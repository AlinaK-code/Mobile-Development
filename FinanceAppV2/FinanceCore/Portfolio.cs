using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.IO;

namespace FinanceCore
{
    public class Portfolio
    {
        private readonly List<IAsset> _assets = new List<IAsset>();
        public CurrencyService CurrencyService { get; } = new CurrencyService();

        public event EventHandler? PortfolioChanged;

        public IReadOnlyList<IAsset> Assets => _assets;

        public void AddAsset(IAsset asset)
        {
            _assets.Add(asset);
            OnPortfolioChanged();
        }

        public void RemoveAsset(string ticker)
        {
            var assetToRemove = _assets.FirstOrDefault(a => a.Ticker == ticker);
            if (assetToRemove != null)
            {
                _assets.Remove(assetToRemove);
                OnPortfolioChanged();
            }
        }

        public void UpdateAsset(string ticker, IAsset newAsset)
        {
            var index = _assets.FindIndex(a => a.Ticker == ticker);
            if (index >= 0)
            {
                _assets[index] = newAsset;
                OnPortfolioChanged();
            }
        }

        public decimal TotalValue => _assets.Sum(a => CurrencyService.ConvertToRub(a.TotalValue, a.Currency));

        public List<PaymentForecast> GetForecast(DateTime month)
        {
            var result = new List<PaymentForecast>();
            foreach (var asset in _assets)
            {
                if (asset.ExpectedMonthlyYield > 0)
                {
                    decimal amount = asset.YieldType == YieldType.FixedAmount
                        ? asset.ExpectedMonthlyYield
                        : asset.TotalValue * (asset.ExpectedMonthlyYield / 100m);

                    result.Add(new PaymentForecast
                    {
                        Name = asset.Name,
                        Type = asset.Type,
                        Amount = CurrencyService.ConvertToRub(amount, asset.Currency),
                        Date = month
                    });
                }
            }
            return result;
        }

        public void SaveToFile(string path)
        {
            var dtos = _assets.Select(a => new AssetDto
            {
                Ticker = a.Ticker,
                Name = a.Name,
                CurrentPrice = a.CurrentPrice,
                Quantity = a.Quantity,
                PurchasePrice = a.PurchasePrice,
                PurchaseDate = a.PurchaseDate,
                Type = a.Type,
                Currency = a.Currency,
                YieldType = a.YieldType,
                ExpectedMonthlyYield = a.ExpectedMonthlyYield
            }).ToList();

            var json = JsonSerializer.Serialize(dtos, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path)) return;
            var json = File.ReadAllText(path);
            var dtos = JsonSerializer.Deserialize<List<AssetDto>>(json);
            if (dtos == null) return;

            _assets.Clear();
            foreach (var dto in dtos)
            {
                var asset = new Stock(dto.Ticker, dto.Name, "Разное")
                {
                    CurrentPrice = dto.CurrentPrice,
                    Quantity = dto.Quantity,
                    PurchasePrice = dto.PurchasePrice,
                    PurchaseDate = dto.PurchaseDate,
                    Type = dto.Type,
                    Currency = dto.Currency,
                    YieldType = dto.YieldType,
                    ExpectedMonthlyYield = dto.ExpectedMonthlyYield
                };
                _assets.Add(asset);
            }
            OnPortfolioChanged();
        }

        protected virtual void OnPortfolioChanged()
        {
            PortfolioChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public class PaymentForecast
    {
        public string Name { get; set; } = string.Empty;
        public AssetType Type { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
    }

    public class AssetDto
    {
        public string Ticker { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal CurrentPrice { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime PurchaseDate { get; set; }
        public AssetType Type { get; set; }
        public Currency Currency { get; set; }
        public YieldType YieldType { get; set; }
        public decimal ExpectedMonthlyYield { get; set; }
    }
}