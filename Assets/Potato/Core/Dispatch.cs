namespace Potato
{
    public sealed partial class Business
    {
        static bool ReadyToShip(Batch batch) => !batch.Empty && batch.stage == Stage.Packed && batch.done == 0;

        public int DispatchQuote(out int count)
        {
            count = 0;
            int money = 0;
            for (int i = 0; i < Farm.StockCount; i += 2)
            {
                Batch batch = f.Stock(i);
                if (!ReadyToShip(batch)) continue;
                count += batch.count;
                money += f.PackPrice(rules, batch.quality) * batch.count;
            }
            // The daily order is a single threshold across all bins and hand sales.
            return money + f.BonusAt(count);
        }

        public int Dispatch()
        {
            int money = DispatchQuote(out int count);
            if (count == 0) return 0;
            for (int i = 0; i < Farm.StockCount; i += 2)
                if (ReadyToShip(f.Stock(i))) f.Bin(i) = default;
            f.courierTimer=0;
            RecordSale(money, count);
            return money;
        }
    }
}
