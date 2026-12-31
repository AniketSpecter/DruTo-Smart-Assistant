using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using AniketTools.Models;

namespace AniketTools.Services;

/// <summary>
/// Taskbar Studio engine (built-in TranslucentTB replacement for Windows 10 & Windows 11 22H2–26H2):
/// 1) Loads our lightweight native XAML TAP (DruToTaskbarTap.dll) via Microsoft's official
///    Windows.UI.Xaml.dll InitializeXamlDiagnosticsEx API to cleanly hide Windows 11's XAML
///    BackgroundFill & BackgroundStroke elements (and auto-restore them on disable, exit, or crash).
/// 2) Applies Clear / Blur / Acrylic / Opaque / Normal window composition across all monitors
///    with per-state dynamic switching (Desktop, Maximized, Start/Search, Battery Saver),
///    theme-accent sync, Explorer restart recovery, and conflict detection.
/// </summary>
public class TaskbarStyleService : IDisposable
{
    #region Native Interop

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

    [StructLayout(LayoutKind.Sequential)]
    private struct TapSharedState
    {
        public uint Version;
        public uint HideBackground;
        public uint HideStroke;
        public uint HostPid;
        public uint TapAlive;
        public uint FoundElements;
        public uint UnloadRequested;
        public uint Reserved;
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

    [DllImport("Windows.UI.Xaml.dll", CharSet = CharSet.Unicode)]
    private static extern int InitializeXamlDiagnosticsEx(
        string endPointName,
        uint pid,
        string wszDllXamlDiagnostics,
        string wszTAPDllName,
        ref Guid tapClsid,
        string wszInitializationData);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int DWMWA_CLOAKED = 14;
    private const int WCA_ACCENT_POLICY = 19;

    private const int ACCENT_DISABLED = 0;
    private const int ACCENT_GRADIENT = 1;
    private const int ACCENT_TRANSPARENTGRADIENT = 2;
    private const int ACCENT_BLURBEHIND = 3;
    private const int ACCENT_ACRYLICBLURBEHIND = 4;

    private const string SharedMemName = @"Local\DruTo_TaskbarTap_State_v1";
    private const string StateEventName = @"Local\DruTo_TaskbarTap_Event_v1";
    private static readonly Guid TapClsid = new("D7A91E42-6F38-4C1B-9A25-8E31D7003112");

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

    private MemoryMappedFile? _tapMmf;
    private MemoryMappedViewAccessor? _tapAccessor;
    private EventWaitHandle? _tapEvent;
    private uint _attachedExplorerPid;
    private DateTime _lastTapAttempt = DateTime.MinValue;
    private bool _lastHideXaml;

    private DateTime _lastForce = DateTime.MinValue;
    private DateTime _lastConflictCheck = DateTime.MinValue;
    private bool _active;
    private bool _busy;
    private string _lastStatus = "";

    public string ActiveStateName { get; private set; } = "Off";
    public string ActiveModeName { get; private set; } = "Windows Default";
    public string? ConflictingTool { get; private set; }
    public int TaskbarCount { get; private set; }
    public bool IsXamlTapConnected { get; private set; }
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
            if (_active || IsXamlTapConnected) RestoreAllLocked();
            Publish("Off", "Windows Default", "Taskbar Studio is off — Windows default taskbar.");
            return;
        }

        if ((DateTime.UtcNow - _lastConflictCheck).TotalSeconds >= 3 || force)
        {
            _lastConflictCheck = DateTime.UtcNow;
            ConflictingTool = ConflictProcessNames.FirstOrDefault(n => Process.GetProcessesByName(n).Length > 0);
        }

        if (ConflictingTool != null && !s.TaskbarOverrideOtherTools)
        {
            if (_active || IsXamlTapConnected) RestoreAllLocked();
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
        bool anyStyled = false;

        foreach (var tray in trays)
        {
            IntPtr mon = MonitorFromWindow(tray, 2);
            string name = "Desktop";
            TaskbarStateStyle style = s.TaskbarDesktop;

            if (startOpen && s.TaskbarStartMenu.Enabled) { name = "Start / Search"; style = s.TaskbarStartMenu; }
            else if (maximizedMonitors.Contains(mon) && s.TaskbarMaximized.Enabled) { name = "Window maximized"; style = s.TaskbarMaximized; }
            else if (batterySaver && s.TaskbarBatterySaver.Enabled) { name = "Battery saver"; style = s.TaskbarBatterySaver; }

            if (tray == trays[0]) { stateName = name; shownStyle = style; }
            if (style.Mode != TaskbarAppearance.Normal) anyStyled = true;

            var (accent, color) = BuildAccent(style, s);
            if (forceNow || !_applied.TryGetValue(tray, out var prev) || prev.State != accent || prev.Color != color)
            {
                ApplyAccent(tray, accent, color);
                _applied[tray] = (accent, color);
            }
        }

        // Attach & update our native Windows 11 XAML TAP so Windows 11's BackgroundFill/Stroke never blocks Clear/Blur/Acrylic!
        EnsureXamlTapAndSyncLocked(trays[0], hideXamlBackground: anyStyled);

        foreach (var dead in _applied.Keys.Where(k => !trays.Contains(k)).ToList()) _applied.Remove(dead);

        _active = true;
        TaskbarCount = trays.Count;
        string engineTag = IsXamlTapConnected ? "Win11 XAML Engine" : "Win32 Composition";
        string tool = ConflictingTool != null ? $" • taking over from {ConflictingTool}" : "";
        Publish(stateName, shownStyle.Mode.ToString(), $"Active ({engineTag}) — {stateName}: {shownStyle.Mode} on {trays.Count} taskbar(s){tool}.");
    }

    #region Native Windows 11 XAML TAP Host (DruToTaskbarTap.dll)

    private static string? FindTapDllPath()
    {
        string baseDir = AppContext.BaseDirectory;
        string[] candidates =
        {
            Path.Combine(baseDir, "DruToTaskbarTap.dll"),
            Path.Combine(baseDir, "native", "DruToTaskbarTap", "bin", "x64", "DruToTaskbarTap.dll")
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private void EnsureSharedMemLocked()
    {
        if (_tapMmf == null)
            _tapMmf = MemoryMappedFile.CreateOrOpen(SharedMemName, 64);
        if (_tapAccessor == null)
            _tapAccessor = _tapMmf.CreateViewAccessor(0, 64);
        if (_tapEvent == null)
            _tapEvent = new EventWaitHandle(false, EventResetMode.AutoReset, StateEventName);
    }

    private void EnsureXamlTapAndSyncLocked(IntPtr mainTray, bool hideXamlBackground)
    {
        try
        {
            GetWindowThreadProcessId(mainTray, out uint explorerPid);
            if (explorerPid <= 4) return;

            EnsureSharedMemLocked();

            // Check if TAP is already alive for this explorer.exe instance
            _tapAccessor!.Read(0, out TapSharedState st);
            bool aliveForCurrentExplorer = st.TapAlive == 1 && _attachedExplorerPid == explorerPid;

            if (!aliveForCurrentExplorer && (DateTime.UtcNow - _lastTapAttempt).TotalSeconds >= 5)
            {
                _lastTapAttempt = DateTime.UtcNow;
                string? dllPath = FindTapDllPath();
                if (!string.IsNullOrEmpty(dllPath))
                {
                    st = new TapSharedState
                    {
                        Version = 1,
                        HideBackground = hideXamlBackground ? 1u : 0u,
                        HideStroke = hideXamlBackground ? 1u : 0u,
                        HostPid = (uint)Environment.ProcessId,
                        TapAlive = 0,
                        FoundElements = 0,
                        UnloadRequested = 0
                    };
                    _tapAccessor.Write(0, ref st);

                    Guid clsid = TapClsid;
                    for (int i = 1; i <= 15; i++)
                    {
                        int hr = InitializeXamlDiagnosticsEx($"VisualDiagConnection{i}", explorerPid, "", dllPath, ref clsid, "");
                        if (hr == 0)
                        {
                            _attachedExplorerPid = explorerPid;
                            _lastHideXaml = hideXamlBackground;
                            break;
                        }
                    }

                    // Read back alive status briefly
                    _tapAccessor.Read(0, out st);
                    aliveForCurrentExplorer = st.TapAlive == 1 || _attachedExplorerPid == explorerPid;
                }
            }

            IsXamlTapConnected = aliveForCurrentExplorer;

            if (aliveForCurrentExplorer && (_lastHideXaml != hideXamlBackground || st.HideBackground != (hideXamlBackground ? 1u : 0u)))
            {
                st.Version = 1;
                st.HideBackground = hideXamlBackground ? 1u : 0u;
                st.HideStroke = hideXamlBackground ? 1u : 0u;
                st.HostPid = (uint)Environment.ProcessId;
                st.UnloadRequested = 0;
                _tapAccessor.Write(0, ref st);
                _tapEvent?.Set();
                _lastHideXaml = hideXamlBackground;
            }
        }
        catch
        {
            IsXamlTapConnected = false;
        }
    }

    private void SignalTapRestoreLocked(bool unload)
    {
        try
        {
            if (_tapAccessor != null)
            {
                _tapAccessor.Read(0, out TapSharedState st);
                st.HideBackground = 0;
                st.HideStroke = 0;
                st.UnloadRequested = unload ? 1u : 0u;
                _tapAccessor.Write(0, ref st);
                _tapEvent?.Set();
                _lastHideXaml = false;
            }
        }
        catch { }

        if (unload)
        {
            IsXamlTapConnected = false;
            _attachedExplorerPid = 0;
        }
    }

    #endregion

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

    #region Style → Accent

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

    #region State Detection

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

    #region Restore & Cleanup

    private void RestoreAllLocked(bool unloadTap = false)
    {
        SignalTapRestoreLocked(unloadTap);
        var targets = GetTrayWindows(true);
        foreach (var t in targets) ApplyAccent(t, ACCENT_DISABLED, 0);
        _applied.Clear();
        _active = false;
        try { SendMessageTimeout(new IntPtr(0xffff), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 1000, out _); } catch { }
    }

    public void RestoreNow()
    {
        lock (_lock) { RestoreAllLocked(unloadTap: false); }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        try { lock (_lock) { RestoreAllLocked(unloadTap: true); } } catch { }
        try { Thread.Sleep(150); } catch { }
        try { _tapAccessor?.Dispose(); } catch { }
        try { _tapMmf?.Dispose(); } catch { }
        try { _tapEvent?.Dispose(); } catch { }
    }

    #endregion
}
