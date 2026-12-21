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

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateUI();
        try
        {
            await _myPortfolio.UpdatePricesAsync();
            UpdateUI();
        }
        catch
        {
            await DisplayAlert("Не удалось обновить цены", "Проверьте подключение к интернету :(", "ОК");
        }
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

    private async void OnClearImportedClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Очистить", "Удалить все импортированные активы и их историю?", "Да", "Нет");
        if (confirm)
        {
            _myPortfolio.ClearImported();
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

            try
            {
                await _myPortfolio.UpdatePricesAsync();
                UpdateUI();
            }
            catch { }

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
                TextColor = AppStyles.TextMuted,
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

            var groupStack = new VerticalStackLayout { Spacing = 8 };

            decimal groupTotal = group.Sum(a => _myPortfolio.CurrencyService.ConvertToRub(a.TotalValue, a.Currency));
            decimal groupProfit = group.Sum(a => (a.CurrentPrice - a.PurchasePrice) * a.Quantity);
            decimal groupPurchaseTotal = group.Sum(a => a.PurchasePrice * a.Quantity);
            decimal groupProfitPercent = groupPurchaseTotal > 0 ? groupProfit / groupPurchaseTotal * 100 : 0;

            var groupHeader = new HorizontalStackLayout
            {
                Spacing = 10,
                Margin = new Thickness(0, 8, 0, 0)
            };

            groupHeader.Children.Add(new Label
            {
                Text = $"{groupTitle} — {groupTotal:N2} ₽",
                FontSize = AppStyles.GroupTitleFontSize,
                FontAttributes = FontAttributes.Bold,
                TextColor = AppStyles.TextPrimary
            });

            groupHeader.Children.Add(new Label
            {
                Text = $"{(groupProfit >= 0 ? "+" : "")}{groupProfit:N2} ₽ · {Math.Abs(groupProfitPercent):N2}%",
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = groupProfit >= 0 ? AppStyles.Positive : AppStyles.Negative,
                VerticalOptions = LayoutOptions.Center
            });

            groupStack.Children.Add(groupHeader);

            foreach (var asset in group)
            {
                var card = new Border
                {
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = AppStyles.CardRadius },
                    StrokeThickness = 1,
                    Stroke = AppStyles.Border,
                    BackgroundColor = AppStyles.Surface,
                    Padding = 14,
                    Margin = new Thickness(0, 2, 0, 2)
                };

                var grid = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    ColumnSpacing = 10
                };

                var infoStack = new VerticalStackLayout { Spacing = 2 };
                string displayName = string.IsNullOrWhiteSpace(asset.Name) ? asset.Ticker : asset.Name;
                infoStack.Children.Add(new Label
                {
                    Text = displayName,
                    FontSize = AppStyles.CardNameFontSize,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = AppStyles.TextPrimary
                });
                infoStack.Children.Add(new Label
                {
                    Text = $"{asset.Quantity} шт. • {asset.CurrentPrice:N2} {asset.Currency}",
                    FontSize = AppStyles.CardSubFontSize,
                    TextColor = AppStyles.TextSecondary
                });

                decimal profit = (asset.CurrentPrice - asset.PurchasePrice) * asset.Quantity;
                decimal profitPercent = asset.PurchasePrice > 0 ? (asset.CurrentPrice - asset.PurchasePrice) / asset.PurchasePrice * 100 : 0;

                var profitLabel = new Label
                {
                    Text = $"{(profit >= 0 ? "+" : "")}{profit:N2} ₽ · {Math.Abs(profitPercent):N2}%",
                    FontSize = 11,
                    TextColor = profit >= 0 ? AppStyles.Positive : AppStyles.Negative,
                    HorizontalOptions = LayoutOptions.End
                };

                var valueStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                valueStack.Children.Add(new Label
                {
                    Text = $"{asset.TotalValue:N2} {asset.Currency}",
                    FontSize = AppStyles.CardValueFontSize,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = AppStyles.TextPrimary,
                    HorizontalOptions = LayoutOptions.End
                });
                valueStack.Children.Add(profitLabel);

                var actionsStack = new HorizontalStackLayout
                {
                    Spacing = 8,
                    VerticalOptions = LayoutOptions.Center
                };

                var editButton = new Button
                {
                    Text = "Изменить",
                    BackgroundColor = AppStyles.EditBackground,
                    TextColor = AppStyles.EditText,
                    FontSize = AppStyles.ButtonFontSize,
                    HeightRequest = 30,
                    CornerRadius = (int)AppStyles.SmallButtonRadius,
                    Padding = new Thickness(8, 0)
                };
                editButton.Clicked += (s, e) => OnEditAssetClicked(asset);

                var deleteButton = new Button
                {
                    Text = "Удалить",
                    BackgroundColor = AppStyles.DeleteBackground,
                    TextColor = AppStyles.DeleteText,
                    FontSize = AppStyles.ButtonFontSize,
                    HeightRequest = 30,
                    CornerRadius = (int)AppStyles.SmallButtonRadius,
                    Padding = new Thickness(8, 0)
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

                actionsStack.Children.Add(editButton);
                actionsStack.Children.Add(deleteButton);

                Grid.SetColumn(infoStack, 0);
                Grid.SetColumn(valueStack, 1);
                Grid.SetColumn(actionsStack, 2);
                grid.Children.Add(infoStack);
                grid.Children.Add(valueStack);
                grid.Children.Add(actionsStack);

                card.Content = grid;
                groupStack.Children.Add(card);
            }

            AssetsGroupsContainer.Children.Add(groupStack);
        }
    }
}