using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using AniketTools.Models;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using Drawing = System.Drawing;
using DrawingImaging = System.Drawing.Imaging;
using Forms = System.Windows.Forms;

namespace AniketTools.Services;

public static class OcrAndCaptureService
{
    public static (Drawing.Bitmap Bitmap, Drawing.Rectangle Bounds) CaptureVirtualScreen()
    {
        var bounds = Forms.SystemInformation.VirtualScreen;
        var bmp = new Drawing.Bitmap(bounds.Width, bounds.Height, DrawingImaging.PixelFormat.Format32bppArgb);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, Drawing.CopyPixelOperation.SourceCopy);
        }
        return (bmp, bounds);
    }

    public static BitmapImage ToBitmapImage(Drawing.Bitmap bitmap)
    {
        using var ms = new MemoryStream();
        bitmap.Save(ms, DrawingImaging.ImageFormat.Png);
        ms.Position = 0;

        var img = new BitmapImage();
        img.BeginInit();
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.StreamSource = ms;
        img.EndInit();
        img.Freeze();
        return img;
    }

    public static async Task<string> ExtractTextFromBitmapAsync(Drawing.Bitmap bitmap)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                     ?? OcrEngine.TryCreateFromLanguage(new global::Windows.Globalization.Language("en-US"));

        if (engine == null)
            return "[Error: Windows OCR language pack not installed on this system.]";

        using var ms = new MemoryStream();
        bitmap.Save(ms, DrawingImaging.ImageFormat.Png);
        ms.Position = 0;

        using var ras = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(ras.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(ms.ToArray());
            await writer.StoreAsync();
        }
        ras.Seek(0);

        var decoder = await global::Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(ras);
        using var softBmp = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        var result = await engine.RecognizeAsync(softBmp);

        if (result == null || result.Lines.Count == 0)
            return "";

        return string.Join(Environment.NewLine, result.Lines.Select(l => l.Text));
    }

    public static PickedColorInfo FormatColorInfo(Drawing.Color c)
    {
        string hex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        string rgb = $"rgb({c.R}, {c.G}, {c.B})";

        double r = c.R / 255.0;
        double g = c.G / 255.0;
        double b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double l = (max + min) / 2.0;
        double h = 0, s = 0;

        if (Math.Abs(max - min) > 0.0001)
        {
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (Math.Abs(max - r) < 0.0001) h = (g - b) / d + (g < b ? 6 : 0);
            else if (Math.Abs(max - g) < 0.0001) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;
            h *= 60;
        }

        string hsl = $"hsl({Math.Round(h)}, {Math.Round(s * 100)}%, {Math.Round(l * 100)}%)";

        return new PickedColorInfo
        {
            Hex = hex,
            Rgb = rgb,
            Hsl = hsl,
            PickedAt = DateTime.Now
        };
    }
}
