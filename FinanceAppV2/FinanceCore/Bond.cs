namespace FinanceCore
{
    public class Bond : AssetBase
    {
        public decimal CouponRate { get; set; }
        public int PaymentsPerYear { get; set; }

        public Bond(string ticker, string name) : base(ticker, name)
        {
            Type = AssetType.Bond;
            Currency = Currency.RUB;
        }
    }
}