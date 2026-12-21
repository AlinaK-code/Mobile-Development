using FinanceCore;
using Microcharts;
using SkiaSharp;
using Microsoft.Maui.Graphics;

namespace FinanceAppV2;

public partial class AnalyticsPage : ContentPage
{
    private readonly Portfolio _portfolio = App.SharedPortfolio;
    public GrowthChartDrawable GrowthDrawable { get; } = new GrowthChartDrawable();

    public AnalyticsPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadAnalytics();
    }

    private void LoadAnalytics()
    {
        decimal totalRub = _portfolio.TotalValue;
        TotalCapitalLabel.Text = $"{totalRub:N2} ₽";

        BuildGrowthChart();
        BuildClassDonut(totalRub);
        BuildCurrencyPie(totalRub);
    }

    private void BuildGrowthChart()
    {
        var buys = _portfolio.Transactions
            .Where(t => t.OperationType == OperationType.Buy && t.TradeDate != DateTime.MinValue)
            .OrderBy(t => t.TradeDate)
            .ToList();

        if (buys.Count == 0)
        {
            GrowthDrawable.Points = new List<GrowthPoint>();
            GrowthChartView.Invalidate();
            return;
        }

        var points = new List<GrowthPoint>();
        decimal cumulative = 0;

        foreach (var buy in buys)
        {
            cumulative += buy.TotalAmount;
            points.Add(new GrowthPoint
            {
                Date = buy.TradeDate,
                Value = cumulative
            });
        }

        GrowthDrawable.Points = points;
        GrowthChartView.Invalidate();
    }

    private void BuildClassDonut(decimal totalRub)
    {
        ClassLegend.Children.Clear();
        var entries = new List<ChartEntry>();
        var legendItems = new List<(string Name, Color Color, decimal Percent)>();

        foreach (var group in _portfolio.Assets.GroupBy(a => a.Type))
        {
            decimal amount = group.Sum(a => _portfolio.CurrencyService.ConvertToRub(a.TotalValue, a.Currency));
            if (amount <= 0) continue;

            Color color = group.Key switch
            {
                AssetType.Stock => AppStyles.StockColor,
                AssetType.Bond => AppStyles.BondColor,
                AssetType.Crypto => AppStyles.CryptoColor,
                AssetType.RealEstate => AppStyles.RealEstateColor,
                AssetType.Deposit => AppStyles.DepositColor,
                _ => AppStyles.DividendColor
            };

            decimal percent = totalRub > 0 ? amount / totalRub * 100 : 0;

            entries.Add(new ChartEntry((float)amount)
            {
                Label = string.Empty,
                ValueLabel = string.Empty,
                Color = ToSKColor(color)
            });

            legendItems.Add((group.Key.ToString(), color, percent));
        }

        ClassDonut.Chart = new DonutChart
        {
            Entries = entries,
            BackgroundColor = new SKColor(26, 28, 33),
            LabelTextSize = 0,
            HoleRadius = 0.4f
        };

        foreach (var item in legendItems)
        {
            var stack = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(new Border
            {
                StrokeThickness = 0,
                BackgroundColor = item.Color,
                WidthRequest = 12,
                HeightRequest = 12,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 3 },
                VerticalOptions = LayoutOptions.Center
            });
            stack.Children.Add(new Label
            {
                Text = $"{item.Name} — {item.Percent:N0}%",
                FontSize = 11,
                TextColor = AppStyles.TextPrimary,
                VerticalOptions = LayoutOptions.Center
            });
            ClassLegend.Children.Add(stack);
        }
    }

    private void BuildCurrencyPie(decimal totalRub)
    {
        CurrencyLegend.Children.Clear();
        var entries = new List<ChartEntry>();
        var legendItems = new List<(string Name, Color Color, decimal Percent)>();

        foreach (var group in _portfolio.Assets.GroupBy(a => a.Currency))
        {
            decimal amount = group.Sum(a => _portfolio.CurrencyService.ConvertToRub(a.TotalValue, a.Currency));
            if (amount <= 0) continue;

            Color color = group.Key switch
            {
                Currency.RUB => Color.FromArgb("#4CAF50"),
                Currency.USD => Color.FromArgb("#2196F3"),
                Currency.EUR => Color.FromArgb("#FFC107"),
                _ => Color.FromArgb("#9E9E9E")
            };

            decimal percent = totalRub > 0 ? amount / totalRub * 100 : 0;

            entries.Add(new ChartEntry((float)amount)
            {
                Label = string.Empty,
                ValueLabel = string.Empty,
                Color = ToSKColor(color)
            });

            legendItems.Add((group.Key.ToString(), color, percent));
        }

        CurrencyPie.Chart = new DonutChart
        {
            Entries = entries,
            BackgroundColor = new SKColor(26, 28, 33),
            LabelTextSize = 0,
            HoleRadius = 0f
        };

        foreach (var item in legendItems)
        {
            var stack = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
            stack.Children.Add(new Border
            {
                StrokeThickness = 0,
                BackgroundColor = item.Color,
                WidthRequest = 12,
                HeightRequest = 12,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 3 },
                VerticalOptions = LayoutOptions.Center
            });
            stack.Children.Add(new Label
            {
                Text = $"{item.Name} — {item.Percent:N0}%",
                FontSize = 11,
                TextColor = AppStyles.TextPrimary,
                VerticalOptions = LayoutOptions.Center
            });
            CurrencyLegend.Children.Add(stack);
        }
    }

    private static SKColor ToSKColor(Color color)
    {
        return new SKColor(
            (byte)(color.Red * 255),
            (byte)(color.Green * 255),
            (byte)(color.Blue * 255),
            (byte)(color.Alpha * 255));
    }
}

public class GrowthPoint
{
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
}

public class GrowthChartDrawable : IDrawable
{
    public List<GrowthPoint> Points { get; set; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Points.Count == 0)
        {
            canvas.FontSize = 14;
            canvas.FontColor = Color.FromArgb("#8B8F98");
            canvas.DrawString("Нет данных для графика", dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        float paddingLeft = 60;
        float paddingRight = 16;
        float paddingTop = 16;
        float paddingBottom = 32;
        float chartWidth = dirtyRect.Width - paddingLeft - paddingRight;
        float chartHeight = dirtyRect.Height - paddingTop - paddingBottom;

        decimal maxValue = Points.Max(p => p.Value);
        if (maxValue <= 0) return;

        int steps = 5;
        for (int i = 0; i <= steps; i++)
        {
            float value = (float)maxValue / steps * i;
            float y = paddingTop + chartHeight - (chartHeight / steps * i);

            canvas.StrokeColor = Color.FromArgb("#3A3E48");
            canvas.StrokeSize = 1;
            canvas.DrawLine(paddingLeft, y, paddingLeft + chartWidth, y);

            string label = value >= 1000 ? $"{value / 1000:N0}к" : $"{value:N0}";
            canvas.FontSize = 12;
            canvas.FontColor = Color.FromArgb("#8B8F98");
            canvas.DrawString(label, 0, y - 8, paddingLeft - 6, 16, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        int stepCount = Math.Min(Points.Count, 5);
        int step = Math.Max(1, Points.Count / stepCount);

        for (int i = 0; i < Points.Count; i += step)
        {
            float x = paddingLeft + (chartWidth / Math.Max(1, Points.Count - 1)) * i;
            string dateLabel = Points[i].Date.ToString("MMM yy");
            canvas.FontSize = 11;
            canvas.FontColor = Color.FromArgb("#8B8F98");
            canvas.DrawString(dateLabel, x - 25, paddingTop + chartHeight + 4, 50, 16, HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        var fillPath = new PathF();
        fillPath.MoveTo(paddingLeft, paddingTop + chartHeight);
        for (int i = 0; i < Points.Count; i++)
        {
            float x = paddingLeft + (chartWidth / Math.Max(1, Points.Count - 1)) * i;
            float y = paddingTop + chartHeight - (float)(Points[i].Value / maxValue) * chartHeight;
            fillPath.LineTo(x, y);
        }
        fillPath.LineTo(paddingLeft + chartWidth, paddingTop + chartHeight);
        fillPath.Close();

        canvas.FillColor = Color.FromArgb("#33C6A15B");
        canvas.FillPath(fillPath);

        var path = new PathF();
        for (int i = 0; i < Points.Count; i++)
        {
            float x = paddingLeft + (chartWidth / Math.Max(1, Points.Count - 1)) * i;
            float y = paddingTop + chartHeight - (float)(Points[i].Value / maxValue) * chartHeight;
            if (i == 0) path.MoveTo(x, y);
            else path.LineTo(x, y);
        }

        canvas.StrokeColor = Color.FromArgb("#C6A15B");
        canvas.StrokeSize = 3;
        canvas.DrawPath(path);

        var last = Points[^1];
        float lx = paddingLeft + chartWidth;
        float ly = paddingTop + chartHeight - (float)(last.Value / maxValue) * chartHeight;
        canvas.FillColor = Color.FromArgb("#C6A15B");
        canvas.FillCircle(lx, ly, 4);
    }
}