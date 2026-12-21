using System;

namespace FinanceCore
{
    public interface IAsset
    {
        string Ticker { get; }
        string Name { get; }
        decimal CurrentPrice { get; set; }
        decimal Quantity { get; set; }
        decimal PurchasePrice { get; set; }
        DateTime PurchaseDate { get; set; }
        decimal TotalValue { get; }
        AssetType Type { get; set; }
        Currency Currency { get; set; }
        YieldType YieldType { get; set; }
        decimal ExpectedMonthlyYield { get; set; }
        bool IsImported { get; set; }
    }
}