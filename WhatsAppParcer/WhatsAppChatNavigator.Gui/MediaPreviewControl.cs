using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhatsAppChatNavigator.Core.Models;
using WpfAnimatedGif;

namespace WhatsAppChatNavigator.Gui;

public sealed class MediaPreviewControl : UserControl
{
    public MediaPreviewControl(Message message)
    {
        var firstAttachment = message.Attachments.FirstOrDefault();
        if (firstAttachment?.FullPath is null || !File.Exists(firstAttachment.FullPath))
        {
            Content = CreatePlaceholder("Файл вложения отсутствует");
            return;
        }

        var fullPath = firstAttachment.FullPath;

        switch (firstAttachment.Kind)
        {
            case AttachmentKind.Image:
            case AttachmentKind.Sticker:
                Content = CreateImagePreview(firstAttachment, fullPath);
                break;

            case AttachmentKind.Video:
            case AttachmentKind.Audio:
            case AttachmentKind.Voice:
                Content = CreateMediaPlayerPreview(firstAttachment, fullPath);
                break;

            default:
                Content = CreateDocumentPreview(firstAttachment);
                break;
        }
    }

    private static UIElement CreateImagePreview(Attachment attachment, string filePath)
    {
        try
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(filePath);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 320;

            if (extension == ".gif")
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;

            bitmap.EndInit();

            if (extension != ".gif")
                bitmap.Freeze();

            var image = new Image
            {
                MaxWidth = 320,
                MaxHeight = 400,
                Stretch = Stretch.Uniform
            };

            if (extension == ".gif")
            {
                ImageBehavior.SetAnimatedSource(image, bitmap);
            }
            else
            {
                image.Source = bitmap;
            }

            return image;
        }
        catch (Exception ex)
        {
            var isSticker = attachment.Kind == AttachmentKind.Sticker;
            return CreatePlaceholder(isSticker
                ? $"Стикер (webp) — не удалось открыть: {ex.Message}"
                : $"Не удалось открыть изображение: {ex.Message}");
        }
    }

    private static UIElement CreateMediaPlayerPreview(Attachment attachment, string fullPath)
    {
        var isVideo = attachment.Kind == AttachmentKind.Video;

        var mediaElement = new MediaElement
        {
            Source = new Uri(fullPath),
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Stop,
            Height = isVideo ? 240 : 60,
            Width = 300
        };

        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = attachment.FileName,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 0, 0, 6),
            TextWrapping = TextWrapping.Wrap
        });

        panel.Children.Add(mediaElement);

        var playButton = new Button
        {
            Content = "▶ Воспроизвести",
            Margin = new Thickness(0, 6, 0, 0),
            Padding = new Thickness(8, 4, 8, 4),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        var isPlaying = false;
        playButton.Click += (_, _) =>
        {
            try
            {
                if (isPlaying)
                {
                    mediaElement.Pause();
                    isPlaying = false;
                    playButton.Content = "▶ Воспроизвести";
                }
                else
                {
                    mediaElement.Play();
                    isPlaying = true;
                    playButton.Content = "⏸ Пауза";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось воспроизвести:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        panel.Children.Add(playButton);
        return panel;
    }

    private static UIElement CreateDocumentPreview(Attachment attachment)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = "Документ:",
            Foreground = Brushes.White
        });
        panel.Children.Add(new TextBlock
        {
            Text = attachment.FileName,
            Foreground = Brushes.LightGray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0)
        });
        if (attachment.SizeBytes is not null)
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"Размер: {attachment.SizeBytes:N0} байт",
                Foreground = Brushes.LightGray,
                Margin = new Thickness(0, 4, 0, 0)
            });
        }
        return panel;
    }

    private static TextBlock CreatePlaceholder(string text)
    {
        return new TextBlock
        {
            Text = text,
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap
        };
    }
}