using System.Windows;
using System.Windows.Controls;

namespace WhatsAppChatNavigator.Gui;

public sealed class FormattedTextBlock : TextBlock
{
    public static readonly DependencyProperty RawTextProperty =
        DependencyProperty.Register(
            nameof(RawText),
            typeof(string),
            typeof(FormattedTextBlock),
            new PropertyMetadata(string.Empty, OnRawTextChanged));

    public string RawText
    {
        get => (string)GetValue(RawTextProperty);
        set => SetValue(RawTextProperty, value);
    }

    public FormattedTextBlock()
    {
        TextWrapping = TextWrapping.Wrap;
    }

    private static void OnRawTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FormattedTextBlock block)
            return;

        block.Inlines.Clear();
        var text = e.NewValue as string ?? string.Empty;
        foreach (var inline in WhatsAppTextFormatter.CreateInlines(text))
            block.Inlines.Add(inline);
    }
}