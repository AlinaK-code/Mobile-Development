namespace FinanceCore
{
    public class Bond : AssetBase
    {
        public decimal CouponRate { get; set; } // Процент купона
        public int PaymentsPerYear { get; set; } // Выплат в год

        public Bond(string ticker, string name) : base(ticker, name) { }
    }
}