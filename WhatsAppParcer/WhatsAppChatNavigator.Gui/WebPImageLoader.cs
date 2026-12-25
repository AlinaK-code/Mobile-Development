using System.IO;
using System.Windows.Media.Imaging;
using SkiaSharp;

namespace WhatsAppChatNavigator.Gui;

public static class WebPImageLoader
{
    public static BitmapSource? TryLoad(string filePath, int maxWidth)
    {
        try
        {
            using var stream = File.OpenRead(filePath);
            using var skBitmap = SKBitmap.Decode(stream);
            if (skBitmap is null)
                return null;

            using var image = SKImage.FromBitmap(skBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 90);
            if (data is null)
                return null;

            using var memory = new MemoryStream(data.ToArray());
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = memory;
            bitmap.DecodePixelWidth = maxWidth;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}