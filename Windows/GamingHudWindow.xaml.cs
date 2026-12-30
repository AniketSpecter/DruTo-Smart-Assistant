using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Windows;

public partial class GamingHudWindow : Window
{
    private readonly SettingsService _settings;
    private readonly FpsMonitorService _fpsService;
    private readonly DispatcherTimer _topmostTimer;

    public GamingHudWindow(SettingsService settings, FpsMonitorService fpsService)
    {
        _settings = settings;
        _fpsService = fpsService;
        InitializeComponent();

        Loaded += (_, _) =>
        {
            Win32Helper.HideFromAltTab(this);
            ApplyLayoutAndStyle();
            PositionFromSettings();
        };

        SizeChanged += (_, _) =>
        {
            if (_settings.Current.GamingHudCorner != GamingHudCorner.FreeDrag)
                PositionFromSettings();
        };

        MouseLeftButtonDown += (_, e) =>
        {
            if (!_settings.Current.LockGamingHud && e.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    _settings.Current.GamingHudCorner = GamingHudCorner.FreeDrag;
                    _settings.Current.GamingHudLeft = Left;
                    _settings.Current.GamingHudTop = Top;
                    _settings.Save();
                }
                catch { }
            }
        };

        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _topmostTimer.Tick += (_, _) =>
        {
            if (IsVisible) Win32Helper.EnsureTopmostNoActivate(this);
        };
        _topmostTimer.Start();
    }

    public void ApplyLayoutAndStyle()
    {
        var s = _settings.Current;

        Win32Helper.SetClickThrough(this, s.LockGamingHud);
        DragHintText.Visibility = s.LockGamingHud ? Visibility.Collapsed : Visibility.Visible;
        Cursor = s.LockGamingHud ? Cursors.Arrow : Cursors.SizeAll;

        byte alpha = (byte)Math.Clamp(s.GamingHudOpacity * 255, 110, 250);
        var tint = ThemeService.GetAcrylicTintColor(s.Theme);
        HudShell.Background = new SolidColorBrush(Color.FromArgb(alpha, tint.R, tint.G, tint.B));
        HudRootGrid.LayoutTransform = new ScaleTransform(Math.Clamp(s.GamingHudScale, 0.8, 1.4), Math.Clamp(s.GamingHudScale, 0.8, 1.4));

        bool isMicro = s.GamingHudLayout == GamingHudLayout.MicroBar;
        bool isPro = s.GamingHudLayout == GamingHudLayout.ProHud;

        MicroBarPanel.Visibility = isMicro ? Visibility.Visible : Visibility.Collapsed;
        ProHudPanel.Visibility = isMicro ? Visibility.Collapsed : Visibility.Visible;
        HudShell.CornerRadius = new CornerRadius(isMicro ? 18 : 14);

        // Micro toggles
        MicroFpsGroup.Visibility = s.HudShowFps ? Visibility.Visible : Visibility.Collapsed;
        MicroGpuGroup.Visibility = s.HudShowGpu ? Visibility.Visible : Visibility.Collapsed;
        MicroCpuGroup.Visibility = s.HudShowCpu ? Visibility.Visible : Visibility.Collapsed;
        MicroRamGroup.Visibility = s.HudShowRam ? Visibility.Visible : Visibility.Collapsed;
        MicroPingGroup.Visibility = s.HudShowNetworkPing ? Visibility.Visible : Visibility.Collapsed;

        // Pro / Compact toggles
        ProFpsRow.Visibility = s.HudShowFps ? Visibility.Visible : Visibility.Collapsed;
        ProGraphBorder.Visibility = (isPro && s.HudShowFps && s.HudShowFrametimeGraph) ? Visibility.Visible : Visibility.Collapsed;
        ProGpuBlock.Visibility = s.HudShowGpu ? Visibility.Visible : Visibility.Collapsed;
        ProGpuExtraRow.Visibility = (isPro && (s.HudShowVram || s.HudShowGpuPowerFan)) ? Visibility.Visible : Visibility.Collapsed;
        ProVramText.Visibility = s.HudShowVram ? Visibility.Visible : Visibility.Collapsed;
        ProGpuPowerFanText.Visibility = s.HudShowGpuPowerFan ? Visibility.Visible : Visibility.Collapsed;
        ProCpuRow.Visibility = s.HudShowCpu ? Visibility.Visible : Visibility.Collapsed;
        ProRamRow.Visibility = s.HudShowRam ? Visibility.Visible : Visibility.Collapsed;
        ProNetRow.Visibility = s.HudShowNetworkPing ? Visibility.Visible : Visibility.Collapsed;
        HudSessionTimerText.Visibility = s.HudShowSessionTimer ? Visibility.Visible : Visibility.Collapsed;

        PositionFromSettings();
    }

    public void PositionFromSettings()
    {
        var s = _settings.Current;
        var screenW = SystemParameters.PrimaryScreenWidth;
        var screenH = SystemParameters.PrimaryScreenHeight;
        double w = ActualWidth > 20 ? ActualWidth : 250;
        double h = ActualHeight > 20 ? ActualHeight : 140;

        switch (s.GamingHudCorner)
        {
            case GamingHudCorner.TopLeft:
                Left = 16; Top = 16; break;
            case GamingHudCorner.TopRight:
                Left = Math.Max(16, screenW - w - 16); Top = 16; break;
            case GamingHudCorner.BottomLeft:
                Left = 16; Top = Math.Max(16, screenH - h - 62); break;
            case GamingHudCorner.BottomRight:
                Left = Math.Max(16, screenW - w - 16); Top = Math.Max(16, screenH - h - 62); break;
            default:
                Left = Math.Clamp(s.GamingHudLeft, 0, Math.Max(0, screenW - w));
                Top = Math.Clamp(s.GamingHudTop, 0, Math.Max(0, screenH - h));
                break;
        }
    }

    public void UpdateTelemetry(GamingTelemetrySnapshot t)
    {
        Dispatcher.Invoke(() =>
        {
            var s = _settings.Current;

            string fpsStr = t.IsEtwFpsActive
                ? (t.CurrentFps > 0 ? $"{t.CurrentFps:0}" : "IDLE")
                : "ADM";

            // Micro bar
            MicroFpsText.Text = fpsStr;
            MicroGpuText.Text = $"{(t.GpuTempC.HasValue ? $"{t.GpuTempC:0}°C" : "--°C")}  {t.GpuLoadPercent:0}%";
            MicroGpuText.Foreground = GetTempBrush(t.GpuTempC, s.GpuThermalAlertC);
            MicroCpuText.Text = $"{(t.CpuTempC.HasValue ? $"{t.CpuTempC:0}°C" : "--°C")}  {t.CpuLoadPercent:0}%";
            MicroCpuText.Foreground = GetTempBrush(t.CpuTempC, s.CpuThermalAlertC);
            MicroRamText.Text = $"{t.RamUsedGb:0.0}G";
            MicroPingText.Text = t.PingMs.HasValue ? $"{t.PingMs} ms" : "-- ms";

            // Pro / Compact HUD
            HudGameTitle.Text = string.IsNullOrWhiteSpace(t.ActiveGameName) ? "GAMING MODE" : t.ActiveGameName.ToUpperInvariant();
            HudSessionTimerText.Text = t.SessionDuration.TotalHours >= 1
                ? $"{(int)t.SessionDuration.TotalHours:00}:{t.SessionDuration.Minutes:00}:{t.SessionDuration.Seconds:00}"
                : $"{t.SessionDuration.Minutes:00}:{t.SessionDuration.Seconds:00}";

            ProFpsValue.Text = fpsStr;
            ProLow1Text.Text = t.IsEtwFpsActive
                ? (t.OnePercentLowFps > 0 ? $"1% LOW: {t.OnePercentLowFps:0}" : "1% LOW: --")
                : "RUN AS ADMIN FOR FPS";
            ProFtText.Text = t.FrameTimeMs > 0 ? $"FT: {t.FrameTimeMs:0.0} ms" : "FT: -- ms";

            ProGpuTempText.Text = t.GpuTempC.HasValue ? $"{t.GpuTempC:0}°C" : "--°C";
            ProGpuTempText.Foreground = GetTempBrush(t.GpuTempC, s.GpuThermalAlertC);
            ProGpuLoadText.Text = $"{t.GpuLoadPercent:0}%";
            ProGpuClockText.Text = t.GpuCoreClockMhz > 0 ? $"{t.GpuCoreClockMhz} MHz" : "";
            ProVramText.Text = t.GpuVramTotalGb > 0 ? $"VRAM {t.GpuVramUsedGb:0.1}/{t.GpuVramTotalGb:0} GB" : "VRAM --";
            ProGpuPowerFanText.Text = (t.GpuPowerWatts.HasValue || t.GpuFanPercent.HasValue)
                ? $"{t.GpuPowerWatts:0}W • Fan {t.GpuFanPercent}%"
                : "";

            ProCpuTempText.Text = t.CpuTempC.HasValue ? $"{t.CpuTempC:0}°C" : "--°C";
            ProCpuTempText.Foreground = GetTempBrush(t.CpuTempC, s.CpuThermalAlertC);
            ProCpuLoadText.Text = $"{t.CpuLoadPercent:0}%";
            ProCpuClockText.Text = t.CpuClockMhz > 0 ? $"{t.CpuClockMhz} MHz" : "";

            ProRamText.Text = $"{t.RamUsedGb:0.1} / {t.RamTotalGb:0} GB ({t.RamPercent:0}%)";
            ProNetSpeedText.Text = $"↓{t.DownloadFormatted}";
            ProPingText.Text = t.PingMs.HasValue ? $"{t.PingMs} ms" : "-- ms";
            ProPingText.Foreground = t.PingMs switch
            {
                null => (Brush)FindResource("TextSecondaryBrush"),
                < 50 => (Brush)FindResource("SuccessBrush"),
                < 110 => (Brush)FindResource("WarningBrush"),
                _ => (Brush)FindResource("DangerBrush")
            };

            // Frametime sparkline
            if (ProGraphBorder.Visibility == Visibility.Visible)
            {
                double[] pts;
                lock (_fpsService.FrametimeHistoryMs) pts = _fpsService.FrametimeHistoryMs.ToArray();
                DrawFrametimeGraph(pts);
            }
        });
    }

    private Brush GetTempBrush(double? tempC, double alertThreshold)
    {
        if (!tempC.HasValue) return (Brush)FindResource("TextSecondaryBrush");
        if (tempC.Value >= alertThreshold) return (Brush)FindResource("DangerBrush");
        if (tempC.Value >= alertThreshold - 10) return (Brush)FindResource("WarningBrush");
        return (Brush)FindResource("SuccessBrush");
    }

    private void DrawFrametimeGraph(double[] values)
    {
        double w = FtGraphCanvas.ActualWidth > 10 ? FtGraphCanvas.ActualWidth : 210;
        double h = FtGraphCanvas.ActualHeight > 6 ? FtGraphCanvas.ActualHeight : 24;
        var col = new PointCollection();
        if (values.Length > 1)
        {
            double maxMs = Math.Max(33.3, values.Max() * 1.15);
            double stepX = w / (values.Length - 1);
            for (int i = 0; i < values.Length; i++)
            {
                double x = i * stepX;
                double y = h - Math.Clamp(values[i] / maxMs, 0, 1) * (h - 3) - 1.5;
                col.Add(new Point(x, y));
            }
        }
        FtGraphLine.Points = col;
    }
}
