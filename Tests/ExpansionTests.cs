using Potato;
using System;
using System.Linq;
using System.Text.Json;

static class ExpansionTests
{
    public static void Run(Rules rules, Action<bool,string> check)
    {
        var options=new JsonSerializerOptions { IncludeFields=true, IgnoreReadOnlyProperties=true };
        Farm Restore(Farm f) => JsonSerializer.Deserialize<Farm>(JsonSerializer.Serialize(f,options),options);
        var old=new Farm{version=3,owns=new bool[9],cash=71,autoPack=true,autoWash=true};
        old.owns[0]=old.owns[5]=old.owns[7]=true;
        old.shelves[1]=new Batch(5,98,Stage.Peeled){done=3};
        old.Identify(ref old.shelves[1]);
        old.shelves[2]=new Batch(5,98,Stage.Packed);
        old.hand=new Batch(5,90);
        old.Identify(ref old.hand);
        old.grip=new Tuber{id=old.nextId++,grade=91};
        old.loose.Add(new Loose{item=new Tuber{id=old.nextId++,grade=98},y=.63f,wx=3});
        var doc=JsonSerializer.SerializeToNode(old,options).AsObject();
        foreach(string name in new[]{"rawStock","washedStock","autoFeed","autoPlant","autoIntake","autoCourier",
            "intakeTimer","courierTimer","plantCycle","feedCycle","workerToCellar"}) doc.Remove(name);
        var f=doc.Deserialize<Farm>(options);
        check(f.Upgrade() && f.Upgrade() && f.Valid() && f.version==4 && f.owns.Length==18 && f.autoPack &&
            f.autoWash && f.owns[7] && !f.workerToCellar && !f.autoCourier && f.CellarLimit==100 && f.CellarCount==0,
            "Migracja 0.1.2 zachowuje zakupy, przełączniki i starą trasę B1");
        check(f.cash==71 && f.Stock(3).done==3 && f.Stock(3).items[4].id==5 && f.Stock(4).count==5 &&
            f.hand.items[4].id==10 && f.grip.id==11 && f.loose.Single().item.id==12 && f.nextId==13,
            "Migracja wszystkich półek, pracy w toku, dłoni i lotu bez zmiany identyfikatorów");
        var under=doc.Deserialize<Farm>(options);
        under.playerX=under.bucketX=under.loose[0].x=Handling.CellarX;
        under.playerZ=under.bucketZ=under.loose[0].z=Handling.CellarZ(0);
        under.carrying=false;
        check(under.Upgrade() && under.playerX> -6.9f && under.bucketX> -6.9f && under.loose[0].x> -6.9f &&
            under.loose[0].item.id==12 && under.hand.count==5,"Usunięcie kolizji starego zapisu z nowym magazynem");
        var bad=Restore(f);
        bad.rawStock=bad.hand;
        check(!bad.Valid(),"Zapis nie może zawierać tej samej sztuki w wiadrze i magazynie");

        foreach(bool triple in new[]{false,true})
        {
            f=new Farm{cash=500};
            var game=new Business(f,rules);
            if(triple && !game.Purchase(Farm.Triple)) throw new Exception("Uchwyty");
            for(int j=0;j<4;j++)
            {
                if(!game.Field(0)||!game.Field(0)||!game.Field(0)||!game.Field(0)) throw new Exception("Pole");
                game.Tick(23);
                if(!game.Field(0)) throw new Exception("Zbiór");
                foreach(var loose in f.loose.ToArray()) if(!game.Pick(loose.item.id,true)) throw new Exception("Chwyt");
            }
            check(f.hand.count==20 && f.hand.quality==100 && f.Valid() && game.Deposit(3) && game.Retrieve(3),
                "Cztery plony mieszczą się w wiadrze i jednej skrzyni");
            int moves=0;
            for(int i=0;i<6;i++)
            {
                if(i==3)
                {
                    if(!game.UseStation(3) || f.slots[3].batch.count!=20) throw new Exception("Garnek");
                    game.Tick(6);
                    if(!game.UseStation(3)) throw new Exception("Koszyk");
                    continue;
                }
                while((int)f.hand.stage==i)
                {
                    if(!game.UseStation(i) || ++moves>100 || !f.Valid()) throw new Exception("Ruch przy blacie");
                    if(f.hand.done==6)
                    {
                        if(!game.Deposit(0)) throw new Exception("Odkładanie partii");
                        f=Restore(f);
                        game=new Business(f,rules);
                        if(!f.Upgrade() || !game.Retrieve(0) || f.hand.done!=6) throw new Exception("Wznowienie partii");
                    }
                }
            }
            check(moves==(triple?35:100) && f.produced==20 && f.hand.count==20 && f.hand.stage==Stage.Packed,
                "Pełne wiadro przez wszystkie blaty i garnek, liczba ruchów przy pięciu blatach "+moves);
            check(f.expenses==12+16+(triple?rules.machines[Farm.Triple].cost:0) && game.Sell() &&
                f.income==198 && f.todaySold==20 && f.Valid(),"Materiały na cztery piątki i jedna premia za 20 paczek");
        }

        f=new Farm{cash=3000};
        var b=new Business(f,rules);
        check(!b.Purchase(-1) && !b.Purchase(18) && !b.Purchase(Farm.Drive) && !b.Purchase(Farm.Intake) &&
            !b.Purchase(Farm.SiloIII) && f.cash==3000,"Wymagania ulepszeń bez pobierania opłaty");
        check(b.Purchase(Farm.SiloII) && b.Purchase(Farm.SiloIII) && !b.Purchase(Farm.SiloII) &&
            f.CellarLimit==400 && b.Purchase(Farm.Rake) && b.Purchase(Farm.Worker),"Kolejne nadstawki, zbierak i pracownica");
        f.plots[0].soil=Soil.Ripe;
        check(b.WorkerAction(0) && b.WorkerTarget()==7 && b.WorkerAction(7) && f.CellarCount==4 &&
            b.ToggleDevice(Farm.Worker) && !f.workerToCellar,"Nowa trasa do magazynu przy polu i powrót na B1");
        check(b.Purchase(0) && b.Purchase(Farm.Drive) && b.Purchase(Farm.Intake) && b.TickIntake(.1f)==0 &&
            Math.Abs(b.SecondsLeft(0)-2)<.0001f,"Napęd zwiększa prędkość myjki o 50 procent");
        b.Tick(1.95f);
        check(!f.slots[0].Ready(0),"Napęd nie pomija ostatniego kroku");
        b.Tick(.051f);
        check(f.slots[0].Ready(0) && b.Purchase(1) && f.BeltTime<.58f,"Umyta partia i szybsza taśma");
        f.hand=new Batch(20,90,Stage.Sliced);
        b.UseStation(3);
        b.Tick(4);
        check(f.slots[3].elapsed==4 && f.slots[1].batch.count==4,"Napęd nie przyspiesza ręcznego smażenia");
        f.rack=new Batch(20,100,Stage.Packed);
        check(b.Purchase(Farm.Courier) && b.TickCourier(29)==0 && b.Dispatch()==198 && f.courierTimer==0 &&
            b.TickCourier(1)==0 && f.todaySold==20 && f.Valid(),"Ręczny odbiór przed kurierem anuluje licznik i drugą zapłatę");
        check(!b.ToggleDevice(Farm.SiloIII) && !b.ToggleDevice(-1) && !b.ToggleDevice(Farm.Feeder),
            "Panel automatyzacji odrzuca niedostępne przełączniki");

        int hits=0;
        for(int lane=0;lane<2;lane++)
        foreach(float step in new[]{.01f,.02f,1f/30})
        foreach(float distance in new[]{.45f,1.3f,2.4f,3.2f})
        foreach(float zOffset in new[]{-.45f,0f,.45f})
        {
            float x=Handling.CellarX+distance,z=Handling.CellarZ(lane)+zOffset,y=1.36f;
            int n=Handling.FlightSteps((float)Math.Sqrt(distance*distance+zOffset*zOffset+.28f*.28f),step);
            float vx=Handling.LaunchSpeed(-distance,0,Handling.Drag,step,n);
            float vy=Handling.LaunchSpeed(Handling.CellarLip-y,-9.81f,Handling.Drag,step,n);
            float vz=Handling.LaunchSpeed(-zOffset,0,Handling.Drag,step,n);
            for(int j=0;j<n+2;j++)
            {
                float damping=1-Handling.Drag*step;
                vx*=damping; vy=(vy-9.81f*step)*damping; vz*=damping;
                if(Handling.CellarCrossing(x,y,z,x+vx*step,y+vy*step,z+vz*step)==lane){hits++;break;}
                x+=vx*step; y+=vy*step; z+=vz*step;
            }
        }
        check(hits==72 && Handling.CellarCrossing(-8,0,-2.75f,-8,2,-2.75f)==-1,
            "72 trajektorie do dwóch komór i odrzucenie trafienia od spodu");
    }
}
