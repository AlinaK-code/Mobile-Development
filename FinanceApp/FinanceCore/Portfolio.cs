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

        public void SaveToFile(string filePath)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(_assets, options);
            File.WriteAllText(filePath, json);
        }

        public void LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath)) return;

            var json = File.ReadAllText(filePath);
            var loadedAssets = JsonSerializer.Deserialize<List<AssetBase>>(json);

            if (loadedAssets != null)
            {
                _assets.Clear();
                _assets.AddRange(loadedAssets);
                OnPortfolioChanged();
            }
        }

        public decimal TotalValue => _assets.Sum(a => a.TotalValue);

        protected virtual void OnPortfolioChanged()
        {
            PortfolioChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}