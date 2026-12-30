using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using AniketTools.Interop;
using AniketTools.Models;
using Forms = System.Windows.Forms;

namespace AniketTools.Services;

public class SystemMonitorService : IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly System.Timers.Timer _timer;
    private readonly string _usageFilePath;

    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasCpuBaseline;

    private long _prevBytesReceived;
    private long _prevBytesSent;
    private DateTime _prevSampleTime = DateTime.UtcNow;
    private bool _hasNetBaseline;

    private long _sessionReceived;
    private long _sessionSent;
    private double _peakDownload;
    private double _peakUpload;

    private int _tickCount;
    private double? _lastTempC;
    private int? _lastPingMs;
    private bool _pingInFlight;

    private List<DiskDriveStat> _cachedDrives = new();
    private List<ProcessUsageItem> _cachedTopMem = new();
    private List<ProcessUsageItem> _cachedTopCpu = new();
    private readonly Dictionary<int, (TimeSpan CpuTime, DateTime Timestamp)> _prevProcCpu = new();

    private Dictionary<string, DailyUsageRecord> _dailyUsage = new();

    public SystemStatsSnapshot Latest { get; private set; } = new();
    public bool DetailedTelemetryActive { get; set; } // Throttle heavy OS process scans when Flyout is hidden!
    public Queue<double> DownloadHistoryKb { get; } = new();
    public Queue<double> UploadHistoryKb { get; } = new();
    public Queue<double> CpuHistory { get; } = new();

    public event Action<SystemStatsSnapshot>? StatsUpdated;

    public SystemMonitorService(SettingsService settingsService)
    {
        _settingsService = settingsService;
        _usageFilePath = Path.Combine(settingsService.DataDirectory, "network_usage.json");
        LoadUsageHistory();

        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += (_, _) => Sample();
    }

    public void Start()
    {
        Sample();
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        SaveUsageHistory();
    }

    public void ResetTodayUsage()
    {
        string todayKey = DateTime.Today.ToString("yyyy-MM-dd");
        _dailyUsage[todayKey] = new DailyUsageRecord { DateKey = todayKey };
        _sessionReceived = 0;
        _sessionSent = 0;
        _peakDownload = 0;
        _peakUpload = 0;
        SaveUsageHistory();
    }

    public bool TryKillProcess(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.Kill();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void LoadUsageHistory()
    {
        try
        {
            if (File.Exists(_usageFilePath))
            {
                var json = File.ReadAllText(_usageFilePath);
                var list = JsonSerializer.Deserialize<List<DailyUsageRecord>>(json);
                if (list != null)
                {
                    _dailyUsage = list
                        .Where(r => !string.IsNullOrWhiteSpace(r.DateKey))
                        .GroupBy(r => r.DateKey)
                        .ToDictionary(g => g.Key, g => g.First());
                }
            }
        }
        catch
        {
            _dailyUsage = new();
        }
    }

    private void SaveUsageHistory()
    {
        try
        {
            var cutoff = DateTime.Today.AddDays(-60).ToString("yyyy-MM-dd");
            var trimmed = _dailyUsage.Values
                .Where(r => string.CompareOrdinal(r.DateKey, cutoff) >= 0)
                .OrderBy(r => r.DateKey)
                .ToList();
            var json = JsonSerializer.Serialize(trimmed, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_usageFilePath, json);
        }
        catch { }
    }

    private void Sample()
    {
        try
        {
            var now = DateTime.UtcNow;
            var elapsedSec = Math.Max(0.25, (now - _prevSampleTime).TotalSeconds);
            _prevSampleTime = now;
            _tickCount++;

            // 1. Network Throughput + Active Adapter Intelligence
            long totalRx = 0;
            long totalTx = 0;
            string activeAdapter = "Offline";
            ConnectionKind connKind = ConnectionKind.Offline;
            long linkSpeedMbps = 0;
            string localIp = "--";
            long bestScore = -1;

            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback) continue;

                string descLower = (ni.Description + " " + ni.Name).ToLowerInvariant();
                bool isVirtualNoise = descLower.Contains("vethernet") || descLower.Contains("wsl") || descLower.Contains("vmware") || descLower.Contains("virtualbox") || descLower.Contains("hyper-v");
                bool isVpn = descLower.Contains("vpn") || descLower.Contains("wireguard") || descLower.Contains("tailscale") || descLower.Contains("tap-") || descLower.Contains("tun");

                try
                {
                    var stats = ni.GetIPv4Statistics();
                    if (!isVirtualNoise)
                    {
                        totalRx += stats.BytesReceived;
                        totalTx += stats.BytesSent;
                    }

                    var ipProps = ni.GetIPProperties();
                    var ipv4 = ipProps.UnicastAddresses
                        .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254."));
                    bool hasGateway = ipProps.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);

                    if (ipv4 != null && !isVirtualNoise)
                    {
                        long score = (hasGateway ? 1_000_000_000_000L : 0) + stats.BytesReceived + stats.BytesSent;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            activeAdapter = ni.Name;
                            localIp = ipv4.Address.ToString();
                            linkSpeedMbps = ni.Speed > 0 ? ni.Speed / 1_000_000L : 0;

                            if (isVpn) connKind = ConnectionKind.Vpn;
                            else if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) connKind = ConnectionKind.WiFi;
                            else if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet || ni.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet) connKind = ConnectionKind.Ethernet;
                            else if (descLower.Contains("wwan") || descLower.Contains("cellular") || descLower.Contains("mobile")) connKind = ConnectionKind.MobileHotspot;
                            else connKind = ConnectionKind.Other;
                        }
                    }
                }
                catch { }
            }

            // Native Wi-Fi SSID & Signal quality when connected over Wi-Fi
            string wifiSsid = "";
            int wifiSignal = 0;
            if (connKind == ConnectionKind.WiFi)
            {
                var wifi = Win32Helper.GetActiveWifiInfo();
                if (wifi.Connected)
                {
                    wifiSsid = wifi.Ssid;
                    wifiSignal = wifi.SignalPercent;
                    if (wifi.RxMbps > 0) linkSpeedMbps = wifi.RxMbps;
                }
            }

            double dlSpeed = 0, ulSpeed = 0;
            long deltaRx = 0, deltaTx = 0;

            if (_hasNetBaseline)
            {
                long rawRx = totalRx - _prevBytesReceived;
                long rawTx = totalTx - _prevBytesSent;
                if (rawRx >= 0 && rawRx < 10L * 1024 * 1024 * 1024)
                {
                    deltaRx = rawRx;
                    dlSpeed = rawRx / elapsedSec;
                    _sessionReceived += rawRx;
                    if (dlSpeed > _peakDownload) _peakDownload = dlSpeed;
                }
                if (rawTx >= 0 && rawTx < 10L * 1024 * 1024 * 1024)
                {
                    deltaTx = rawTx;
                    ulSpeed = rawTx / elapsedSec;
                    _sessionSent += rawTx;
                    if (ulSpeed > _peakUpload) _peakUpload = ulSpeed;
                }
            }

            _prevBytesReceived = totalRx;
            _prevBytesSent = totalTx;
            _hasNetBaseline = true;

            // Accumulate daily / monthly persistent data usage
            string todayKey = DateTime.Today.ToString("yyyy-MM-dd");
            if (!_dailyUsage.TryGetValue(todayKey, out var todayRec))
            {
                todayRec = new DailyUsageRecord { DateKey = todayKey };
                _dailyUsage[todayKey] = todayRec;
            }
            todayRec.DownloadBytes += deltaRx;
            todayRec.UploadBytes += deltaTx;
            long deltaCombined = deltaRx + deltaTx;
            if (connKind == ConnectionKind.WiFi) todayRec.WifiBytes += deltaCombined;
            else if (connKind == ConnectionKind.Ethernet) todayRec.EthernetBytes += deltaCombined;
            else todayRec.OtherBytes += deltaCombined;

            if (_tickCount % 30 == 0) SaveUsageHistory();

            string monthPrefix = DateTime.Today.ToString("yyyy-MM");
            long monthTotal = _dailyUsage.Values
                .Where(r => r.DateKey.StartsWith(monthPrefix, StringComparison.Ordinal))
                .Sum(r => r.TotalBytes);

            var last7 = new List<DailyUsageRecord>();
            for (int d = 6; d >= 0; d--)
            {
                string key = DateTime.Today.AddDays(-d).ToString("yyyy-MM-dd");
                last7.Add(_dailyUsage.TryGetValue(key, out var rec)
                    ? rec
                    : new DailyUsageRecord { DateKey = key });
            }

            // 2. Background Ping check every 5 seconds
            if (_settingsService.Current.EnablePingMonitor && _tickCount % 5 == 1 && !_pingInFlight && connKind != ConnectionKind.Offline)
            {
                _pingInFlight = true;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var p = new Ping();
                        var reply = await p.SendPingAsync("1.1.1.1", 1500);
                        _lastPingMs = reply.Status == IPStatus.Success ? (int)reply.RoundtripTime : null;
                    }
                    catch
                    {
                        _lastPingMs = null;
                    }
                    finally
                    {
                        _pingInFlight = false;
                    }
                });
            }
            else if (connKind == ConnectionKind.Offline)
            {
                _lastPingMs = null;
            }

            // 3. CPU via GetSystemTimes
            double cpuPct = 0;
            if (Win32Helper.GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
            {
                ulong idle = idleFt.ToUInt64();
                ulong kernel = kernelFt.ToUInt64();
                ulong user = userFt.ToUInt64();

                if (_hasCpuBaseline)
                {
                    ulong idleDiff = idle - _prevIdle;
                    ulong kernelDiff = kernel - _prevKernel;
                    ulong userDiff = user - _prevUser;
                    ulong total = kernelDiff + userDiff;
                    if (total > 0)
                        cpuPct = Math.Clamp((double)(total - idleDiff) / total * 100.0, 0, 100);
                }
                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;
                _hasCpuBaseline = true;
            }

            // 4. RAM
            var mem = new Win32Helper.MEMORYSTATUSEX();
            double ramTotalGb = 0, ramUsedGb = 0, ramPct = 0;
            if (Win32Helper.GlobalMemoryStatusEx(mem))
            {
                ramTotalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                ramUsedGb = Math.Max(0, ramTotalGb - availGb);
                ramPct = mem.dwMemoryLoad;
            }

            // 5. Battery
            var ps = Forms.SystemInformation.PowerStatus;
            bool hasBattery = (ps.BatteryChargeStatus & Forms.BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f;
            int batPct = hasBattery ? (int)Math.Round(ps.BatteryLifePercent * 100) : 0;
            bool isCharging = ps.PowerLineStatus == Forms.PowerLineStatus.Online;
            int batRemainingMin = ps.BatteryLifeRemaining > 0 ? ps.BatteryLifeRemaining / 60 : -1;

            // 6. Heavy sensors every 4 ticks (Only scan 200+ OS processes when Flyout is open to save CPU/RAM!)
            if (_tickCount == 1 || (_tickCount % 4 == 1 && DetailedTelemetryActive))
            {
                _lastTempC = TryReadAcpiTemperature();
                _cachedDrives = ReadDrives();
                (_cachedTopMem, _cachedTopCpu) = SampleTopProcesses();
            }
            else if (_tickCount % 20 == 1)
            {
                _cachedDrives = ReadDrives();
            }

            var snapshot = new SystemStatsSnapshot
            {
                DownloadBytesPerSec = dlSpeed,
                UploadBytesPerSec = ulSpeed,
                PeakDownloadBytesPerSec = _peakDownload,
                PeakUploadBytesPerSec = _peakUpload,
                ConnectionType = connKind,
                ActiveAdapterName = activeAdapter,
                WifiSsid = wifiSsid,
                WifiSignalPercent = wifiSignal,
                LinkSpeedMbps = linkSpeedMbps,
                LocalIp = localIp,
                PingMs = _lastPingMs,
                TotalSessionDownloadedBytes = _sessionReceived,
                TotalSessionUploadedBytes = _sessionSent,
                TodayDownloadBytes = todayRec.DownloadBytes,
                TodayUploadBytes = todayRec.UploadBytes,
                TodayWifiBytes = todayRec.WifiBytes,
                TodayEthernetBytes = todayRec.EthernetBytes,
                MonthTotalBytes = monthTotal,
                Last7Days = last7,
                CpuPercent = Math.Round(cpuPct, 1),
                RamPercent = Math.Round(ramPct, 1),
                RamUsedGb = Math.Round(ramUsedGb, 1),
                RamTotalGb = Math.Round(ramTotalGb, 1),
                HasBattery = hasBattery,
                BatteryPercent = batPct,
                IsCharging = isCharging,
                BatteryLifeRemainingMinutes = batRemainingMin,
                CpuTempC = _lastTempC,
                SystemUptime = TimeSpan.FromMilliseconds(Environment.TickCount64),
                Drives = _cachedDrives,
                TopMemoryProcesses = _cachedTopMem,
                TopCpuProcesses = _cachedTopCpu
            };

            lock (DownloadHistoryKb)
            {
                DownloadHistoryKb.Enqueue(dlSpeed / 1024.0);
                while (DownloadHistoryKb.Count > 45) DownloadHistoryKb.Dequeue();
            }
            lock (UploadHistoryKb)
            {
                UploadHistoryKb.Enqueue(ulSpeed / 1024.0);
                while (UploadHistoryKb.Count > 45) UploadHistoryKb.Dequeue();
            }
            lock (CpuHistory)
            {
                CpuHistory.Enqueue(cpuPct);
                while (CpuHistory.Count > 45) CpuHistory.Dequeue();
            }

            Latest = snapshot;
            StatsUpdated?.Invoke(snapshot);
        }
        catch { }
    }

    private static List<DiskDriveStat> ReadDrives()
    {
        var list = new List<DiskDriveStat>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (!d.IsReady || d.DriveType != DriveType.Fixed) continue;
                double totalGb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
                double freeGb = d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                list.Add(new DiskDriveStat
                {
                    Name = d.Name.TrimEnd('\\'),
                    Label = string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel,
                    TotalGb = Math.Round(totalGb, 1),
                    UsedGb = Math.Round(Math.Max(0, totalGb - freeGb), 1)
                });
            }
        }
        catch { }
        return list;
    }

    private (List<ProcessUsageItem> TopMem, List<ProcessUsageItem> TopCpu) SampleTopProcesses()
    {
        var items = new List<ProcessUsageItem>();
        var now = DateTime.UtcNow;
        int cores = Math.Max(1, Environment.ProcessorCount);
        var alivePids = new HashSet<int>();

        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.Id <= 4) continue;
                alivePids.Add(p.Id);
                double memMb = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                double cpuPct = 0;

                try
                {
                    var totalCpu = p.TotalProcessorTime;
                    if (_prevProcCpu.TryGetValue(p.Id, out var prev))
                    {
                        double elapsedMs = (now - prev.Timestamp).TotalMilliseconds;
                        if (elapsedMs > 200)
                        {
                            double usedMs = (totalCpu - prev.CpuTime).TotalMilliseconds;
                            cpuPct = Math.Clamp(usedMs / (elapsedMs * cores) * 100.0, 0, 100);
                        }
                    }
                    _prevProcCpu[p.Id] = (totalCpu, now);
                }
                catch { }

                items.Add(new ProcessUsageItem
                {
                    Pid = p.Id,
                    Name = p.ProcessName,
                    MemoryMb = memMb,
                    CpuPercent = Math.Round(cpuPct, 1)
                });
            }
            catch { }
            finally { p.Dispose(); }
        }

        // Cleanup dead PIDs
        foreach (var dead in _prevProcCpu.Keys.Where(k => !alivePids.Contains(k)).ToList())
            _prevProcCpu.Remove(dead);

        var topMem = items.OrderByDescending(i => i.MemoryMb).Take(5).ToList();
        var topCpu = items.OrderByDescending(i => i.CpuPercent).Take(5).ToList();
        return (topMem, topCpu);
    }

    private static double? TryReadAcpiTemperature()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            double maxC = double.MinValue;
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["CurrentTemperature"] is uint raw && raw > 2732)
                {
                    double c = (raw - 2732) / 10.0;
                    if (c is > 10 and < 120 && c > maxC)
                        maxC = c;
                }
            }
            return maxC > 10 ? Math.Round(maxC, 1) : null;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        SaveUsageHistory();
    }
}
