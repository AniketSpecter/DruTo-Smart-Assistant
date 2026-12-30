using AniketTools.Models;
using NAudio.CoreAudioApi;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AniketTools.Services;

/// <summary>
/// Safe USB Direct-Mode RGB Reactive Engine (Screen Ambilight & Audio Pulse).
/// STRICT SAFETY RULE: Targets ONLY non-motherboard USB devices supporting 'Direct' mode
/// (e.g., ASUS TUF Gaming K3 & Logitech G502 HERO). NEVER spams ASRock motherboard SMBus/USB headers!
/// </summary>
public class RgbReactiveService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly RgbService _rgb;
    private readonly System.Timers.Timer _timer;
    private bool _running;
    private string _lastSentHex = "";

    public RgbReactiveService(SettingsService settings, RgbService rgb)
    {
        _settings = settings;
        _rgb = rgb;
        _timer = new System.Timers.Timer(160); // ~6 FPS smooth, low-CPU peripheral updates
        _timer.Elapsed += (_, _) => Tick();
    }

    public void ApplySettings()
    {
        bool shouldRun = _settings.Current.RgbReactiveMode != RgbReactiveMode.Off;
        if (shouldRun && !_running)
        {
            _running = true;
            _timer.Start();
        }
        else if (!shouldRun && _running)
        {
            _running = false;
            _timer.Stop();
        }
    }

    private void Tick()
    {
        if (!_running || !_rgb.IsConnected) return;
        var mode = _settings.Current.RgbReactiveMode;
        if (mode == RgbReactiveMode.Off) return;

        try
        {
            // Strictly filter to USB Direct-mode non-motherboard devices!
            var directDevices = _rgb.GetDevices()
                .Where(d => d.Category != RgbDeviceCategory.Motherboard &&
                            d.Modes.Any(m => m.Name.Equals("Direct", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (directDevices.Count == 0) return;

            string targetHex = mode == RgbReactiveMode.ScreenAmbilight
                ? SampleScreenAverageHex()
                : SampleAudioPeakHex();

            if (string.IsNullOrEmpty(targetHex) || targetHex == _lastSentHex) return;
            _lastSentHex = targetHex;

            foreach (var dev in directDevices)
            {
                _rgb.SetColor(dev.Id, null, targetHex, bypassCooldown: true);
            }
        }
        catch { }
    }

    private static string SampleScreenAverageHex()
    {
        var bounds = Forms.Screen.PrimaryScreen?.Bounds ?? new Drawing.Rectangle(0, 0, 1920, 1080);
        // Fast tiny 16x9 downsample of screen center
        using var bmp = new Drawing.Bitmap(16, 9);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(bounds.Left + bounds.Width / 4, bounds.Top + bounds.Height / 4, 0, 0, new Drawing.Size(16, 9), Drawing.CopyPixelOperation.SourceCopy);
        }

        long r = 0, gr = 0, b = 0;
        int count = 16 * 9;
        for (int y = 0; y < 9; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                var px = bmp.GetPixel(x, y);
                r += px.R; gr += px.G; b += px.B;
            }
        }
        byte avgR = (byte)Math.Clamp(r / count, 0, 255);
        byte avgG = (byte)Math.Clamp(gr / count, 0, 255);
        byte avgB = (byte)Math.Clamp(b / count, 0, 255);
        return $"#{avgR:X2}{avgG:X2}{avgB:X2}";
    }

    private string SampleAudioPeakHex()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            float peak = Math.Clamp(dev.AudioMeterInformation.MasterPeakValue, 0f, 1f);

            var baseColor = ThemeService.ParseColor(
                _settings.Current.UseThemeDefaultAccent
                    ? ThemeService.GetThemeDefaultAccent(_settings.Current.Theme)
                    : _settings.Current.AccentHex,
                System.Windows.Media.Color.FromRgb(0, 240, 255));

            double scale = 0.15 + peak * 0.85;
            byte r = (byte)Math.Clamp(baseColor.R * scale, 0, 255);
            byte g = (byte)Math.Clamp(baseColor.G * scale, 0, 255);
            byte b = (byte)Math.Clamp(baseColor.B * scale, 0, 255);
            return $"#{r:X2}{g:X2}{b:X2}";
        }
        catch { return "#00F0FF"; }
    }

    public void Dispose()
    {
        _running = false;
        _timer.Stop();
        _timer.Dispose();
    }
}
