using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WhatsAppChatNavigator.Core.Models;

namespace WhatsAppChatNavigator.Gui;

public sealed class PollControl : UserControl
{
    public static readonly DependencyProperty PollProperty =
        DependencyProperty.Register(
            nameof(Poll),
            typeof(Poll),
            typeof(PollControl),
            new PropertyMetadata(null, OnPollChanged));

    public Poll? Poll
    {
        get => (Poll?)GetValue(PollProperty);
        set => SetValue(PollProperty, value);
    }

    private static void OnPollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PollControl control)
            control.Rebuild();
    }

    private void Rebuild()
    {
        Content = null;

        var poll = Poll;
        if (poll is null)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        Visibility = Visibility.Visible;

        var maxVotes = poll.Options.Count > 0 ? poll.Options.Max(o => o.VoteCount) : 0;
        var maxValue = Math.Max(maxVotes, 1);

        var root = new StackPanel
        {
            Margin = new Thickness(0, 4, 0, 4)
        };

        root.Children.Add(new TextBlock
        {
            Text = poll.Question,
            FontWeight = FontWeights.SemiBold,
            FontSize = 14,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });

        foreach (var option in poll.Options)
        {
            root.Children.Add(CreateOptionRow(option, maxValue));
        }

        root.Children.Add(new TextBlock
        {
            Text = $"Всего голосов: {poll.TotalVotes}",
            FontSize = 11,
            Foreground = Brushes.LightGray,
            Margin = new Thickness(0, 4, 0, 0)
        });

        Content = root;
    }

    private static FrameworkElement CreateOptionRow(PollOption option, int maxVotes)
    {
        var ratio = maxVotes > 0 ? (double)option.VoteCount / maxVotes : 0;

        var bar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(90, 37, 211, 102)),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = 0
        };

        var optionText = new TextBlock
        {
            Text = option.Text,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 6, 12, 6),
            TextWrapping = TextWrapping.Wrap
        };

        var voteText = new TextBlock
        {
            Text = option.VoteCount.ToString(),
            Foreground = Brushes.LightGray,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(12, 6, 12, 6)
        };

        var overlay = new Grid();
        overlay.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        overlay.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        Grid.SetColumn(optionText, 0);
        Grid.SetColumn(voteText, 1);
        overlay.Children.Add(optionText);
        overlay.Children.Add(voteText);

        var container = new Grid
        {
            Margin = new Thickness(0, 0, 0, 4),
            MinHeight = 32,
            Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        container.Children.Add(bar);
        container.Children.Add(overlay);

        container.SizeChanged += (_, args) =>
        {
            if (args.NewSize.Width <= 0)
                return;

            bar.Width = option.VoteCount > 0
                ? Math.Max(8, args.NewSize.Width * ratio)
                : 0;
        };

        return container;
    }
}