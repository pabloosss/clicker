using Potato;
using System;
using System.Linq;
using System.Text.Json;

static class CellarTests
{
    static readonly JsonSerializerOptions Options = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    static string Save(Farm farm) => JsonSerializer.Serialize(farm, Options);
    static Farm Restore(Farm farm) => JsonSerializer.Deserialize<Farm>(Save(farm), Options);

    public static void Run(Rules rules, Action<bool,string> check)
    {
        Farm f = new();
        Business b = new(f, rules);
        check(f.CellarCount == 0 && f.CellarLimit == 100 && Farm.Capacity == 20,
            "Na starcie 20 miejsc w wiadrze i 100 wspólnych miejsc na nieobrane ziemniaki");

        void Load(int count, int grade, Stage stage = Stage.Raw)
        {
            if (!f.hand.Empty || count > Farm.Capacity) throw new Exception("Nieprawidłowa partia testowa");
            f.hand = new Batch(count, grade, stage);
            f.Identify(ref f.hand);
        }
        void Store(int count, int grade, Stage stage = Stage.Raw)
        {
            Load(count, grade, stage);
            if (b.PreviewDeposit() != count || b.ToCellar() != count || !f.hand.Empty || !f.Valid())
                throw new Exception("Błąd zapełniania magazynu ziemniaków");
        }

        for (int i = 0; i < 3; i++) Store(20, 90);
        Store(18, 99);
        Store(16, 95, Stage.Washed);
        Load(20, 100);
        string before = Save(f);
        check(b.PreviewDeposit() == 6 && b.PreviewDeposit(true) == 1 && b.PreviewWithdrawal(0) == 0 &&
            b.PreviewWithdrawal(1) == 0 && Save(f) == before,
            "Zapowiedź przeładunku uwzględnia obie komory i nic nie przenosi");
        check(b.ToCellar() == 6 && f.rawStock.count == 84 && f.washedStock.count == 16 &&
            f.rawStock.quality == 92 && f.hand.count == 14 && f.hand.items[13].id == 108 && f.Valid(),
            "Ostatnie sześć wolnych miejsc, nadmiar zostaje w wiadrze");
        f.loose.Add(new Loose { item=new Tuber { id=f.nextId++, grade=97, stage=Stage.Washed } });
        before = Save(f);
        check(b.ToCellar() == 0 && b.FromCellar(1) == 0 && !b.CatchInCellar(115) &&
            !b.CanStoreCrop(1) && Save(f) == before,
            "Pełny magazyn odrzuca rzut i dostawę, umyte nie mieszają się z surowymi");
        check(b.PreviewWithdrawal(0) == 6 && b.FromCellar(0) == 6 && b.FromCellar(0) == 0 &&
            f.hand.count == 20 && f.hand.quality == 100 && f.rawStock.count == 78 &&
            f.hand.items.Select(t => t.id).SequenceEqual(Enumerable.Range(95, 20)),
            "Dobieranie do pełnego wiadra zachowuje kolejność i jakość sztuk");
        check(b.CatchInCellar(115) && !b.CatchInCellar(115) && f.loose.Count == 0 &&
            f.washedStock.items[16].id == 115 && f.Valid(),
            "Po opróżnieniu miejsca rzut trafia raz do komory umytych");
        check(b.FromCellar(1, true) == 1 && f.grip.id == 115 && b.FromCellar(0, true) == 0 &&
            b.ToCellar() == 1 && !f.grip.Present && f.hand.count == 20 && f.washedStock.count == 17,
            "Pojedyncza sztuka z dłoni ma pierwszeństwo przed zawartością wiadra");
        check(b.ToCellar(true) == 1 && f.hand.count == 19 && f.rawStock.items[78].id == 114 &&
            b.ToCellar() == 4 && f.CellarCount == 100 && f.hand.count == 15 && f.Valid(),
            "Odkładanie pojedynczej bulwy i uzupełnianie do wspólnego limitu");
        f = Restore(f);
        b = new Business(f, rules);
        check(f.Upgrade() && f.CellarCount == 100 && f.nextId == 116 && f.washedStock.items[16].grade == 97,
            "Wczytanie obu rodzajów nieobranych wraz z ocenami i identyfikatorami");
        Farm bad = Restore(f);
        bad.rawStock.items[0] = bad.rawStock.items[1];
        check(!bad.Valid(), "Uszkodzony zapis z powieloną bulwą w dużym magazynie");
        bad = Restore(f);
        bad.washedStock.stage = Stage.Raw;
        foreach (ref Tuber item in bad.washedStock.items.AsSpan()) item.stage = Stage.Raw;
        check(!bad.Valid(), "Surowe bulwy w komorze umytych unieważniają zapis");
        bad = Restore(f);
        bad.rawStock.done = 2;
        check(!bad.Valid(), "Nie można wczytać rozpoczętej pracy w magazynie nieobranych");

        f.owns[Farm.SiloII] = true;
        check(f.CellarLimit == 200 && f.CellarCount == 100 && b.ToCellar() == 15 && f.hand.Empty,
            "Rozbudowa do 200 miejsc bez usuwania zapasów");
        for (int i = 0; i < 4; i++) Store(20, 94, Stage.Washed);
        Store(5, 90);
        f.owns[Farm.SiloIII] = true;
        for (int i = 0; i < 10; i++) Store(20, 92);
        f = Restore(f);
        b = new Business(f, rules);
        check(f.Valid() && f.CellarLimit == 400 && f.CellarCount == 400 && f.nextId == 401,
            "Druga rozbudowa i odczyt 400 osobnych bulw");
        bad = Restore(f);
        bad.owns[Farm.SiloIII] = false;
        check(!bad.Valid(), "Odrzucenie zapasu powyżej pojemności z zapisu");

        f = new Farm();
        b = new Business(f, rules);
        Store(20, 92);
        Store(5, 96);
        Store(16, 95, Stage.Washed);
        before = Save(f);
        check(b.FeedCellar(0) == 0 && b.FeedCellar(1) == 0 && b.FeedCellar(2) == 0 &&
            b.FromCellar(-1) == 0 && b.FromCellar(8, true) == 0 && Save(f) == before,
            "Brak maszyny i nieprawidłowe wejście nie pobierają plonów");
        f.owns[0] = f.owns[1] = true;
        check(b.FeedCellar(0) == 20 && b.FeedCellar(0) == 0 && f.rawStock.count == 5 &&
            f.slots[0].batch.quality == 93 && f.slots[0].batch.items[0].id == 6 && f.Valid(),
            "Myjka przyjmuje do 20 surowych sztuk i pozostawia resztę");
        b.Tick(rules.machines[0].seconds - .05f);
        b.Tick(.1f);
        check(b.Reserved(1) && b.FeedCellar(1) == 0 && f.washedStock.count == 16,
            "Podajnik omija obieraczkę zarezerwowaną przez taśmę");
        b.Tick(1.2f);
        check(b.FeedCellar(1) == 0 && b.FeedCellar(0) == 5 && f.slots[1].batch.count == 20 && f.Valid(),
            "Załadunek reszty po opróżnieniu myjki nie nadpisuje obieraczki");
        b.Tick(rules.machines[1].seconds);
        check(b.UseStation(1) && b.FeedCellar(1) == 16 && f.slots[1].batch.stage == Stage.Washed &&
            f.hand.stage == Stage.Peeled && b.ToCellar() == 0 && f.CellarCount == 0 && f.Valid(),
            "Obieraczka pobiera umyte bulwy, obrane pozostają w wiadrze");

        f = new Farm { workerLoad=new Batch(5,100) };
        b = new Business(f, rules);
        f.Identify(ref f.workerLoad);
        for (int i = 0; i < 4; i++) Store(20, 90);
        Store(16, 98, Stage.Washed);
        check(!b.CanStoreCrop(5) && !b.StoreCrop() && f.workerLoad.count == 5 && f.CellarCount == 96 &&
            b.FromCellar(1, true) == 1 && b.CanStoreCrop(5) && b.StoreCrop() &&
            f.workerLoad.Empty && f.rawStock.count == 85 && f.rawStock.items[84].id == 5 && f.Valid(),
            "Maja czeka z pełną dostawą, aż wystarczy miejsca na cały zbiór");
        f.carrying = false;
        check(!b.StoreCrop() && b.FromCellar(0) == 0 && b.FromCellar(0, true) == 0 &&
            b.Release(new Loose()) && b.FromCellar(1, true) == 1 && b.ToCellar() == 1 && f.Valid(),
            "Z odstawionym wiadrem nadal można przekładać po sztuce");
        f.carrying = true;
        Load(3, 90);
        f.hand.done = 2;
        before = Save(f);
        check(b.ToCellar() == 0 && b.ToCellar(true) == 0 && b.FromCellar(0) == 0 &&
            Save(f) == before && f.Valid(), "Magazyn nie rozdziela rozpoczętego mycia");
    }
}
