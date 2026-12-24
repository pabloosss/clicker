using System;

namespace Potato
{
    public sealed partial class Business
    {
        public readonly Farm f;
        public readonly Rules rules;
        public Business(Farm farm, Rules definitions) { f = farm; rules = definitions; }
        void Pay(int amount) { f.cash -= amount; f.expenses += amount; }
        void Earn(int amount) { f.cash += amount; f.income += amount; }

        public bool Purchase(int i)
        {
            if(i<0 || i>=rules.machines.Length || MissingRequirement(i)!="") return false;
            int cost = rules.machines[i].cost;
            if (f.owns[i] || f.cash < cost || (i < 6 && !f.slots[i].batch.Empty)) return false;
            Pay(cost);
            f.owns[i] = true;
            if(i==Farm.Worker) f.workerToCellar=true;
            if(i==Farm.Planter) f.autoPlant=true;
            if(i==Farm.Feeder) f.autoFeed=true;
            if(i==Farm.Intake) f.autoIntake=true;
            if(i==Farm.Courier) f.autoCourier=true;
            return true;
        }

        public bool Sell()
        {
            int money = f.Quote(rules);
            if (!f.carrying || money == 0) return false;
            RecordSale(money, f.hand.stage == Stage.Packed ? f.hand.count : 0);
            f.hand = default;
            return true;
        }

        void RecordSale(int money, int packs)
        {
            f.sold += packs;
            f.todaySold += packs;
            Earn(money);
        }

        public bool OddJob()
        {
            if (f.cash >= 2) return false;
            Earn(10);
            return true;
        }

        public bool Field(int i, bool employee = false)
        {
            if (i < 0 || i >= f.Area) return false;
            Plot p = f.plots[i];
            switch (p.soil)
            {
                case Soil.Grass: p.soil = Soil.Dug; break;
                case Soil.Dug:
                    if (f.cash < (employee ? 6 : 2)) return false;
                    Pay(2);
                    p.soil = Soil.Planted;
                    break;
                case Soil.Planted: p.soil = Soil.Wet; break;
                case Soil.Wet:
                    if (employee || p.enriched || f.cash < 1) return false;
                    Pay(1);
                    p.enriched = true;
                    break;
                case Soil.Ripe:
                    Batch crop = p.enriched ? new Batch(5, 100) : new Batch(4);
                    f.Identify(ref crop);
                    if (employee)
                    {
                        if (!f.workerLoad.Empty || f.cash < 4) return false;
                        Pay(4);
                        f.workerLoad = crop;
                    }
                    else Unearth(crop,i);
                    p.Clear();
                    break;
                default: return false;
            }
            return true;
        }

        public bool TakeCrate() => f.hand.Empty && Retrieve(1);

        static void Transfer(ref Batch source, ref Batch target)
        {
            target = source;
            source = default;
        }

        public bool Reserved(int i) => i>0 && f.slots[i-1].belt>0;

        public bool UseStation(int i)
        {
            if (!f.carrying) return false;
            Slot slot = f.slots[i];
            if (!slot.batch.Empty)
            {
                if (!f.hand.Empty || slot.belt > 0) return false;
                if (i == 3 && !f.owns[i])
                {
                    if (slot.elapsed < 2) return false;
                    int loss = slot.elapsed < Farm.Perfect ? 25 : slot.elapsed > Farm.Burn ? 55 : 0;
                    slot.batch.quality -= loss;
                    Finish(ref slot.batch);
                }
                if (!slot.Ready(i)) return false;
                Transfer(ref slot.batch, ref f.hand);
                slot.elapsed = 0;
                return true;
            }
            if (Reserved(i) || f.hand.Empty || (int)f.hand.stage != i) return false;
            f.Identify(ref f.hand);
            if (f.owns[i] || i == 3)
            {
                Transfer(ref f.hand, ref slot.batch);
                slot.elapsed = slot.belt = 0;
            }
            else
            {
                f.hand.done=Math.Min(f.hand.count,f.hand.done+f.StrokeSize);
                if(f.hand.done==f.hand.count) Finish(ref f.hand);
            }
            return true;
        }

        void Finish(ref Batch batch)
        {
            // Oil, seasoning and film are invoiced on use, even on credit.
            int supplies=(batch.count+4)/5;
            if (batch.stage == Stage.Sliced) Pay(2*supplies);
            if (batch.stage == Stage.Fried) Pay(supplies);
            if (batch.stage == Stage.Salted) { Pay(supplies); f.produced += batch.count; }
            batch.done=0;
            batch.stage++;
            if(batch.stage>Stage.Peeled) batch.items=null;
            else if(batch.items!=null)
                for(int j=0;j<batch.items.Length;j++) batch.items[j].stage=batch.stage;
        }

        public void Tick(float dt)
        {
            f.time += dt;
            if (f.time >= Farm.Day)
            {
                f.time -= Farm.Day;
                f.day++;
                f.todaySold = f.income = f.expenses = f.produced = 0;
            }
            f.rest = Math.Max(0, f.rest - dt);
            for (int i = 0; i < f.Area; i++)
            {
                var p = f.plots[i];
                if (p.soil == Soil.Planted && f.owns[Farm.Sprinkler]) p.soil = Soil.Wet;
                if (p.soil != Soil.Wet) continue;
                p.growth = Math.Min(1, p.growth + dt / Farm.Growth);
                if (p.growth >= 1) p.soil = Soil.Ripe;
            }
            // Downstream first. Never advance one lot through multiple stages in a tick.
            for (int i = 5; i >= 0; --i)
            {
                Slot s = f.slots[i];
                if (s.batch.Empty) continue;
                if (!s.Ready(i))
                {
                    s.elapsed += f.owns[i]?dt*f.Power:dt;
                    if (f.owns[i] && s.elapsed >= rules.machines[i].seconds) Finish(ref s.batch);
                }
                if (i == 5 || !s.Ready(i) || !f.owns[i+1]) continue;
                Slot next = f.slots[i+1];
                if (!next.batch.Empty) continue;
                s.belt += dt / f.BeltTime;
                if (s.belt < 1) continue;
                Transfer(ref s.batch, ref next.batch);
                next.belt = next.elapsed = s.belt = s.elapsed = 0;
            }
        }

        // 6 is the dock next to the washer, 7 is the bulk store by the field.
        int UnloadTarget(int count)
        {
            bool washer=f.owns[0] && f.slots[0].batch.Empty;
            if(f.workerToCellar && (!washer || f.autoIntake) && CanStoreCrop(count)) return 7;
            if(washer || (!f.workerToCellar && f.crate.Empty)) return 6;
            return -1;
        }
        public int WorkerTarget()
        {
            if (!f.owns[Farm.Worker] || f.workerPaused || f.rest > 0) return -1;
            if (!f.workerLoad.Empty) return UnloadTarget(f.workerLoad.count);
            if (f.cash < 4 || UnloadTarget(4)<0) return -1;
            for (int i = 0; i < f.Area; i++)
                if (f.plots[i].soil==Soil.Ripe && UnloadTarget(f.plots[i].enriched?5:4)>=0) return i;
            for (int i = 0; i < f.Area; i++)
            {
                Soil soil = f.plots[i].soil;
                if ((soil == Soil.Planted && !f.owns[Farm.Sprinkler]) ||
                    (f.cash >= 6 && (soil == Soil.Dug || soil == Soil.Grass))) return i;
            }
            return -1;
        }
        public bool WorkerAction(int target)
        {
            if (target < 0 || target != WorkerTarget()) return false;
            if (target < 6) return Field(target, true);
            if (target==7)
            {
                if(!StoreCrop()) return false;
            }
            else if (f.owns[0] && f.slots[0].batch.Empty) Transfer(ref f.workerLoad, ref f.slots[0].batch);
            else Transfer(ref f.workerLoad, ref f.crate);
            f.xp++;
            if (f.xp % 3 == 0) f.rest = 12;
            return true;
        }
    }
}
