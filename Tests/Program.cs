using Potato;
using System.Text.Json;


// Read the flat definitions from the same YAML assets as the Unity scene.
var json = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
T[] Read<T>(string file)
{
    var rows = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file+".asset"))
        .Replace("\r","").Split("  items:\n")[1].Split("  - ", StringSplitOptions.RemoveEmptyEntries);
    return rows.Select(row =>
    {
        var fields = row.Trim().Split('\n').Select(line => line.Trim().Split(": ", 2));
        return JsonSerializer.Deserialize<T>("{"+string.Join(",", fields.Select(x => "\""+x[0]+"\":"+x[1]))+"}", json);
    }).ToArray();
}
var rules = new Rules(Read<Product>("Products"), Read<Machine>("Machines"), Read<Recipe>("Recipes"));
int checks=0;
void Check(bool valid, string name)
{
    if (!valid) throw new Exception(name);
    Console.WriteLine($"OK {++checks}  {name}");
}
Farm f = new();
Business b = new(f,rules);
Check(!b.Sell() && !b.Purchase(0) && !b.Field(3), "Blokady startowe");
Check(b.Field(0) && b.Field(0) && b.Field(0) && b.Field(0) && !b.Field(0), "Kopanie, sadzenie, woda, nawóz tylko raz");
b.Tick(15);
Check(f.plots[0].soil==Soil.Wet,"Wzrost");
b.Tick(8);
Check(b.Field(0) && f.hand.Empty && f.loose.Count==5,"Pięć osobnych ziemniaków po wykopaniu");
int original=f.loose[0].item.id;
Check(b.Pick(original,false) && f.grip.id==original && !b.Pick(original,false),"Osobny chwyt i ochrona przed duplikatem");
Check(b.Pocket() && f.hand.count==1 && !b.Pocket(),"Jedna sztuka do wiadra");
foreach(var p in f.loose.ToArray()) if(!b.Pick(p.item.id,true)) throw new Exception("Pick");
Check(f.hand.count==5 && f.hand.quality==100 && f.loose.Count==0 && f.Valid(), "Zbiór do wiadra");
bool Work(int i)
{
    int n=f.hand.count-f.hand.done;
    for(int j=0;j<n;j++) if(!b.UseStation(i)) return false;
    return f.hand.stage==(Stage)(i+1);
}
Check(!b.UseStation(1) && Work(0) && Work(1) && Work(2) && b.UseStation(3), "Kolejność etapów");
Check(!b.UseStation(3), "Nie można wyjąć od razu");
b.Tick(6);
Check(b.UseStation(3) && f.hand.quality==100 && Work(4) && Work(5), "Idealne smażenie, sól i pakowanie");
Check(b.Sell() && !b.Sell() && f.cash==56 && f.sold==5 && f.expenses==7, "Bilans i pojedyncza sprzedaż");
Check(b.Purchase(0) && !b.Purchase(0) && f.cash==11, "Zakup i blokada duplikatu");
foreach(var t in new[]{3,12})
{
    f.hand=new Batch(4,90,Stage.Sliced);
    b.UseStation(3);
    b.Tick(t);
    Check(b.UseStation(3) && f.hand.quality==(t==3?65:35),"Jakość po "+t+" s");
}
f.cash=0;
f.hand=default;
Check(b.OddJob() && !b.OddJob() && f.cash==10,"Zlecenie ratunkowe");
f.hand=new Batch(4);
Check(b.Sell() && f.cash==18,"Skup ziemniaków");
f.cash=1000;
for(int i=1;i<9;i++) Check(b.Purchase(i), "Zakup "+i);
Check(f.Area==6 && b.WorkerAction(0) && b.WorkerAction(0),"Pracownik przygotowuje pole");
b.Tick(23);
Check(f.plots[0].soil==Soil.Ripe && b.WorkerAction(0) && b.WorkerAction(6) && f.xp==1,"Zraszacze i dostawa pracownika");
b.Tick(3.2f);
Check(f.slots[0].belt>0 || f.slots[1].batch.count==4,"Przejście na taśmę");
var copy=JsonSerializer.Deserialize<Farm>(JsonSerializer.Serialize(f,json),json);
Check(copy.Valid() && copy.slots[1].batch.count==4 && copy.xp==1,"Odtworzenie stanu linii");
f=copy;
b=new(f,rules);
f.hand=new Batch(5);
Check(b.UseStation(0),"Druga partia");
for(int i=0;i<800;i++) b.Tick(.1f);
Check(f.slots[5].Ready(5) && f.slots[4].Ready(4) && f.produced==9,"Zator bez utraty partii");
Check(b.UseStation(5) && b.Sell(),"Odbiór z pakowarki");
for(int i=0;i<60;i++) b.Tick(.1f);
Check(b.UseStation(5) && f.hand.count==5 && f.BonusAt(5)==18 && b.Sell(),"Odblokowanie linii i premia za zamówienie");
b.Tick(Farm.Day-f.time+.1f);
Check(f.day==2 && f.income==0 && f.expenses==0 && f.todaySold==0 && f.sold==14,"Rozliczenie doby");
f.version=0;
Check(!f.Valid(),"Odrzucenie złej wersji");

f=new Farm {cash=300};
b=new Business(f,rules);
b.Purchase(Farm.Worker);
f.workerToCellar=false;
f.workerPaused=true;
Check(b.WorkerTarget()<0 && !b.WorkerAction(0),"Wstrzymanie pracy");
f.workerPaused=false;
f.plots[2].soil=Soil.Ripe;
Check(b.WorkerAction(2) && b.WorkerAction(6) && b.WorkerTarget()==-1 && f.crate.count==4,"Dostawa i pełna skrzynia");
Check(b.TakeCrate() && !b.TakeCrate() && b.Sell(),"Odbiór tylko raz");
f.hand=new Batch(4,90,Stage.Sliced);
Check(b.UseStation(3) && !b.Purchase(3),"Wymiana zajętego garnka zablokowana");
b.Tick(5.5f);
Check(b.UseStation(3) && b.Purchase(3),"Wymiana wolnego garnka");
f.hand=default;
f.cash=0;
f.plots[1].soil=Soil.Ripe;
Check(b.WorkerTarget()==-1 && b.Field(1) && b.Pick(f.loose[0].item.id,true) && b.Sell(),"Samodzielny zbiór bez gotówki");
f.carrying=false;
Check(!b.Sell() && !b.UseStation(1),"Obowiązkowe wiadro");

// Exercise backpressure, interrupted transfers and resuming after serialization.
f=new Farm {cash=3000};
b=new Business(f,rules);
for(int i=0;i<9;i++) b.Purchase(i);
f.workerToCellar=false;
int start=f.cash;
int harvested=0, paid=0;
for(int n=0;n<48000;n++)
{
    b.Tick(.1f);
    if(n%22==0)
    {
        int job=b.WorkerTarget();
        if(job>=0)
        {
            bool harvest=job<6 && f.plots[job].soil==Soil.Ripe;
            if(!b.WorkerAction(job)) throw new Exception("Worker lost target");
            if(harvest) harvested+=4;
        }
    }
    if(n%79==0 && f.slots[5].Ready(5))
    {
        if(!b.UseStation(5)) throw new Exception("Cannot collect");
        paid+=f.Quote(rules);
        if(!b.Sell()) throw new Exception("Cannot sell");
    }
    if(n%31==0 && !f.crate.Empty && f.slots[0].batch.Empty)
    {
        b.TakeCrate();
        b.UseStation(0);
    }
    if(n%557==0)
    {
        f=JsonSerializer.Deserialize<Farm>(JsonSerializer.Serialize(f,json),json);
        b=new Business(f,rules);
    }
    if(!f.Valid() || harvested!=f.sold+f.slots.Sum(s=>s.batch.count)+f.workerLoad.count+f.hand.count+f.crate.count)
        throw new Exception("Lost lot at tick "+n);
}
Check(f.sold>400 && f.xp>100 && f.cash>start && paid>=f.cash-start,"80 minut symulacji bez utraty ani powielenia towaru");
Console.WriteLine($"Dostawy {f.xp}, sprzedane paczki {f.sold}, saldo początkowe {start} zł, końcowe {f.cash} zł.");

Farm Restore(Farm data) => JsonSerializer.Deserialize<Farm>(JsonSerializer.Serialize(data,json),json);
f=new Farm{version=1,hand=new Batch(3,90,Stage.Washed),crate=new Batch(4),workerLoad=new Batch(5)};
f.owns[0]=true;
f.slots[0].batch=new Batch(4);
f=Restore(f);
Check(f.Upgrade() && f.nextId==17 && f.hand.items.Length==3 && f.hand.items[0].stage==Stage.Washed,"Migracja zapisu 0.1 z wiadrem, maszyną, pracownikiem i skrzynią");
Check(f.Upgrade() && f.nextId==17,"Ponowny odczyt zachowuje identyfikatory");
f.hand.items[0]=f.hand.items[1];
Check(!f.Valid(),"Odrzucenie powtórzonej bulwy w zapisie");
f=new Farm();
b=new Business(f,rules);
f.plots[0].soil=f.plots[1].soil=Soil.Ripe;
f.plots[1].enriched=true;
Check(b.Field(0) && b.Field(1) && f.loose.Count==9 && f.Valid(),"Dwa zbiory o różnej jakości");
for(int i=0;i<5;i++) b.Pick(f.loose[0].item.id,true);
Check(f.hand.quality==92 && f.hand.count==5 && f.loose.Count==4,"Mieszanie jakości z dwóch grządek");
Check(b.Withdraw() && f.grip.grade==100 && f.hand.quality==90 && f.hand.count==4,"Wyjęcie dokładnie jednej sztuki z zachowaniem jakości");
int selected=f.grip.id;
var toss=new Loose {x=2,y=1,z=3,vx=3,vy=1,vz=4,rx=12,wy=4};
Check(b.Release(toss) && !b.Release(toss) && f.loose.Count==5,"Pojedynczy rzut");
f=Restore(f); b=new Business(f,rules);
Check(f.Valid() && b.Find(selected).vz==4 && b.Find(selected).rx==12 && b.Find(selected).wy==4,"Zapis lotu i obrotu");
Check(!b.Catch(selected),"Wiadro w dłoni nie łapie rzutów z ziemi");
f.carrying=false;
Check(b.Catch(selected) && !b.Catch(selected) && f.hand.quality==92,"Trafienie do odłożonego wiadra");
var capacityFarm=Restore(f);
var full=new Business(capacityFarm,rules);
for(int i=0;i<4;i++){ capacityFarm.plots[0].soil=Soil.Ripe; full.Field(0); }
while(capacityFarm.hand.count<Farm.Capacity)
    if(!full.Catch(capacityFarm.loose[0].item.id)) throw new Exception("Wiadro nie przyjmuje plonu");
int spare=capacityFarm.loose[0].item.id;
Check(capacityFarm.hand.count==20 && !full.Catch(spare) && capacityFarm.loose.Count==5 &&
    capacityFarm.Valid(),"Pełne wiadro odbija 21. sztukę bez straty");
capacityFarm.carrying=true;
Check(!full.Pick(spare,true) && full.Find(spare)!=null,"Pełne wiadro pozostawia pozostałe bulwy na ziemi");
Check(Business.ThroughRim(-.6f,.2f,0,.6f,-.2f,0) && !Business.ThroughRim(0,.1f,.32f,0,-.1f,.32f) &&
    !Business.ThroughRim(0,-.2f,0,0,.2f,0),"Przecięcie otworu wiadra tylko z góry");
f.carrying=true;
Check(b.UseStation(0) && f.hand.done==1 && f.hand.stage==Stage.Raw && !b.Withdraw(),"Mycie jednej sztuki i blokada wyjęcia w połowie czynności");
f=Restore(f); b=new Business(f,rules);
Check(f.Valid() && f.hand.done==1 && Work(0) && f.hand.items[4].id==selected && f.hand.items[4].stage==Stage.Washed,"Powrót do mycia i zachowane identyfikatory");
Check(!b.Pick(f.loose[0].item.id,true) && b.Withdraw() && f.grip.stage==Stage.Washed && b.Pocket(),"Wyjęcie i odłożenie umytej bulwy");
Check(b.Withdraw() && b.Release(new Loose {y=1}) && !b.Pick(f.loose[0].item.id,true) && b.Pick(selected,true),"Blokada mieszania surowych i umytych");
Check(Work(1) && f.hand.items[4].id==selected && Work(2) && f.hand.items==null && f.hand.count==5,"Bulwy zmieniają się w porcje dopiero po krojeniu");
int grab=f.loose[0].item.id;
Check(b.Pick(grab,false) && Restore(f).grip.id==grab && Restore(f).Valid(),"Zapis ziemniaka trzymanego w prawej dłoni");
var scrub=new Stroke(0);
Check(!scrub.Step(3,0,0,true,false,false) && !scrub.Step(.1f,3,4,false,false,false) &&
    scrub.Step(.1f,3,4,true,false,false),"Szorowanie liczy ruch pod naciskiem w dowolnym kierunku");
var peel=new Stroke(1);
Check(!peel.Step(.2f,12,0,true,false,false) && peel.Step(.2f,0,-5,true,false,false) &&
    peel.Step(.2f,0,4,true,false,false),"Obieraczka działa w obie strony i ignoruje ruch poprzeczny");
var slice=new Stroke(2);
Check(slice.Step(.02f,0,0,true,true,false) && !slice.Step(.03f,0,0,false,false,false) &&
    !slice.Step(.03f,0,0,true,true,false) && slice.Step(.09f,0,0,false,false,false) &&
    !slice.Step(.4f,0,0,false,false,false),"Szybkie drugie kliknięcie czeka na powrót noża i tnie raz");
Check(slice.Step(.02f,0,0,true,true,false) && !slice.Step(.18f,0,0,true,false,false) &&
    slice.Step(.18f,0,0,true,false,false),"Przytrzymanie uruchamia rytmiczne krojenie");
var shake=new Stroke(4);
Check(shake.Step(.1f,-6,0,true,false,false) && !shake.Step(.2f,-10,0,true,false,false) &&
    shake.saltDirection==1 && shake.Step(.2f,4,0,true,false,false),"Sól wypada po naprzemiennych ruchach solniczki");
var seal=new Stroke(5);
Check(!seal.Step(.1f,9,0,true,true,false) && !seal.Step(.1f,0,0,false,false,false) &&
    !seal.Step(.3f,0,0,true,true,false) && seal.hot && !seal.Step(1,0,0,true,false,false) &&
    seal.Step(.02f,0,0,false,false,false) && !seal.hot,"Zgrzewarka zachowuje ciepło i pakuje po zwolnieniu nacisku");
Check(new[]{0,1,2,4,5}.All(i=>new Stroke(i).Step(.016f,0,0,false,false,true)),"Pojedynczy ruch klawiszem E na każdym blacie");

f=new Farm();
b=new Business(f,rules);
f.plots[0].soil=Soil.Ripe;
b.Field(0);
foreach(var p in f.loose.ToArray()) b.Pick(p.item.id,true);
f.carrying=false;
int chosen=f.hand.items[1].id;
Check(!b.Withdraw() && !b.Withdraw(999) && b.Withdraw(chosen) && f.grip.id==chosen &&
    f.hand.count==3 && f.Valid(),"Wyjęcie wskazanej sztuki ze środka odłożonego wiadra");
Check(!b.Pocket() && b.Pocket(true) && f.hand.count==4 && f.Valid(),"Odłożenie do wiadra po wycelowaniu");
f.carrying=true;
f.owns[0]=f.owns[1]=f.owns[2]=true;
b.UseStation(0);
b.Tick(2.99f);
b.Tick(.13f);
Check(f.slots[0].belt>0 && f.slots[0].batch.items[3].id==chosen,"Taśma niesie tę samą bulwę");
f=Restore(f); b=new Business(f,rules);
for(int i=0;i<55;i++) b.Tick(.1f);
Check(f.Valid() && f.slots[1].batch.items[3].id==chosen && f.slots[1].batch.items[3].stage==Stage.Peeled,"Tożsamość po przetworzeniu i wczytaniu w drodze");
for(int i=0;i<50;i++) b.Tick(.1f);
Check(f.slots[2].batch.items==null && f.slots[2].batch.count==4 && f.Valid(),"Krajalnica przekazuje dokładną liczbę porcji");

FieldTests.Run(Check);
WarehouseTests.Run(rules,Check);
HandlingTests.Run(rules,Check);
DispatchTests.Run(rules,Check);
FlowTests.Run(rules,Check);
CellarTests.Run(rules,Check);
FieldMachineTests.Run(rules,Check);
EmpireTests.Run(rules,Check);
ExpansionTests.Run(rules,Check);
