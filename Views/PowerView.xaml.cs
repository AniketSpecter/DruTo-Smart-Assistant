using System.Windows;
using System.Windows.Controls;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class PowerView : UserControl
{
    private readonly PowerCaffeineService _power;
    private readonly PomodoroService _pomo;
    private readonly SoundAndMusicService _sfx;

    public PowerView(PowerCaffeineService power, PomodoroService pomo, SoundAndMusicService sfx)
    {
        _power = power;
        _pomo = pomo;
        _sfx = sfx;
        InitializeComponent();
        _power.StateChanged += () => Dispatcher.Invoke(RefreshUi);
        _pomo.StateChanged += () => Dispatcher.Invoke(RefreshPomo);
        RefreshUi();
        RefreshPomo();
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
