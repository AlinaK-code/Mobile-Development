using FinanceCore;

namespace FinanceAppV2;

public partial class OperationsHistoryPage : ContentPage
{
    private readonly Portfolio _portfolio = App.SharedPortfolio;

    public OperationsHistoryPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadHistory();
    }

    private async void OnClearHistoryClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Очистить", "Удалить всю историю операций?", "Да", "Нет");
        if (confirm)
        {
            _portfolio.ClearAllTransactions();
            LoadHistory();
        }
    }

    private void LoadHistory()
    {
        HistoryContainer.Children.Clear();

        if (_portfolio.Transactions.Count == 0)
        {
            HistoryContainer.Children.Add(new Label
            {
                Text = "Нет операций. Импортируйте отчёт.",
                TextColor = AppStyles.TextMuted,
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        foreach (var t in _portfolio.Transactions.OrderByDescending(x => x.TradeDate))
        {
            string opText = t.OperationType switch
            {
                OperationType.Buy => "Покупка",
                OperationType.Sell => "Продажа",
                OperationType.Dividend => "Дивиденды",
                OperationType.Coupon => "Купон",
                _ => "Операция"
            };

            Color opColor = t.OperationType switch
            {
                OperationType.Buy => AppStyles.EditText,
                OperationType.Sell => AppStyles.Negative,
                _ => AppStyles.Positive
            };

            string title = string.IsNullOrWhiteSpace(t.AssetName) ? t.Ticker : t.AssetName;

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = AppStyles.CardRadius },
                StrokeThickness = 1,
                Stroke = AppStyles.Border,
                BackgroundColor = AppStyles.Surface,
                Padding = 14
            };

            var stack = new VerticalStackLayout { Spacing = 3 };
            stack.Children.Add(new Label
            {
                Text = $"{opText}: {title}",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = opColor
            });
            stack.Children.Add(new Label
            {
                Text = $"{t.TradeDate:dd.MM.yyyy} • {t.Quantity} шт. • {t.Price:N2} {t.Currency}",
                FontSize = 12,
                TextColor = AppStyles.TextSecondary
            });
            stack.Children.Add(new Label
            {
                Text = $"Сумма: {t.TotalAmount:N2} {t.Currency}",
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = AppStyles.TextPrimary
            });

            card.Content = stack;
            HistoryContainer.Children.Add(card);
        }
    }
}