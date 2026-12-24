using Potato;
using System;
using System.Linq;
using System.Text.Json;

static class FlowTests
{
    public static void Run(Rules rules, Action<bool,string> check)
    {
        const float dt=.125f;
        const int opening=1500, perCrop=4;
        var json=new JsonSerializerOptions { IncludeFields=true, IgnoreReadOnlyProperties=true };
        var f=new Farm { cash=opening };
        var b=new Business(f,rules);
        int investments=rules.machines.Take(9).Sum(m=>m.cost);
        for(int i=0;i<9;i++)
            if(!b.Purchase(i)) throw new Exception("Nieudany zakup maszyny "+i);
        f.workerToCellar=false; // Legacy B1 route with both dock switches.
        check(b.ToggleDock(0) && b.ToggleDock(1) && f.cash==opening-investments,
            "Start pełnej linii z pracownicą i oboma przeładunkami");

        int step=0, sown=0, crops=0, direct=0, buffered=0, fed=0;
        int shipped=0, revenue=0, expenses=investments, packed=0, bonuses=0;
        int day=1, priorSales=0, priorRevenue=0, priorExpenses=0, priorPacked=0;
        int jams=0, held=0, restarts=0, reloads=0;
        bool savedBelt=false, savedBlock=false, waitingForRestart=false;
        int[] market={0,1,-1,2};

        void Require(bool good,string message)
        {
            if(!good) throw new Exception($"Cykl produkcji, krok {step}, dzień {f.day}. {message}");
        }

        void Reload()
        {
            string snapshot=JsonSerializer.Serialize(f,json);
            f=JsonSerializer.Deserialize<Farm>(snapshot,json);
            Require(f.Upgrade() && JsonSerializer.Serialize(f,json)==snapshot,"Zmiana stanu po wczytaniu");
            b=new Business(f,rules);
            reloads++;
        }

        void Dispatch()
        {
            int amount=f.Stock(0).count+f.Stock(2).count+f.Stock(4).count;
            int today=shipped-priorSales;
            bool bonus=today<12 && today+amount>=12;
            // Each harvest is unfertilized. Its grade is 90, adding 1 zł per pack.
            int price=rules.products[6].price+1+market[(f.day-1)%4];
            int value=amount*price+(bonus?18:0);
            Require(b.DispatchQuote(out int count)==value && count==amount &&
                    b.Dispatch()==value && b.Dispatch()==0,"Niezgodna wycena lub podwójna sprzedaż");
            revenue+=value;
            shipped+=amount;
            if(bonus) bonuses++;
        }

        // Recreate the ledger from inventories and farm operations, independently
        // of the business's payment methods. A batch on a belt still has one owner.
        void Audit()
        {
            int units=shipped;
            packed=shipped;
            expenses=investments+2*sown+4*crops+4*(shipped/perCrop);
            void Count(Batch batch)
            {
                if(batch.Empty) return;
                Require(batch.count==perCrop && batch.quality==90,"Uszkodzona partia");
                units+=batch.count;
                if(batch.stage>=Stage.Fried) expenses+=2;
                if(batch.stage>=Stage.Salted) expenses++;
                if(batch.stage==Stage.Packed) { expenses++; packed+=batch.count; }
            }
            Count(f.workerLoad);
            for(int i=0;i<Farm.StockCount;i++) Count(f.Stock(i));
            foreach(var slot in f.slots) Count(slot.batch);
            Require(f.Valid() && f.hand.Empty && !f.grip.Present && f.loose.Count==0 &&
                units==crops*perCrop && f.sold==shipped && f.nextId==1+units,"Nie zgadza się liczba porcji");
            Require(f.cash==opening+revenue-expenses && f.income==revenue-priorRevenue &&
                f.expenses==expenses-priorExpenses,"Nie zgadza się saldo lub przepływy dnia");
            Require(f.produced==packed-priorPacked && f.todaySold==shipped-priorSales,"Nie zgadza się raport dnia");
        }

        // Four full in-game days at 8 Hz. Simulate arrival once per second,
        // leaving movement, rendering and NavMesh to the Unity Play checks.
        int productionSteps=(int)(4*Farm.Day/dt);
        for(step=0;step<productionSteps+1200;step++)
        {
            bool drain=step>=productionSteps;
            if(drain && f.workerLoad.Empty) f.workerPaused=true;
            b.Tick(dt);
            if(f.day!=day)
            {
                day=f.day;
                priorSales=shipped; priorRevenue=revenue;
                priorExpenses=expenses; priorPacked=packed;
            }
            if(step%8==0)
            {
                int job=b.WorkerTarget();
                if(job>=0)
                {
                    if(job==6)
                    {
                        if(f.slots[0].batch.Empty) direct++; else buffered++;
                    }
                    else if(f.plots[job].soil==Soil.Dug) sown++;
                    else if(f.plots[job].soil==Soil.Ripe) crops++;
                    Require(b.WorkerAction(job),"Pracownica nie wykonała dostępnej czynności");
                }
            }
            int moved=b.TickDocks(dt);
            if(moved==1) fed++;
            if(waitingForRestart && moved==0) { restarts++; waitingForRestart=false; }
            if(!savedBelt && f.slots.Any(s=>s.belt>0)) { Reload(); savedBelt=true; }

            bool blocked=!f.Stock(0).Empty && !f.Stock(2).Empty && !f.Stock(4).Empty && !f.crate.Empty;
            for(int i=0;blocked && i<f.slots.Length;i++) blocked=f.slots[i].Ready(i);
            if(blocked && !drain)
            {
                Require(moved<0 && b.WorkerTarget()==-1,"Linia nadpisuje zajęty bufor");
                if(!savedBlock) { Reload(); savedBlock=true; }
                if(++held==40)
                {
                    Dispatch();
                    jams++;
                    held=0;
                    waitingForRestart=true;
                }
            }
            else if(drain) Dispatch();
            else Require(held==0,"Zator zniknął bez odbioru towaru");
            Audit();
            if(drain && shipped==crops*perCrop) break;
        }
        check(direct>0 && buffered>0 && fed==buffered && f.xp==direct+buffered,
            "Maja dostarczyła ziemniaki bezpośrednio i przez B1. Każda dostawa trafiła do myjki");
        check(savedBlock && savedBelt && reloads==2,
            "Wczytanie podczas ruchu taśmy i przy pełnych buforach zachowało cały stan");
        check(jams>=20 && restarts==jams,
            "Pełne magazyny wstrzymują produkcję. Każda wysyłka wznawia linię");
        check(f.day>=5 && bonuses>=4 && revenue>expenses && f.cash==opening+revenue-expenses,
            "Cztery doby produkcji z uwzględnieniem kosztów, dziennych cen i premii");
        check(crops==direct+buffered && shipped==crops*perCrop && packed==shipped,
            "Po opróżnieniu linii każda zebrana porcja została sprzedana dokładnie raz");
        Console.WriteLine($"Cykl magazynu • {step+1} kroków, {jams} zatorów, dostawy przez B1 {fed}, sprzedane paczki {shipped}, przychód {revenue} zł, wydatki {expenses} zł, saldo {f.cash} zł.");
    }
}
