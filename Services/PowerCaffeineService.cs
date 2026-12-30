using System.Diagnostics;
using AniketTools.Interop;

namespace AniketTools.Services;

public enum PowerTimerAction
{
    None,
    Shutdown,
    Restart,
    Sleep,
    Lock
}

public class PowerCaffeineService : IDisposable
{
    private readonly System.Timers.Timer _tickTimer;

    public bool IsCaffeineActive { get; private set; }
    public DateTime? CaffeineExpiresAt { get; private set; }

    public PowerTimerAction ScheduledAction { get; private set; } = PowerTimerAction.None;
    public DateTime? ScheduledActionAt { get; private set; }

    public event Action? StateChanged;
    public event Action<string, string>? NotificationRequested;

    public PowerCaffeineService()
    {
        _tickTimer = new System.Timers.Timer(1000);
        _tickTimer.Elapsed += (_, _) => OnTick();
        _tickTimer.Start();
    }

    public void EnableCaffeine(TimeSpan? duration)
    {
        IsCaffeineActive = true;
        CaffeineExpiresAt = duration.HasValue ? DateTime.Now.Add(duration.Value) : null;
        ApplyExecutionState(true);
        StateChanged?.Invoke();
    }

    public void DisableCaffeine()
    {
        IsCaffeineActive = false;
        CaffeineExpiresAt = null;
        ApplyExecutionState(false);
        StateChanged?.Invoke();
    }

    public void ToggleCaffeine()
    {
        if (IsCaffeineActive) DisableCaffeine();
        else EnableCaffeine(null);
    }

    public void SchedulePowerAction(PowerTimerAction action, TimeSpan delay)
    {
        if (action == PowerTimerAction.None || delay <= TimeSpan.Zero)
        {
            CancelPowerTimer();
            return;
        }

        ScheduledAction = action;
        ScheduledActionAt = DateTime.Now.Add(delay);
        StateChanged?.Invoke();
        NotificationRequested?.Invoke("Power Timer Scheduled", $"{action} scheduled in {FormatDuration(delay)}.");
    }

    public void CancelPowerTimer()
    {
        ScheduledAction = PowerTimerAction.None;
        ScheduledActionAt = null;
        StateChanged?.Invoke();
    }

    public TimeSpan? CaffeineRemaining =>
        IsCaffeineActive && CaffeineExpiresAt.HasValue
            ? MaxZero(CaffeineExpiresAt.Value - DateTime.Now)
            : null;

    public TimeSpan? PowerTimerRemaining =>
        ScheduledAction != PowerTimerAction.None && ScheduledActionAt.HasValue
            ? MaxZero(ScheduledActionAt.Value - DateTime.Now)
            : null;

    private void OnTick()
    {
        bool changed = false;

        if (IsCaffeineActive)
        {
            // Periodically refresh execution state so Windows keeps awake reliably
            ApplyExecutionState(true);

            if (CaffeineExpiresAt.HasValue && DateTime.Now >= CaffeineExpiresAt.Value)
            {
                IsCaffeineActive = false;
                CaffeineExpiresAt = null;
                ApplyExecutionState(false);
                NotificationRequested?.Invoke("Caffeine Finished", "Keep-awake timer ended. Normal sleep settings restored.");
                changed = true;
            }
            else if (CaffeineExpiresAt.HasValue)
            {
                changed = true;
            }
        }

        if (ScheduledAction != PowerTimerAction.None && ScheduledActionAt.HasValue)
        {
            changed = true;
            if (DateTime.Now >= ScheduledActionAt.Value)
            {
                var actionToRun = ScheduledAction;
                ScheduledAction = PowerTimerAction.None;
                ScheduledActionAt = null;
                ExecutePowerAction(actionToRun);
            }
        }

        if (changed) StateChanged?.Invoke();
    }

    private static void ApplyExecutionState(bool keepAwake)
    {
        try
        {
            if (keepAwake)
            {
                Win32Helper.SetThreadExecutionState(
                    Win32Helper.EXECUTION_STATE.ES_CONTINUOUS |
                    Win32Helper.EXECUTION_STATE.ES_SYSTEM_REQUIRED |
                    Win32Helper.EXECUTION_STATE.ES_DISPLAY_REQUIRED);
            }
            else
            {
                Win32Helper.SetThreadExecutionState(Win32Helper.EXECUTION_STATE.ES_CONTINUOUS);
            }
        }
        catch { }
    }

    public static void SetPowerPlan(string planKey)
    {
        string guid = planKey switch
        {
            "saver" => "a1841308-3541-4fab-bc81-f71556f20b4a",
            "high" => "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c",
            _ => "381b4222-f694-41f0-9685-ff5bb260df2e" // Balanced
        };
        try
        {
            Process.Start(new ProcessStartInfo("powercfg", $"/setactive {guid}")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch { }
    }

    public static void ExecuteImmediateAction(PowerTimerAction action) => ExecutePowerAction(action);

    private static void ExecutePowerAction(PowerTimerAction action)
    {
        try
        {
            switch (action)
            {
                case PowerTimerAction.Shutdown:
                    Process.Start(new ProcessStartInfo("shutdown", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false });
                    break;
                case PowerTimerAction.Restart:
                    Process.Start(new ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
                    break;
                case PowerTimerAction.Sleep:
                    Win32Helper.SetSuspendState(false, false, false);
                    break;
                case PowerTimerAction.Lock:
                    Win32Helper.LockWorkStation();
                    break;
            }
        }
        catch { }
    }

    private static TimeSpan MaxZero(TimeSpan t) => t < TimeSpan.Zero ? TimeSpan.Zero : t;

    public static string FormatDuration(TimeSpan t)
    {
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m {t.Seconds:00}s";
        return $"{t.Minutes:00}m {t.Seconds:00}s";
    }

    public void Dispose()
    {
        _tickTimer.Stop();
        _tickTimer.Dispose();
        ApplyExecutionState(false);
    }
}
