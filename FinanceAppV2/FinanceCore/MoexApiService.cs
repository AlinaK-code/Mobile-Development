using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinanceCore
{
    public class MoexApiService
    {
        private static readonly HttpClient _http = new HttpClient();
        private const string BaseUrl = "https://iss.moex.com/iss";

        public async Task<Dictionary<string, decimal>> LoadPricesAsync()
        {
            var result = new Dictionary<string, decimal>();

            try
            {
                var url = $"{BaseUrl}/engines/stock/markets/shares/boards/tqbr/securities.json?iss.meta=off&iss.only=securities,marketdata&securities.columns=SECID,PREVPRICE&marketdata.columns=SECID,LAST,MARKETPRICE";
                var json = await _http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                var secData = doc.RootElement.GetProperty("securities").GetProperty("data");
                var mdData = doc.RootElement.GetProperty("marketdata").GetProperty("data");

                var mdPrices = new Dictionary<string, decimal>();
                foreach (var row in mdData.EnumerateArray())
                {
                    var secid = row[0].GetString();
                    if (string.IsNullOrEmpty(secid)) continue;
                    if (row[1].ValueKind == JsonValueKind.Number && row[1].GetDecimal() > 0)
                        mdPrices[secid] = row[1].GetDecimal();
                    else if (row[2].ValueKind == JsonValueKind.Number && row[2].GetDecimal() > 0)
                        mdPrices[secid] = row[2].GetDecimal();
                }

                foreach (var row in secData.EnumerateArray())
                {
                    var secid = row[0].GetString();
                    if (string.IsNullOrEmpty(secid)) continue;
                    if (mdPrices.TryGetValue(secid, out var price))
                        result[secid] = price;
                    else if (row[1].ValueKind == JsonValueKind.Number && row[1].GetDecimal() > 0)
                        result[secid] = row[1].GetDecimal();
                }
            }
            catch { }

            try
            {
                var url = $"{BaseUrl}/engines/stock/markets/bonds/securities.json?iss.meta=off&iss.only=securities,marketdata&securities.columns=SECID,PREVPRICE&marketdata.columns=SECID,LAST,MARKETPRICE";
                var json = await _http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                var secData = doc.RootElement.GetProperty("securities").GetProperty("data");
                var mdData = doc.RootElement.GetProperty("marketdata").GetProperty("data");

                var mdPrices = new Dictionary<string, decimal>();
                foreach (var row in mdData.EnumerateArray())
                {
                    var secid = row[0].GetString();
                    if (string.IsNullOrEmpty(secid)) continue;
                    if (row[1].ValueKind == JsonValueKind.Number && row[1].GetDecimal() > 0)
                        mdPrices[secid] = row[1].GetDecimal();
                    else if (row[2].ValueKind == JsonValueKind.Number && row[2].GetDecimal() > 0)
                        mdPrices[secid] = row[2].GetDecimal();
                }

                foreach (var row in secData.EnumerateArray())
                {
                    var secid = row[0].GetString();
                    if (string.IsNullOrEmpty(secid)) continue;
                    if (mdPrices.TryGetValue(secid, out var price))
                        result[secid] = price;
                    else if (row[1].ValueKind == JsonValueKind.Number && row[1].GetDecimal() > 0)
                        result[secid] = row[1].GetDecimal();
                }
            }
            catch { }

            return result;
        }

        public async Task<List<PaymentForecast>> LoadDividendsAsync(IEnumerable<IAsset> assets, DateTime from, DateTime to)
        {
            var result = new List<PaymentForecast>();
            foreach (var asset in assets)
            {
                if (asset.Type != AssetType.Stock) continue;
                try
                {
                    var url = $"{BaseUrl}/securities/{asset.Ticker}/dividends.json?iss.meta=off";
                    var json = await _http.GetStringAsync(url);
                    using var doc = JsonDocument.Parse(json);
                    var dividends = doc.RootElement.GetProperty("dividends");
                    var columns = dividends.GetProperty("columns");
                    var data = dividends.GetProperty("data");
                    int dateIdx = -1, valueIdx = -1;
                    for (int i = 0; i < columns.GetArrayLength(); i++)
                    {
                        var col = columns[i].GetString();
                        if (col == "registryclosedate") dateIdx = i;
                        if (col == "value") valueIdx = i;
                    }
                    if (dateIdx < 0 || valueIdx < 0) continue;
                    foreach (var row in data.EnumerateArray())
                    {
                        var dateStr = row[dateIdx].GetString();
                        var value = row[valueIdx].GetDecimal();
                        if (DateTime.TryParse(dateStr, out var date) && date >= from && date <= to)
                        {
                            result.Add(new PaymentForecast
                            {
                                Name = asset.Name,
                                Type = asset.Type,
                                Amount = value * asset.Quantity,
                                Date = date
                            });
                        }
                    }
                }
                catch { }
            }
            return result;
        }

        public async Task<List<PaymentForecast>> LoadCouponsAsync(IEnumerable<IAsset> assets, DateTime from, DateTime to)
        {
            var result = new List<PaymentForecast>();
            foreach (var asset in assets)
            {
                if (asset.Type != AssetType.Bond) continue;
                try
                {
                    var url = $"{BaseUrl}/securities/{asset.Ticker}/bondization.json?iss.meta=off";
                    var json = await _http.GetStringAsync(url);
                    using var doc = JsonDocument.Parse(json);
                    var coupons = doc.RootElement.GetProperty("coupons");
                    var columns = coupons.GetProperty("columns");
                    var data = coupons.GetProperty("data");
                    int dateIdx = -1, valueIdx = -1;
                    for (int i = 0; i < columns.GetArrayLength(); i++)
                    {
                        var col = columns[i].GetString();
                        if (col == "coupondate") dateIdx = i;
                        if (col == "value") valueIdx = i;
                    }
                    if (dateIdx < 0 || valueIdx < 0) continue;
                    foreach (var row in data.EnumerateArray())
                    {
                        var dateStr = row[dateIdx].GetString();
                        var value = row[valueIdx].GetDecimal();
                        if (DateTime.TryParse(dateStr, out var date) && date >= from && date <= to)
                        {
                            result.Add(new PaymentForecast
                            {
                                Name = asset.Name,
                                Type = asset.Type,
                                Amount = value * asset.Quantity,
                                Date = date
                            });
                        }
                    }
                }
                catch { }
            }
            return result;
        }
    }
}