using FinanceCore;
Console.OutputEncoding = System.Text.Encoding.UTF8;

var myStock = new Stock("SBER", "Сбербанк", "Банки");
myStock.Quantity = 10;
myStock.PurchasePrice = 250;
myStock.CurrentPrice = 300;
myStock.PurchaseDate = new DateTime(2024, 1, 15);

Console.WriteLine($"Актив: {myStock.GetInfo()}");
Console.WriteLine($"Общая стоимость: {myStock.TotalValue} руб.");
Console.WriteLine($"Прибыль: {myStock.TotalValue - (myStock.PurchasePrice * myStock.Quantity)} руб.");