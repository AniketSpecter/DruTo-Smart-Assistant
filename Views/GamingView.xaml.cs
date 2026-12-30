using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class GamingView : UserControl
{
    private readonly GamingModeService _gaming;
    private readonly SettingsService _settings;
    private readonly SoundAndMusicService _sfx;
    private bool _loading = true;

    public GamingView(GamingModeService gaming, SettingsService settings, SoundAndMusicService sfx)
    {
        _gaming = gaming;
        _settings = settings;
        _sfx = sfx;
        InitializeComponent();

        _gaming.TelemetryUpdated += snap => Dispatcher.Invoke(() => RenderTelemetry(snap));
        _gaming.ModeChanged += (_, _) => Dispatcher.Invoke(RefreshModeButtons);

        LoadSettingsToUi();
        RefreshModeButtons();
        RenderTelemetry(_gaming.Latest);
    }

    public void LoadSettingsToUi()
    {
        _loading = true;
        try
        {
            var s = _settings.Current;
            ShowHudCheck.IsChecked = s.ShowGamingHudInGameMode;
            LockHudCheck.IsChecked = s.LockGamingHud;
            SelectCombo(HudLayoutCombo, s.GamingHudLayout.ToString());
            SelectCombo(HudCornerCombo, s.GamingHudCorner.ToString());
            HudOpacitySlider.Value = s.GamingHudOpacity;
            HudOpacityLabel.Text = $"{Math.Round(s.GamingHudOpacity * 100)}%";

            HudFpsCheck.IsChecked = s.HudShowFps;
            HudGraphCheck.IsChecked = s.HudShowFrametimeGraph;
            HudGpuCheck.IsChecked = s.HudShowGpu;
            HudVramCheck.IsChecked = s.HudShowVram;
            HudPowerFanCheck.IsChecked = s.HudShowGpuPowerFan;
            HudCpuCheck.IsChecked = s.HudShowCpu;
            HudRamCheck.IsChecked = s.HudShowRam;
            HudNetCheck.IsChecked = s.HudShowNetworkPing;

            CrosshairCheck.IsChecked = s.EnableCrosshair;
            SelectCombo(CrosshairStyleCombo, s.CrosshairStyle.ToString());

            AutoDetectCheck.IsChecked = s.AutoDetectGames;
            BoostPowerCheck.IsChecked = s.GamingBoostHighPerfPower;
            AutoHidePillCheck.IsChecked = s.GamingAutoHideTaskbarPill;
            AutoMuteMusicCheck.IsChecked = s.GamingAutoMuteAmbientMusic;
            SilenceNotifsCheck.IsChecked = s.GamingSilenceNotifications;
            AutoTrimRamCheck.IsChecked = s.GamingAutoTrimRam;
            ThermalAlertCheck.IsChecked = s.GamingThermalAlert;
        }
        finally
        {
            _loading = false;
        }
    }

    private void RefreshModeButtons()
    {
        bool gaming = _gaming.IsGamingModeActive;
        NormalModeBtn.Style = (Style)FindResource(!gaming ? "AccentButton" : "SoftButton");
        GamingModeBtn.Style = (Style)FindResource(gaming ? "AccentButton" : "SoftButton");
        ModeStatusTitle.Text = gaming ? $"Gaming Mode ACTIVE • {_gaming.Latest.ActiveGameName}" : "Normal Mode Active";
        ModeStatusSub.Text = gaming
            ? "Gaming HUD & boosters active • Switch back to Normal Mode anytime"
            : "Switch to Gaming Mode or press Ctrl+Shift+G to launch HUD & Boosters";
    }

    private void RenderTelemetry(GamingTelemetrySnapshot t)
    {
        AdminBanner.Visibility = t.IsElevatedAdmin ? Visibility.Collapsed : Visibility.Visible;

        GpuNameText.Text = t.GpuName;
        GpuTempText.Text = t.GpuTempC.HasValue ? $"{t.GpuTempC:0}°C" : "--°C";
        GpuTempText.Foreground = GetTempBrush(t.GpuTempC, _settings.Current.GpuThermalAlertC);
        GpuLoadGauge.Value = t.GpuLoadPercent;
        GpuLoadGauge.CenterValueText = $"{t.GpuLoadPercent:0}%";
        GpuClockText.Text = t.GpuCoreClockMhz > 0 ? $"Clock: {t.GpuCoreClockMhz} MHz" : "Clock: --";
        GpuPowerText.Text = t.GpuPowerWatts.HasValue ? $"Power: {t.GpuPowerWatts:0.0} W" : "Power: --";
        GpuFanText.Text = t.GpuFanPercent.HasValue ? $"Fan: {t.GpuFanPercent}%" : "Fan: --";

        GpuVramText.Text = t.GpuVramTotalGb > 0 ? $"{t.GpuVramUsedGb:0.1} / {t.GpuVramTotalGb:0} GB" : "--";
        GpuVramBar.Value = t.GpuVramTotalGb > 0 ? Math.Clamp(t.GpuVramUsedGb / t.GpuVramTotalGb * 100.0, 0, 100) : 0;

        LiveFpsText.Text = t.IsEtwFpsActive ? (t.CurrentFps > 0 ? $"{t.CurrentFps:0}" : "IDLE") : "--";
        LiveFpsMetaText.Text = t.IsEtwFpsActive
            ? $"1% Low: {(t.OnePercentLowFps > 0 ? $"{t.OnePercentLowFps:0}" : "--")} • FT: {(t.FrameTimeMs > 0 ? $"{t.FrameTimeMs:0.0}ms" : "--")}"
            : "Run as Admin for ETW FPS";

        CpuTempText.Text = t.CpuTempC.HasValue ? $"{t.CpuTempC:0}°C" : "--°C";
        CpuTempText.Foreground = GetTempBrush(t.CpuTempC, _settings.Current.CpuThermalAlertC);
        CpuLoadClockText.Text = t.CpuClockMhz > 0 ? $"CPU {t.CpuLoadPercent:0}% • {t.CpuClockMhz} MHz" : $"CPU {t.CpuLoadPercent:0}%";

        SessionClockText.Text = t.IsGamingModeActive
            ? $"{(int)t.SessionDuration.TotalMinutes:00}:{t.SessionDuration.Seconds:00}"
            : "IDLE";

        PeakFpsText.Text = t.PeakFps > 0 ? $"{t.PeakFps:0}" : "--";
        PeakGpuTempText.Text = t.PeakGpuTempC > 0 ? $"{t.PeakGpuTempC:0}°C" : (t.GpuTempC.HasValue ? $"{t.GpuTempC:0}°C" : "--°C");
        GamingPingText.Text = t.PingMs.HasValue ? $"{t.PingMs} ms" : "-- ms";
    }

    private Brush GetTempBrush(double? temp, double threshold)
    {
        if (!temp.HasValue) return (Brush)FindResource("TextSecondaryBrush");
        if (temp.Value >= threshold) return (Brush)FindResource("DangerBrush");
        if (temp.Value >= threshold - 10) return (Brush)FindResource("WarningBrush");
        return (Brush)FindResource("SuccessBrush");
    }

    private void SaveFromUi()
    {
        if (_loading || _settings == null) return;
        var s = _settings.Current;

        s.ShowGamingHudInGameMode = ShowHudCheck.IsChecked == true;
        s.LockGamingHud = LockHudCheck.IsChecked == true;
        if (Enum.TryParse<GamingHudLayout>(GetTag(HudLayoutCombo), out var layout)) s.GamingHudLayout = layout;
        if (Enum.TryParse<GamingHudCorner>(GetTag(HudCornerCombo), out var corner)) s.GamingHudCorner = corner;
        s.GamingHudOpacity = Math.Round(HudOpacitySlider.Value, 2);

        s.HudShowFps = HudFpsCheck.IsChecked == true;
        s.HudShowFrametimeGraph = HudGraphCheck.IsChecked == true;
        s.HudShowGpu = HudGpuCheck.IsChecked == true;
        s.HudShowVram = HudVramCheck.IsChecked == true;
        s.HudShowGpuPowerFan = HudPowerFanCheck.IsChecked == true;
        s.HudShowCpu = HudCpuCheck.IsChecked == true;
        s.HudShowRam = HudRamCheck.IsChecked == true;
        s.HudShowNetworkPing = HudNetCheck.IsChecked == true;

        s.EnableCrosshair = CrosshairCheck.IsChecked == true;
        if (Enum.TryParse<CrosshairStyle>(GetTag(CrosshairStyleCombo), out var cs)) s.CrosshairStyle = cs;

        s.AutoDetectGames = AutoDetectCheck.IsChecked == true;
        s.GamingBoostHighPerfPower = BoostPowerCheck.IsChecked == true;
        s.GamingAutoHideTaskbarPill = AutoHidePillCheck.IsChecked == true;
        s.GamingAutoMuteAmbientMusic = AutoMuteMusicCheck.IsChecked == true;
        s.GamingSilenceNotifications = SilenceNotifsCheck.IsChecked == true;
        s.GamingAutoTrimRam = AutoTrimRamCheck.IsChecked == true;
        s.GamingThermalAlert = ThermalAlertCheck.IsChecked == true;

        _settings.Save();
    }

    private void NormalMode_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        _gaming.SetGamingMode(false);
    }

    private void GamingMode_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Chime);
        _gaming.SetGamingMode(true);
    }

    private void RunAsAdmin_Click(object sender, RoutedEventArgs e)
    {
        GamingModeService.RestartAsAdministrator();
        Application.Current.Shutdown();
    }

    private void AnyCheck_Changed(object sender, RoutedEventArgs e) => SaveFromUi();
    private void AnyCombo_Changed(object sender, SelectionChangedEventArgs e) => SaveFromUi();
    private void HudSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        if (HudOpacityLabel != null) HudOpacityLabel.Text = $"{Math.Round(HudOpacitySlider.Value * 100)}%";
        SaveFromUi();
    }

    private static void SelectCombo(ComboBox cb, string tag)
    {
        foreach (ComboBoxItem item in cb.Items)
            if (item.Tag?.ToString() == tag) { cb.SelectedItem = item; return; }
    }

    private static string GetTag(ComboBox cb) => (cb.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
}
