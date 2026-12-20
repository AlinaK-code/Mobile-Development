using FinanceCore;

namespace FinanceAppV2;

public partial class MainPage : ContentPage
{
    private readonly Portfolio _myPortfolio = App.SharedPortfolio;
    private Currency _displayCurrency = Currency.RUB;

    public MainPage()
    {
        InitializeComponent();
        _myPortfolio.PortfolioChanged += (s, e) => UpdateUI();
        LoadRates();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateUI();
    }

    private async void LoadRates()
    {
        await _myPortfolio.CurrencyService.LoadRatesAsync();
        UsdRateLabel.Text = $"USD: {_myPortfolio.CurrencyService.UsdRate:N2} ₽";
        EurRateLabel.Text = $"EUR: {_myPortfolio.CurrencyService.EurRate:N2} ₽";
        UpdateUI();
    }

    private void SavePortfolio()
    {
        _myPortfolio.SaveToFile(App.PortfolioFilePath);
    }

    private void UpdateUI()
    {
        decimal rubTotal = _myPortfolio.TotalValue;
        decimal displayTotal = _myPortfolio.CurrencyService.ConvertFromRub(rubTotal, _displayCurrency);

        string symbol = _displayCurrency switch
        {
            Currency.USD => "$",
            Currency.EUR => "€",
            _ => "₽"
        };

        TotalCapitalLabel.Text = $"{displayTotal:N2} {symbol}";
        UpdateAssetsGroups();
    }

    private void OnCapitalTapped(object sender, EventArgs e)
    {
        _displayCurrency = _displayCurrency switch
        {
            Currency.RUB => Currency.USD,
            Currency.USD => Currency.EUR,
            Currency.EUR => Currency.RUB,
            _ => Currency.RUB
        };
        UpdateUI();
    }

    private async void OnAddAssetClicked(object sender, EventArgs e)
    {
        var addPage = new AddAssetPage();
        var tcs = new TaskCompletionSource<bool>();
        addPage.Disappearing += (s, args) => tcs.TrySetResult(true);

        await Navigation.PushAsync(addPage);
        await tcs.Task;

        if (addPage.CreatedAsset != null)
        {
            _myPortfolio.AddAsset(addPage.CreatedAsset);
            SavePortfolio();
            UpdateUI();
        }
    }

    private async void OnEditAssetClicked(IAsset asset)
    {
        var editPage = new AddAssetPage(asset as AssetBase);
        var tcs = new TaskCompletionSource<bool>();
        editPage.Disappearing += (s, args) => tcs.TrySetResult(true);

        await Navigation.PushAsync(editPage);
        await tcs.Task;

        if (editPage.CreatedAsset != null)
        {
            _myPortfolio.UpdateAsset(editPage.OriginalTicker ?? asset.Ticker, editPage.CreatedAsset);
            SavePortfolio();
            UpdateUI();
        }
    }

    private void UpdateAssetsGroups()
    {
        AssetsGroupsContainer.Children.Clear();

        if (_myPortfolio.Assets.Count == 0)
        {
            AssetsGroupsContainer.Children.Add(new Label
            {
                Text = "Пока нет активов. Добавьте первый!",
                TextColor = Colors.Gray,
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        var grouped = _myPortfolio.Assets.GroupBy(a => a.Type);

        foreach (var group in grouped)
        {
            var groupTitle = group.Key switch
            {
                AssetType.Stock => "Ценные бумаги",
                AssetType.Crypto => "Криптовалюты",
                AssetType.RealEstate => "Недвижимость",
                AssetType.Deposit => "Вклады и счета",
                _ => "Другое"
            };

            var groupStack = new VerticalStackLayout { Spacing = 10 };

            groupStack.Children.Add(new Label
            {
                Text = groupTitle,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black,
                Margin = new Thickness(0, 10, 0, 0)
            });

            foreach (var asset in group)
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
                    },
                    RowDefinitions =
                    {
                        new RowDefinition { Height = GridLength.Auto },
                        new RowDefinition { Height = GridLength.Auto }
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
                    Text = $"{asset.Quantity} шт. • {asset.CurrentPrice:N2} {asset.Currency}",
                    FontSize = 14,
                    TextColor = Colors.Gray
                });

                var valueLabel = new Label
                {
                    Text = $"{asset.TotalValue:N2} {asset.Currency}",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#2E3B4E"),
                    VerticalOptions = LayoutOptions.Center
                };

                var actionsStack = new HorizontalStackLayout
                {
                    Spacing = 10,
                    HorizontalOptions = LayoutOptions.End
                };

                var editButton = new Button
                {
                    Text = "Изменить",
                    BackgroundColor = Color.FromArgb("#E8F0FE"),
                    TextColor = Color.FromArgb("#1A73E8"),
                    FontSize = 13,
                    HeightRequest = 35,
                    CornerRadius = 8,
                    Padding = new Thickness(12, 0)
                };
                editButton.Clicked += (s, e) => OnEditAssetClicked(asset);

                var deleteButton = new Button
                {
                    Text = "Удалить",
                    BackgroundColor = Color.FromArgb("#FFE5E5"),
                    TextColor = Colors.Red,
                    FontSize = 13,
                    HeightRequest = 35,
                    CornerRadius = 8,
                    Padding = new Thickness(12, 0)
                };
                deleteButton.Clicked += async (s, e) =>
                {
                    bool confirm = await DisplayAlert("Удалить", $"Удалить актив {asset.Name}?", "Да", "Нет");
                    if (confirm)
                    {
                        _myPortfolio.RemoveAsset(asset.Ticker);
                        SavePortfolio();
                        UpdateUI();
                    }
                };

                actionsStack.Children.Add(editButton);
                actionsStack.Children.Add(deleteButton);

                Grid.SetColumn(infoStack, 0);
                Grid.SetRow(infoStack, 0);
                Grid.SetColumn(valueLabel, 1);
                Grid.SetRow(valueLabel, 0);
                Grid.SetColumnSpan(actionsStack, 2);
                Grid.SetRow(actionsStack, 1);

                grid.Children.Add(infoStack);
                grid.Children.Add(valueLabel);
                grid.Children.Add(actionsStack);

                card.Content = grid;
                groupStack.Children.Add(card);
            }

            AssetsGroupsContainer.Children.Add(groupStack);
        }
    }
}