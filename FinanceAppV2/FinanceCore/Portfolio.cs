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
        public MoexApiService MoexService { get; } = new MoexApiService();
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
                Commission = 0,
                IsImported = false
            });
            OnPortfolioChanged();
        }

        public void RemoveAsset(string ticker)
        {
            var assetToRemove = _assets.FirstOrDefault(a => a.Ticker == ticker);
            if (assetToRemove != null)
            {
                _assets.Remove(assetToRemove);
                Transactions.Add(new Transaction
                {
                    TradeNumber = $"MANUAL-{Guid.NewGuid():N}",
                    TradeDate = DateTime.Now,
                    OperationType = OperationType.Sell,
                    AssetName = assetToRemove.Name,
                    Ticker = assetToRemove.Ticker,
                    Price = assetToRemove.CurrentPrice,
                    Currency = assetToRemove.Currency,
                    Quantity = assetToRemove.Quantity,
                    TotalAmount = assetToRemove.CurrentPrice * assetToRemove.Quantity,
                    Commission = 0,
                    IsImported = false
                });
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

        public void ClearImported()
        {
            _assets.RemoveAll(a => a.IsImported);
            Transactions.RemoveAll(t => t.IsImported);
            OnPortfolioChanged();
        }

        public void ClearAllTransactions()
        {
            Transactions.Clear();
            OnPortfolioChanged();
        }

        public async Task UpdatePricesAsync()
        {
            var prices = await MoexService.LoadPricesAsync();
            System.Diagnostics.Debug.WriteLine($"=== Цен получено: {prices.Count} ===");

            foreach (var asset in _assets)
            {
                if (asset.Type != AssetType.Stock && asset.Type != AssetType.Bond) continue;
                string ticker = asset.Ticker.Replace("@", "");

                if (prices.TryGetValue(ticker, out var price))
                {
                    System.Diagnostics.Debug.WriteLine($"Обновлён {ticker}: {price}");
                    asset.CurrentPrice = price;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"НЕ НАЙДЕН {ticker}");
                }
            }
            OnPortfolioChanged();
        }

        public async Task<List<PaymentForecast>> LoadForecastAsync(DateTime from, DateTime to)
        {
            var result = new List<PaymentForecast>();
            result.AddRange(await MoexService.LoadDividendsAsync(_assets, from, to));
            result.AddRange(await MoexService.LoadCouponsAsync(_assets, from, to));

            foreach (var asset in _assets)
            {
                if (asset.ExpectedMonthlyYield <= 0) continue;
                if (asset.Type == AssetType.Stock || asset.Type == AssetType.Bond) continue;

                decimal amount = asset.YieldType == YieldType.FixedAmount
                    ? asset.ExpectedMonthlyYield
                    : asset.TotalValue * (asset.ExpectedMonthlyYield / 100m);

                for (var date = from.Date; date <= to.Date; date = date.AddMonths(1))
                {
                    result.Add(new PaymentForecast
                    {
                        Name = asset.Name,
                        Type = asset.Type,
                        Amount = CurrencyService.ConvertToRub(amount, asset.Currency),
                        Date = date
                    });
                }
            }

            return result;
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

            var existingKeys = new HashSet<string>(
                Transactions.Select(t => string.IsNullOrEmpty(t.TradeNumber)
                    ? $"{t.TradeDate:yyyyMMdd}|{t.Ticker}|{t.Quantity}|{t.Price}|{t.TotalAmount}"
                    : t.TradeNumber)
            );

            foreach (var t in importer.Transactions)
            {
                string key = string.IsNullOrEmpty(t.TradeNumber)
                    ? $"{t.TradeDate:yyyyMMdd}|{t.Ticker}|{t.Quantity}|{t.Price}|{t.TotalAmount}"
                    : t.TradeNumber;

                if (existingKeys.Contains(key))
                    continue;

                t.IsImported = true;
                Transactions.Add(t);
                existingKeys.Add(key);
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

                bool isBond = first.Ticker.StartsWith("SU", StringComparison.OrdinalIgnoreCase)
                   || first.Ticker.StartsWith("RU000A", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("ОФЗ", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("облигац", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("купон", StringComparison.OrdinalIgnoreCase);

                var existing = _assets.FirstOrDefault(a => a.Ticker == first.Ticker && (a.Type == AssetType.Stock || a.Type == AssetType.Bond));
                if (existing != null)
                {
                    decimal totalQty = existing.Quantity + netQty;
                    decimal totalCost = existing.PurchasePrice * existing.Quantity + avgPrice * netQty;
                    existing.Quantity = totalQty;
                    existing.PurchasePrice = totalQty > 0 ? totalCost / totalQty : 0;
                    existing.CurrentPrice = existing.PurchasePrice;
                }
                else
                {
                    AssetBase asset;
                    if (isBond)
                        asset = new Bond(first.Ticker, name);
                    else
                        asset = new Stock(first.Ticker, name, "Разное");

                    asset.Type = isBond ? AssetType.Bond : AssetType.Stock;
                    asset.Currency = first.Currency;
                    asset.Quantity = netQty;
                    asset.PurchasePrice = avgPrice;
                    asset.CurrentPrice = avgPrice;
                    asset.YieldType = YieldType.Percent;
                    asset.ExpectedMonthlyYield = 0;
                    asset.IsImported = true;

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
                ExpectedMonthlyYield = a.ExpectedMonthlyYield,
                IsImported = a.IsImported
            }).ToList();

            var transJson = JsonSerializer.Serialize(Transactions, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path.Replace(".json", "_transactions.json"), transJson);

            var json = JsonSerializer.Serialize(dtos, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path)) return;
            var json = File.ReadAllText(path);
            var dtos = JsonSerializer.Deserialize<List<AssetDto>>(json);
            var transPath = path.Replace(".json", "_transactions.json");
            if (File.Exists(transPath))
            {
                var transJson = File.ReadAllText(transPath);
                var trans = JsonSerializer.Deserialize<List<Transaction>>(transJson);
                if (trans != null)
                {
                    Transactions.Clear();
                    Transactions.AddRange(trans);
                }
            }
            if (dtos == null) return;

            _assets.Clear();
            foreach (var dto in dtos)
            {
                AssetBase asset;
                if (dto.Type == AssetType.Bond)
                    asset = new Bond(dto.Ticker, dto.Name);
                else
                    asset = new Stock(dto.Ticker, dto.Name, "Разное");

                asset.CurrentPrice = dto.CurrentPrice;
                asset.Quantity = dto.Quantity;
                asset.PurchasePrice = dto.PurchasePrice;
                asset.PurchaseDate = dto.PurchaseDate;
                asset.Type = dto.Type;
                asset.Currency = dto.Currency;
                asset.YieldType = dto.YieldType;
                asset.ExpectedMonthlyYield = dto.ExpectedMonthlyYield;
                asset.IsImported = dto.IsImported;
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
        public bool IsImported { get; set; }
    }
}