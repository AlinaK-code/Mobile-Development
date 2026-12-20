using Microcharts;
using SkiaSharp;
using FinanceCore;

namespace FinanceAppV2;

public partial class AnalyticsPage : ContentPage
{
    public AnalyticsPage()
    {
        InitializeComponent();
        LoadCharts();
    }

    private void LoadCharts()
    {
        var capitalEntries = new[]
        {
            new ChartEntry(100000) { Label = "Янв", ValueLabel = "100k", Color = SKColor.Parse("#4CAF50") },
            new ChartEntry(150000) { Label = "Фев", ValueLabel = "150k", Color = SKColor.Parse("#4CAF50") },
            new ChartEntry(200000) { Label = "Мар", ValueLabel = "200k", Color = SKColor.Parse("#4CAF50") },
            new ChartEntry(250000) { Label = "Апр", ValueLabel = "250k", Color = SKColor.Parse("#4CAF50") },
            new ChartEntry(310000) { Label = "Май", ValueLabel = "310k", Color = SKColor.Parse("#4CAF50") }
        };
        CapitalChart.Chart = new LineChart { Entries = capitalEntries, LineMode = LineMode.Straight, LineSize = 8, BackgroundColor = SKColor.Parse("#FFFFFF") };

        var allocationEntries = new[]
        {
            new ChartEntry(60) { Label = "Акции", ValueLabel = "60%", Color = SKColor.Parse("#4CAF50") },
            new ChartEntry(20) { Label = "Крипта", ValueLabel = "20%", Color = SKColor.Parse("#2196F3") },
            new ChartEntry(15) { Label = "Недвижимость", ValueLabel = "15%", Color = SKColor.Parse("#FFC107") },
            new ChartEntry(5) { Label = "Вклады", ValueLabel = "5%", Color = SKColor.Parse("#9E9E9E") }
        };
        AllocationChart.Chart = new DonutChart { Entries = allocationEntries, BackgroundColor = SKColor.Parse("#FFFFFF") };
    }
}