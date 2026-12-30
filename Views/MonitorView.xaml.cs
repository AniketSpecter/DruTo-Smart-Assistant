using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using AniketTools.Controls;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class MonitorView : UserControl
{
    private readonly SystemMonitorService _monitor;
    private readonly SettingsService _settings;
    private bool _sortByCpu;

    public MonitorView(SystemMonitorService monitor, SettingsService settings)
    {
        InitializeComponent();
        _monitor = monitor;
        _settings = settings;
        _monitor.StatsUpdated += stats => Dispatcher.Invoke(() => Render(stats));
        Render(_monitor.Latest);
    }

    private void Render(SystemStatsSnapshot s)
    {
        // 1. Active Connection Hero
        ConnectionIconGlyph.Text = s.ConnectionType switch
        {
            ConnectionKind.WiFi => s.WifiSignalPercent >= 75 ? FluentGlyphs.Wifi4 : s.WifiSignalPercent >= 50 ? FluentGlyphs.Wifi3 : FluentGlyphs.Wifi2,
            ConnectionKind.Ethernet => FluentGlyphs.Ethernet,
            ConnectionKind.Offline => FluentGlyphs.Offline,
            _ => FluentGlyphs.Globe
        };
        ConnectionTitleText.Text = s.ConnectionDisplayTitle;
        string extra = s.ConnectionType == ConnectionKind.WiFi && s.WifiSignalPercent > 0
            ? $"Signal {s.WifiSignalPercent}% • {s.LinkSpeedMbps} Mbps • IP {s.LocalIp}"
            : s.LinkSpeedMbps > 0
                ? $"Link {s.LinkSpeedMbps} Mbps • IP {s.LocalIp}"
                : $"IP {s.LocalIp}";
        ConnectionMetaText.Text = extra;
        PingBadgeText.Text = s.PingHealthLabel;
        PingBadgeText.Foreground = s.PingMs switch
        {
            null => (Brush)FindResource("TextSecondaryBrush"),
            < 50 => (Brush)FindResource("SuccessBrush"),
            < 120 => (Brush)FindResource("WarningBrush"),
            _ => (Brush)FindResource("DangerBrush")
        };

        // 2. Live Speeds
        DownloadSpeedText.Text = s.DownloadFormatted;
        UploadSpeedText.Text = s.UploadFormatted;
        PeakDownText.Text = $"Peak {SystemStatsSnapshot.FormatSpeed(s.PeakDownloadBytesPerSec)}";
        PeakUpText.Text = $"Peak {SystemStatsSnapshot.FormatSpeed(s.PeakUploadBytesPerSec)}";
        SessionDownText.Text = $"Session: {SystemStatsSnapshot.FormatBytes(s.TotalSessionDownloadedBytes)}";
        SessionUpText.Text = $"Session: {SystemStatsSnapshot.FormatBytes(s.TotalSessionUploadedBytes)}";

        // 3. Dual Bandwidth Graph
        double[] downPts, upPts;
        lock (_monitor.DownloadHistoryKb) downPts = _monitor.DownloadHistoryKb.ToArray();
        lock (_monitor.UploadHistoryKb) upPts = _monitor.UploadHistoryKb.ToArray();
        double maxKb = Math.Max(50, Math.Max(downPts.DefaultIfEmpty(0).Max(), upPts.DefaultIfEmpty(0).Max()) * 1.15);
        DrawDualGraph(downPts, upPts, maxKb);

        // 4. Data Usage Breakdown
        UsageSessionTotal.Text = SystemStatsSnapshot.FormatBytes(s.SessionTotalBytes);
        UsageTodayTotal.Text = SystemStatsSnapshot.FormatBytes(s.TodayTotalBytes);
        UsageMonthTotal.Text = SystemStatsSnapshot.FormatBytes(s.MonthTotalBytes);
        WifiEthSplitText.Text = $"Today Split — Wi-Fi: {SystemStatsSnapshot.FormatBytes(s.TodayWifiBytes)}  •  Ethernet: {SystemStatsSnapshot.FormatBytes(s.TodayEthernetBytes)}";

        double capGb = Math.Max(10, _settings.Current.MonthlyDataCapGb);
        double monthGb = s.MonthTotalBytes / (1024.0 * 1024.0 * 1024.0);
        double capPct = Math.Clamp(monthGb / capGb * 100.0, 0, 100);
        MonthCapBar.Value = capPct;
        CapPercentText.Text = $"{capPct:0.0}% of {capGb:0} GB cap";

        Render7DayBars(s.Last7Days);

        // 5. Gauges + Drives + Hardware
        CpuGauge.Value = s.CpuPercent;
        CpuGauge.CenterValueText = $"{s.CpuPercent:0}%";
        CpuGauge.SubLabel = s.CpuTempC.HasValue ? $"{s.CpuTempC:0}°C" : "Processor";

        RamGauge.Value = s.RamPercent;
        RamGauge.CenterValueText = $"{s.RamPercent:0}%";
        RamGauge.SubLabel = $"{s.RamUsedGb:0.1}/{s.RamTotalGb:0}G";

        var firstDrive = s.Drives.FirstOrDefault();
        if (firstDrive != null)
        {
            DiskGauge.Value = firstDrive.UsedPercent;
            DiskGauge.Title = $"DISK {firstDrive.Name}";
            DiskGauge.CenterValueText = $"{firstDrive.UsedPercent:0}%";
            DiskGauge.SubLabel = $"{firstDrive.FreeGb:0}G free";
        }

        DrivesStack.Children.Clear();
        foreach (var d in s.Drives)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 4) };
            g.RowDefinitions.Add(new RowDefinition());
            g.RowDefinitions.Add(new RowDefinition());

            var header = new Grid();
            header.Children.Add(new TextBlock { Text = $"{d.Name} ({d.Label})", FontSize = 11, FontWeight = FontWeights.SemiBold });
            header.Children.Add(new TextBlock
            {
                Text = $"{d.UsedGb:0} / {d.TotalGb:0} GB ({d.FreeGb:0} GB free)",
                FontSize = 10.5,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            var bar = new ProgressBar
            {
                Height = 5,
                Maximum = 100,
                Value = d.UsedPercent,
                Foreground = (Brush)FindResource(d.UsedPercent > 88 ? "DangerBrush" : "AccentBrush"),
                Background = (Brush)FindResource("SurfaceBrush"),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 3, 0, 0)
            };
            Grid.SetRow(bar, 1);
            g.Children.Add(header);
            g.Children.Add(bar);
            DrivesStack.Children.Add(g);
        }

        BatteryText.Text = s.HasBattery
            ? $"{s.BatteryPercent}%{(s.IsCharging ? " ⚡" : "")}"
            : "AC Power";
        TempText.Text = s.CpuTempC.HasValue ? $"{s.CpuTempC:0.0}°C" : "Sensor N/A";
        UptimeText.Text = $"{(int)s.SystemUptime.TotalHours}h {s.SystemUptime.Minutes}m";

        // 6. Top 5 Processes
        RenderProcesses(_sortByCpu ? s.TopCpuProcesses : s.TopMemoryProcesses);
    }

    private void DrawDualGraph(double[] down, double[] up, double maxVal)
    {
        double w = NetGraphCanvas.ActualWidth > 10 ? NetGraphCanvas.ActualWidth : 480;
        double h = NetGraphCanvas.ActualHeight > 10 ? NetGraphCanvas.ActualHeight : 58;

        var dPts = new PointCollection();
        var dFill = new PointCollection();
        var uPts = new PointCollection();

        if (down.Length > 1)
        {
            double stepX = w / (down.Length - 1);
            dFill.Add(new Point(0, h));
            for (int i = 0; i < down.Length; i++)
            {
                double x = i * stepX;
                double y = h - Math.Clamp(down[i] / maxVal, 0, 1) * (h - 4) - 2;
                dPts.Add(new Point(x, y));
                dFill.Add(new Point(x, y));
            }
            dFill.Add(new Point(w, h));
        }

        if (up.Length > 1)
        {
            double stepX = w / (up.Length - 1);
            for (int i = 0; i < up.Length; i++)
            {
                double x = i * stepX;
                double y = h - Math.Clamp(up[i] / maxVal, 0, 1) * (h - 4) - 2;
                uPts.Add(new Point(x, y));
            }
        }

        NetDownLine.Points = dPts;
        NetDownFill.Points = dFill;
        NetUpLine.Points = uPts;
    }

    private void Render7DayBars(List<DailyUsageRecord> days)
    {
        DailyBarsGrid.Children.Clear();
        long maxBytes = Math.Max(1024 * 1024, days.Select(d => d.TotalBytes).DefaultIfEmpty(0).Max());

        foreach (var rec in days)
        {
            double ratio = Math.Clamp((double)rec.TotalBytes / maxBytes, 0.08, 1.0);
            string dayLabel = DateTime.TryParse(rec.DateKey, out var dt) ? dt.ToString("ddd") : rec.DateKey[^2..];

            var col = new Grid { Margin = new Thickness(3, 0, 3, 0) };
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var bar = new Border
            {
                CornerRadius = new CornerRadius(4, 4, 2, 2),
                Background = (Brush)FindResource(rec.DateKey == DateTime.Today.ToString("yyyy-MM-dd") ? "AccentBrush" : "AccentSoftBrush"),
                VerticalAlignment = VerticalAlignment.Bottom,
                Height = Math.Max(4, 36 * ratio),
                ToolTip = $"{rec.DateKey}: {SystemStatsSnapshot.FormatBytes(rec.TotalBytes)} (↓{SystemStatsSnapshot.FormatBytes(rec.DownloadBytes)} / ↑{SystemStatsSnapshot.FormatBytes(rec.UploadBytes)})"
            };
            var lbl = new TextBlock
            {
                Text = dayLabel,
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                Margin = new Thickness(0, 3, 0, 0)
            };
            Grid.SetRow(lbl, 1);
            col.Children.Add(bar);
            col.Children.Add(lbl);
            DailyBarsGrid.Children.Add(col);
        }
    }

    private void RenderProcesses(List<ProcessUsageItem> procs)
    {
        ProcessesStack.Children.Clear();
        foreach (var p in procs)
        {
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameTxt = new TextBlock { Text = p.Name, FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var memTxt = new TextBlock { Text = $"{p.MemoryMb:0} MB", FontSize = 11, FontFamily = new FontFamily("Consolas"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var cpuTxt = new TextBlock { Text = $"{p.CpuPercent:0.0}%", FontSize = 11, FontFamily = new FontFamily("Consolas"), Foreground = (Brush)FindResource("AccentBrush"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };

            var killBtn = new Button
            {
                Content = "End",
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(7, 2, 7, 2),
                FontSize = 10,
                ToolTip = $"End process {p.Name} (PID {p.Pid})"
            };
            int pid = p.Pid;
            killBtn.Click += (_, _) => _monitor.TryKillProcess(pid);

            Grid.SetColumn(nameTxt, 0);
            Grid.SetColumn(memTxt, 1);
            Grid.SetColumn(cpuTxt, 2);
            Grid.SetColumn(killBtn, 3);
            row.Children.Add(nameTxt);
            row.Children.Add(memTxt);
            row.Children.Add(cpuTxt);
            row.Children.Add(killBtn);

            ProcessesStack.Children.Add(new Border
            {
                Background = (Brush)FindResource("SurfaceBrush"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 4),
                Child = row
            });
        }
    }

    private void ResetToday_Click(object sender, RoutedEventArgs e) => _monitor.ResetTodayUsage();

    private async void TrimRam_Click(object sender, RoutedEventArgs e)
    {
        TrimRamBtn.Content = "Trimming…";
        int n = await Task.Run(Win32Helper.TrimSystemRam);
        TrimRamBtn.Content = $"Trimmed {n} apps ✓";
        await Task.Delay(2000);
        TrimRamBtn.Content = "Trim Unused RAM";
    }

    private void SortByRam_Click(object sender, RoutedEventArgs e)
    {
        _sortByCpu = false;
        SortRamBtn.Style = (Style)FindResource("AccentButton");
        SortCpuBtn.Style = (Style)FindResource("SoftButton");
        RenderProcesses(_monitor.Latest.TopMemoryProcesses);
    }

    private void SortByCpu_Click(object sender, RoutedEventArgs e)
    {
        _sortByCpu = true;
        SortCpuBtn.Style = (Style)FindResource("AccentButton");
        SortRamBtn.Style = (Style)FindResource("SoftButton");
        RenderProcesses(_monitor.Latest.TopCpuProcesses);
    }
}
