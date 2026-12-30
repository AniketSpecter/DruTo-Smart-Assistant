using System.Runtime.InteropServices;
using System.Text;

namespace AniketTools.Services;

public class NvidiaGpuSnapshot
{
    public bool Available { get; set; }
    public string Name { get; set; } = "NVIDIA GPU";
    public double TempC { get; set; }
    public double LoadPercent { get; set; }
    public double VramUsedGb { get; set; }
    public double VramTotalGb { get; set; }
    public int CoreClockMhz { get; set; }
    public int MemClockMhz { get; set; }
    public double PowerWatts { get; set; }
    public int FanPercent { get; set; }
}

/// <summary>
/// Direct zero-overhead native P/Invoke to NVIDIA NVML (C:\Windows\System32\nvml.dll).
/// Works without Administrator privileges on all NVIDIA GeForce RTX/GTX drivers.
/// </summary>
public class NvidiaNvmlService : IDisposable
{
    private const int NVML_SUCCESS = 0;
    private const int NVML_TEMPERATURE_GPU = 0;
    private const int NVML_CLOCK_GRAPHICS = 0;
    private const int NVML_CLOCK_MEM = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlUtilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlMemory
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlInit_v2();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlShutdown();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetName(IntPtr device, StringBuilder name, uint length);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtilization utilization);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out NvmlMemory memory);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint clock);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint powerMilliWatts);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetFanSpeed(IntPtr device, out uint speedPercent);

    private bool _initialized;
    private IntPtr _deviceHandle = IntPtr.Zero;
    private string _gpuName = "NVIDIA GPU";

    public bool IsAvailable => _initialized && _deviceHandle != IntPtr.Zero;

    public NvidiaNvmlService()
    {
        try
        {
            if (nvmlInit_v2() == NVML_SUCCESS)
            {
                _initialized = true;
                if (nvmlDeviceGetHandleByIndex_v2(0, out _deviceHandle) == NVML_SUCCESS && _deviceHandle != IntPtr.Zero)
                {
                    var sb = new StringBuilder(96);
                    if (nvmlDeviceGetName(_deviceHandle, sb, (uint)sb.Capacity) == NVML_SUCCESS)
                        _gpuName = sb.ToString();
                }
            }
        }
        catch
        {
            _initialized = false;
        }
    }

    public NvidiaGpuSnapshot Read()
    {
        if (!IsAvailable) return new NvidiaGpuSnapshot { Available = false };

        var snap = new NvidiaGpuSnapshot
        {
            Available = true,
            Name = _gpuName
        };

        try
        {
            if (nvmlDeviceGetTemperature(_deviceHandle, NVML_TEMPERATURE_GPU, out uint temp) == NVML_SUCCESS)
                snap.TempC = temp;

            if (nvmlDeviceGetUtilizationRates(_deviceHandle, out var util) == NVML_SUCCESS)
                snap.LoadPercent = util.Gpu;

            if (nvmlDeviceGetMemoryInfo(_deviceHandle, out var mem) == NVML_SUCCESS)
            {
                snap.VramTotalGb = Math.Round(mem.Total / (1024.0 * 1024.0 * 1024.0), 1);
                snap.VramUsedGb = Math.Round(mem.Used / (1024.0 * 1024.0 * 1024.0), 1);
            }

            if (nvmlDeviceGetClockInfo(_deviceHandle, NVML_CLOCK_GRAPHICS, out uint coreClk) == NVML_SUCCESS)
                snap.CoreClockMhz = (int)coreClk;

            if (nvmlDeviceGetClockInfo(_deviceHandle, NVML_CLOCK_MEM, out uint memClk) == NVML_SUCCESS)
                snap.MemClockMhz = (int)memClk;

            if (nvmlDeviceGetPowerUsage(_deviceHandle, out uint mw) == NVML_SUCCESS)
                snap.PowerWatts = Math.Round(mw / 1000.0, 1);

            if (nvmlDeviceGetFanSpeed(_deviceHandle, out uint fan) == NVML_SUCCESS)
                snap.FanPercent = (int)fan;
        }
        catch { }

        return snap;
    }

    public void Dispose()
    {
        if (_initialized)
        {
            try { nvmlShutdown(); } catch { }
            _initialized = false;
            _deviceHandle = IntPtr.Zero;
        }
    }
}
