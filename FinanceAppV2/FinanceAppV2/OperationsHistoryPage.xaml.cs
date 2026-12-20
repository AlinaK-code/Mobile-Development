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

    private void LoadHistory()
    {
        HistoryContainer.Children.Clear();

        if (_portfolio.Transactions.Count == 0)
        {
            HistoryContainer.Children.Add(new Label
            {
                Text = "Нет операций. Импортируйте отчёт.",
                TextColor = Colors.Gray,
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
                OperationType.Buy => Colors.Blue,
                OperationType.Sell => Colors.Red,
                _ => Colors.Green
            };

            string title = string.IsNullOrWhiteSpace(t.AssetName) ? t.Ticker : t.AssetName;

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                StrokeThickness = 0,
                BackgroundColor = Colors.White,
                Padding = 15
            };

            var stack = new VerticalStackLayout { Spacing = 5 };
            stack.Children.Add(new Label
            {
                Text = $"{opText}: {title}",
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = opColor
            });
            stack.Children.Add(new Label
            {
                Text = $"{t.TradeDate:dd.MM.yyyy} • {t.Quantity} шт. • {t.Price:N2} {t.Currency}",
                FontSize = 13,
                TextColor = Colors.Gray
            });
            stack.Children.Add(new Label
            {
                Text = $"Сумма: {t.TotalAmount:N2} {t.Currency}",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black
            });

            card.Content = stack;
            HistoryContainer.Children.Add(card);
        }
    }
}