using System;

namespace FinanceCore
{
    public enum OperationType { Buy, Sell, Dividend, Coupon }

    public class Transaction
    {
        public string TradeNumber { get; set; } = string.Empty;
        public DateTime TradeDate { get; set; }
        public OperationType OperationType { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string Ticker { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public Currency Currency { get; set; }
        public decimal Quantity { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal Commission { get; set; }
        public bool IsImported { get; set; }
    }
}