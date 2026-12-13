using System;

namespace FinanceCore
{
    // Интерфейс: контракт, что должен уметь любой актив
    public interface IAsset
    {
        string Ticker { get; }
        string Name { get; }
        decimal CurrentPrice { get; set; }
        decimal Quantity { get; set; }
        decimal PurchasePrice { get; set; }
        DateTime PurchaseDate { get; set; }
        decimal TotalValue { get; }
    }

    public abstract class AssetBase : IAsset
    {
        public string Ticker { get; private set; }
        public string Name { get; private set; }
        public decimal CurrentPrice { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime PurchaseDate { get; set; }

        // Вычисляемое свойство: текущая стоимость = цена * количество
        public decimal TotalValue => CurrentPrice * Quantity;

        // Конструктор
        protected AssetBase(string ticker, string name)
        {
            Ticker = ticker;
            Name = name;
        }

        public virtual string GetInfo()
        {
            return $"{Name} ({Ticker}) - {Quantity} шт. по {CurrentPrice}";
        }
    }
}