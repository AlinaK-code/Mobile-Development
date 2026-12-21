using FinanceCore;
using Microsoft.Maui.Graphics;

namespace FinanceAppV2;

public partial class CalendarPage : ContentPage
{
    private readonly Portfolio _portfolio = App.SharedPortfolio;
    public StackedChartDrawable ChartDrawable { get; } = new StackedChartDrawable();

    public CalendarPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadForecast();
    }

    private async Task LoadForecast()
    {
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        ForecastContainer.Children.Clear();
        LegendContainer.Children.Clear();

        try
        {
            var from = DateTime.Now.Date;
            var to = from.AddYears(1);
            var forecast = await _portfolio.LoadForecastAsync(from, to);

            if (forecast.Count == 0)
            {
                TotalForecastLabel.Text = "0 ₽ за год";
                ForecastContainer.Children.Add(new Label
                {
                    Text = "Нет данных для прогноза.",
                    TextColor = AppStyles.TextMuted,
                    HorizontalOptions = LayoutOptions.Center
                });
                return;
            }

            decimal total = forecast.Sum(f => f.Amount);
            TotalForecastLabel.Text = $"{total:N2} ₽ за год";

            var monthly = forecast
                .GroupBy(f => new DateTime(f.Date.Year, f.Date.Month, 1))
                .OrderBy(g => g.Key)
                .ToList();

            ChartDrawable.Months = monthly.Select(m => new ChartMonth
            {
                Label = m.Key.ToString("MMM"),
                Total = m.Sum(x => x.Amount),
                Segments = m.GroupBy(x => x.Type)
                    .Select(g => new ChartSegment
                    {
                        Type = g.Key,
                        Amount = g.Sum(x => x.Amount)
                    }).ToList()
            }).ToList();

            ForecastChartView.Invalidate();

            BuildLegend(monthly);

            var byDate = forecast
                .GroupBy(f => f.Date.Date)
                .OrderBy(g => g.Key);

            foreach (var day in byDate)
            {
                var dateHeader = new Label
                {
                    Text = day.Key.ToString("dd MMMM"),
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = AppStyles.TextPrimary,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                ForecastContainer.Children.Add(dateHeader);

                foreach (var item in day)
                {
                    var card = new Border
                    {
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                        StrokeThickness = 0,
                        BackgroundColor = AppStyles.Surface,
                        Padding = 12
                    };

                    var grid = new Grid
                    {
                        ColumnDefinitions =
                        {
                            new ColumnDefinition { Width = GridLength.Auto },
                            new ColumnDefinition { Width = GridLength.Star },
                            new ColumnDefinition { Width = GridLength.Auto }
                        },
                        ColumnSpacing = 12
                    };

                    Color color;
                    if (item.Name.Contains("Отпуск", StringComparison.OrdinalIgnoreCase) ||
                        item.Name.Contains("Подушка", StringComparison.OrdinalIgnoreCase))
                    {
                        color = Color.FromArgb("#A5D6A7");
                    }
                    else
                    {
                        color = item.Type switch
                        {
                            AssetType.Stock => AppStyles.StockColor,
                            AssetType.Bond => AppStyles.BondColor,
                            AssetType.Crypto => AppStyles.CryptoColor,
                            AssetType.RealEstate => AppStyles.RealEstateColor,
                            AssetType.Deposit => AppStyles.DepositColor,
                            _ => AppStyles.DividendColor
                        };
                    }

                    var icon = new Border
                    {
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                        StrokeThickness = 0,
                        BackgroundColor = color,
                        WidthRequest = 40,
                        HeightRequest = 40,
                        VerticalOptions = LayoutOptions.Center
                    };

                    var infoStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                    infoStack.Children.Add(new Label
                    {
                        Text = item.Name,
                        FontSize = 15,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = AppStyles.TextPrimary
                    });
                    infoStack.Children.Add(new Label
                    {
                        Text = item.Type.ToString(),
                        FontSize = 12,
                        TextColor = AppStyles.TextSecondary
                    });

                    var amountLabel = new Label
                    {
                        Text = $"+ {item.Amount:N2} ₽",
                        FontSize = 15,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = AppStyles.Positive,
                        VerticalOptions = LayoutOptions.Center
                    };

                    Grid.SetColumn(icon, 0);
                    Grid.SetColumn(infoStack, 1);
                    Grid.SetColumn(amountLabel, 2);

                    grid.Children.Add(icon);
                    grid.Children.Add(infoStack);
                    grid.Children.Add(amountLabel);

                    card.Content = grid;
                    ForecastContainer.Children.Add(card);
                }
            }
        }
        catch
        {
            TotalForecastLabel.Text = "0 ₽ за год";
            ForecastContainer.Children.Add(new Label
            {
                Text = "Не удалось загрузить прогноз (API недоступен).",
                TextColor = AppStyles.TextMuted,
                HorizontalOptions = LayoutOptions.Center
            });
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private void BuildLegend(List<IGrouping<DateTime, PaymentForecast>> monthly)
    {
        var types = monthly.SelectMany(m => m).Select(x => x.Type).Distinct();
        foreach (var type in types)
        {
            var color = type switch
            {
                AssetType.Stock => AppStyles.StockColor,
                AssetType.Bond => AppStyles.BondColor,
                AssetType.Crypto => AppStyles.CryptoColor,
                AssetType.RealEstate => AppStyles.RealEstateColor,
                AssetType.Deposit => AppStyles.DepositColor,
                _ => AppStyles.DividendColor
            };

            var stack = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(new Border
            {
                StrokeThickness = 0,
                BackgroundColor = color,
                WidthRequest = 12,
                HeightRequest = 12,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 3 },
                VerticalOptions = LayoutOptions.Center
            });
            stack.Children.Add(new Label
            {
                Text = type.ToString(),
                FontSize = 12,
                TextColor = AppStyles.TextSecondary,
                VerticalOptions = LayoutOptions.Center
            });
            LegendContainer.Children.Add(stack);
        }
    }
}

public class ChartSegment
{
    public AssetType Type { get; set; }
    public decimal Amount { get; set; }
}

public class ChartMonth
{
    public string Label { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public List<ChartSegment> Segments { get; set; } = new();
}

public class StackedChartDrawable : IDrawable
{
    public List<ChartMonth> Months { get; set; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Months.Count == 0) return;

        float paddingLeft = 16;
        float paddingRight = 16;
        float paddingTop = 28;
        float paddingBottom = 28;
        float chartWidth = dirtyRect.Width - paddingLeft - paddingRight;
        float chartHeight = dirtyRect.Height - paddingTop - paddingBottom;

        float maxTotal = (float)Months.Max(m => m.Total);
        if (maxTotal <= 0) return;

        float spacing = chartWidth / Months.Count;
        float barWidth = spacing * 0.6f;

        for (int i = 0; i < Months.Count; i++)
        {
            var month = Months[i];
            float x = paddingLeft + i * spacing + (spacing - barWidth) / 2;
            float yBottom = paddingTop + chartHeight;

            float currentY = yBottom;

            foreach (var segment in month.Segments)
            {
                float segmentHeight = (float)segment.Amount / maxTotal * chartHeight;
                canvas.FillColor = GetColor(segment.Type);
                canvas.FillRectangle(x, currentY - segmentHeight, barWidth, segmentHeight);
                currentY -= segmentHeight;
            }

            string totalLabel = month.Total >= 1000 ? $"{month.Total / 1000:N0}к" : $"{month.Total:N0}";
            canvas.FontSize = 12;
            canvas.FontColor = Color.FromArgb("#8B8F98");
            canvas.DrawString(totalLabel, x, currentY - 20, barWidth, 20, HorizontalAlignment.Center, VerticalAlignment.Bottom);
            canvas.DrawString(month.Label, x, yBottom + 4, barWidth, 20, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }

    private Color GetColor(AssetType type)
    {
        return type switch
        {
            AssetType.Stock => AppStyles.StockColor,
            AssetType.Bond => AppStyles.BondColor,
            AssetType.Crypto => AppStyles.CryptoColor,
            AssetType.RealEstate => AppStyles.RealEstateColor,
            AssetType.Deposit => AppStyles.DepositColor,
            _ => AppStyles.DividendColor
        };
    }
}