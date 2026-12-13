using FinanceCore;

namespace FinanceApp;

public partial class MainPage : ContentPage
{
    private readonly Portfolio _myPortfolio = new Portfolio();

    public MainPage()
    {
        InitializeComponent();
        _myPortfolio.PortfolioChanged += (s, e) => UpdateUI();
        LoadTestData();
    }

    private void LoadTestData()
    {
        var sber = new Stock("SBER", "Сбербанк", "Банки")
        {
            Quantity = 100,
            PurchasePrice = 250,
            CurrentPrice = 310
        };

        _myPortfolio.AddAsset(sber);
    }

    private void UpdateUI()
    {
        TotalCapitalLabel.Text = $"{_myPortfolio.TotalValue:N2} ₽";
    }
}