namespace AniketTools.Models;

public class GamingTelemetrySnapshot
{
    // Mode & Session
    public bool IsGamingModeActive { get; set; }
    public string ActiveGameName { get; set; } = "Desktop";
    public TimeSpan SessionDuration { get; set; }

    // FPS & Frametime
    public bool IsEtwFpsActive { get; set; }
    public double CurrentFps { get; set; }
    public double OnePercentLowFps { get; set; }
    public double FrameTimeMs { get; set; }
    public double PeakFps { get; set; }
    public double AvgFps { get; set; }

    // GPU (NVIDIA NVML / LibreHardwareMonitor)
    public bool HasGpuTelemetry { get; set; }
    public string GpuName { get; set; } = "GPU";
    public double? GpuTempC { get; set; }
    public double GpuLoadPercent { get; set; }
    public double GpuVramUsedGb { get; set; }
    public double GpuVramTotalGb { get; set; }
    public int GpuCoreClockMhz { get; set; }
    public int GpuMemClockMhz { get; set; }
    public double? GpuPowerWatts { get; set; }
    public int? GpuFanPercent { get; set; }

    // CPU (LibreHardwareMonitor + Win32)
    public string CpuName { get; set; } = "CPU";
    public double? CpuTempC { get; set; }
    public double CpuLoadPercent { get; set; }
    public int CpuClockMhz { get; set; }
    public double? CpuPowerWatts { get; set; }

    // RAM & Network
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public double RamPercent { get; set; }
    public int? PingMs { get; set; }
    public string DownloadFormatted { get; set; } = "0 KB/s";
    public string UploadFormatted { get; set; } = "0 KB/s";

    // Session Peaks
    public double PeakGpuTempC { get; set; }
    public double PeakCpuTempC { get; set; }

    // Privileges Status
    public bool IsElevatedAdmin { get; set; }
}
