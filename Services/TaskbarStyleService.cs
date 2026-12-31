using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using AniketTools.Models;

namespace AniketTools.Services;

/// <summary>
/// Taskbar Studio engine (built-in "TranslucentTB"): makes the Windows 10/11 taskbar Clear / Blur / Acrylic / Opaque
/// using the same window-composition accent API Windows' own Settings uses, with per-state styles
/// (Desktop, Maximized window, Start/Search open, Battery saver), multi-monitor support, theme-accent sync,
/// automatic recovery after explorer.exe restarts, safe restore on exit, and conflict detection with other taskbar tools.
/// </summary>
public class TaskbarStyleService : IDisposable
{
    #region Native

    [StructLayout(LayoutKind.Sequential)]
    private struct ACCENT_POLICY { public int AccentState; public int AccentFlags; public uint GradientColor; public int AnimationId; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WCA_DATA { public int Attribute; public IntPtr Data; public int SizeOfData; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WCA_DATA data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string? cls, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? cls, string? title);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr result);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int DWMWA_CLOAKED = 14;
    private const int WCA_ACCENT_POLICY = 19;

    private const int ACCENT_DISABLED = 0;
    private const int ACCENT_GRADIENT = 1;
    private const int ACCENT_TRANSPARENTGRADIENT = 2;
    private const int ACCENT_BLURBEHIND = 3;
    private const int ACCENT_ACRYLICBLURBEHIND = 4;

    private static readonly string[] ConflictProcessNames =
    {
        "TranslucentTB", "ExplorerBlurMica", "TaskbarX", "MicaForEveryone", "windhawk", "TaskbarTools", "RoundedTB"
    };

    private static readonly HashSet<string> StartProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI"
    };

    private static readonly HashSet<string> IgnoredMaximizedClasses = new(StringComparer.Ordinal)
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow"
    };

    #endregion

    private readonly SettingsService _settings;
    private readonly System.Timers.Timer _timer;
    private readonly Dictionary<IntPtr, (int State, uint Color)> _applied = new();
    private readonly object _lock = new();
    private DateTime _lastForce = DateTime.MinValue;
    private DateTime _lastConflictCheck = DateTime.MinValue;
    private bool _active;
    private bool _busy;
    private string _lastStatus = "";

    public string ActiveStateName { get; private set; } = "Off";
    public string ActiveModeName { get; private set; } = "Windows Default";
    public string? ConflictingTool { get; private set; }
    public int TaskbarCount { get; private set; }
    public string StatusText { get; private set; } = "Taskbar Studio is off — Windows default taskbar.";

    public event Action? StatusChanged;

    public TaskbarStyleService(SettingsService settings)
    {
        _settings = settings;
        _timer = new System.Timers.Timer(450) { AutoReset = true };
        _timer.Elapsed += (_, _) => Tick(false);
    }

    public void Start()
    {
        _timer.Start();
        ApplySettingsNow();
    }

    public void ApplySettingsNow() => Task.Run(() => Tick(true));

    public static string DescribeConflictAdvice(string tool) =>
        $"{tool} is already controlling the taskbar. Pause/exit it (or tick \"Take over\") — two tools fighting over the taskbar causes flicker.";

    private void Tick(bool force)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            lock (_lock) TickLocked(force);
        }
        catch { }
        finally { _busy = false; }
    }

    private void TickLocked(bool force)
    {
        var s = _settings.Current;

        if (!s.EnableTaskbarStyle)
        {
            if (_active) RestoreAllLocked();
            Publish("Off", "Windows Default", "Taskbar Studio is off — Windows default taskbar.");
            return;
        }

        // Detect other tools fighting for the taskbar (checked every 3 s - process listing is not free)
        if ((DateTime.UtcNow - _lastConflictCheck).TotalSeconds >= 3 || force)
        {
            _lastConflictCheck = DateTime.UtcNow;
            ConflictingTool = ConflictProcessNames.FirstOrDefault(n => Process.GetProcessesByName(n).Length > 0);
        }

        if (ConflictingTool != null && !s.TaskbarOverrideOtherTools)
        {
            if (_active) RestoreAllLocked();
            Publish("Paused", "—", DescribeConflictAdvice(ConflictingTool));
            return;
        }

        var trays = GetTrayWindows(s.TaskbarAllMonitors);
        if (trays.Count == 0)
        {
            Publish("Waiting", "—", "Waiting for the Windows taskbar (explorer.exe) to start…");
            return;
        }

        bool startOpen = IsStartOrSearchOpen();
        bool batterySaver = IsBatterySaverOn();
        var maximizedMonitors = GetMaximizedMonitors();
        bool forceNow = force || (DateTime.UtcNow - _lastForce).TotalSeconds >= 2.5;
        if (forceNow) _lastForce = DateTime.UtcNow;

        string stateName = "Desktop";
        TaskbarStateStyle shownStyle = s.TaskbarDesktop;

        foreach (var tray in trays)
        {
            IntPtr mon = MonitorFromWindow(tray, 2);
            string name = "Desktop";
            TaskbarStateStyle style = s.TaskbarDesktop;

            if (startOpen && s.TaskbarStartMenu.Enabled) { name = "Start / Search"; style = s.TaskbarStartMenu; }
            else if (maximizedMonitors.Contains(mon) && s.TaskbarMaximized.Enabled) { name = "Window maximized"; style = s.TaskbarMaximized; }
            else if (batterySaver && s.TaskbarBatterySaver.Enabled) { name = "Battery saver"; style = s.TaskbarBatterySaver; }

            if (tray == trays[0]) { stateName = name; shownStyle = style; }

            var (accent, color) = BuildAccent(style, s);
            if (forceNow || !_applied.TryGetValue(tray, out var prev) || prev.State != accent || prev.Color != color)
            {
                ApplyAccent(tray, accent, color);
                _applied[tray] = (accent, color);
            }
        }

        // forget closed taskbars
        foreach (var dead in _applied.Keys.Where(k => !trays.Contains(k)).ToList()) _applied.Remove(dead);

        _active = true;
        TaskbarCount = trays.Count;
        string tool = ConflictingTool != null ? $" • taking over from {ConflictingTool}" : "";
        Publish(stateName, shownStyle.Mode.ToString(), $"Active — {stateName} style: {shownStyle.Mode} on {trays.Count} taskbar(s){tool}.");
    }

    private void Publish(string state, string mode, string status)
    {
        ActiveStateName = state;
        ActiveModeName = mode;
        StatusText = status;
        if (status != _lastStatus)
        {
            _lastStatus = status;
            try { StatusChanged?.Invoke(); } catch { }
        }
    }

    #region Style → accent

    private static (int Accent, uint AbgrColor) BuildAccent(TaskbarStateStyle style, AppSettings s)
    {
        Color c = s.TaskbarAutoThemeColor ? ThemeService.CurrentAccent : ThemeService.ParseColor(style.ColorHex, Colors.Black);
        int op = Math.Clamp(style.Opacity, 0, 100);
        byte a = (byte)Math.Round(op * 255 / 100.0);

        return style.Mode switch
        {
            TaskbarAppearance.Normal => (ACCENT_DISABLED, 0u),
            TaskbarAppearance.Clear => (ACCENT_TRANSPARENTGRADIENT, Abgr(a, c)),
            TaskbarAppearance.Blur => (ACCENT_BLURBEHIND, Abgr(a, c)),
            TaskbarAppearance.Acrylic => (ACCENT_ACRYLICBLURBEHIND, Abgr(Math.Max((byte)1, a), c)),
            TaskbarAppearance.Opaque => (ACCENT_GRADIENT, Abgr(255, c)),
            _ => (ACCENT_DISABLED, 0u)
        };
    }

    private static uint Abgr(byte a, Color c) => ((uint)a << 24) | ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;

    private static void ApplyAccent(IntPtr hwnd, int accent, uint abgr)
    {
        var policy = new ACCENT_POLICY { AccentState = accent, AccentFlags = 2, GradientColor = abgr, AnimationId = 0 };
        int size = Marshal.SizeOf(policy);
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WCA_DATA { Attribute = WCA_ACCENT_POLICY, Data = ptr, SizeOfData = size };
            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally { Marshal.FreeHGlobal(ptr); }
    }

    #endregion

    #region State detection

    private static List<IntPtr> GetTrayWindows(bool allMonitors)
    {
        var list = new List<IntPtr>();
        IntPtr main = FindWindow("Shell_TrayWnd", null);
        if (main != IntPtr.Zero) list.Add(main);
        if (allMonitors)
        {
            IntPtr sec = IntPtr.Zero;
            while ((sec = FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                list.Add(sec);
        }
        return list;
    }

    private static bool IsStartOrSearchOpen()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            GetWindowThreadProcessId(fg, out uint pid);
            if (pid <= 4) return false;
            using var p = Process.GetProcessById((int)pid);
            return StartProcessNames.Contains(p.ProcessName);
        }
        catch { return false; }
    }

    private static bool IsBatterySaverOn()
    {
        try { return GetSystemPowerStatus(out var st) && (st.SystemStatusFlag & 1) == 1; }
        catch { return false; }
    }

    private static HashSet<IntPtr> GetMaximizedMonitors()
    {
        var set = new HashSet<IntPtr>();
        var sb = new StringBuilder(64);
        EnumWindows((h, _) =>
        {
            try
            {
                if (!IsWindowVisible(h) || IsIconic(h) || !IsZoomed(h)) return true;
                if ((GetWindowLong(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return true;
                if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
                sb.Clear();
                GetClassName(h, sb, sb.Capacity);
                if (IgnoredMaximizedClasses.Contains(sb.ToString())) return true;
                set.Add(MonitorFromWindow(h, 2));
            }
            catch { }
            return true;
        }, IntPtr.Zero);
        return set;
    }

    #endregion

    #region Restore

    private void RestoreAllLocked()
    {
        var targets = GetTrayWindows(true);
        foreach (var t in targets) ApplyAccent(t, ACCENT_DISABLED, 0);
        _applied.Clear();
        _active = false;
        try { SendMessageTimeout(new IntPtr(0xffff), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 1000, out _); } catch { }
    }

    public void RestoreNow()
    {
        lock (_lock) { if (_active) RestoreAllLocked(); }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        try { lock (_lock) { if (_active) RestoreAllLocked(); } } catch { }
    }

    #endregion
}
