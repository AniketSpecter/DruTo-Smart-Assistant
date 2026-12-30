using System.Runtime.InteropServices;

namespace AniketTools.Services;

public class PhysicalMonitorInfo
{
    public int Index { get; set; }
    public string Name { get; set; } = "Display";
    public int Brightness { get; set; } = 75;
    public int MinBrightness { get; set; }
    public int MaxBrightness { get; set; } = 100;
    public bool SupportsDdc { get; set; }
}

/// <summary>
/// Controls real external desktop monitor hardware brightness via Windows native DDC/CI (dxva2.dll).
/// Works with zero external apps on DisplayPort/HDMI monitors that have DDC/CI enabled.
/// </summary>
public class MonitorBrightnessService : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    private delegate bool MonitorEnumDelegate(IntPtr hMonitor, IntPtr hdcMonitor, ref Interop.Win32Helper.RECT lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumDelegate lpfnEnum, IntPtr dwData);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

    private readonly object _lock = new();
    private readonly List<PHYSICAL_MONITOR> _handles = new();
    private readonly SettingsService _settings;
    private readonly System.Timers.Timer _scheduleTimer;
    private bool _nightApplied;

    public List<PhysicalMonitorInfo> Monitors { get; private set; } = new();

    public MonitorBrightnessService(SettingsService settings)
    {
        _settings = settings;
        _scheduleTimer = new System.Timers.Timer(60_000);
        _scheduleTimer.Elapsed += (_, _) => CheckNightSchedule();
        _scheduleTimer.Start();
    }

    public List<PhysicalMonitorInfo> RefreshMonitors()
    {
        lock (_lock)
        {
            ReleaseHandlesLocked();
            var result = new List<PhysicalMonitorInfo>();
            int idx = 0;

            try
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr _, ref Interop.Win32Helper.RECT _, IntPtr _) =>
                {
                    if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out uint count) && count > 0)
                    {
                        var arr = new PHYSICAL_MONITOR[count];
                        if (GetPhysicalMonitorsFromHMONITOR(hMon, count, arr))
                        {
                            foreach (var pm in arr)
                            {
                                _handles.Add(pm);
                                bool ok = GetMonitorBrightness(pm.hPhysicalMonitor, out uint min, out uint cur, out uint max);
                                string desc = string.IsNullOrWhiteSpace(pm.szPhysicalMonitorDescription)
                                    ? $"Monitor {idx + 1}"
                                    : pm.szPhysicalMonitorDescription.Trim();
                                if (desc.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase))
                                    desc = $"Display {idx + 1}";

                                result.Add(new PhysicalMonitorInfo
                                {
                                    Index = idx++,
                                    Name = desc,
                                    SupportsDdc = ok && max > min,
                                    MinBrightness = (int)min,
                                    MaxBrightness = ok ? (int)max : 100,
                                    Brightness = ok ? (int)cur : 75
                                });
                            }
                        }
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }

            Monitors = result;
            return result;
        }
    }

    public bool SetBrightness(int monitorIndex, int value)
    {
        lock (_lock)
        {
            if (monitorIndex < 0 || monitorIndex >= _handles.Count) return false;
            var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
            if (mon == null || !mon.SupportsDdc) return false;

            uint clamped = (uint)Math.Clamp(value, mon.MinBrightness, mon.MaxBrightness);
            bool ok = SetMonitorBrightness(_handles[monitorIndex].hPhysicalMonitor, clamped);
            if (ok) mon.Brightness = (int)clamped;
            return ok;
        }
    }

    public void SetAllBrightness(int percent)
    {
        if (Monitors.Count == 0) RefreshMonitors();
        foreach (var m in Monitors.Where(x => x.SupportsDdc))
        {
            int target = m.MinBrightness + (int)Math.Round((m.MaxBrightness - m.MinBrightness) * Math.Clamp(percent, 0, 100) / 100.0);
            SetBrightness(m.Index, target);
        }
    }

    private void CheckNightSchedule()
    {
        var s = _settings.Current;
        if (!s.EnableDdcBrightness || !s.EnableNightDimSchedule) return;
        int hr = DateTime.Now.Hour;
        bool isNight = hr >= s.NightDimStartHour || hr < 6;
        if (isNight && !_nightApplied)
        {
            _nightApplied = true;
            SetAllBrightness(s.NightDimBrightness);
        }
        else if (!isNight && _nightApplied)
        {
            _nightApplied = false;
            SetAllBrightness(s.DayBrightness);
        }
    }

    private void ReleaseHandlesLocked()
    {
        if (_handles.Count > 0)
        {
            try { DestroyPhysicalMonitors((uint)_handles.Count, _handles.ToArray()); } catch { }
            _handles.Clear();
        }
    }

    public void Dispose()
    {
        _scheduleTimer.Stop();
        _scheduleTimer.Dispose();
        lock (_lock) ReleaseHandlesLocked();
    }
}
