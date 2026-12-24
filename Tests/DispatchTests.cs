using Potato;
using System;
using System.Text.Json;

static class DispatchTests
{
    public static void Run(Rules rules, Action<bool,string> check)
    {
        var options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        string Save(Farm farm) => JsonSerializer.Serialize(farm, options);
        var f = new Farm { cash=22, income=12, sold=16, day=3, carrying=false };
        var b = new Business(f, rules);
        f.hand = new Batch(2,90,Stage.Packed);
        f.grip = new Tuber { id=f.nextId++, grade=94 };
        f.crate = new Batch(4,90,Stage.Packed);
        f.Bin(3) = new Batch(3,95,Stage.Packed);
        f.Bin(5) = new Batch(5,60,Stage.Packed);
        f.owns[5] = true;
        f.slots[5].batch = new Batch(2,95,Stage.Packed);
        string before = Save(f);
        check(b.DispatchQuote(out int count)==0 && count==0 && b.Dispatch()==0 && before==Save(f),
            "Wysyłka omija wiadro, dłoń, pakowarkę i rząd B");

        f.rack = new Batch(4,95,Stage.Packed);
        f.Bin(2) = new Batch(3,80,Stage.Packed);
        f.Bin(4) = new Batch(5,59,Stage.Packed);
        before = Save(f);
        int quote = b.DispatchQuote(out count);
        check(count==12 && quote==4*8+3*7+5*3+18 && before==Save(f),
            "Podgląd wysyłki wycenia każdą jakość i jedną premię za 12 paczek");
        check(b.Dispatch()==quote && f.income==12+quote && f.cash==22+quote && f.sold==28 &&
            f.todaySold==12 && f.Stock(0).Empty && f.Stock(2).Empty && f.Stock(4).Empty && f.Valid(),
            "Jednorazowy odbiór wszystkich gotowych partii z A1, A2 i A3");
        check(b.Dispatch()==0 && f.hand.count==2 && f.grip.id==1 && f.Stock(1).count==4 &&
            f.Stock(3).count==3 && f.Stock(5).count==5 && f.slots[5].batch.count==2 && f.cash==22+quote,
            "Powtórne naciśnięcie nie sprzedaje ponownie i nie rusza innych zapasów");
        f.carrying = true;
        check(b.Sell() && f.todaySold==14 && f.income==12+quote+2*7,
            "Sprzedaż ręczna po wysyłce nie dubluje premii");

        f.rack = new Batch(3,100,Stage.Salted) { done=2 };
        f.Bin(2) = new Batch(4,90,Stage.Raw);
        f.Identify(ref f.Bin(2));
        int id = f.Stock(2).items[0].id;
        f.Bin(4) = new Batch(3,60,Stage.Packed);
        b.Tick(Farm.Day);
        check(f.day==4 && b.DispatchQuote(out count)==3*9 && count==3 && b.Dispatch()==3*9 &&
            f.todaySold==3 && f.rack.done==2 && f.Stock(2).items[0].id==id && f.Valid(),
            "Nowy dzień zmienia cenę, ziemniaki i niedokończona praca zostają");
        f.todaySold = 10;
        f.Bin(4) = new Batch(5,100,Stage.Packed);
        check(b.Dispatch()==5*11+18 && f.todaySold==15 && f.income==3*9+5*11+18,
            "Przekroczenie progu z wcześniejszą sprzedażą nalicza premię tylko raz");
    }
}
