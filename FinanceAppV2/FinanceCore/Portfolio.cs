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
        public List<Transaction> Transactions { get; } = new List<Transaction>();

        public event EventHandler? PortfolioChanged;

        public IReadOnlyList<IAsset> Assets => _assets;

        public void AddAsset(IAsset asset)
        {
            _assets.Add(asset);
            Transactions.Add(new Transaction
            {
                TradeNumber = $"MANUAL-{Guid.NewGuid():N}",
                TradeDate = DateTime.Now,
                OperationType = OperationType.Buy,
                AssetName = asset.Name,
                Ticker = asset.Ticker,
                Price = asset.PurchasePrice,
                Currency = asset.Currency,
                Quantity = asset.Quantity,
                TotalAmount = asset.PurchasePrice * asset.Quantity,
                Commission = 0
            });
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

        public void ClearStocksAndHistory()
        {
            _assets.RemoveAll(a => a.Type == AssetType.Stock);
            Transactions.Clear();
            OnPortfolioChanged();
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

        public void ImportFromExcel(string filePath)
        {
            var importer = new ExcelReportImporter();
            importer.Import(filePath);

            var existingNumbers = new HashSet<string>(Transactions.Where(t => !string.IsNullOrEmpty(t.TradeNumber)).Select(t => t.TradeNumber));

            foreach (var t in importer.Transactions)
            {
                if (!string.IsNullOrEmpty(t.TradeNumber) && existingNumbers.Contains(t.TradeNumber))
                    continue;
                Transactions.Add(t);
                if (!string.IsNullOrEmpty(t.TradeNumber))
                    existingNumbers.Add(t.TradeNumber);
            }

            var grouped = importer.Transactions
                .Where(t => t.OperationType == OperationType.Buy || t.OperationType == OperationType.Sell)
                .GroupBy(t => t.Ticker);

            foreach (var group in grouped)
            {
                decimal buyQty = group.Where(t => t.OperationType == OperationType.Buy).Sum(t => t.Quantity);
                decimal sellQty = group.Where(t => t.OperationType == OperationType.Sell).Sum(t => t.Quantity);
                decimal netQty = buyQty - sellQty;
                if (netQty <= 0) continue;

                decimal buySum = group.Where(t => t.OperationType == OperationType.Buy).Sum(t => t.Price * t.Quantity);
                decimal avgPrice = buyQty > 0 ? buySum / buyQty : 0;

                var first = group.First();
                string name = string.IsNullOrWhiteSpace(first.AssetName) ? first.Ticker : first.AssetName;

                var existing = _assets.FirstOrDefault(a => a.Ticker == first.Ticker && a.Type == AssetType.Stock);
                if (existing is Stock existingStock)
                {
                    decimal totalQty = existingStock.Quantity + netQty;
                    decimal totalCost = existingStock.PurchasePrice * existingStock.Quantity + avgPrice * netQty;
                    existingStock.Quantity = totalQty;
                    existingStock.PurchasePrice = totalQty > 0 ? totalCost / totalQty : 0;
                    existingStock.CurrentPrice = existingStock.PurchasePrice;
                }
                else
                {
                    bool isBond = first.Ticker.StartsWith("RU000", StringComparison.OrdinalIgnoreCase);

                    AssetBase asset;
                    if (isBond)
                    {
                        asset = new Bond(first.Ticker, name);
                    }
                    else
                    {
                        asset = new Stock(first.Ticker, name, "Разное");
                    }

                    asset.Type = isBond ? AssetType.Bond : AssetType.Stock;
                    asset.Currency = first.Currency;
                    asset.Quantity = netQty;
                    asset.PurchasePrice = avgPrice;
                    asset.CurrentPrice = avgPrice;
                    asset.YieldType = YieldType.Percent;
                    asset.ExpectedMonthlyYield = 0;

                    _assets.Add(asset);
                }
            }

            OnPortfolioChanged();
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