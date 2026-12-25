using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace WhatsAppChatNavigator.Gui;

public static class WhatsAppTextFormatter
{
    private static readonly Regex TokenRegex = new(
        @"(?<mono>```[\s\S]+?```)|(?<bold>\*[^*\n]+\*)|(?<italic>_[^_\n]+_)|(?<strike>~[^~\n]+~)",
        RegexOptions.Compiled);

    public static List<Inline> CreateInlines(string rawText)
    {
        var inlines = new List<Inline>();
        var position = 0;

        foreach (Match match in TokenRegex.Matches(rawText))
        {
            if (match.Index > position)
            {
                inlines.Add(new Run(rawText[position..match.Index]));
            }

            if (match.Groups["mono"].Success)
            {
                var inner = match.Groups["mono"].Value[3..^3];
                inlines.Add(new Run(inner) { FontFamily = new FontFamily("Consolas") });
            }
            else if (match.Groups["bold"].Success)
            {
                var inner = match.Groups["bold"].Value[1..^1];
                inlines.Add(new Run(inner) { FontWeight = FontWeights.Bold });
            }
            else if (match.Groups["italic"].Success)
            {
                var inner = match.Groups["italic"].Value[1..^1];
                inlines.Add(new Run(inner) { FontStyle = FontStyles.Italic });
            }
            else if (match.Groups["strike"].Success)
            {
                var inner = match.Groups["strike"].Value[1..^1];
                inlines.Add(new Run(inner) { TextDecorations = TextDecorations.Strikethrough });
            }

            position = match.Index + match.Length;
        }

        if (position < rawText.Length)
        {
            inlines.Add(new Run(rawText[position..]));
        }

        return inlines;
    }
}