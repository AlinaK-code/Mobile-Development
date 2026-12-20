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
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(UpdateUI);
            return;
        }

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

    private async void OnClearStocksClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Очистить", "Удалить все акции и историю операций?", "Да", "Нет");
        if (confirm)
        {
            _myPortfolio.ClearStocksAndHistory();
            SavePortfolio();
            UpdateUI();
        }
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

    private async void OnImportReportClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions { PickerTitle = "Выберите брокерский отчёт (.xlsx)" });
            if (result == null) return;

            await Task.Run(() => _myPortfolio.ImportFromExcel(result.FullPath));

            SavePortfolio();
            UpdateUI();

            await DisplayAlert("Успех", $"Импортировано активов: {_myPortfolio.Assets.Count}, операций: {_myPortfolio.Transactions.Count}", "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка импорта", ex.Message, "ОК");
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
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(UpdateAssetsGroups);
            return;
        }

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
                AssetType.Bond => "Облигации",
                AssetType.Crypto => "Криптовалюты",
                AssetType.RealEstate => "Недвижимость",
                AssetType.Deposit => "Вклады и счета",
                _ => "Другое"
            };

            var groupStack = new VerticalStackLayout { Spacing = 10 };

            decimal groupTotal = group.Sum(a => _myPortfolio.CurrencyService.ConvertToRub(a.TotalValue, a.Currency));

            groupStack.Children.Add(new Label
            {
                Text = $"{groupTitle} — {groupTotal:N2} ₽",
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
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
                };

                var infoStack = new VerticalStackLayout { Spacing = 2 };
                string displayName = string.IsNullOrWhiteSpace(asset.Name) ? asset.Ticker : asset.Name;
                infoStack.Children.Add(new Label
                {
                    Text = displayName,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.Black
                });
                infoStack.Children.Add(new Label
                {
                    Text = $"{asset.Quantity} шт. • {asset.CurrentPrice:N2} {asset.Currency}",
                    FontSize = 13,
                    TextColor = Colors.Gray
                });

                var valueLabel = new Label
                {
                    Text = $"{asset.TotalValue:N2} {asset.Currency}",
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#2E3B4E"),
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(10, 0, 10, 0)
                };

                var editButton = new Button
                {
                    Text = "Изменить",
                    BackgroundColor = Color.FromArgb("#E8F0FE"),
                    TextColor = Color.FromArgb("#1A73E8"),
                    FontSize = 12,
                    HeightRequest = 32,
                    CornerRadius = 6,
                    Padding = new Thickness(8, 0),
                    VerticalOptions = LayoutOptions.Center
                };
                editButton.Clicked += (s, e) => OnEditAssetClicked(asset);

                var deleteButton = new Button
                {
                    Text = "Удалить",
                    BackgroundColor = Color.FromArgb("#FFE5E5"),
                    TextColor = Colors.Red,
                    FontSize = 12,
                    HeightRequest = 32,
                    CornerRadius = 6,
                    Padding = new Thickness(8, 0),
                    VerticalOptions = LayoutOptions.Center
                };
                deleteButton.Clicked += async (s, e) =>
                {
                    bool confirm = await DisplayAlert("Удалить", $"Удалить актив {displayName}?", "Да", "Нет");
                    if (confirm)
                    {
                        _myPortfolio.RemoveAsset(asset.Ticker);
                        SavePortfolio();
                        UpdateUI();
                    }
                };

                Grid.SetColumn(infoStack, 0);
                Grid.SetColumn(valueLabel, 1);
                Grid.SetColumn(editButton, 2);
                Grid.SetColumn(deleteButton, 3);

                grid.Children.Add(infoStack);
                grid.Children.Add(valueLabel);
                grid.Children.Add(editButton);
                grid.Children.Add(deleteButton);

                card.Content = grid;
                groupStack.Children.Add(card);
            }

            AssetsGroupsContainer.Children.Add(groupStack);
        }
}
}