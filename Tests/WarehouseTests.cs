using Potato;
using System;
using System.Text.Json;

static class WarehouseTests
{
    static readonly JsonSerializerOptions Options = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };

    static string Save(Farm f) => JsonSerializer.Serialize(f, Options);
    static Farm Restore(Farm f) => JsonSerializer.Deserialize<Farm>(Save(f), Options);

    public static void Run(Rules rules, Action<bool,string> check)
    {
        Farm f = new Farm { version=1, rack=new Batch(3,90,Stage.Washed), crate=new Batch(4) };
        check(f.Upgrade() && f.version==Farm.SaveVersion && f.Stock(0).items==f.rack.items &&
            f.Stock(1).items==f.crate.items && f.nextId==8, "Stary magazyn zachowuje oba pojemniki");
        f.version=2;
        f.grip=new Tuber { id=f.nextId++, grade=97 };
        f.loose.Add(new Loose { item=new Tuber { id=f.nextId++, grade=91 }, y=.6f, vx=.8f });
        f.rack.done=1;
        var legacy=JsonSerializer.SerializeToNode(f,Options).AsObject();
        legacy.Remove("shelves");
        f=legacy.Deserialize<Farm>(Options);
        check(f.Upgrade() && f.Upgrade() && f.version==Farm.SaveVersion && f.Stock(0).done==1 &&
            f.Stock(1).items[0].id==4 && f.grip.id==8 && f.loose[0].item.id==9 &&
            f.nextId==10 && f.Stock(5).Empty, "Migracja wersji 2 zachowuje numery i postęp");
        var b=new Business(f,rules);
        string before=Save(f);
        check(!b.Deposit(-1) && !b.Retrieve(6) && !b.StoreLoose(6,9) &&
            b.CanStoreLoose(2,9) && b.CanDeposit(2) && !b.CanRetrieve(0) && before==Save(f),
            "Podpowiedzi i błędne cele nie zmieniają zapisu");
        f.carrying=false;
        check(b.Deposit(2) && f.Stock(2).items[0].id==8 && !f.grip.Present &&
            !b.Retrieve(2) && b.Retrieve(2,true) && f.grip.id==8 && f.Stock(2).Empty,
            "Odłożenie i podniesienie sztuki bez wiadra");
        // Fill to the new capacity while preserving the original four and their IDs.
        f.hand=new Batch(15,90);
        f.Identify(ref f.hand);
        f.carrying=true;
        var last=f.grip; f.grip=default;
        check(b.Deposit(1) && f.crate.count==19,"Połączenie dwóch zbiorów w skrzyni");
        f.grip=last;
        check(b.Deposit(1) && f.Stock(1).count==Farm.Capacity && f.crate.quality==90 &&
            !b.StoreLoose(1,9) && b.Find(9)!=null, "Pełna skrzynia nie zabiera rzuconej sztuki");
        check(!b.StoreLoose(0,9) && b.StoreLoose(2,9) && !b.StoreLoose(3,9) &&
            f.Stock(2).items[0].id==9 && f.loose.Count==0 && f.Valid(),
            "Jednorazowy odbiór rzutu przez zgodny pojemnik");
        f.carrying=true;
        check(b.Retrieve(1) && !b.Deposit(2) && !b.Retrieve(2) &&
            f.hand.count==Farm.Capacity && f.Stock(2).count==1, "Brak miejsca blokuje całą operację");
        check(b.Deposit(3,true) && f.Stock(3).items[0].id==8 && f.hand.count==19 &&
            f.hand.quality==90 && b.Retrieve(2) && f.hand.quality==90,
            "Podział i łączenie przelicza ocenę z indywidualnych bulw");
        before=Save(f);
        check(!b.Deposit(0) && !b.Deposit(0,true) && !b.Retrieve(0,true) && before==Save(f),
            "Bez zamiany różnych produktów i dzielenia niedokończonej pracy");
        check(b.Deposit(4) && b.Retrieve(0) && f.hand.done==1 && b.Deposit(5) &&
            f.Stock(5).done==1 && f.Valid(), "Przeniesienie partii ze stanem obierania");
        f=Restore(f);
        b=new Business(f,rules);
        check(f.Valid() && b.Retrieve(5) && b.UseStation(1) && b.UseStation(1) &&
            f.hand.stage==Stage.Peeled && f.hand.items[0].id==1,
            "Dokończenie pracy po zmianie skrzyni i wczytaniu");
        f.shelves[0]=f.hand;
        check(!f.Valid(), "Wykrycie powielonej sztuki także na nowych półkach");
        f.shelves=new Batch[3];
        check(!f.Valid() && !b.Deposit(5), "Odrzucenie uszkodzonej liczby półek");

        f=new Farm();
        b=new Business(f,rules);
        f.owns[Farm.Worker]=true; f.workerToCellar=false;
        f.plots[0].soil=Soil.Ripe;
        f.hand=new Batch(3,95,Stage.Packed);
        check(b.WorkerAction(0) && b.Deposit(1) && !b.WorkerAction(6) &&
            f.workerLoad.count==4 && f.Stock(1).stage==Stage.Packed,
            "Dostawa Mai ustępuje towarowi odłożonemu w drodze");
        check(!b.Retrieve(1,true) && b.Retrieve(1) && b.WorkerAction(6) &&
            f.crate.count==4 && f.hand.stage==Stage.Packed && f.Valid(),
            "Zwolnienie skrzyni odblokowuje dostawę");
        check(b.Deposit(5) && b.TakeCrate() && b.Withdraw() && b.Deposit(2) &&
            f.hand.count==3 && f.Stock(2).count==1 && f.grip.id==0,
            "Najpierw odkłada się sztukę z dłoni");
        check(b.Deposit(2) && f.Stock(2).count==4 && f.hand.Empty &&
            b.Retrieve(5) && f.hand.quality==95 && b.Sell() && f.sold==3 && f.Valid(),
            "Scalenie plonu i sprzedaż paczek z magazynu");

        // Replay mixed inputs with intermittent reloads. Every transfer must preserve
        // all 25 unique IDs, their grades, and the original source on a blocked action.
        f=new Farm();
        b=new Business(f,rules);
        for(int i=0;i<5;i++)
        {
            f.hand=new Batch(5,90+i);
            if(!b.Deposit(i)) throw new Exception("Nieudane przygotowanie magazynu");
        }
        var random=new Random(624);
        for(int n=0;n<2000;n++)
        {
            int bin=random.Next(Farm.StockCount);
            bool single=random.Next(2)==0, take=random.Next(2)==0;
            bool allowed=take?b.CanRetrieve(bin,single):b.CanDeposit(bin,single);
            string original=allowed?null:Save(f);
            bool moved=take?b.Retrieve(bin,single):b.Deposit(bin,single);
            if(allowed!=moved || (!moved && Save(f)!=original)) throw new Exception("Niezgodna operacja "+n);
            if(n%43==0) { f=Restore(f); b=new Business(f,rules); }
            int amount=f.hand.count+(f.grip.Present?1:0);
            for(int i=0;i<Farm.StockCount;i++) amount+=f.Stock(i).count;
            if(amount!=25 || f.nextId!=26 || !f.Valid()) throw new Exception("Błąd bilansu w kroku "+n);
        }
        check(f.Valid(), "2000 losowych operacji i powrotów do zapisu bez utraty sztuk");

        f=new Farm { crate=new Batch(3,90) };
        f.Identify(ref f.crate);
        b=new Business(f,rules);
        check(!b.ToggleDock(0) && !b.ToggleDock(1) && !b.ToggleDock(2) &&
            !f.autoPack && !f.autoWash, "Automatyczne przeładunki wymagają odpowiednich maszyn");
        f.owns[0]=f.owns[5]=true;
        f.slots[5].batch=new Batch(4,96,Stage.Packed);
        before=Save(f);
        check(b.TickDocks(1)==-1 && Save(f)==before, "Przeładunek domyślnie wyłączony");
        check(b.ToggleDock(1) && b.ToggleDock(0) && f.autoWash && f.autoPack &&
            b.TickDocks(0)==-1, "Włączenie podajnika i odbioru. Pauza zatrzymuje przeładunek");
        f=Restore(f);
        b=new Business(f,rules);
        check(f.autoWash && f.autoPack && b.TickDocks(.02f)==0 &&
            f.rack.stage==Stage.Packed && f.rack.quality==96 && f.crate.count==3 &&
            f.slots[5].batch.Empty && f.Valid(), "Pierwszy odbiór po wczytaniu idzie do A1");
        f.slots[5].batch=new Batch(2,89,Stage.Packed);
        check(b.TickDocks(.6f)==-1 && b.TickDocks(.11f)==1 && f.crate.Empty &&
            f.slots[0].batch.items[0].id==1 && f.slots[5].batch.count==2,
            "Odstęp między dostawami i naprzemienna obsługa B1");
        check(b.TickDocks(.7f)==2 && f.Stock(2).count==2 && f.Stock(0).count==4,
            "Zajęte A1 kieruje partię do A2");
        f.slots[5].batch=new Batch(3,82,Stage.Packed);
        check(b.TickDocks(30)==4 && f.Stock(4).count==3 && f.Valid(), "Kolejny odbiór trafia do A3");
        f.slots[5].batch=new Batch(4,90,Stage.Packed);
        before=Save(f);
        check(b.TickDocks(1)==-1 && before==Save(f) && f.Stock(3).Empty,
            "Pełny magazyn A zatrzymuje pakowarkę bez zajęcia B");
        check(b.Retrieve(2) && b.TickDocks(.01f)==2 && f.Stock(2).count==4 &&
            f.hand.count==2 && f.Valid(), "Odbiór zwalnia miejsce i wznawia linię");
        f.crate=new Batch(4,99);
        f.Identify(ref f.crate);
        check(b.TickDocks(1)==-1 && f.crate.count==4 && f.slots[0].batch.count==3,
            "Zajęta myjka nie zabiera nowej dostawy");
        f.slots[0].batch=default;
        f.crate.done=1;
        check(b.TickDocks(1)==-1 && f.crate.done==1, "Podajnik omija partię w trakcie pracy");
        f.crate=new Batch(3,90,Stage.Washed);
        f.Identify(ref f.crate);
        f.slots[5].batch=new Batch(2,85,Stage.Salted);
        f.rack=default;
        before=Save(f);
        check(b.TickDocks(1)==-1 && before==Save(f),
            "Tylko surowe ziemniaki z B1 i ukończone paczki z pakowarki");
        check(b.ToggleDock(0) && b.ToggleDock(1) && !f.autoWash && !f.autoPack && f.Valid(),
            "Wyłączniki obu końców linii działają po wczytaniu");
    }
}
