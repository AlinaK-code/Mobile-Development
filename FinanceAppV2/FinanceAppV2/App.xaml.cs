using FinanceCore;

namespace FinanceAppV2
{
    public partial class App : Application
    {
        public static Portfolio SharedPortfolio { get; } = new Portfolio();
        public static string PortfolioFilePath { get; } = Path.Combine(FileSystem.AppDataDirectory, "portfolio.json");

        public App()
        {
            InitializeComponent();
            SharedPortfolio.LoadFromFile(PortfolioFilePath);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new WelcomePage());
        }
    }
}