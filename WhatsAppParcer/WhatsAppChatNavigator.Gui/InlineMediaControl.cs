using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhatsAppChatNavigator.Core.Models;
using WpfAnimatedGif;

namespace WhatsAppChatNavigator.Gui;

public sealed class InlineMediaControl : UserControl
{
    public static readonly DependencyProperty AttachmentProperty =
        DependencyProperty.Register(
            nameof(Attachment),
            typeof(Attachment),
            typeof(InlineMediaControl),
            new PropertyMetadata(null, OnAttachmentChanged));

    public Attachment? Attachment
    {
        get => (Attachment?)GetValue(AttachmentProperty);
        set => SetValue(AttachmentProperty, value);
    }

    private MediaElement? videoMediaElement;

    private static void OnAttachmentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InlineMediaControl control)
            control.Rebuild();
    }

    private void Rebuild()
    {
        if (videoMediaElement is not null)
        {
            videoMediaElement.Stop();
            videoMediaElement.Close();
            videoMediaElement = null;
        }

        Content = null;

        var attachment = Attachment;
        if (attachment is null)
            return;

        if (attachment.FullPath is null || !File.Exists(attachment.FullPath))
        {
            Content = CreateMissingPlaceholder(attachment);
            return;
        }

        switch (attachment.Kind)
        {
            case AttachmentKind.Image:
            case AttachmentKind.Sticker:
                Content = CreateImageOrStickerThumbnail(attachment);
                break;

            case AttachmentKind.Audio:
            case AttachmentKind.Voice:
                Content = CreateAudioPlayer(attachment);
                break;

            case AttachmentKind.Video:
                Content = CreateVideoPlayer(attachment);
                break;

            default:
                Content = CreateDocumentLink(attachment);
                break;
        }
    }

    private UIElement CreateImageOrStickerThumbnail(Attachment attachment)
    {
        var filePath = attachment.FullPath!;
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        var isSticker = attachment.Kind == AttachmentKind.Sticker;

        try
        {
            if (extension == ".webp")
            {
                var webpBitmap = WebPImageLoader.TryLoad(filePath, isSticker ? 160 : 320);
                if (webpBitmap is not null)
                    return CreateClickableImage(attachment, webpBitmap, isSticker ? 160 : 320);
            }

            if (extension == ".gif")
                return CreateAnimatedGifThumbnail(attachment, filePath);

            return CreateStaticImageThumbnail(attachment, filePath);
        }
        catch (Exception ex)
        {
            return new TextBlock
            {
                Text = $"Не удалось открыть {(isSticker ? "стикер" : "изображение")}: {ex.Message}",
                Foreground = Brushes.Gray,
                FontStyle = FontStyles.Italic,
                Margin = new Thickness(0, 6, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 320
            };
        }
    }

    private static UIElement CreateClickableImage(Attachment attachment, ImageSource source, int maxSize)
    {
        var image = new Image
        {
            Source = source,
            MaxWidth = maxSize,
            MaxHeight = maxSize,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 6, 0, 0),
            ToolTip = attachment.Kind == AttachmentKind.Sticker
                ? "Стикер — клик для открытия"
                : "Клик для открытия во внешнем просмотрщике"
        };

        image.MouseLeftButtonDown += (_, _) => OpenExternally(attachment.FullPath!);
        return image;
    }

    private static UIElement CreateAnimatedGifThumbnail(Attachment attachment, string filePath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(filePath);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        bitmap.DecodePixelWidth = 320;
        bitmap.EndInit();

        var image = new Image
        {
            MaxWidth = 320,
            MaxHeight = 320,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 6, 0, 0),
            ToolTip = "GIF — клик для открытия во внешнем просмотрщике"
        };

        ImageBehavior.SetAnimatedSource(image, bitmap);
        image.MouseLeftButtonDown += (_, _) => OpenExternally(filePath);
        return image;
    }

    private static UIElement CreateStaticImageThumbnail(Attachment attachment, string filePath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(filePath);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.DecodePixelWidth = 320;
        bitmap.EndInit();
        bitmap.Freeze();

        return CreateClickableImage(attachment, bitmap,
            attachment.Kind == AttachmentKind.Sticker ? 160 : 320);
    }

    private UIElement CreateVideoPlayer(Attachment attachment)
    {
        var filePath = attachment.FullPath!;

        var mediaElement = new MediaElement
        {
            Source = new Uri(filePath),
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Close,
            Height = 240,
            Width = 320,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        mediaElement.MediaEnded += (_, _) => mediaElement.Stop();
        videoMediaElement = mediaElement;

        var playButton = new Button
        {
            Content = "▶",
            Width = 32,
            Height = 32,
            Background = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Воспроизвести / пауза"
        };

        var openButton = new Button
        {
            Content = "Открыть внешне",
            Background = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(8, 4, 8, 4),
            Cursor = Cursors.Hand,
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        openButton.Click += (_, _) => OpenExternally(filePath);

        var isPlaying = false;
        playButton.Click += (_, _) =>
        {
            try
            {
                if (isPlaying)
                {
                    mediaElement.Pause();
                    isPlaying = false;
                    playButton.Content = "▶";
                }
                else
                {
                    mediaElement.Play();
                    isPlaying = true;
                    playButton.Content = "⏸";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось воспроизвести видео:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 4, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        controls.Children.Add(playButton);
        controls.Children.Add(openButton);

        var root = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        root.Children.Add(mediaElement);
        root.Children.Add(controls);
        return root;
    }

    private static UIElement CreateAudioPlayer(Attachment attachment)
    {
        var filePath = attachment.FullPath!;

        var playButton = new Button
        {
            Content = "▶",
            Width = 32,
            Height = 32,
            Background = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };

        var label = new TextBlock
        {
            Text = attachment.Kind == AttachmentKind.Voice
                ? $"Голосовое: {attachment.FileName}"
                : $"Аудио: {attachment.FileName}",
            Foreground = Brushes.LightGray,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var panel = new DockPanel
        {
            Margin = new Thickness(0, 6, 0, 0),
            LastChildFill = true
        };
        DockPanel.SetDock(playButton, Dock.Left);
        panel.Children.Add(playButton);
        panel.Children.Add(label);

        MediaPlayer? player = null;
        var isPlaying = false;

        playButton.Click += (_, _) =>
        {
            try
            {
                if (player is null)
                {
                    player = new MediaPlayer();
                    player.Open(new Uri(filePath));
                    player.MediaEnded += (_, _) =>
                    {
                        isPlaying = false;
                        playButton.Content = "▶";
                        player.Position = TimeSpan.Zero;
                    };
                }

                if (isPlaying)
                {
                    player.Pause();
                    isPlaying = false;
                    playButton.Content = "▶";
                }
                else
                {
                    player.Play();
                    isPlaying = true;
                    playButton.Content = "⏸";
                }
            }
            catch (Exception exception)
            {
                MessageBox.Show($"Не удалось воспроизвести аудио:\n{exception.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        return panel;
    }

    private static UIElement CreateDocumentLink(Attachment attachment)
    {
        var button = new Button
        {
            Content = $"📎 {attachment.FileName}",
            Background = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = Cursors.Hand
        };

        button.Click += (_, _) => OpenExternally(attachment.FullPath!);
        return button;
    }

    private static UIElement CreateMissingPlaceholder(Attachment attachment)
    {
        return new TextBlock
        {
            Text = $"{attachment.FileName} — файл отсутствует",
            Foreground = Brushes.Gray,
            FontStyle = FontStyles.Italic,
            Margin = new Thickness(0, 6, 0, 0)
        };
    }

    private static void OpenExternally(string filePath)
    {
        try
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
        catch
        {
            // ignore
        }
    }
}