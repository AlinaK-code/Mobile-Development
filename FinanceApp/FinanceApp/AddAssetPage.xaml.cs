namespace FinanceApp;

public partial class AddAssetPage : ContentPage
{
    public FinanceCore.Stock? CreatedAsset { get; private set; }

    public AddAssetPage()
    {
        InitializeComponent();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TickerEntry.Text) || string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("Ошибка", "Заполните тикер и название", "ОК");
            return;
        }

        if (!decimal.TryParse(QuantityEntry.Text, out decimal quantity) ||
            !decimal.TryParse(PriceEntry.Text, out decimal price))
        {
            await DisplayAlert("Ошибка", "Введите корректные числа", "ОК");
            return;
        }

        CreatedAsset = new FinanceCore.Stock(TickerEntry.Text.ToUpper(), NameEntry.Text, "Разное")
        {
            Quantity = quantity,
            PurchasePrice = price,
            CurrentPrice = price
        };

        await Navigation.PopAsync();
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}