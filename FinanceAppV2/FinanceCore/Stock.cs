namespace FinanceCore
{
    public class Stock : AssetBase
    {
        public string Sector { get; set; }

        public Stock(string ticker, string name, string sector) : base(ticker, name)
        {
            Sector = sector;
            Type = AssetType.Stock;
            Currency = Currency.RUB;
        }
    }
}