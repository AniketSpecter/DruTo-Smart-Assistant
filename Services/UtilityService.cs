using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Media.Imaging;
using QRCoder;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using DrawingImaging = System.Drawing.Imaging;

namespace AniketTools.Services;

public class UtilityService
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };

    // Built-in offline fallback rates (base = USD)
    private Dictionary<string, double> _usdRates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = 1.0,
        ["INR"] = 84.50,
        ["EUR"] = 0.92,
        ["GBP"] = 0.79,
        ["JPY"] = 153.0,
        ["AUD"] = 1.53,
        ["CAD"] = 1.39,
        ["AED"] = 3.67,
        ["SGD"] = 1.34,
        ["CNY"] = 7.24,
        ["CHF"] = 0.88
    };

    public bool RatesFetchedLive { get; private set; }

    public IReadOnlyList<string> Currencies => _usdRates.Keys.OrderBy(k => k).ToList();

    public async Task<bool> RefreshExchangeRatesAsync()
    {
        try
        {
            var json = await _http.GetStringAsync("https://open.er-api.com/v6/latest/USD");
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("rates", out var ratesEl))
            {
                var updated = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var key in _usdRates.Keys)
                {
                    if (ratesEl.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.Number)
                        updated[key] = val.GetDouble();
                    else
                        updated[key] = _usdRates[key];
                }
                _usdRates = updated;
                RatesFetchedLive = true;
                return true;
            }
        }
        catch { /* offline fallback stays active */ }
        return false;
    }

    public double ConvertCurrency(double amount, string from, string to)
    {
        if (!_usdRates.TryGetValue(from, out double rFrom) || !_usdRates.TryGetValue(to, out double rTo) || rFrom == 0)
            return amount;
        return amount / rFrom * rTo;
    }

    public static Dictionary<string, Dictionary<string, double>> UnitCategories { get; } = new()
    {
        ["Length"] = new()
        {
            ["Meter (m)"] = 1.0,
            ["Kilometer (km)"] = 1000.0,
            ["Centimeter (cm)"] = 0.01,
            ["Millimeter (mm)"] = 0.001,
            ["Mile (mi)"] = 1609.344,
            ["Foot (ft)"] = 0.3048,
            ["Inch (in)"] = 0.0254
        },
        ["Weight"] = new()
        {
            ["Kilogram (kg)"] = 1.0,
            ["Gram (g)"] = 0.001,
            ["Milligram (mg)"] = 0.000001,
            ["Pound (lb)"] = 0.45359237,
            ["Ounce (oz)"] = 0.0283495231,
            ["Metric Ton (t)"] = 1000.0
        },
        ["Data Size"] = new()
        {
            ["Byte (B)"] = 1.0,
            ["Kilobyte (KB)"] = 1024.0,
            ["Megabyte (MB)"] = 1024.0 * 1024.0,
            ["Gigabyte (GB)"] = 1024.0 * 1024.0 * 1024.0,
            ["Terabyte (TB)"] = 1024.0 * 1024.0 * 1024.0 * 1024.0
        },
        ["Speed"] = new()
        {
            ["km/h"] = 1.0,
            ["m/s"] = 3.6,
            ["mph"] = 1.609344,
            ["Knot"] = 1.852
        },
        ["Temperature"] = new()
        {
            ["Celsius (°C)"] = 0,
            ["Fahrenheit (°F)"] = 1,
            ["Kelvin (K)"] = 2
        }
    };

    public static double ConvertUnit(string category, double value, string fromUnit, string toUnit)
    {
        if (category == "Temperature")
        {
            double c = fromUnit switch
            {
                "Fahrenheit (°F)" => (value - 32.0) * 5.0 / 9.0,
                "Kelvin (K)" => value - 273.15,
                _ => value
            };
            return toUnit switch
            {
                "Fahrenheit (°F)" => c * 9.0 / 5.0 + 32.0,
                "Kelvin (K)" => c + 273.15,
                _ => c
            };
        }

        if (!UnitCategories.TryGetValue(category, out var units)) return value;
        if (!units.TryGetValue(fromUnit, out double fFrom) || !units.TryGetValue(toUnit, out double fTo)) return value;
        return value * fFrom / fTo;
    }

    public static (BitmapImage Image, byte[] PngBytes) GenerateQrCode(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(string.IsNullOrEmpty(payload) ? "AniketTools" : payload, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        byte[] bytes = qr.GetGraphic(10);

        using var ms = new MemoryStream(bytes);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        return (bmp, bytes);
    }

    public static (string OutputPath, long OriginalBytes, long OutputBytes) ConvertAndCompressImage(
        string inputPath, string targetFormat, int jpegQuality, int? maxDimension = null)
    {
        long origSize = new FileInfo(inputPath).Length;
        string dir = Path.GetDirectoryName(inputPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string baseName = Path.GetFileNameWithoutExtension(inputPath);
        string ext = targetFormat.ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => ".jpg",
            "bmp" => ".bmp",
            _ => ".png"
        };

        string outputPath = Path.Combine(dir, $"{baseName}_aniket{ext}");
        int counter = 1;
        while (File.Exists(outputPath))
        {
            outputPath = Path.Combine(dir, $"{baseName}_aniket_{counter++}{ext}");
        }

        using var src = new Drawing.Bitmap(inputPath);
        Drawing.Bitmap working = src;
        bool createdResized = false;

        if (maxDimension.HasValue && maxDimension.Value > 0 && (src.Width > maxDimension.Value || src.Height > maxDimension.Value))
        {
            double ratio = Math.Min((double)maxDimension.Value / src.Width, (double)maxDimension.Value / src.Height);
            int nw = Math.Max(1, (int)Math.Round(src.Width * ratio));
            int nh = Math.Max(1, (int)Math.Round(src.Height * ratio));
            working = new Drawing.Bitmap(nw, nh);
            using var g = Drawing.Graphics.FromImage(working);
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = Drawing2D.SmoothingMode.HighQuality;
            g.DrawImage(src, 0, 0, nw, nh);
            createdResized = true;
        }

        try
        {
            if (ext == ".jpg")
            {
                var codec = DrawingImaging.ImageCodecInfo.GetImageEncoders()
                    .First(c => c.FormatID == DrawingImaging.ImageFormat.Jpeg.Guid);
                using var ep = new DrawingImaging.EncoderParameters(1);
                ep.Param[0] = new DrawingImaging.EncoderParameter(DrawingImaging.Encoder.Quality, Math.Clamp(jpegQuality, 10, 100));
                working.Save(outputPath, codec, ep);
            }
            else if (ext == ".bmp")
            {
                working.Save(outputPath, DrawingImaging.ImageFormat.Bmp);
            }
            else
            {
                working.Save(outputPath, DrawingImaging.ImageFormat.Png);
            }
        }
        finally
        {
            if (createdResized) working.Dispose();
        }

        long outSize = new FileInfo(outputPath).Length;
        return (outputPath, origSize, outSize);
    }
}
