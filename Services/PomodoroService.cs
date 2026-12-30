namespace AniketTools.Services;

public class PomodoroService : IDisposable
{
    private readonly System.Timers.Timer _timer;

    public bool IsRunning { get; private set; }
    public bool IsBreakPhase { get; private set; }
    public TimeSpan Remaining { get; private set; } = TimeSpan.FromMinutes(25);
    public int CompletedSessions { get; private set; }

    public event Action? StateChanged;
    public event Action<string, string>? PhaseCompleted;

    public PomodoroService()
    {
        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += (_, _) => OnTick();
    }

    public void StartWork(int minutes = 25)
    {
        IsBreakPhase = false;
        Remaining = TimeSpan.FromMinutes(minutes);
        IsRunning = true;
        _timer.Start();
        StateChanged?.Invoke();
    }

    public void StartBreak(int minutes = 5)
    {
        IsBreakPhase = true;
        Remaining = TimeSpan.FromMinutes(minutes);
        IsRunning = true;
        _timer.Start();
        StateChanged?.Invoke();
    }

    public void TogglePause()
    {
        if (IsRunning)
        {
            IsRunning = false;
            _timer.Stop();
        }
        else
        {
            if (Remaining <= TimeSpan.Zero) Remaining = TimeSpan.FromMinutes(IsBreakPhase ? 5 : 25);
            IsRunning = true;
            _timer.Start();
        }
        StateChanged?.Invoke();
    }

    public void Reset()
    {
        IsRunning = false;
        _timer.Stop();
        IsBreakPhase = false;
        Remaining = TimeSpan.FromMinutes(25);
        StateChanged?.Invoke();
    }

    private void OnTick()
    {
        if (!IsRunning) return;
        Remaining = Remaining - TimeSpan.FromSeconds(1);
        if (Remaining <= TimeSpan.Zero)
        {
            IsRunning = false;
            _timer.Stop();
            Remaining = TimeSpan.Zero;
            if (!IsBreakPhase)
            {
                CompletedSessions++;
                PhaseCompleted?.Invoke("Focus Session Complete!", "Great work! Take a 5-minute break.");
            }
            else
            {
                PhaseCompleted?.Invoke("Break Finished", "Ready for your next focus sprint?");
            }
        }
        StateChanged?.Invoke();
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }
}
