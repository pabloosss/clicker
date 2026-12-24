using Potato;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

static class EmpireTests
{
    public static void Run(Rules rules, Action<bool,string> check)
    {
        const int opening=5000, hz=8;
        const float dt=1f/hz;
        var f=new Farm { cash=opening };
        var game=new Business(f,rules);
        var json=new JsonSerializerOptions { IncludeFields=true, IgnoreReadOnlyProperties=true };
        int investment=rules.machines.Sum(m=>m.cost);
        int expenses=investment, sales=0, income=0, soldCosts=0;
        int step=0, day=1, oldSales=0, oldIncome=0, oldExpenses=0, oldPacked=0, packed=0;
        int crops=0, delivered=0, sown=0, fertilized=0, intakes=0, pickups=0, saved=0, peak=0;
        int courierOn=-1, intakeOn=-1, stoppedSales=0;
        float courierTime=0, intakeTime=0;
        bool blocked=false, resumed=false, loadedFull=false, resumedIntake=false;
        var whole=new Dictionary<int,int>();
        var seen=new HashSet<int>();
        int cut=0, harvested=0;

        void Require(bool good,string detail)
        {
            if(!good) throw new Exception($"Automatyzacja, dzień {f.day}, krok {step}. {detail}");
        }
        void Reload()
        {
            string snapshot=JsonSerializer.Serialize(f,json);
            f=JsonSerializer.Deserialize<Farm>(snapshot,json);
            Require(f.Upgrade() && snapshot==JsonSerializer.Serialize(f,json),"Niezgodny stan po odczycie");
            game=new Business(f,rules);
            saved++;
        }

        for(int i=0;i<rules.machines.Length;i++) Require(game.Purchase(i),"Zakup "+i);
        check(f.owns.Length==18 && f.owns.All(x=>x) && f.cash==opening-expenses && f.CellarLimit==400 &&
            f.autoFeed && f.autoPlant && f.autoIntake && f.autoCourier && f.workerToCellar &&
            game.ToggleDock(0) && f.autoPack, "Wszystkie 18 zakupów i automatyczna trasa od pola do kuriera");

        // A trip to the next job takes two seconds here. A real NavMesh run is separate.
        void Worker()
        {
            int job=game.WorkerTarget();
            if(job<0) return;
            Soil soil=job<6?f.plots[job].soil:Soil.Grass;
            bool rich=job<6 && f.plots[job].enriched;
            Require(game.WorkerAction(job),"Odmowa zadania Mai");
            if(job==7) delivered++;
            if(soil==Soil.Dug) sown++;
            if(job>=6 || soil!=Soil.Ripe) return;
            crops++;
            Require(f.workerLoad.count==(rich?5:4),"Niezgodny plon po zbiorze");
            foreach(var t in f.workerLoad.items)
            {
                harvested++;
                Require(t.id==harvested && t.grade==(rich?100:90),"Numer lub jakość nowej bulwy");
                whole.Add(t.id,t.grade);
            }
        }

        // Recreate the courier manifest and value before Dispatch clears the shelves.
        void Pickup()
        {
            int count=0, amount=0;
            for(int i=0;i<Farm.StockCount;i+=2)
            {
                Batch lot=f.Stock(i);
                if(lot.Empty) continue;
                Require(lot.stage==Stage.Packed && lot.done==0,"Niedokończona paczka na wysyłce");
                count+=lot.count;
                int quality=lot.quality>=95?2:1;
                amount+=lot.count*(rules.products[6].price+f.Demand+quality);
                soldCosts+=4*((lot.count+4)/5);
            }
            Require(count>0 && f.autoCourier,"Pusty lub wstrzymany odbiór");
            if(sales-oldSales<12 && sales-oldSales+count>=12) amount+=18;
            sales+=count;
            income+=amount;
            pickups++;
        }

        void Audit()
        {
            seen.Clear();
            int units=sales, goods=sales;
            expenses=investment+2*sown+fertilized+4*crops+soldCosts;
            void Count(Batch lot)
            {
                if(lot.Empty) return;
                units+=lot.count;
                if(lot.stage<=Stage.Peeled)
                {
                    foreach(var t in lot.items)
                        Require(seen.Add(t.id) && whole.TryGetValue(t.id,out int grade) && grade==t.grade,
                            "Podwójny, utracony lub zmieniony ziemniak");
                }
                else
                {
                    goods+=lot.count;
                    int supplies=(lot.count+4)/5;
                    if(lot.stage>=Stage.Fried) expenses+=2*supplies;
                    if(lot.stage>=Stage.Salted) expenses+=supplies;
                    if(lot.stage==Stage.Packed) { expenses+=supplies; packed+=lot.count; }
                }
            }
            packed=sales;
            Count(f.workerLoad);
            Count(f.rawStock);
            Count(f.washedStock);
            foreach(var slot in f.slots) Count(slot.batch);
            for(int i=0;i<Farm.StockCount;i++) Count(f.Stock(i));
            Require(f.Valid() && f.hand.Empty && !f.grip.Present && f.loose.Count==0 &&
                harvested==units && harvested==f.nextId-1 && seen.Count==whole.Count && goods==cut,
                "Nie zgadza się bilans przed krojeniem lub po nim");
            Require(f.sold==sales && f.todaySold==sales-oldSales && f.produced==packed-oldPacked &&
                f.cash==opening+income-expenses && f.income==income-oldIncome && f.expenses==expenses-oldExpenses,
                "Niezgodna sprzedaż, produkcja lub bilans finansowy");
        }

        // Stop dispatch for two days, then let the line drain. Pause intake in the
        // middle of its cooldown while the courier continues to collect packages.
        int daySteps=(int)(Farm.Day*hz), stop=4*daySteps;
        for(step=0;step<stop+2*daySteps;step++)
        {
            if(step>=stop && f.workerLoad.Empty) f.workerPaused=true;
            if(step==stop)
            {
                Require(game.ToggleDevice(Farm.Planter) && game.ToggleDevice(Farm.Feeder),"Wyłączenie uprawy");
            }
            if(courierOn<0 && f.courierTimer>=5)
            {
                courierOn=step+2*daySteps;
                courierTime=f.courierTimer;
                stoppedSales=f.sold;
                Require(game.ToggleDevice(Farm.Courier) && !f.autoCourier,"Wstrzymanie kuriera");
                Reload();
            }
            if(step==courierOn) Require(game.ToggleDevice(Farm.Courier) && f.autoCourier,"Wznowienie odbiorów");
            if(resumed && intakeOn<0 && f.intakeTimer>0)
            {
                intakeOn=step+60*hz;
                intakeTime=f.intakeTimer;
                Require(game.ToggleDevice(Farm.Intake) && !f.autoIntake,"Wstrzymanie podajnika");
                Reload();
            }
            if(step==intakeOn) Require(game.ToggleDevice(Farm.Intake) && f.autoIntake,"Wznowienie podajnika");

            Batch slicing=f.slots[2].batch;
            game.Tick(dt);
            if(!slicing.Empty && slicing.stage==Stage.Peeled && f.slots[2].Ready(2))
                foreach(var t in slicing.items)
                {
                    Require(whole.Remove(t.id),"Powtórne krojenie tej samej sztuki");
                    cut++;
                }
            if(f.day!=day)
            {
                day=f.day;
                oldIncome=income; oldExpenses=expenses; oldPacked=packed; oldSales=sales;
            }
            if(step%(2*hz)==0) Worker();
            game.TickFieldMachines(dt,-1);
            if(game.plantedBed>=0 && !game.tilling) sown++;
            if(game.fedBed>=0) fertilized++;
            game.TickDocks(dt);
            int lane=game.TickIntake(dt);
            if(lane>=0)
            {
                Require(f.autoIntake && lane==0,"Nieoczekiwane pobranie z magazynu");
                intakes++;
                if(intakeOn>=0 && step>=intakeOn) resumedIntake=true;
            }
            if(!f.autoIntake) Require(f.intakeTimer==intakeTime && lane==-1,"Podajnik zadziałał podczas pauzy");
            int prior=income;
            int value=game.TickCourier(dt,Pickup);
            Require(value==income-prior,"Kurier zapłacił inną kwotę niż wycena");
            if(!f.autoCourier)
                Require(f.sold==stoppedSales && value==0 && courierTime==f.courierTimer,"Kurier zadziałał podczas pauzy");
            if(blocked && value>0) resumed=true;
            peak=Math.Max(peak,f.CellarCount);
            if(!f.autoCourier && f.CellarCount==f.CellarLimit && game.WorkerTarget()==-1 &&
                Enumerable.Range(0,6).All(i=>f.slots[i].Ready(i)))
            {
                blocked=true;
                if(!loadedFull) { Reload(); loadedFull=true; }
            }
            Audit();
            if(step>=stop && harvested==sales && whole.Count==0) break;
        }
        check(sown>0 && fertilized>0 && crops>0 && delivered>0 && intakes>0,
            "Automatyczna uprawa i dostawy Mai do magazynu nieobranych");
        check(courierOn>0 && peak==400 && blocked && resumed && pickups>1,
            "Dwie doby bez kuriera, pełne 400 miejsc i wznowienie odbiorów");
        check(intakeOn>0 && resumedIntake && loadedFull && saved==3,
            "Zapis podczas obu pauz i przy pełnej linii, potem ponowne podawanie");
        check(f.day>=5 && f.workerPaused && sales==harvested && cut==harvested && whole.Count==0 &&
            f.sold==sales && f.cash==opening+income-expenses && income>expenses,
            "Pełny rozładunek automatycznej linii, każda bulwa pokrojona i sprzedana raz");
        Console.WriteLine($"Pełna automatyzacja • {step+1} kroków, {harvested} ziemniaków, {sales} sprzedanych paczek, odbiory kuriera {pickups}, pobrania z magazynu {intakes}, {income} zł wpływów, {expenses} zł kosztów.");
    }
}
