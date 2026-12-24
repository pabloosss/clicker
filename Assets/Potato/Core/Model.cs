using System;

namespace Potato
{
    [Serializable] public class Product { public string label; public int price; }
    [Serializable] public class Machine { public string label, description; public int cost; public float seconds; }
    [Serializable] public class Recipe { public string station, verb; public float seconds; }

    public sealed class Rules
    {
        public readonly Product[] products;
        public readonly Machine[] machines;
        public readonly Recipe[] recipes;

        public Rules(Product[] p, Machine[] m, Recipe[] r)
        {
            products = p;
            machines = m;
            recipes = r;
            if (p.Length != 7 || m.Length != Farm.EquipmentCount || r.Length != 6 ||
                Array.Exists(m, x => x.cost <= 0 || x.seconds <= 0) ||
                Array.Exists(r, x => x.seconds <= 0))
                throw new ArgumentException("Niekompletny katalog gospodarstwa");
        }
    }

    public enum Soil { Grass, Dug, Planted, Wet, Ripe }
    public enum Stage { Raw, Washed, Peeled, Sliced, Fried, Salted, Packed }

    [Serializable] public class Plot
    {
        public Soil soil;
        public float growth;
        public bool enriched;
        public void Clear() { soil = Soil.Grass; growth = 0; enriched = false; }
    }

    // An empty batch has count == 0. Value semantics allow atomic hand-offs.
    [Serializable] public struct Batch
    {
        public int count, quality, done;
        public Tuber[] items;
        public Stage stage;
        public bool Empty => count == 0;
        public Batch(int size, int grade = 90, Stage step = Stage.Raw)
        { count = size; quality = grade; stage = step; done=0; items=null; }
    }

    [Serializable] public class Slot
    {
        public Batch batch;
        public float elapsed, belt;
        public bool Ready(int index) => !batch.Empty && (int)batch.stage == index + 1;
    }

    [Serializable] public sealed partial class Farm
    {
        public const int Sprinkler = 6, Worker = 7, Land = 8;
        public const float Growth = 22, Day = 480, Perfect = 5, Burn = 9;
        public int version = SaveVersion, cash = 18, day = 1, sold, todaySold, income, expenses, produced, xp;
        public float time, rest, playerX = -2.4f, playerZ = -7.8f, yaw, pitch = 16, workerX = -6, workerZ;
        public float bucketX, bucketZ;
        public bool carrying = true, workerPaused;
        public bool[] owns = new bool[EquipmentCount];
        public Batch hand, crate, workerLoad, rack;
        public Plot[] plots = Array.ConvertAll(new int[6], _ => new Plot());
        public Slot[] slots = Array.ConvertAll(new int[6], _ => new Slot());
        public int Area => owns[Land] ? 6 : 3;
        static readonly int[] Market={0,1,-1,2};
        public int Demand => Market[(day - 1) % 4];
        public int BonusAt(int count) => todaySold < 12 && todaySold + count >= 12 ? 18 : 0;
        public int Quote(Rules rules)
        {
            if (hand.Empty) return 0;
            if (hand.stage == Stage.Raw) return rules.products[0].price * hand.count;
            if (hand.stage != Stage.Packed) return 0;
            return PackPrice(rules, hand.quality) * hand.count + BonusAt(hand.count);
        }
        internal int PackPrice(Rules rules, int quality)
        {
            int price = rules.products[6].price + Demand + (quality >= 95 ? 2 :
                        quality >= 80 ? 1 : quality >= 60 ? 0 : -3);
            return Math.Max(2, price);
        }
        bool BaseValid()
        {
            if (owns?.Length != EquipmentCount || slots?.Length != 6 || plots?.Length != 6) return false;
            for (int i=0; i<6; i++)
            {
                Slot s=slots[i];
                if(s==null || s.elapsed<0 || s.belt<0 || s.belt>=1) return false;
                if(!s.batch.Empty && ((!owns[i] && i!=3) ||
                    ((int)s.batch.stage!=i && !s.Ready(i)))) return false;
                if(s.belt>0 && (i==5 || !s.Ready(i) || !owns[i+1])) return false;
            }
            return Math.Abs(playerX)<=11 && Math.Abs(playerZ)<=11 && Math.Abs(pitch)<=90 &&
                Math.Abs(workerX)<=11 && Math.Abs(workerZ)<=11 && Math.Abs(bucketX)<=11 && Math.Abs(bucketZ)<=11 &&
                day > 0 && time >= 0 && time < Day &&
                Array.TrueForAll(plots, p => p != null && (int)p.soil >= 0 && (int)p.soil <= 4) &&
                Array.TrueForAll(slots, s => s != null && ValidBatch(s.batch)) &&
                ValidBatch(hand) && ValidBatch(crate) && ValidBatch(workerLoad) && ValidBatch(rack);
        }
        static bool ValidBatch(Batch b) => b.count >= 0 && b.count <= Capacity && (int)b.stage >= 0 &&
            (int)b.stage <= 6 && b.quality >= 0 && b.quality <= 100;
    }
}
