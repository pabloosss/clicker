using System;

namespace Potato
{
    public sealed partial class Farm
    {
        public Batch rawStock, washedStock;
        public int CellarCount => rawStock.count + washedStock.count;
        public int CellarLimit => owns[SiloIII] ? 400 : owns[SiloII] ? 200 : 100;

        public Batch Cellar(int lane) => lane == 0 ? rawStock : lane == 1 ? washedStock : default;

        internal ref Batch CellarLane(int lane)
        {
            if (lane == 0) return ref rawStock;
            if (lane == 1) return ref washedStock;
            throw new ArgumentOutOfRangeException(nameof(lane));
        }

        // Both compartments share a limit. Check each count before adding them
        // and use the same ID set as the rest of the save, including loose tubers.
        bool CellarValid(Func<Batch, bool> inspect)
        {
            int limit = CellarLimit;
            bool ValidLane(Batch b, Stage expected) =>
                b.count >= 0 && b.count <= limit && b.done == 0 &&
                (b.stage == expected || (b.Empty && b.stage == Stage.Raw)) &&
                b.quality >= 0 && b.quality <= 100 && inspect(b);
            return ValidLane(rawStock, Stage.Raw) && ValidLane(washedStock, Stage.Washed) &&
                CellarCount <= limit;
        }
    }

    public sealed partial class Business
    {
        static bool Unpeeled(Stage stage) => stage == Stage.Raw || stage == Stage.Washed;

        public int PreviewDeposit(bool single = false)
        {
            int free = f.CellarLimit - f.CellarCount;
            if (free <= 0) return 0;
            if (f.grip.Present) return f.grip.Valid && Unpeeled(f.grip.stage) ? 1 : 0;
            if (!f.carrying || !Intact(f.hand) || !Unpeeled(f.hand.stage)) return 0;
            return single ? 1 : Math.Min(f.hand.count, free);
        }

        public int ToCellar(bool single = false)
        {
            int count = PreviewDeposit(single);
            if (count == 0) return 0;
            if (f.grip.Present)
            {
                Append(ref f.CellarLane((int)f.grip.stage), f.grip);
                f.grip = default;
            }
            else Pour(ref f.hand, ref f.CellarLane((int)f.hand.stage), count);
            return count;
        }

        public int PreviewWithdrawal(int lane, bool single = false)
        {
            Batch stock = f.Cellar(lane);
            if (f.grip.Present || !Intact(stock) || (int)stock.stage != lane) return 0;
            if (single) return 1;
            if (!f.carrying || (!f.hand.Empty && (!Intact(f.hand) || f.hand.stage != stock.stage))) return 0;
            return Math.Min(Farm.Capacity - f.hand.count, stock.count);
        }

        public int FromCellar(int lane, bool single = false)
        {
            int count = PreviewWithdrawal(lane, single);
            if (count == 0) return 0;
            ref Batch stock = ref f.CellarLane(lane);
            if (single) f.grip = Extract(ref stock, stock.count - 1);
            else Pour(ref stock, ref f.hand, count);
            return count;
        }

        public bool CatchInCellar(int id)
        {
            Loose loose = Find(id);
            if (loose == null || !loose.item.Valid || !Unpeeled(loose.item.stage) ||
                f.CellarCount >= f.CellarLimit) return false;
            Append(ref f.CellarLane((int)loose.item.stage), loose.item);
            f.loose.Remove(loose);
            return true;
        }

        public bool CanStoreCrop(int count) => count > 0 && count <= f.CellarLimit - f.CellarCount;

        public bool StoreCrop()
        {
            if (!CanStoreCrop(f.workerLoad.count) || f.workerLoad.stage != Stage.Raw || f.workerLoad.done != 0)
                return false;
            Move(ref f.workerLoad, ref f.rawStock, false);
            return true;
        }

        public int FeedCellar(int lane)
        {
            Batch stock = f.Cellar(lane);
            if (!Intact(stock) || (int)stock.stage != lane || !f.owns[lane] || Reserved(lane)) return 0;
            Slot machine = f.slots[lane];
            if (!machine.batch.Empty || machine.belt > 0) return 0;
            int count = Math.Min(stock.count, Farm.Capacity);
            Pour(ref f.CellarLane(lane), ref machine.batch, count);
            machine.elapsed = machine.belt = 0;
            return count;
        }

        // Keep the remaining prefix in place. Splitting once avoids repeated array
        // copies for each potato, and StackOf recalculates both grades from the IDs.
        void Pour(ref Batch source, ref Batch target, int count)
        {
            if (count == source.count || count == 1)
            {
                Move(ref source, ref target, count == 1);
                return;
            }
            f.Identify(ref source);
            f.Identify(ref target);
            var remaining = new Tuber[source.count - count];
            var combined = new Tuber[target.count + count];
            Array.Copy(source.items, remaining, remaining.Length);
            if (!target.Empty) Array.Copy(target.items, combined, target.count);
            Array.Copy(source.items, remaining.Length, combined, target.count, count);
            source = StackOf(remaining);
            target = StackOf(combined);
        }
    }
}
