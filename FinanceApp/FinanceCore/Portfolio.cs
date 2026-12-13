using System;
using System.Collections.Generic;
using System.Linq;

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

        public decimal TotalValue => _assets.Sum(a => a.TotalValue);

        protected virtual void OnPortfolioChanged()
        {
            PortfolioChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}