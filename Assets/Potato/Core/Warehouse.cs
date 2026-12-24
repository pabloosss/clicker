using System;

namespace Potato
{
    public sealed partial class Farm
    {
        public const int StockCount = 6;
        public const int SaveVersion = 4;

        // The original two bins remain the only owners of their contents.
        // Old saves and the worker still refer to rack and crate directly.
        public Batch[] shelves = new Batch[StockCount - 2];

        public Batch Stock(int index) => IsBin(index) ? Bin(index) : default;

        internal bool IsBin(int index) => index >= 0 && index < StockCount &&
            (index < 2 || shelves?.Length == StockCount - 2);

        internal ref Batch Bin(int index)
        {
            if (index == 0) return ref rack;
            if (index == 1) return ref crate;
            return ref shelves[index - 2];
        }
    }

    public sealed partial class Business
    {
        static bool Intact(Batch b) => !b.Empty && b.done == 0 && b.stage <= Stage.Peeled;

        static bool Accepts(Batch target, Tuber item) => item.Valid && target.count < Farm.Capacity &&
            (target.Empty || (Intact(target) && target.stage == item.stage));

        static bool CanMove(Batch source, Batch target, bool single)
        {
            if (source.Empty || (single && !Intact(source))) return false;
            if (target.Empty) return true;
            return Intact(source) && Intact(target) && source.stage == target.stage &&
                target.count + (single ? 1 : source.count) <= Farm.Capacity;
        }

        public bool CanDeposit(int index, bool single = false)
        {
            if (!f.IsBin(index)) return false;
            Batch bin = f.Stock(index);
            if (f.grip.Present) return Accepts(bin, f.grip);
            return f.carrying && CanMove(f.hand, bin, single);
        }

        public bool CanRetrieve(int index, bool single = false)
        {
            if (!f.IsBin(index) || f.grip.Present) return false;
            Batch bin = f.Stock(index);
            return single ? Intact(bin) : f.carrying && CanMove(bin, f.hand, false);
        }

        public bool Deposit(int index, bool single = false)
        {
            if (!CanDeposit(index, single)) return false;
            ref Batch bin = ref f.Bin(index);
            if (f.grip.Present)
            {
                Append(ref bin, f.grip);
                f.grip = default;
            }
            else Move(ref f.hand, ref bin, single);
            return true;
        }

        public bool Retrieve(int index, bool single = false)
        {
            if (!CanRetrieve(index, single)) return false;
            ref Batch bin = ref f.Bin(index);
            if (single) f.grip = Extract(ref bin, bin.count - 1);
            else Move(ref bin, ref f.hand, false);
            return true;
        }

        public bool CanStoreLoose(int index, int id)
        {
            Loose loose = Find(id);
            return f.IsBin(index) && loose != null && Accepts(f.Stock(index), loose.item);
        }

        public bool StoreLoose(int index, int id)
        {
            Loose loose = Find(id);
            if (!f.IsBin(index) || loose == null || !Accepts(f.Stock(index), loose.item)) return false;
            Append(ref f.Bin(index), loose.item);
            f.loose.Remove(loose);
            return true;
        }

        // All operations are checked before moving anything. Never split a batch
        // partway through a recipe, since done describes a prefix of that batch.
        void Move(ref Batch source, ref Batch target, bool single)
        {
            if (single)
            {
                Append(ref target, Extract(ref source, source.count - 1));
                return;
            }
            f.Identify(ref source);
            if (target.Empty)
            {
                Transfer(ref source, ref target);
                return;
            }
            f.Identify(ref target);
            var merged = new Tuber[target.count + source.count];
            Array.Copy(target.items, merged, target.count);
            Array.Copy(source.items, 0, merged, target.count, source.count);
            target = StackOf(merged);
            source = default;
        }

        // Derive the grade from individual tubers. Averaging already rounded batch
        // scores would change the price after repeatedly splitting and combining.
        static Batch StackOf(Tuber[] items)
        {
            int sum = 0;
            foreach (Tuber t in items) sum += t.grade;
            return new Batch(items.Length, sum / items.Length, items[0].stage) { items = items };
        }

        void Append(ref Batch target, Tuber item)
        {
            f.Identify(ref target);
            var items = new Tuber[target.count + 1];
            if (!target.Empty) Array.Copy(target.items, items, target.count);
            items[target.count] = item;
            target = StackOf(items);
        }

        Tuber Extract(ref Batch source, int index)
        {
            f.Identify(ref source);
            Tuber picked = source.items[index];
            if (source.count == 1) source = default;
            else
            {
                var other = new Tuber[source.count - 1];
                Array.Copy(source.items, other, index);
                Array.Copy(source.items, index + 1, other, index, other.Length - index);
                source = StackOf(other);
            }
            return picked;
        }
    }
}
