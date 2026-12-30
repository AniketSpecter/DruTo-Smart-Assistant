using System.Diagnostics;
using Microsoft.Diagnostics.Tracing.Session;

namespace AniketTools.Services;

/// <summary>
/// Anti-cheat-safe real-time FPS & Frametime monitor using official Windows ETW
/// (Microsoft-Windows-DXGI Present events — the same kernel mechanism used by Intel PresentMon & Xbox Game Bar).
/// Zero DLL injection. Gracefully inactive when not running with ETW/Admin privileges.
/// </summary>
public class FpsMonitorService : IDisposable
{
    private const string SessionName = "AniketTools_DXGI_Fps_Session";
    private static readonly Guid DxgiProviderGuid = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

    private TraceEventSession? _session;
    private Thread? _etwThread;
    private readonly object _lock = new();
    private readonly Dictionary<int, List<double>> _processTimestampsMs = new();
    private readonly Stopwatch _sw = Stopwatch.StartNew();

    private int _targetPid;
    public bool IsEtwRunning { get; private set; }
    public Queue<double> FrametimeHistoryMs { get; } = new();

    public void SetTargetProcessId(int pid) => _targetPid = pid;

    public void Start()
    {
        if (IsEtwRunning) return;

        try
        {
            // Requires Admin or Performance Log Users membership
            if (!(TraceEventSession.IsElevated() ?? false))
                return;

            // Clean up any stale session with same name
            try { TraceEventSession.GetActiveSession(SessionName)?.Dispose(); } catch { }

            _session = new TraceEventSession(SessionName) { StopOnDispose = true };
            _session.EnableProvider(DxgiProviderGuid);

            _session.Source.Dynamic.All += data =>
            {
                // Event ID 42 = DXGI Present Start
                if ((int)data.ID == 42 || data.EventName.Contains("Present", StringComparison.OrdinalIgnoreCase))
                {
                    int pid = data.ProcessID;
                    if (pid <= 4) return;
                    double nowMs = _sw.Elapsed.TotalMilliseconds;
                    lock (_lock)
                    {
                        if (!_processTimestampsMs.TryGetValue(pid, out var list))
                        {
                            list = new List<double>(256);
                            _processTimestampsMs[pid] = list;
                        }
                        list.Add(nowMs);
                    }
                }
            };

            _etwThread = new Thread(() =>
            {
                try { _session?.Source.Process(); }
                catch { }
                finally { IsEtwRunning = false; }
            })
            {
                IsBackground = true,
                Name = "AniketTools_ETW_FPS"
            };

            IsEtwRunning = true;
            _etwThread.Start();
        }
        catch
        {
            IsEtwRunning = false;
            Stop();
        }
    }

    public (double Fps, double OnePercentLow, double FrameTimeMs) SampleCurrentFps()
    {
        if (!IsEtwRunning) return (0, 0, 0);

        double nowMs = _sw.Elapsed.TotalMilliseconds;
        double windowStart = nowMs - 1000.0;
        List<double>? chosen = null;

        lock (_lock)
        {
            // Prune stale timestamps older than 1.5s across all processes
            foreach (var kv in _processTimestampsMs.ToList())
            {
                kv.Value.RemoveAll(t => t < nowMs - 1500.0);
                if (kv.Value.Count == 0) _processTimestampsMs.Remove(kv.Key);
            }

            if (_targetPid > 4 && _processTimestampsMs.TryGetValue(_targetPid, out var targetList) && targetList.Count >= 2)
            {
                chosen = targetList.Where(t => t >= windowStart).ToList();
            }
            else
            {
                // Fallback: pick most active rendering process in last 1s
                var best = _processTimestampsMs.Values
                    .Select(l => l.Where(t => t >= windowStart).ToList())
                    .OrderByDescending(l => l.Count)
                    .FirstOrDefault();
                if (best != null && best.Count >= 2) chosen = best;
            }
        }

        if (chosen == null || chosen.Count < 2)
        {
            lock (FrametimeHistoryMs)
            {
                FrametimeHistoryMs.Enqueue(0);
                while (FrametimeHistoryMs.Count > 50) FrametimeHistoryMs.Dequeue();
            }
            return (0, 0, 0);
        }

        double fps = chosen.Count;
        var deltas = new List<double>(chosen.Count - 1);
        for (int i = 1; i < chosen.Count; i++)
        {
            double dt = chosen[i] - chosen[i - 1];
            if (dt is > 0.2 and < 500) deltas.Add(dt);
        }

        double avgFt = deltas.Count > 0 ? deltas.Average() : (1000.0 / Math.Max(1, fps));
        double onePctLow = fps;
        if (deltas.Count >= 5)
        {
            deltas.Sort();
            // 99th percentile slowest frametime = 1% Low FPS
            int idx99 = Math.Clamp((int)Math.Floor(deltas.Count * 0.99), 0, deltas.Count - 1);
            double slowFt = deltas[idx99];
            onePctLow = slowFt > 0 ? Math.Min(fps, 1000.0 / slowFt) : fps;
        }

        lock (FrametimeHistoryMs)
        {
            FrametimeHistoryMs.Enqueue(avgFt);
            while (FrametimeHistoryMs.Count > 50) FrametimeHistoryMs.Dequeue();
        }

        return (Math.Round(fps, 0), Math.Round(onePctLow, 0), Math.Round(avgFt, 1));
    }

    public void Stop()
    {
        IsEtwRunning = false;
        try { _session?.Stop(); } catch { }
        try { _session?.Dispose(); } catch { }
        _session = null;
    }

    public void Dispose() => Stop();
}
