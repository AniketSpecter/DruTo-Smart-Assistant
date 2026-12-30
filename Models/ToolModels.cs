using System.IO;

namespace AniketTools.Models;

public enum ConnectionKind
{
    Offline,
    WiFi,
    Ethernet,
    MobileHotspot,
    Vpn,
    Other
}

public class DiskDriveStat
{
    public string Name { get; set; } = "C:\\";
    public string Label { get; set; } = "";
    public double UsedGb { get; set; }
    public double TotalGb { get; set; }
    public double FreeGb => Math.Max(0, TotalGb - UsedGb);
    public double UsedPercent => TotalGb > 0 ? Math.Round(UsedGb / TotalGb * 100.0, 1) : 0;
}

public class ProcessUsageItem
{
    public int Pid { get; set; }
    public string Name { get; set; } = "";
    public double CpuPercent { get; set; }
    public double MemoryMb { get; set; }
}

public class DailyUsageRecord
{
    public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public long DownloadBytes { get; set; }
    public long UploadBytes { get; set; }
    public long WifiBytes { get; set; }
    public long EthernetBytes { get; set; }
    public long OtherBytes { get; set; }
    public long TotalBytes => DownloadBytes + UploadBytes;
}

public class SystemStatsSnapshot
{
    // Real-time Speeds
    public double DownloadBytesPerSec { get; set; }
    public double UploadBytesPerSec { get; set; }
    public double PeakDownloadBytesPerSec { get; set; }
    public double PeakUploadBytesPerSec { get; set; }

    // Connection Intelligence
    public ConnectionKind ConnectionType { get; set; } = ConnectionKind.Offline;
    public string ActiveAdapterName { get; set; } = "Offline";
    public string WifiSsid { get; set; } = "";
    public int WifiSignalPercent { get; set; }
    public long LinkSpeedMbps { get; set; }
    public string LocalIp { get; set; } = "--";
    public int? PingMs { get; set; }

    // Session, Today, & Monthly Data Usage
    public long TotalSessionDownloadedBytes { get; set; }
    public long TotalSessionUploadedBytes { get; set; }
    public long TodayDownloadBytes { get; set; }
    public long TodayUploadBytes { get; set; }
    public long TodayWifiBytes { get; set; }
    public long TodayEthernetBytes { get; set; }
    public long MonthTotalBytes { get; set; }
    public List<DailyUsageRecord> Last7Days { get; set; } = new();

    // CPU, RAM, Battery, Thermal, Disks, Processes
    public double CpuPercent { get; set; }
    public double RamPercent { get; set; }
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public bool HasBattery { get; set; }
    public int BatteryPercent { get; set; }
    public bool IsCharging { get; set; }
    public int BatteryLifeRemainingMinutes { get; set; }
    public double? CpuTempC { get; set; }
    public TimeSpan SystemUptime { get; set; }
    public List<DiskDriveStat> Drives { get; set; } = new();
    public List<ProcessUsageItem> TopMemoryProcesses { get; set; } = new();
    public List<ProcessUsageItem> TopCpuProcesses { get; set; } = new();

    public string DownloadFormatted => FormatSpeed(DownloadBytesPerSec);
    public string UploadFormatted => FormatSpeed(UploadBytesPerSec);
    public long SessionTotalBytes => TotalSessionDownloadedBytes + TotalSessionUploadedBytes;
    public long TodayTotalBytes => TodayDownloadBytes + TodayUploadBytes;

    public string ConnectionDisplayTitle => ConnectionType switch
    {
        ConnectionKind.WiFi => !string.IsNullOrWhiteSpace(WifiSsid)
            ? $"Wi-Fi • {WifiSsid}"
            : (ActiveAdapterName.Equals("Wi-Fi", StringComparison.OrdinalIgnoreCase) ? "Wi-Fi" : $"Wi-Fi • {ActiveAdapterName}"),
        ConnectionKind.Ethernet => LinkSpeedMbps >= 1000
            ? $"Ethernet • {LinkSpeedMbps / 1000.0:0.#} Gbps"
            : (LinkSpeedMbps > 0 ? $"Ethernet • {LinkSpeedMbps} Mbps" : "Ethernet Connected"),
        ConnectionKind.Vpn => $"VPN • {ActiveAdapterName}",
        ConnectionKind.MobileHotspot => $"Mobile • {ActiveAdapterName}",
        ConnectionKind.Other => ActiveAdapterName,
        _ => "Disconnected"
    };

    public string ConnectionShortBadge => ConnectionType switch
    {
        ConnectionKind.WiFi => WifiSignalPercent > 0 ? $"Wi-Fi {WifiSignalPercent}%" : "Wi-Fi",
        ConnectionKind.Ethernet => LinkSpeedMbps >= 1000 ? $"ETH {LinkSpeedMbps / 1000.0:0.#}G" : "Ethernet",
        ConnectionKind.Vpn => "VPN",
        ConnectionKind.MobileHotspot => "Mobile",
        ConnectionKind.Other => "Online",
        _ => "Offline"
    };

    public string PingHealthLabel => PingMs switch
    {
        null => "No Ping",
        < 40 => $"{PingMs} ms • Excellent",
        < 100 => $"{PingMs} ms • Good",
        < 180 => $"{PingMs} ms • Moderate",
        _ => $"{PingMs} ms • High"
    };

    public static string FormatSpeed(double bytesPerSec)
    {
        if (bytesPerSec < 1024) return $"{bytesPerSec:0} B/s";
        if (bytesPerSec < 1024 * 1024) return $"{bytesPerSec / 1024.0:0.0} KB/s";
        if (bytesPerSec < 1024.0 * 1024.0 * 1024.0) return $"{bytesPerSec / (1024.0 * 1024.0):0.00} MB/s";
        return $"{bytesPerSec / (1024.0 * 1024.0 * 1024.0):0.00} GB/s";
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.1} KB";
        if (bytes < 1024L * 1024L * 1024L) return $"{bytes / (1024.0 * 1024.0):0.1} MB";
        return $"{bytes / (1024.0 * 1024.0 * 1024.0):0.2} GB";
    }
}

public class MediaNowPlayingInfo
{
    public bool HasSession { get; set; }
    public string Title { get; set; } = "Nothing Playing";
    public string Artist { get; set; } = "Start music in Spotify, Chrome, or Media Player";
    public string SourceApp { get; set; } = "";
    public bool IsPlaying { get; set; }
}

public class AudioDeviceInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsDefault { get; set; }
    public float Volume { get; set; }
    public bool IsMuted { get; set; }
}

public class AudioSessionInfo
{
    public string SessionId { get; set; } = "";
    public int ProcessId { get; set; }
    public string DisplayName { get; set; } = "";
    public float Volume { get; set; }
    public bool IsMuted { get; set; }
}

public class ClipboardEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = "";
    public DateTime CapturedAt { get; set; } = DateTime.Now;

    public string Preview
    {
        get
        {
            var single = Text.Replace("\r", " ").Replace("\n", " ↵ ").Trim();
            return single.Length > 120 ? single[..120] + "…" : single;
        }
    }
}

public class ShelfFileItem
{
    public string FullPath { get; set; } = "";
    public string FileName { get; set; } = "";
    public string DirectoryName { get; set; } = "";
    public bool IsDirectory { get; set; }
    public long SizeBytes { get; set; }
    public string SizeFormatted => IsDirectory ? "Folder" : SystemStatsSnapshot.FormatBytes(SizeBytes);

    // Segoe Fluent Icons glyph codes
    public string FluentIconGlyph => IsDirectory ? "\uE8B7" : Path.GetExtension(FileName).ToLowerInvariant() switch
    {
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" or ".svg" => "\uEB9F",
        ".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => "\uE8B2",
        ".mp3" or ".wav" or ".flac" or ".ogg" => "\uEC4F",
        ".pdf" => "\uEA90",
        ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "\uF012",
        ".txt" or ".md" or ".doc" or ".docx" => "\uE8A5",
        ".xls" or ".xlsx" or ".csv" => "\uE9F9",
        ".exe" or ".msi" => "\uE756",
        ".cs" or ".py" or ".js" or ".ts" or ".json" or ".html" or ".css" => "\uE943",
        _ => "\uE7C3"
    };
}
