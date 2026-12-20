using FinanceCore;
using System.Globalization;

namespace FinanceAppV2;

public partial class AddAssetPage : ContentPage
{
    public AssetBase? CreatedAsset { get; private set; }
    public string? OriginalTicker { get; private set; }
    private readonly AssetBase? _editingAsset;

    public AddAssetPage(AssetBase? editingAsset = null)
    {
        InitializeComponent();
        _editingAsset = editingAsset;

        if (_editingAsset != null)
        {
            Title = "Редактировать актив";
            OriginalTicker = _editingAsset.Ticker;
            TickerEntry.Text = _editingAsset.Ticker;
            QuantityEntry.Text = _editingAsset.Quantity.ToString(CultureInfo.InvariantCulture);
            PriceEntry.Text = _editingAsset.PurchasePrice.ToString(CultureInfo.InvariantCulture);
            YieldEntry.Text = _editingAsset.ExpectedMonthlyYield.ToString(CultureInfo.InvariantCulture);

            TypePicker.SelectedIndex = _editingAsset.Type switch
            {
                AssetType.Stock => 0,
                AssetType.Bond => 1,
                AssetType.Crypto => 2,
                AssetType.RealEstate => 3,
                AssetType.Deposit => 4,
                _ => 0
            };

            CurrencyPicker.SelectedIndex = _editingAsset.Currency switch
            {
                Currency.RUB => 0,
                Currency.USD => 1,
                Currency.EUR => 2,
                _ => 0
            };

            YieldTypePicker.SelectedIndex = _editingAsset.YieldType == YieldType.Percent ? 0 : 1;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TickerEntry.Text) || TypePicker.SelectedIndex == -1 || CurrencyPicker.SelectedIndex == -1 || YieldTypePicker.SelectedIndex == -1)
        {
            await DisplayAlert("Ошибка", "Заполните все поля", "ОК");
            return;
        }

        var quantityText = QuantityEntry.Text?.Replace(",", ".") ?? "";
        var priceText = PriceEntry.Text?.Replace(",", ".") ?? "";
        var yieldText = YieldEntry.Text?.Replace(",", ".") ?? "";

        if (!decimal.TryParse(quantityText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal quantity) ||
            !decimal.TryParse(priceText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
        {
            await DisplayAlert("Ошибка", "Введите корректные числа", "ОК");
            return;
        }

        decimal.TryParse(yieldText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal yield);

        var assetType = TypePicker.SelectedIndex switch
        {
            0 => AssetType.Stock,
            1 => AssetType.Bond,
            2 => AssetType.Crypto,
            3 => AssetType.RealEstate,
            4 => AssetType.Deposit,
            _ => AssetType.Stock
        };

        var currency = CurrencyPicker.SelectedIndex switch
        {
            0 => Currency.RUB,
            1 => Currency.USD,
            2 => Currency.EUR,
            _ => Currency.RUB
        };

        var yieldType = YieldTypePicker.SelectedIndex == 0 ? YieldType.Percent : YieldType.FixedAmount;

        var newAsset = new Stock(TickerEntry.Text.ToUpper(), TickerEntry.Text, "Разное");
        newAsset.Type = assetType;
        newAsset.Currency = currency;
        newAsset.Quantity = quantity;
        newAsset.PurchasePrice = price;
        newAsset.CurrentPrice = price;
        newAsset.YieldType = yieldType;
        newAsset.ExpectedMonthlyYield = yield;

        CreatedAsset = newAsset;
        await Navigation.PopAsync();
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}