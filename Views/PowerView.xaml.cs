using System.Windows;
using System.Windows.Controls;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class PowerView : UserControl
{
    private readonly PowerCaffeineService _power;
    private readonly PomodoroService _pomo;
    private readonly LaptopControlService _laptop;
    private readonly SettingsService _settings;
    private readonly SoundAndMusicService _sfx;
    private bool _loading = true;

    public PowerView(
        PowerCaffeineService power,
        PomodoroService pomo,
        LaptopControlService laptop,
        SettingsService settings,
        SoundAndMusicService sfx)
    {
        _loading = true;
        _power = power;
        _pomo = pomo;
        _laptop = laptop;
        _settings = settings;
        _sfx = sfx;

        InitializeComponent();

        _power.StateChanged += () => Dispatcher.Invoke(RefreshUi);
        _pomo.StateChanged += () => Dispatcher.Invoke(RefreshPomo);
        _laptop.SnapshotUpdated += snap => Dispatcher.Invoke(() => RenderLaptop(snap));

        RefreshUi();
        RefreshPomo();
        RenderLaptop(_laptop.Latest);
        _loading = false;
    }

    private void RenderLaptop(LaptopHardwareSnapshot snap)
    {
        _loading = true;
        try
        {
            OemBadgeText.Text = snap.BrandBadgeText;
            MachineModelText.Text = string.IsNullOrWhiteSpace(snap.ModelName)
                ? "Windows 11 Computer"
                : $"{snap.Manufacturer} {snap.ModelName}".Trim();
            OemCapsText.Text = snap.OemCapabilitySummary;
            PowerSourceText.Text = snap.HasBattery
                ? (snap.IsOnAcPower ? (snap.IsCharging ? $"⚡ Charging ({snap.BatteryPercent}%)" : $"AC Plugged ({snap.BatteryPercent}%)") : $"🔋 On Battery ({snap.BatteryPercent}%)")
                : "AC Power (Desktop)";

            OverlayEcoBtn.Style = (Style)FindResource(snap.ActiveOverlayMode == WindowsPowerOverlayMode.BetterBattery ? "AccentButton" : "SoftButton");
            OverlayBalancedBtn.Style = (Style)FindResource(snap.ActiveOverlayMode == WindowsPowerOverlayMode.Balanced ? "AccentButton" : "SoftButton");
            OverlayPerfBtn.Style = (Style)FindResource(snap.ActiveOverlayMode == WindowsPowerOverlayMode.BestPerformance ? "AccentButton" : "SoftButton");

            // Only show "Preview Laptop UI" button on desktop PCs without a physical battery
            bool isRealLaptop = snap.HasBattery && !snap.IsSimulatedPreview;
            LaptopPreviewBtn.Visibility = isRealLaptop ? Visibility.Collapsed : Visibility.Visible;
            LaptopPreviewBtn.Content = _laptop.SimulateLaptopPreview ? "Exit Preview" : "Preview Laptop UI";

            bool showBattery = snap.HasBattery || snap.IsSimulatedPreview;
            LaptopBatteryCard.Visibility = showBattery ? Visibility.Visible : Visibility.Collapsed;

            if (showBattery)
            {
                string state = snap.IsCharging ? "Charging" : (snap.IsOnAcPower ? "AC Plugged" : "Discharging");
                BatteryStateLine.Text = $"{snap.BatteryPercent}% • {state}" + (snap.IsSimulatedPreview ? " (Preview)" : "");
                BatHealthText.Text = snap.DesignCapacityMwh > 0 ? $"{snap.HealthPercent:0.0}%" : "--%";
                BatWearText.Text = snap.DesignCapacityMwh > 0 ? $"Wear {snap.WearPercent:0.0}%" : "ACPI N/A";
                BatCapText.Text = snap.FullChargedCapacityMwh > 0 ? $"{snap.FullChargedCapacityMwh / 1000.0:0.0} Wh" : "-- Wh";
                BatDesignText.Text = snap.DesignCapacityMwh > 0 ? $"of {snap.DesignCapacityMwh / 1000.0:0.0} Wh" : "Design N/A";
                BatWattsText.Text = Math.Abs(snap.ChargeDischargeWatts) > 0.05
                    ? $"{(snap.ChargeDischargeWatts > 0 ? "+" : "")}{snap.ChargeDischargeWatts:0.0} W"
                    : "0.0 W";
                BatVoltsText.Text = snap.VoltageVolts > 0 ? $"{snap.VoltageVolts:0.00} V" : "-- V";
                BatCyclesText.Text = snap.CycleCount > 0 ? snap.CycleCount.ToString() : "N/A";
                BatEtaText.Text = snap.EstimatedRemaining.HasValue
                    ? $"{(int)snap.EstimatedRemaining.Value.TotalHours}h {snap.EstimatedRemaining.Value.Minutes}m"
                    : (snap.IsOnAcPower ? "Plugged" : "--");

                var s = _settings.Current;
                AutoBatteryPilotCheck.IsChecked = s.LaptopAutoSwitchOnBattery;
                Auto60HzCheck.IsChecked = s.LaptopAuto60HzOnBattery;
                AutoEcoModeCheck.IsChecked = s.LaptopAutoPowerModeOnBattery;
                AutoDimBatCheck.IsChecked = s.LaptopAutoDimOnBattery;
                ChargeGuardCheck.IsChecked = s.LaptopChargeLimitAlertEnabled;
            }

            // Lenovo GameZone WMI Hardware Controls (auto-shown on supported Lenovo Legion/IdeaPad/LOQ)
            LenovoOemCard.Visibility = snap.HasLenovoGameZoneWmi ? Visibility.Visible : Visibility.Collapsed;
            if (snap.HasLenovoGameZoneWmi)
            {
                LenQuietBtn.Style = (Style)FindResource(snap.LenovoThermalMode == LenovoThermalMode.Quiet ? "AccentButton" : "SoftButton");
                LenBalBtn.Style = (Style)FindResource(snap.LenovoThermalMode == LenovoThermalMode.Balanced ? "AccentButton" : "SoftButton");
                LenPerfBtn.Style = (Style)FindResource(snap.LenovoThermalMode == LenovoThermalMode.Performance ? "AccentButton" : "SoftButton");
                LenWinKeyCheck.IsChecked = snap.LenovoWinKeyLocked;
                LenTouchpadCheck.IsChecked = snap.LenovoTouchpadLocked;
                LenOverdriveCheck.IsChecked = snap.LenovoOverdriveOn;
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private void RefreshUi()
    {
        if (_power.IsCaffeineActive)
        {
            CaffeineToggleBtn.Content = "Turn OFF";
            CaffeineToggleBtn.Style = (Style)FindResource("SoftButton");
            var rem = _power.CaffeineRemaining;
            CaffeineStatusText.Text = rem.HasValue
                ? $"ACTIVE — Awake for {PowerCaffeineService.FormatDuration(rem.Value)}"
                : "ACTIVE — Keeping screen & PC awake indefinitely";
        }
        else
        {
            CaffeineToggleBtn.Content = "Turn ON";
            CaffeineToggleBtn.Style = (Style)FindResource("AccentButton");
            CaffeineStatusText.Text = "Inactive — Normal Windows sleep active";
        }

        if (_power.ScheduledAction != PowerTimerAction.None && _power.PowerTimerRemaining.HasValue)
        {
            ActiveTimerBanner.Visibility = Visibility.Visible;
            ActiveTimerLabel.Text = $"{_power.ScheduledAction} in {PowerCaffeineService.FormatDuration(_power.PowerTimerRemaining.Value)}";
            ActiveTimerEta.Text = $"Scheduled for {_power.ScheduledActionAt:HH:mm:ss}";
        }
        else
        {
            ActiveTimerBanner.Visibility = Visibility.Collapsed;
        }
    }

    private void RefreshPomo()
    {
        PomoTimeText.Text = $"{(int)_pomo.Remaining.TotalMinutes:00}:{_pomo.Remaining.Seconds:00}";
        PomoPhaseText.Text = _pomo.IsRunning
            ? (_pomo.IsBreakPhase ? "Break Time — Relax your eyes" : $"Focus Sprint Running • {_pomo.CompletedSessions} completed")
            : $"Paused / Ready • {_pomo.CompletedSessions} sessions done";
        PomoPauseBtn.Content = _pomo.IsRunning ? "Pause" : "Resume";
    }

    private void ShowLaptopStatus(string msg)
    {
        LaptopStatusText.Text = msg;
        LaptopStatusText.Visibility = Visibility.Visible;
    }

    private void ToggleLaptopPreview_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        _laptop.SimulateLaptopPreview = !_laptop.SimulateLaptopPreview;
        _ = Task.Run(() => _laptop.RefreshNow());
    }

    private void OverlayMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || !Enum.TryParse<WindowsPowerOverlayMode>(b.Tag?.ToString(), out var mode)) return;
        _sfx.PlaySfx(UiSfxKind.Toggle);
        bool ok = _laptop.SetWindowsPowerOverlay(mode);
        ShowLaptopStatus(ok ? $"Windows 11 Power Mode → {mode}" : "Windows 11 Power Mode updated.");
    }

    private void OpenBatteryReport_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        var (_, msg) = _laptop.GenerateAndOpenBatteryReport();
        ShowLaptopStatus(msg);
    }

    private void LaptopToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        var s = _settings.Current;
        s.LaptopAutoSwitchOnBattery = AutoBatteryPilotCheck.IsChecked == true;
        s.LaptopAuto60HzOnBattery = Auto60HzCheck.IsChecked == true;
        s.LaptopAutoPowerModeOnBattery = AutoEcoModeCheck.IsChecked == true;
        s.LaptopAutoDimOnBattery = AutoDimBatCheck.IsChecked == true;
        s.LaptopChargeLimitAlertEnabled = ChargeGuardCheck.IsChecked == true;
        _settings.Save();
    }

    private void LidAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || !Enum.TryParse<LidCloseAction>(b.Tag?.ToString(), out var act)) return;
        _sfx.PlaySfx(UiSfxKind.Toggle);
        var (_, msg) = _laptop.SetLidCloseActionOnAc(act);
        ShowLaptopStatus(msg);
    }

    private void CpuCapPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string raw) return;
        var parts = raw.Split(',');
        if (parts.Length == 2 && int.TryParse(parts[0], out int ac) && int.TryParse(parts[1], out int dc))
        {
            _sfx.PlaySfx(UiSfxKind.Toggle);
            var (_, msg) = _laptop.SetCpuMaxProcessorState(ac, dc);
            ShowLaptopStatus(msg);
        }
    }

    private void LenovoThermal_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || !Enum.TryParse<LenovoThermalMode>(b.Tag?.ToString(), out var mode)) return;
        _sfx.PlaySfx(UiSfxKind.Chime);
        var (_, msg) = _laptop.SetLenovoThermalMode(mode);
        ShowLaptopStatus(msg);
    }

    private void LenovoToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender == LenWinKeyCheck) ShowLaptopStatus(_laptop.SetLenovoWinKeyLock(LenWinKeyCheck.IsChecked == true).Message);
        else if (sender == LenTouchpadCheck) ShowLaptopStatus(_laptop.SetLenovoTouchpadLock(LenTouchpadCheck.IsChecked == true).Message);
        else if (sender == LenOverdriveCheck) ShowLaptopStatus(_laptop.SetLenovoPanelOverdrive(LenOverdriveCheck.IsChecked == true).Message);
    }

    private void CaffeineToggle_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Toggle); _power.ToggleCaffeine(); }
    private void CaffeineOff_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Click); _power.DisableCaffeine(); }
    private void CaffeinePreset_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        if (sender is Button b && int.TryParse(b.Tag?.ToString(), out int mins))
            _power.EnableCaffeine(mins > 0 ? TimeSpan.FromMinutes(mins) : null);
    }

    private void PomoWork_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Chime); _pomo.StartWork(25); }
    private void PomoBreak_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Click); _pomo.StartBreak(5); }
    private void PomoPause_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Click); _pomo.TogglePause(); }
    private void PomoReset_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Click); _pomo.Reset(); }

    private void PowerPlan_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        if (sender is Button b && b.Tag is string plan) PowerCaffeineService.SetPowerPlan(plan);
    }

    private void InstantLock_Click(object sender, RoutedEventArgs e) => PowerCaffeineService.ExecuteImmediateAction(PowerTimerAction.Lock);
    private void InstantSleep_Click(object sender, RoutedEventArgs e) => PowerCaffeineService.ExecuteImmediateAction(PowerTimerAction.Sleep);

    private void TimerPreset_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag != null) CustomMinutesBox.Text = b.Tag.ToString(); }

    private void StartTimer_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(CustomMinutesBox.Text, out double mins) || mins <= 0) return;
        _sfx.PlaySfx(UiSfxKind.Chime);
        var action = PowerActionCombo.SelectedIndex switch
        {
            0 => PowerTimerAction.Shutdown,
            1 => PowerTimerAction.Restart,
            2 => PowerTimerAction.Sleep,
            3 => PowerTimerAction.Lock,
            _ => PowerTimerAction.Shutdown
        };
        _power.SchedulePowerAction(action, TimeSpan.FromMinutes(mins));
    }

    private void CancelTimer_Click(object sender, RoutedEventArgs e) { _sfx.PlaySfx(UiSfxKind.Click); _power.CancelPowerTimer(); }
}
