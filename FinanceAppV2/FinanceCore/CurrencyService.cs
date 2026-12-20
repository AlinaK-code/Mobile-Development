using System.Text.Json;
using System.Net.Http;

namespace FinanceCore
{
    public class CurrencyService
    {
        private static readonly HttpClient _http = new HttpClient();
        public decimal UsdRate { get; private set; } = 1m;
        public decimal EurRate { get; private set; } = 1m;

        public async Task LoadRatesAsync()
        {
            try
            {
                var json = await _http.GetStringAsync("https://www.cbr-xml-daily.ru/daily_json.js");
                using var doc = JsonDocument.Parse(json);
                var valute = doc.RootElement.GetProperty("Valute");
                UsdRate = valute.GetProperty("USD").GetProperty("Value").GetDecimal();
                EurRate = valute.GetProperty("EUR").GetProperty("Value").GetDecimal();
            }
            catch
            {
                UsdRate = 83.4458m;
                EurRate = 89.3788m;
            }
        }

        public decimal ConvertToRub(decimal amount, Currency currency)
        {
            return currency switch
            {
                Currency.USD => amount * UsdRate,
                Currency.EUR => amount * EurRate,
                _ => amount
            };
        }

        public decimal ConvertFromRub(decimal rubAmount, Currency currency)
        {
            return currency switch
            {
                Currency.USD => rubAmount / UsdRate,
                Currency.EUR => rubAmount / EurRate,
                _ => rubAmount
            };
        }
    }
}