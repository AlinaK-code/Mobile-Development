using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace FinanceCore
{
    public class ExcelReportImporter
    {
        public List<Transaction> Transactions { get; } = new List<Transaction>();

        public void Import(string filePath)
        {
            Transactions.Clear();

            using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(fileStream);
            var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals("broker_rep", StringComparison.OrdinalIgnoreCase))
                        ?? workbook.Worksheets.First();

            var rows = sheet.RowsUsed().ToList();
            int headerRowIndex = -1;
            var columnMap = new Dictionary<string, int>();

            for (int i = 0; i < rows.Count; i++)
            {
                var texts = rows[i].CellsUsed().Select(c => c.GetString().Trim()).ToList();
                if (texts.Any(t => t.Contains("Номер сделки")) &&
                    texts.Any(t => t.Contains("Дата заключения")) &&
                    texts.Any(t => t.Contains("Код актива")))
                {
                    headerRowIndex = i;
                    for (int j = 0; j < rows[i].CellsUsed().Count(); j++)
                    {
                        var header = rows[i].Cell(j + 1).GetString().Trim();
                        if (!string.IsNullOrEmpty(header))
                            columnMap[header] = j + 1;
                    }
                    break;
                }
            }

            if (headerRowIndex == -1)
                throw new InvalidOperationException("Не найдена таблица сделок в отчёте.");

            for (int i = headerRowIndex + 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var code = GetCell(row, columnMap, "Код актива");
                var dateStr = GetCell(row, columnMap, "Дата заключения");
                var typeStr = GetCell(row, columnMap, "Вид сделки");

                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(dateStr))
                    continue;

                if (typeStr != "Покупка" && typeStr != "Продажа")
                    continue;

                if (!TryParseDate(dateStr, out var date))
                    continue;

                var priceStr = GetCell(row, columnMap, "Цена за единицу");
                var qtyStr = GetCell(row, columnMap, "Количество");
                var currencyStr = GetCell(row, columnMap, "Валюта цены");
                var nameStr = GetCell(row, columnMap, "Наименование");
                var commissionStr = GetCell(row, columnMap, "Комиссия брокера");
                var tradeNumberStr = GetCell(row, columnMap, "Номер сделки");

                if (!TryParseDecimal(priceStr, out var price) || !TryParseDecimal(qtyStr, out var qty))
                    continue;

                TryParseDecimal(commissionStr, out var commission);

                Transactions.Add(new Transaction
                {
                    TradeNumber = tradeNumberStr,
                    TradeDate = date,
                    OperationType = typeStr == "Покупка" ? OperationType.Buy : OperationType.Sell,
                    AssetName = nameStr,
                    Ticker = code.Replace("@", "").ToUpper(),
                    Price = price,
                    Currency = ParseCurrency(currencyStr),
                    Quantity = qty,
                    TotalAmount = price * qty,
                    Commission = commission
                });
            }

            ImportDividends(sheet);
        }

        private void ImportDividends(IXLWorksheet sheet)
        {
            var rows = sheet.RowsUsed().ToList();
            int headerRowIndex = -1;
            int operationCol = 0;
            int dateCol = 0;
            int amountCol = 0;
            int commentCol = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                var texts = rows[i].CellsUsed().Select(c => c.GetString().Trim()).ToList();
                if (texts.Any(t => t.Contains("Операция")) && texts.Any(t => t.Contains("Сумма зачисления")))
                {
                    headerRowIndex = i;
                    for (int j = 0; j < rows[i].CellsUsed().Count(); j++)
                    {
                        var header = rows[i].Cell(j + 1).GetString().Trim();
                        if (header.Contains("Операция")) operationCol = j + 1;
                        if (header == "Дата") dateCol = j + 1;
                        if (header.Contains("Сумма зачисления")) amountCol = j + 1;
                        if (header.Contains("Примечание")) commentCol = j + 1;
                    }
                    break;
                }
            }

            if (headerRowIndex == -1 || operationCol == 0 || dateCol == 0 || amountCol == 0)
                return;

            for (int i = headerRowIndex + 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var operation = row.Cell(operationCol).GetString().Trim();
                if (string.IsNullOrWhiteSpace(operation)) continue;

                var comment = commentCol > 0 ? row.Cell(commentCol).GetString().Trim() : string.Empty;

                OperationType? opType = null;
                if (operation.Contains("Выплата доходов", StringComparison.OrdinalIgnoreCase) ||
                    comment.Contains("Выплата дивидендов", StringComparison.OrdinalIgnoreCase))
                    opType = OperationType.Dividend;
                else if (operation.Contains("Купон", StringComparison.OrdinalIgnoreCase) ||
                         comment.Contains("Купон", StringComparison.OrdinalIgnoreCase))
                    opType = OperationType.Coupon;

                if (opType == null) continue;

                var dateStr = row.Cell(dateCol).GetString().Trim();
                var amountStr = row.Cell(amountCol).GetString().Trim();

                if (!TryParseDate(dateStr, out var date) || !TryParseDecimal(amountStr, out var amount))
                    continue;

                string ticker = string.Empty;
                var isinIndex = comment.IndexOf("ISIN:", StringComparison.OrdinalIgnoreCase);
                if (isinIndex >= 0)
                {
                    var after = comment.Substring(isinIndex + 5).Trim();
                    var end = after.IndexOfAny(new[] { ',', ' ', '\n' });
                    ticker = end > 0 ? after.Substring(0, end).Trim() : after.Trim();
                }

                Transactions.Add(new Transaction
                {
                    TradeNumber = string.Empty,
                    TradeDate = date,
                    OperationType = opType.Value,
                    AssetName = comment,
                    Ticker = ticker,
                    Price = 0,
                    Currency = Currency.RUB,
                    Quantity = 0,
                    TotalAmount = amount,
                    Commission = 0
                });
            }
        }

        private string GetCell(IXLRow row, Dictionary<string, int> map, string columnName)
        {
            foreach (var kvp in map)
            {
                if (kvp.Key.Contains(columnName))
                    return row.Cell(kvp.Value).GetString().Trim();
            }
            return string.Empty;
        }

        private bool TryParseDate(string s, out DateTime date)
        {
            date = DateTime.MinValue;
            return DateTime.TryParseExact(s, new[] { "dd.MM.yyyy", "d.M.yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                   || DateTime.TryParse(s, out date);
        }

        private bool TryParseDecimal(string s, out decimal value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Replace(" ", "").Replace(",", ".");
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private Currency ParseCurrency(string s)
        {
            return s.Trim().ToUpper() switch
            {
                "USD" => Currency.USD,
                "EUR" => Currency.EUR,
                _ => Currency.RUB
            };
        }
    }
}