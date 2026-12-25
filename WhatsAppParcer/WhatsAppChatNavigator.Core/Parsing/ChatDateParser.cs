using System.Globalization;
using System.Text.RegularExpressions;

namespace WhatsAppChatNavigator.Core.Parsing;

public sealed class ChatDateParser
{
    private static readonly string[] SupportedFormats =
    [
        "dd.MM.yyyy, HH:mm:ss",
        "dd.MM.yyyy, HH:mm",
        "d.M.yyyy, H:mm:ss",
        "d.M.yyyy, H:mm",
        "dd/MM/yyyy, HH:mm:ss",
        "dd/MM/yyyy, HH:mm",
        "M/d/yy, h:mm tt",
        "M/d/yyyy, h:mm tt",
        "M/d/yy, HH:mm",
        "yyyy-MM-dd, HH:mm:ss",
        "yyyy-MM-dd, HH:mm"
    ];

    private readonly string selectedFormat;

    private ChatDateParser(string format)
    {
        selectedFormat = format;
    }

    public static ChatDateParser DetectFromLines(IEnumerable<string> lines)
    {
        foreach (var line in lines.Take(200))
        {
            var match = Regex.Match(line, @"^\[([^\]]+)\]");
            if (!match.Success)
                continue;

            var rawDate = match.Groups[1].Value;
            foreach (var format in SupportedFormats)
            {
                if (DateTimeOffset.TryParseExact(
                        rawDate,
                        format,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeLocal,
                        out _))
                {
                    return new ChatDateParser(format);
                }
            }
        }

        return new ChatDateParser(SupportedFormats[0]);
    }

    public DateTimeOffset Parse(string rawDate)
    {
        if (DateTimeOffset.TryParseExact(
                rawDate,
                selectedFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var exactDate))
        {
            return exactDate;
        }

        return DateTimeOffset.TryParse(rawDate, out var fallbackDate)
            ? fallbackDate
            : DateTimeOffset.MinValue;
    }
}