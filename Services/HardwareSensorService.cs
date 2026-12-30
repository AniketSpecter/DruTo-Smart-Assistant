using LibreHardwareMonitor.Hardware;

namespace AniketTools.Services;

public class HardwareSensorReading
{
    public string CpuName { get; set; } = "CPU";
    public double? CpuTempC { get; set; }
    public int CpuClockMhz { get; set; }
    public double? CpuPowerWatts { get; set; }

    public bool HasFallbackGpu { get; set; }
    public string FallbackGpuName { get; set; } = "";
    public double? FallbackGpuTempC { get; set; }
    public double FallbackGpuLoad { get; set; }
}

/// <summary>
/// Reads CPU Package Temp (AMD Ryzen Tctl/Tdie / Intel Package), CPU Clocks, CPU Power,
/// and non-NVIDIA GPU fallback sensors via LibreHardwareMonitorLib.
/// </summary>
public class HardwareSensorService : IDisposable
{
    private Computer? _computer;
    private bool _opened;

    public HardwareSensorService()
    {
        try
        {
            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMotherboardEnabled = false,
                IsMemoryEnabled = false,
                IsStorageEnabled = false,
                IsNetworkEnabled = false
            };
            _computer.Open();
            _opened = true;
        }
        catch
        {
            _opened = false;
        }
    }

    public HardwareSensorReading Read()
    {
        var reading = new HardwareSensorReading();
        if (!_opened || _computer == null) return reading;

        try
        {
            foreach (var hw in _computer.Hardware)
            {
                hw.Update();

                if (hw.HardwareType == HardwareType.Cpu)
                {
                    reading.CpuName = hw.Name;
                    double? bestTemp = null;
                    double maxClock = 0;
                    double? pkgPower = null;

                    foreach (var s in hw.Sensors)
                    {
                        if (!s.Value.HasValue) continue;
                        float val = s.Value.Value;

                        if (s.SensorType == SensorType.Temperature && val is > 10 and < 120)
                        {
                            string n = s.Name.ToLowerInvariant();
                            if (n.Contains("tctl") || n.Contains("tdie") || n.Contains("package") || n.Contains("core ("))
                                bestTemp = Math.Round(val, 1);
                            else if (!bestTemp.HasValue)
                                bestTemp = Math.Round(val, 1);
                        }
                        else if (s.SensorType == SensorType.Clock && val > 300)
                        {
                            if (val > maxClock) maxClock = val;
                        }
                        else if (s.SensorType == SensorType.Power && val > 0)
                        {
                            string n = s.Name.ToLowerInvariant();
                            if (n.Contains("package") || !pkgPower.HasValue)
                                pkgPower = Math.Round(val, 1);
                        }
                    }

                    reading.CpuTempC = bestTemp;
                    reading.CpuClockMhz = (int)Math.Round(maxClock);
                    reading.CpuPowerWatts = pkgPower;
                }
                else if (hw.HardwareType is HardwareType.GpuAmd or HardwareType.GpuIntel or HardwareType.GpuNvidia)
                {
                    reading.HasFallbackGpu = true;
                    reading.FallbackGpuName = hw.Name;
                    foreach (var s in hw.Sensors)
                    {
                        if (!s.Value.HasValue) continue;
                        if (s.SensorType == SensorType.Temperature && s.Value.Value is > 10 and < 120 && !reading.FallbackGpuTempC.HasValue)
                            reading.FallbackGpuTempC = Math.Round(s.Value.Value, 1);
                        else if (s.SensorType == SensorType.Load && s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase))
                            reading.FallbackGpuLoad = Math.Round(s.Value.Value, 1);
                    }
                }
            }
        }
        catch { }

        return reading;
    }

    public void Dispose()
    {
        if (_opened && _computer != null)
        {
            try { _computer.Close(); } catch { }
            _opened = false;
        }
    }
}
