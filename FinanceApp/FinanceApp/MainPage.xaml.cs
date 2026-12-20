using FinanceCore;

namespace FinanceApp;

public partial class MainPage : ContentPage
{
    private readonly Portfolio _myPortfolio = new Portfolio();

    // Условные курсы (потом заменим на API)
    private const decimal UsdRate = 90.0m;
    private const decimal EurRate = 100.0m;

    private bool _showInUsd = false;
    private bool _showInEur = false;

    public MainPage()
    {
        InitializeComponent();
        _myPortfolio.PortfolioChanged += (s, e) => UpdateUI();
        LoadTestData();
    }

    private void LoadTestData()
    {
        // Пока жестко зашиваем 3 актива для визуала (потом заменим на API)
        _myPortfolio.AddAsset(new Stock("SBER", "Сбербанк", "Банки") { Quantity = 100, PurchasePrice = 250, CurrentPrice = 310 });
        _myPortfolio.AddAsset(new Stock("GAZP", "Газпром", "Нефтегаз") { Quantity = 50, PurchasePrice = 160, CurrentPrice = 150 });
        _myPortfolio.AddAsset(new Stock("YNDX", "Яндекс", "IT") { Quantity = 10, PurchasePrice = 4000, CurrentPrice = 4500 });
    }

    private void UpdateUI()
    {
        decimal rubTotal = _myPortfolio.TotalValue;

        if (_showInUsd)
        {
            TotalCapitalLabel.Text = $"{rubTotal / UsdRate:N2} $";
            TotalCapitalSecondaryLabel.Text = $"{rubTotal:N2} ₽";
        }
        else if (_showInEur)
        {
            TotalCapitalLabel.Text = $"{rubTotal / EurRate:N2} €";
            TotalCapitalSecondaryLabel.Text = $"{rubTotal:N2} ₽";
        }
        else
        {
            TotalCapitalLabel.Text = $"{rubTotal:N2} ₽";
            TotalCapitalSecondaryLabel.Text = $"{rubTotal / UsdRate:N2} $";
        }

        UpdateAssetsList();
    }

    private async void OnChangeCurrencyClicked(object sender, EventArgs e)
    {
        string action = await DisplayActionSheet("Выберите валюту", "Отмена", null, "Рубли (₽)", "Доллары ($)", "Евро (€)");

        if (action == "Рубли (₽)") { _showInUsd = false; _showInEur = false; }
        else if (action == "Доллары ($)") { _showInUsd = true; _showInEur = false; }
        else if (action == "Евро (€)") { _showInUsd = false; _showInEur = true; }

        UpdateUI();
    }

    private void UpdateAssetsList()
    {
        AssetsListContainer.Children.Clear();

        if (_myPortfolio.Assets.Count == 0)
        {
            AssetsListContainer.Children.Add(new Label
            {
                Text = "Пока нет активов.",
                TextColor = Colors.Gray,
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        foreach (var asset in _myPortfolio.Assets)
        {
            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                StrokeThickness = 0,
                BackgroundColor = Colors.White,
                Padding = 15,
                Margin = new Thickness(0, 5, 0, 5)
            };

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };

            var infoStack = new VerticalStackLayout { Spacing = 5 };
            infoStack.Children.Add(new Label
            {
                Text = asset.Name,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black
            });
            infoStack.Children.Add(new Label
            {
                Text = $"{asset.Quantity} шт. • {asset.CurrentPrice:N2} ₽",
                FontSize = 14,
                TextColor = Colors.Gray
            });

            var valueLabel = new Label
            {
                Text = $"{asset.TotalValue:N2} ₽",
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#2E3B4E"),
                VerticalOptions = LayoutOptions.Center
            };

            Grid.SetColumn(infoStack, 0);
            Grid.SetColumn(valueLabel, 1);

            grid.Children.Add(infoStack);
            grid.Children.Add(valueLabel);

            card.Content = grid;
            AssetsListContainer.Children.Add(card);
        }
    }
}