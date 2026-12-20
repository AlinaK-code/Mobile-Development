using FinanceCore;

namespace FinanceAppV2;

public partial class CalendarPage : ContentPage
{
    private readonly Portfolio _portfolio = App.SharedPortfolio;

    public CalendarPage()
    {
        InitializeComponent();
        LoadForecast();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadForecast();
    }

    private void LoadForecast()
    {
        var currentMonth = DateTime.Now;
        var forecast = _portfolio.GetForecast(currentMonth);

        ForecastContainer.Children.Clear();

        if (forecast.Count == 0)
        {
            ForecastContainer.Children.Add(new Label
            {
                Text = "Нет данных для прогноза.",
                TextColor = Colors.Gray,
                HorizontalOptions = LayoutOptions.Center
            });
            TotalForecastLabel.Text = "Итого за месяц: 0 ₽";
            return;
        }

        decimal total = 0;

        foreach (var item in forecast)
        {
            total += item.Amount;

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                StrokeThickness = 0,
                BackgroundColor = Colors.White,
                Padding = 15,
                Margin = new Thickness(0, 5, 0, 5)
            };

            var stack = new VerticalStackLayout { Spacing = 5 };
            stack.Children.Add(new Label
            {
                Text = item.Name,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black
            });
            stack.Children.Add(new Label
            {
                Text = $"+ {item.Amount:N2} ₽",
                FontSize = 14,
                TextColor = Color.FromArgb("#4CAF50")
            });

            card.Content = stack;
            ForecastContainer.Children.Add(card);
        }

        TotalForecastLabel.Text = $"Итого за месяц: {total:N2} ₽";
    }
}