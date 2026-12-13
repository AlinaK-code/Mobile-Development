using System;
using FinanceCore;

namespace FinanceTest
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            var myPortfolio = new Portfolio();

            myPortfolio.PortfolioChanged += (sender, e) =>
            {
                Console.WriteLine($"[СОБЫТИЕ] Сумма изменилась: {myPortfolio.TotalValue} руб.");
            };

            var sber = new Stock("SBER", "Сбербанк", "Банки") { Quantity = 10, CurrentPrice = 300 };
            var gazprom = new Stock("GAZP", "Газпром", "Нефтегаз") { Quantity = 20, CurrentPrice = 150 };

            Console.WriteLine("Добавляем активы...");
            myPortfolio.AddAsset(sber);
            myPortfolio.AddAsset(gazprom);

            Console.WriteLine($"Общая стоимость: {myPortfolio.TotalValue} руб.");
            Console.ReadKey();
        }
    }
}