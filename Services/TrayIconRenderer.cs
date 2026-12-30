using System.Runtime.InteropServices;
using AniketTools.Models;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using DrawingText = System.Drawing.Text;

namespace AniketTools.Services;

public static class TrayIconRenderer
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Drawing.Icon CreateTemperatureIcon(double? tempC, TemperatureUnit unit, bool showTemp)
    {
        using var bmp = new Drawing.Bitmap(32, 32);
        using var g = Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = DrawingText.TextRenderingHint.AntiAliasGridFit;
        g.Clear(Drawing.Color.Transparent);

        Drawing.Color bg = tempC switch
        {
            null => Drawing.Color.FromArgb(255, 14, 165, 233),
            < 5 => Drawing.Color.FromArgb(255, 59, 130, 246),
            < 18 => Drawing.Color.FromArgb(255, 14, 165, 233),
            < 28 => Drawing.Color.FromArgb(255, 16, 185, 129),
            < 35 => Drawing.Color.FromArgb(255, 245, 158, 11),
            _ => Drawing.Color.FromArgb(255, 239, 68, 68)
        };

        using var bgBrush = new Drawing.SolidBrush(bg);
        using var path = RoundedRect(new Drawing.Rectangle(1, 1, 30, 30), 8);
        g.FillPath(bgBrush, path);

        string label = showTemp && tempC.HasValue
            ? $"{WmoWeatherHelper.FormatTempShort(tempC.Value, unit)}°"
            : "AT";

        float fontSize = label.Length >= 4 ? 10.5f : label.Length == 3 ? 12.5f : 14f;
        using var font = new Drawing.Font("Segoe UI", fontSize, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
        using var sf = new Drawing.StringFormat
        {
            Alignment = Drawing.StringAlignment.Center,
            LineAlignment = Drawing.StringAlignment.Center
        };
        g.DrawString(label, font, Drawing.Brushes.White, new Drawing.RectangleF(0, 1, 32, 31), sf);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tempIcon = Drawing.Icon.FromHandle(hIcon);
            return (Drawing.Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static Drawing2D.GraphicsPath RoundedRect(Drawing.Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new Drawing2D.GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
