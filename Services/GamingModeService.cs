using System.Diagnostics;
using AniketTools.Interop;
using AniketTools.Models;
using Forms = System.Windows.Forms;

namespace AniketTools.Services;

public class GamingModeService : IDisposable
{
    private static readonly HashSet<string> KnownGameProcessHints = new(StringComparer.OrdinalIgnoreCase)
    {
        "valorant-win64-shipping", "cs2", "csgo", "gta5", "gtav", "rdr2", "cyberpunk2077",
        "eldenring", "fortniteclient-win64-shipping", "r5apex", "cod", "modernwarfare",
        "overwatch", "dota2", "league of legends", "minecraft", "javaw", "genshinimpact",
        "starrail", "pubg", "tslgame", "forzahorizon5", "f1_24", "f1_23", "ac_client",
        "witcher3", "bg3", "bg3_dx11", "helldivers2", "palworld", "rocketleague",
        "destiny2", "rainbow6", "warframe", "bf2042", "fc24", "fc25", "sekiro", "godofwar",
        "spider-man", "hollow_knight", "hades", "stardew valley", "terraria", "robloxplayerbeta"
    };

    private static readonly HashSet<string> NonGameFullscreenProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "applicationframehost", "shellexperiencehost", "searchhost",
        "startmenuexperiencehost", "lockapp", "anikettools", "mstsc", "chrome", "msedge",
        "firefox", "brave", "opera", "code", "devenv", "vlc", "mpv", "discord", "obs64"
    };

    private readonly SettingsService _settings;
    private readonly SystemMonitorService _monitor;
    private readonly PowerCaffeineService _power;
    private readonly SoundAndMusicService _music;
    private readonly NvidiaNvmlService _nvml;
    private readonly HardwareSensorService _hwSensors;
    private readonly FpsMonitorService _fps;
    private readonly System.Timers.Timer _timer;

    private DateTime? _sessionStart;
    private double _fpsSum;
    private int _fpsSamples;
    private double _peakFps;
    private double _peakGpuTemp;
    private double _peakCpuTemp;
    private bool _autoActivated;
    private bool _musicWasPlayingBeforeGame;
    private bool _caffeineWasActiveBeforeGame;
    private DateTime _lastThermalAlert = DateTime.MinValue;
    private int _detectCooldownTicks;

    public bool IsGamingModeActive { get; private set; }
    public GamingTelemetrySnapshot Latest { get; private set; } = new();
    public FpsMonitorService FpsService => _fps;

    public event Action<GamingTelemetrySnapshot>? TelemetryUpdated;
    public event Action<bool, string>? ModeChanged; // isGaming, activeGameName
    public event Action<string, string>? ThermalAlertTriggered;

    public GamingModeService(
        SettingsService settings,
        SystemMonitorService monitor,
        PowerCaffeineService power,
        SoundAndMusicService music)
    {
        _settings = settings;
        _monitor = monitor;
        _power = power;
        _music = music;

        _nvml = new NvidiaNvmlService();
        _hwSensors = new HardwareSensorService();
        _fps = new FpsMonitorService();
        _fps.Start();

        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += (_, _) => SampleTick();
    }

    public void Start()
    {
        SampleTick();
        _timer.Start();
    }

    public void SetGamingMode(bool enable, string? detectedGame = null, bool isAuto = false)
    {
        if (IsGamingModeActive == enable) return;

        IsGamingModeActive = enable;
        _autoActivated = enable && isAuto;
        var s = _settings.Current;

        if (enable)
        {
            _sessionStart = DateTime.Now;
            _fpsSum = 0;
            _fpsSamples = 0;
            _peakFps = 0;
            _peakGpuTemp = 0;
            _peakCpuTemp = 0;

            // Apply configured Gaming Boosters
            if (s.GamingBoostHighPerfPower)
                PowerCaffeineService.SetPowerPlan("high");

            _caffeineWasActiveBeforeGame = _power.IsCaffeineActive;
            if (!_caffeineWasActiveBeforeGame)
                _power.EnableCaffeine(null);

            _musicWasPlayingBeforeGame = s.EnableAmbientMusic;
            if (s.GamingAutoMuteAmbientMusic && _musicWasPlayingBeforeGame)
                _music.StopMusic();

            if (s.GamingAutoTrimRam)
                _ = Task.Run(Win32Helper.TrimSystemRam);
        }
        else
        {
            _sessionStart = null;
            _autoActivated = false;

            if (s.GamingBoostHighPerfPower)
                PowerCaffeineService.SetPowerPlan("balanced");

            if (!_caffeineWasActiveBeforeGame && _power.IsCaffeineActive)
                _power.DisableCaffeine();

            if (s.GamingAutoMuteAmbientMusic && _musicWasPlayingBeforeGame)
                _music.ApplySettings();
        }

        string gameLabel = string.IsNullOrWhiteSpace(detectedGame)
            ? (enable ? "Gaming Session" : "Desktop")
            : detectedGame;

        Latest.IsGamingModeActive = enable;
        Latest.ActiveGameName = gameLabel;
        ModeChanged?.Invoke(enable, gameLabel);
        SampleTick();
    }

    public void ToggleGamingMode() => SetGamingMode(!IsGamingModeActive);

    public static void RestartAsAdministrator()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exe)) return;
            Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                Verb = "runas"
            });
        }
        catch { }
    }

    private void SampleTick()
    {
        try
        {
            // 1. Detect foreground process for FPS target & optional Game Auto-Detect
            var (fgPid, fgName, isFullscreenGame) = InspectForegroundApp();
            if (fgPid > 4) _fps.SetTargetProcessId(fgPid);

            if (_settings.Current.AutoDetectGames)
            {
                if (isFullscreenGame && !IsGamingModeActive)
                {
                    _detectCooldownTicks++;
                    if (_detectCooldownTicks >= 2)
                    {
                        _detectCooldownTicks = 0;
                        SetGamingMode(true, fgName, isAuto: true);
                    }
                }
                else if (!isFullscreenGame && IsGamingModeActive && _autoActivated)
                {
                    _detectCooldownTicks++;
                    if (_detectCooldownTicks >= 6)
                    {
                        _detectCooldownTicks = 0;
                        SetGamingMode(false, "Desktop", isAuto: true);
                    }
                }
                else
                {
                    _detectCooldownTicks = 0;
                }
            }

            // 2. Read Hardware Sensors
            var gpu = _nvml.Read();
            var hw = _hwSensors.Read();
            var sys = _monitor.Latest;
            var (fps, low1, ftMs) = _fps.SampleCurrentFps();

            double? gpuTemp = gpu.Available ? gpu.TempC : hw.FallbackGpuTempC;
            double gpuLoad = gpu.Available ? gpu.LoadPercent : hw.FallbackGpuLoad;
            string gpuName = gpu.Available ? gpu.Name : (hw.HasFallbackGpu ? hw.FallbackGpuName : "GPU");
            double? cpuTemp = hw.CpuTempC ?? sys.CpuTempC;

            // Update session stats
            if (IsGamingModeActive)
            {
                if (fps > 1)
                {
                    _fpsSum += fps;
                    _fpsSamples++;
                    if (fps > _peakFps) _peakFps = fps;
                }
                if (gpuTemp.HasValue && gpuTemp.Value > _peakGpuTemp) _peakGpuTemp = gpuTemp.Value;
                if (cpuTemp.HasValue && cpuTemp.Value > _peakCpuTemp) _peakCpuTemp = cpuTemp.Value;

                CheckThermalAlerts(gpuTemp, cpuTemp);
            }

            var snap = new GamingTelemetrySnapshot
            {
                IsGamingModeActive = IsGamingModeActive,
                ActiveGameName = IsGamingModeActive
                    ? (isFullscreenGame ? fgName : (string.IsNullOrWhiteSpace(Latest.ActiveGameName) ? "Gaming Session" : Latest.ActiveGameName))
                    : "Normal Mode",
                SessionDuration = _sessionStart.HasValue ? DateTime.Now - _sessionStart.Value : TimeSpan.Zero,

                IsEtwFpsActive = _fps.IsEtwRunning,
                CurrentFps = fps,
                OnePercentLowFps = low1,
                FrameTimeMs = ftMs,
                PeakFps = _peakFps,
                AvgFps = _fpsSamples > 0 ? Math.Round(_fpsSum / _fpsSamples, 0) : 0,

                HasGpuTelemetry = gpu.Available || hw.HasFallbackGpu,
                GpuName = gpuName,
                GpuTempC = gpuTemp,
                GpuLoadPercent = Math.Round(gpuLoad, 0),
                GpuVramUsedGb = gpu.VramUsedGb,
                GpuVramTotalGb = gpu.VramTotalGb,
                GpuCoreClockMhz = gpu.CoreClockMhz,
                GpuMemClockMhz = gpu.MemClockMhz,
                GpuPowerWatts = gpu.Available ? gpu.PowerWatts : null,
                GpuFanPercent = gpu.Available ? gpu.FanPercent : null,

                CpuName = hw.CpuName,
                CpuTempC = cpuTemp,
                CpuLoadPercent = Math.Round(sys.CpuPercent, 0),
                CpuClockMhz = hw.CpuClockMhz,
                CpuPowerWatts = hw.CpuPowerWatts,

                RamUsedGb = sys.RamUsedGb,
                RamTotalGb = sys.RamTotalGb,
                RamPercent = sys.RamPercent,
                PingMs = sys.PingMs,
                DownloadFormatted = sys.DownloadFormatted,
                UploadFormatted = sys.UploadFormatted,

                PeakGpuTempC = _peakGpuTemp,
                PeakCpuTempC = _peakCpuTemp,
                IsElevatedAdmin = Win32Helper.IsRunningAsAdministrator()
            };

            Latest = snap;
            TelemetryUpdated?.Invoke(snap);
        }
        catch { }
    }

    private void CheckThermalAlerts(double? gpuTemp, double? cpuTemp)
    {
        var s = _settings.Current;
        if (!s.GamingThermalAlert) return;
        if ((DateTime.Now - _lastThermalAlert).TotalMinutes < 5) return;

        if (gpuTemp.HasValue && gpuTemp.Value >= s.GpuThermalAlertC)
        {
            _lastThermalAlert = DateTime.Now;
            ThermalAlertTriggered?.Invoke("High GPU Temperature", $"GPU reached {gpuTemp.Value:0}°C (threshold {s.GpuThermalAlertC:0}°C).");
        }
        else if (cpuTemp.HasValue && cpuTemp.Value >= s.CpuThermalAlertC)
        {
            _lastThermalAlert = DateTime.Now;
            ThermalAlertTriggered?.Invoke("High CPU Temperature", $"CPU reached {cpuTemp.Value:0}°C (threshold {s.CpuThermalAlertC:0}°C).");
        }
    }

    private static (int Pid, string Name, bool IsFullscreenGame) InspectForegroundApp()
    {
        try
        {
            IntPtr hwnd = Win32Helper.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return (0, "", false);

            Win32Helper.GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid <= 4) return (0, "", false);

            using var proc = Process.GetProcessById((int)pid);
            string name = proc.ProcessName;

            if (KnownGameProcessHints.Contains(name))
                return ((int)pid, name, true);

            if (NonGameFullscreenProcesses.Contains(name))
                return ((int)pid, name, false);

            // Check if window spans full screen monitor (likely fullscreen / borderless game)
            if (Win32Helper.GetWindowRect(hwnd, out var rect))
            {
                var screen = Forms.Screen.FromHandle(hwnd).Bounds;
                int w = rect.Right - rect.Left;
                int h = rect.Bottom - rect.Top;
                bool coversScreen = w >= screen.Width - 2 && h >= screen.Height - 2;
                // Only treat as game if covering full screen AND using substantial GPU/RAM (>350MB)
                if (coversScreen && proc.WorkingSet64 > 350L * 1024 * 1024)
                    return ((int)pid, name, true);
            }

            return ((int)pid, name, false);
        }
        catch
        {
            return (0, "", false);
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        if (IsGamingModeActive) SetGamingMode(false);
        _fps.Dispose();
        _hwSensors.Dispose();
        _nvml.Dispose();
    }
}
