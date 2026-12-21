using System;

namespace FinanceCore
{
    public enum AssetType { Stock, Crypto, RealEstate, Deposit, Bond }
    public enum Currency { RUB, USD, EUR }
    public enum YieldType { Percent, FixedAmount }

    public abstract class AssetBase : IAsset
    {
        public string Ticker { get; private set; }
        public string Name { get; private set; }
        public decimal CurrentPrice { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime PurchaseDate { get; set; }
        public AssetType Type { get; set; }
        public Currency Currency { get; set; }
        public YieldType YieldType { get; set; }
        public decimal ExpectedMonthlyYield { get; set; }
        public bool IsImported { get; set; }

        public decimal TotalValue => CurrentPrice * Quantity;

        protected AssetBase(string ticker, string name)
        {
            Ticker = ticker;
            Name = name;
        }
    }
}