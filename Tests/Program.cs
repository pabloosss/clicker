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
Check(b.Field(0) && f.hand.count==5 && f.hand.quality==100, "Zbiór do wiadra");
Check(!b.UseStation(1) && b.UseStation(0) && b.UseStation(1) && b.UseStation(2) && b.UseStation(3), "Kolejność etapów");
Check(!b.UseStation(3), "Nie można wyjąć od razu");
b.Tick(6);
Check(b.UseStation(3) && f.hand.quality==100 && b.UseStation(4) && b.UseStation(5), "Idealne smażenie, sól i pakowanie");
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
Check(b.WorkerTarget()==-1 && b.Field(1) && b.Sell(),"Samodzielny zbiór bez gotówki");
f.carrying=false;
Check(!b.Sell() && !b.UseStation(1),"Obowiązkowe wiadro");

// Exercise backpressure, interrupted transfers and resuming after serialization.
f=new Farm {cash=3000};
b=new Business(f,rules);
for(int i=0;i<9;i++) b.Purchase(i);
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
