using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AniketTools.Models;

namespace AniketTools.Services;

/// <summary>
/// Universal Multi-Monitor Display Studio Engine:
/// - Real EDID Brand & Model Auto-Detection (LG UltraGear, Sony INZONE/Bravia, Creo/Kreo, ASUS, Dell, Samsung, BenQ, MSI, Laptop WMI)
/// - 2-Stage DDC/CI Capability Discovery (MCCS 2.2 String Parser + Direct VCP & Brand Gaming Feature Probing)
/// - Full VCP Read/Write (Brightness, Contrast, Sharpness, Color Temp, RGB Gains, Input Source, Speakers, Overdrive, Game Mode, DPMS Power)
/// - Universal Per-Monitor Software Eye-Care (Warmth Kelvin, Ultra-Dim & Gamma via gdi32.dll SetDeviceGammaRamp)
/// - Live Refresh Rate (Hz) Switcher, Linked Multi-Monitor Brightness Sync, Display Profiles & Custom VCP Hardware Lab.
/// </summary>
public class MonitorBrightnessService : IDisposable
{
    #region Win32 / DXVA2 / GDI32 Native Interop

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public Interop.Win32Helper.RECT rcMonitor;
        public Interop.Win32Helper.RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAMP
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Red;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Green;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ushort[] Blue;
    }

    private const int ENUM_CURRENT_SETTINGS = -1;
    private const int DM_DISPLAYFREQUENCY = 0x00400000;
    private const int CDS_UPDATEREGISTRY = 0x00000001;
    private const int DISP_CHANGE_SUCCESSFUL = 0;

    private delegate bool MonitorEnumDelegate(IntPtr hMonitor, IntPtr hdcMonitor, ref Interop.Win32Helper.RECT lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumDelegate lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetCapabilitiesStringLength(IntPtr hMonitor, out uint pdwCapabilitiesStringLengthInCharacters);

    [DllImport("dxva2.dll", SetLastError = true, CharSet = CharSet.Ansi)]
    private static extern bool CapabilitiesRequestAndCapabilitiesReply(IntPtr hMonitor, StringBuilder pszASCIICapabilitiesString, uint dwCapabilitiesStringLengthInCharacters);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr hMonitor, byte bVCPCode, out int pvct, out uint pdwCurrentValue, out uint pdwMaximumValue);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool SetVCPFeature(IntPtr hMonitor, byte bVCPCode, uint dwNewValue);

    [DllImport("gdi32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr CreateDC(string? lpszDriver, string lpszDevice, string? lpszOutput, IntPtr lpInitData);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    [DllImport("gdi32.dll")]
    private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

    #endregion

    private sealed class EdidRecord
    {
        public string ManufacturerCode { get; set; } = "";
        public string ProductCode { get; set; } = "";
        public string FriendlyName { get; set; } = "";
        public string SerialNumber { get; set; } = "";
        public int Year { get; set; }
        public string InstanceName { get; set; } = "";
    }

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private readonly object _lock = new();
    private readonly List<PHYSICAL_MONITOR> _handles = new();
    private readonly Dictionary<string, RAMP> _originalGammaRamps = new(StringComparer.OrdinalIgnoreCase);
    private readonly SettingsService _settings;
    private readonly string _configPath;
    private readonly System.Timers.Timer _scheduleTimer;
    private bool _nightApplied;

    public DisplayStudioConfig Config { get; private set; }
    public List<DisplayMonitorInfo> Monitors { get; private set; } = new();
    public string ActiveProfileName { get; private set; } = "Custom";

    public event Action? DisplaysUpdated;
    public event Action? ProfilesChanged;

    public MonitorBrightnessService(SettingsService settings)
    {
        _settings = settings;
        _configPath = Path.Combine(settings.DataDirectory, "display_config.json");
        Config = LoadConfig();

        _scheduleTimer = new System.Timers.Timer(60_000);
        _scheduleTimer.Elapsed += (_, _) => CheckNightSchedule();
        _scheduleTimer.Start();
    }

    #region Config & Profiles Persistence

    private DisplayStudioConfig LoadConfig()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                var loaded = JsonSerializer.Deserialize<DisplayStudioConfig>(File.ReadAllText(_configPath), JsonOpts);
                if (loaded != null)
                {
                    if (loaded.Profiles == null || loaded.Profiles.Count == 0)
                        loaded.Profiles = DisplayVendorCatalog.CreateDefaultProfiles();
                    loaded.MonitorCustomizations ??= new();
                    return loaded;
                }
            }
        }
        catch { }

        var fresh = new DisplayStudioConfig { Profiles = DisplayVendorCatalog.CreateDefaultProfiles() };
        SaveConfig(fresh);
        return fresh;
    }

    public void SaveConfig(DisplayStudioConfig? cfg = null)
    {
        try
        {
            var target = cfg ?? Config;
            File.WriteAllText(_configPath, JsonSerializer.Serialize(target, JsonOpts));
        }
        catch { }
    }

    public MonitorUserCustomization GetOrCreateCustomization(string monitorKey)
    {
        var existing = Config.MonitorCustomizations.FirstOrDefault(c => c.MonitorKey.Equals(monitorKey, StringComparison.OrdinalIgnoreCase));
        if (existing != null) return existing;

        existing = new MonitorUserCustomization { MonitorKey = monitorKey };
        Config.MonitorCustomizations.Add(existing);
        return existing;
    }

    public void SaveCustomProfile(string name, string description, DisplayMonitorInfo sourceMonitor, bool dimSecondaries = false)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        string cleanName = name.Trim();

        int? GetFeatVal(byte code) => sourceMonitor.Features.FirstOrDefault(f => f.Code == code)?.CurrentValue;

        var existing = Config.Profiles.FirstOrDefault(p => p.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase));
        var preset = existing ?? new DisplayProfilePreset { Name = cleanName, IsBuiltIn = false };
        preset.Description = string.IsNullOrWhiteSpace(description) ? $"Saved from {sourceMonitor.DisplayTitle}" : description.Trim();
        preset.Brightness = sourceMonitor.Brightness;
        preset.Contrast = sourceMonitor.SupportsContrast ? sourceMonitor.Contrast : null;
        preset.Sharpness = GetFeatVal(0x87);
        preset.WarmthKelvin = sourceMonitor.SoftwareWarmthKelvin;
        preset.SoftwareDimPercent = sourceMonitor.SoftwareDimPercent;
        preset.SoftwareGamma = sourceMonitor.SoftwareGamma;
        preset.ColorTempVcpValue = GetFeatVal(0x14);
        preset.LgPictureModeValue = sourceMonitor.Brand == MonitorBrand.LG ? GetFeatVal(0xF4) : null;
        preset.LgOverdriveValue = sourceMonitor.Brand == MonitorBrand.LG ? GetFeatVal(0xF5) : null;
        preset.GenericDisplayModeValue = GetFeatVal(0xDC);
        preset.DimSecondaryDisplays = dimSecondaries;

        if (existing == null) Config.Profiles.Add(preset);
        SaveConfig();
        ProfilesChanged?.Invoke();
    }

    public bool DeleteCustomProfile(string name)
    {
        var target = Config.Profiles.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && !p.IsBuiltIn);
        if (target == null) return false;
        Config.Profiles.Remove(target);
        SaveConfig();
        ProfilesChanged?.Invoke();
        return true;
    }

    #endregion

    #region Universal Monitor Discovery (EDID + MCCS + Active VCP + WMI Laptop)

    public List<DisplayMonitorInfo> RefreshMonitors()
    {
        lock (_lock)
        {
            ReleaseHandlesLocked();
            var edidList = ReadWmiEdidRecords();
            int? wmiLaptopBrightness = TryReadWmiLaptopBrightness();
            var result = new List<DisplayMonitorInfo>();
            int idx = 0;

            try
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr _, ref Interop.Win32Helper.RECT _, IntPtr _) =>
                {
                    var mi = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
                    GetMonitorInfo(hMon, ref mi);
                    string gdiDevice = mi.szDevice ?? $@"\\.\DISPLAY{idx + 1}";
                    bool isPrimary = (mi.dwFlags & 1) != 0;

                    var (devId, devString) = ReadGdiMonitorDeviceInfo(gdiDevice);
                    var (width, height, hz, availHz) = ReadDisplayModes(gdiDevice);
                    var edid = MatchEdidRecord(devId, edidList);

                    string mfgCode = edid?.ManufacturerCode ?? ExtractPnpCodeFromDeviceId(devId);
                    string modelName = !string.IsNullOrWhiteSpace(edid?.FriendlyName)
                        ? edid.FriendlyName
                        : (!string.IsNullOrWhiteSpace(devString) && !devString.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase)
                            ? devString
                            : $"Display {idx + 1}");

                    bool isInternalLaptop = wmiLaptopBrightness.HasValue &&
                        (devId.Contains("BOE", StringComparison.OrdinalIgnoreCase) ||
                         devId.Contains("AUO", StringComparison.OrdinalIgnoreCase) ||
                         devId.Contains("CMN", StringComparison.OrdinalIgnoreCase) ||
                         devId.Contains("SHP", StringComparison.OrdinalIgnoreCase) ||
                         devId.Contains("LGD", StringComparison.OrdinalIgnoreCase));

                    var brandMeta = DisplayVendorCatalog.ResolveBrand(mfgCode, modelName, isInternalLaptop);
                    string cleanModel = FormatFriendlyModelName(brandMeta.Brand, mfgCode, modelName);
                    string monitorKey = !string.IsNullOrWhiteSpace(edid?.ProductCode)
                        ? $"{mfgCode}{edid.ProductCode}_{idx}"
                        : $"{(string.IsNullOrWhiteSpace(mfgCode) ? "MON" : mfgCode)}_{idx}";

                    if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out uint count) && count > 0)
                    {
                        var arr = new PHYSICAL_MONITOR[count];
                        if (GetPhysicalMonitorsFromHMONITOR(hMon, count, arr))
                        {
                            foreach (var pm in arr)
                            {
                                _handles.Add(pm);
                                var info = BuildDisplayInfoLocked(
                                    idx++, pm.hPhysicalMonitor, monitorKey, gdiDevice, devId,
                                    mfgCode, brandMeta, cleanModel, edid, isPrimary, isInternalLaptop,
                                    wmiLaptopBrightness, width, height, hz, availHz);
                                result.Add(info);
                            }
                        }
                    }
                    else
                    {
                        // Still add monitor with software eye-care / WMI support even if DXVA2 returned 0 handles
                        _handles.Add(new PHYSICAL_MONITOR { hPhysicalMonitor = IntPtr.Zero });
                        var info = BuildDisplayInfoLocked(
                            idx++, IntPtr.Zero, monitorKey, gdiDevice, devId,
                            mfgCode, brandMeta, cleanModel, edid, isPrimary, isInternalLaptop,
                            wmiLaptopBrightness, width, height, hz, availHz);
                        result.Add(info);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }

            Monitors = result;
        }

        // Re-apply saved software warmth/dimming per monitor if non-default
        foreach (var mon in Monitors)
        {
            if (mon.SoftwareWarmthKelvin != 6500 || mon.SoftwareDimPercent != 100 || Math.Abs(mon.SoftwareGamma - 1.0) > 0.01)
                ApplySoftwareEyeCare(mon.Index, mon.SoftwareWarmthKelvin, mon.SoftwareDimPercent, mon.SoftwareGamma, save: false);
        }

        DisplaysUpdated?.Invoke();
        return Monitors;
    }

    private DisplayMonitorInfo BuildDisplayInfoLocked(
        int index,
        IntPtr hPhysical,
        string monitorKey,
        string gdiDevice,
        string devId,
        string mfgCode,
        DisplayVendorCatalog.BrandMetadata brandMeta,
        string cleanModel,
        EdidRecord? edid,
        bool isPrimary,
        bool isInternalLaptop,
        int? wmiLaptopBrightness,
        int width,
        int height,
        int hz,
        List<int> availHz)
    {
        var custom = GetOrCreateCustomization(monitorKey);
        var info = new DisplayMonitorInfo
        {
            Index = index,
            MonitorKey = monitorKey,
            DeviceName = gdiDevice,
            DeviceId = devId,
            ManufacturerCode = mfgCode,
            Brand = brandMeta.Brand,
            BrandDisplayName = brandMeta.DisplayName,
            BrandBadgeText = brandMeta.Badge,
            BrandAccentHex = brandMeta.AccentHex,
            ModelName = cleanModel,
            CustomNickname = custom.CustomNickname,
            SerialNumber = edid?.SerialNumber ?? "",
            ManufactureYear = edid?.Year ?? 0,
            IsPrimary = isPrimary,
            IsInternalLaptop = isInternalLaptop,
            Width = width,
            Height = height,
            RefreshRateHz = hz,
            AvailableRefreshRates = availHz,
            LinkedBrightnessOffset = custom.LinkedBrightnessOffset,
            SoftwareWarmthKelvin = custom.SoftwareWarmthKelvin is >= 2700 and <= 6500 ? custom.SoftwareWarmthKelvin : 6500,
            SoftwareDimPercent = Math.Clamp(custom.SoftwareDimPercent, 20, 100),
            SoftwareGamma = Math.Clamp(custom.SoftwareGamma, 0.70, 1.40)
        };

        // Stage 1: Attempt MCCS capabilities string discovery
        Dictionary<byte, List<int>> parsedCaps = new();
        if (hPhysical != IntPtr.Zero)
        {
            try
            {
                if (GetCapabilitiesStringLength(hPhysical, out uint capLen) && capLen > 2 && capLen < 8192)
                {
                    var sb = new StringBuilder((int)capLen);
                    if (CapabilitiesRequestAndCapabilitiesReply(hPhysical, sb, capLen))
                    {
                        info.RawCapabilities = sb.ToString();
                        info.MccsVersion = DisplayVendorCatalog.ParseMccsVersionFromCaps(info.RawCapabilities);
                        parsedCaps = DisplayVendorCatalog.ParseMccsCapabilities(info.RawCapabilities);
                    }
                }
            }
            catch { }

            // Read MCCS Version from VCP 0xDF if capability string wasn't returned (e.g., LG MP59G / UltraGear)
            if (string.IsNullOrEmpty(info.MccsVersion) &&
                GetVCPFeatureAndVCPFeatureReply(hPhysical, 0xDF, out _, out uint verCur, out _))
            {
                uint major = (verCur >> 8) & 0xFF;
                uint minor = verCur & 0xFF;
                if (major is >= 1 and <= 4) info.MccsVersion = $"MCCS {major}.{minor}";
            }
        }

        // Stage 2: Build candidate VCP probe list = Universal + Brand Vendor Extensions + MCCS advertised + User Custom VCPs
        var probeCodes = new List<byte>();
        probeCodes.AddRange(DisplayVendorCatalog.UniversalProbeCodes);
        probeCodes.AddRange(DisplayVendorCatalog.GetVendorProbeCodes(info.Brand));

        // Add Hardware Reset buttons if MCCS advertised them (0x05, 0x08)
        if (parsedCaps.ContainsKey(0x05)) probeCodes.Add(0x05);
        if (parsedCaps.ContainsKey(0x08)) probeCodes.Add(0x08);

        var probedSet = new HashSet<byte>();
        if (hPhysical != IntPtr.Zero)
        {
            foreach (byte code in probeCodes.Distinct())
            {
                // Action buttons (0x05, 0x08) don't need readback
                if (code is 0x05 or 0x08)
                {
                    var actFeat = DisplayVendorCatalog.CreateFeatureMetadata(code, info.Brand, 1, 1, null);
                    if (actFeat != null)
                    {
                        actFeat.IsHiddenByUser = custom.HiddenVcpCodes.Contains(code);
                        info.Features.Add(actFeat);
                        probedSet.Add(code);
                    }
                    continue;
                }

                // Skip vendor probe if MCCS caps explicitly existed AND didn't advertise non-standard code (except LG/Sony/Creo overrides)
                if (GetVCPFeatureAndVCPFeatureReply(hPhysical, code, out _, out uint cur, out uint max))
                {
                    // Guard against bogus empty responses (max==0 & cur==0 for continuous controls)
                    if (code is 0x10 or 0x12 or 0x16 or 0x18 or 0x1A or 0x62 or 0x87 or 0x8A && max == 0)
                        continue;
                    if (code == 0xDC && max == 0 && cur == 0 && !parsedCaps.ContainsKey(0xDC))
                        continue;

                    parsedCaps.TryGetValue(code, out var advOpts);
                    var feat = DisplayVendorCatalog.CreateFeatureMetadata(code, info.Brand, (int)cur, (int)max, advOpts);
                    if (feat != null)
                    {
                        feat.IsHiddenByUser = custom.HiddenVcpCodes.Contains(code);
                        info.Features.Add(feat);
                        probedSet.Add(code);
                    }
                }
            }

            // Append user-defined Custom VCP Controls for this monitor!
            foreach (var cDef in custom.CustomVcpControls)
            {
                int curVal = cDef.MinValue;
                int maxVal = cDef.MaxValue;
                if (cDef.Kind != VcpControlKind.ActionButton &&
                    GetVCPFeatureAndVCPFeatureReply(hPhysical, cDef.Code, out _, out uint cCur, out uint cMax))
                {
                    curVal = (int)cCur;
                    if (cMax > 0 && cDef.MaxValue <= 0) maxVal = (int)cMax;
                }
                info.Features.Add(new DisplayVcpFeature
                {
                    Code = cDef.Code,
                    Name = cDef.Name,
                    Category = string.IsNullOrWhiteSpace(cDef.Category) ? "Custom" : cDef.Category,
                    Description = $"Custom user VCP control (0x{cDef.Code:X2}).",
                    Kind = cDef.Kind,
                    CurrentValue = curVal,
                    MinValue = cDef.MinValue,
                    MaxValue = Math.Max(cDef.MinValue + 1, maxVal),
                    Options = cDef.Options ?? new(),
                    IsCustomUserAdded = true,
                    IsHiddenByUser = custom.HiddenVcpCodes.Contains(cDef.Code)
                });
            }
        }

        // Sync Brightness & Contrast summary fields
        var brightFeat = info.Features.FirstOrDefault(f => f.Code == 0x10);
        if (brightFeat != null)
        {
            info.SupportsDdc = true;
            info.MinBrightness = brightFeat.MinValue;
            info.MaxBrightness = brightFeat.MaxValue;
            info.Brightness = brightFeat.CurrentValue;
        }
        else if (isInternalLaptop && wmiLaptopBrightness.HasValue)
        {
            info.SupportsWmiBrightness = true;
            info.MinBrightness = 0;
            info.MaxBrightness = 100;
            info.Brightness = wmiLaptopBrightness.Value;
        }

        var contrastFeat = info.Features.FirstOrDefault(f => f.Code == 0x12);
        if (contrastFeat != null)
        {
            info.SupportsContrast = true;
            info.Contrast = contrastFeat.CurrentValue;
        }

        return info;
    }

    #endregion

    #region Hardware VCP Read/Write, WMI Laptop Brightness & VCP Bus Scanner

    public bool SetBrightness(int monitorIndex, int value, bool applyLinkSync = false)
    {
        var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (mon == null) return false;

        bool ok = SetSingleMonitorBrightness(mon, value);

        if (applyLinkSync && _settings.Current.DisplayLinkBrightness && Monitors.Count > 1)
        {
            int basePercent = NormalizeToPercent(mon, value);
            foreach (var other in Monitors.Where(m => m.Index != monitorIndex))
            {
                int targetPct = Math.Clamp(basePercent + other.LinkedBrightnessOffset - mon.LinkedBrightnessOffset, 0, 100);
                int targetRaw = DenormalizeFromPercent(other, targetPct);
                SetSingleMonitorBrightness(other, targetRaw);
            }
        }

        if (ok) DisplaysUpdated?.Invoke();
        return ok;
    }

    private bool SetSingleMonitorBrightness(DisplayMonitorInfo mon, int rawValue)
    {
        int clamped = Math.Clamp(rawValue, mon.MinBrightness, mon.MaxBrightness);
        if (mon.SupportsDdc)
        {
            bool ok = SetVcpFeatureInternal(mon.Index, 0x10, (uint)clamped);
            if (ok)
            {
                mon.Brightness = clamped;
                var f = mon.Features.FirstOrDefault(x => x.Code == 0x10);
                if (f != null) f.CurrentValue = clamped;
            }
            return ok;
        }

        if (mon.SupportsWmiBrightness)
        {
            if (TrySetWmiLaptopBrightness(clamped))
            {
                mon.Brightness = clamped;
                return true;
            }
        }

        // Software fallback dimmer if neither DDC nor WMI is available!
        int softDim = Math.Clamp(clamped, 20, 100);
        ApplySoftwareEyeCare(mon.Index, mon.SoftwareWarmthKelvin, softDim, mon.SoftwareGamma, save: false);
        mon.Brightness = softDim;
        return true;
    }

    public void SetAllBrightness(int percent)
    {
        if (Monitors.Count == 0) RefreshMonitors();
        int pct = Math.Clamp(percent, 0, 100);
        foreach (var m in Monitors)
        {
            int adjustedPct = _settings.Current.DisplayLinkBrightness
                ? Math.Clamp(pct + m.LinkedBrightnessOffset, 0, 100)
                : pct;
            SetSingleMonitorBrightness(m, DenormalizeFromPercent(m, adjustedPct));
        }
        DisplaysUpdated?.Invoke();
    }

    public int StepAllBrightness(int deltaPercent)
    {
        if (Monitors.Count == 0) RefreshMonitors();
        var primary = Monitors.FirstOrDefault(m => m.IsPrimary) ?? Monitors.FirstOrDefault();
        if (primary == null) return 0;

        int currentPct = NormalizeToPercent(primary, primary.Brightness);
        int nextPct = Math.Clamp(currentPct + deltaPercent, 0, 100);
        SetAllBrightness(nextPct);
        return nextPct;
    }

    public bool SetVcpFeature(int monitorIndex, byte vcpCode, int newValue)
    {
        var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (mon == null) return false;

        if (vcpCode == 0x10)
            return SetBrightness(monitorIndex, newValue, applyLinkSync: _settings.Current.DisplayLinkBrightness);

        bool ok = SetVcpFeatureInternal(monitorIndex, vcpCode, (uint)Math.Max(0, newValue));
        if (ok)
        {
            var feat = mon.Features.FirstOrDefault(f => f.Code == vcpCode);
            if (feat != null) feat.CurrentValue = newValue;
            if (vcpCode == 0x12) mon.Contrast = newValue;
            DisplaysUpdated?.Invoke();
        }
        return ok;
    }

    private bool SetVcpFeatureInternal(int monitorIndex, byte vcpCode, uint newValue)
    {
        lock (_lock)
        {
            if (monitorIndex < 0 || monitorIndex >= _handles.Count) return false;
            IntPtr h = _handles[monitorIndex].hPhysicalMonitor;
            if (h == IntPtr.Zero) return false;
            return SetVCPFeature(h, vcpCode, newValue);
        }
    }

    /// <summary>
    /// Safely probes non-destructive VCP codes (0x10..0xFF) on a monitor so users can discover
    /// hidden brand/OSD features on ANY monitor (LG, Sony, Creo, ASUS, Dell, Samsung, etc.).
    /// </summary>
    public Task<List<VcpScanResultItem>> ScanMonitorVcpBusAsync(int monitorIndex, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            var found = new List<VcpScanResultItem>();
            var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
            if (mon == null) return found;

            var mappedCodes = mon.Features.Select(f => f.Code).ToHashSet();
            // Skip destructive reset/power/test codes during scan
            byte[] skip = { 0x04, 0x05, 0x06, 0x08, 0x0A, 0xD6 };

            for (int c = 0x10; c <= 0xFE; c++)
            {
                if (ct.IsCancellationRequested) break;
                byte code = (byte)c;
                if (skip.Contains(code)) continue;

                bool ok;
                uint cur, max;
                lock (_lock)
                {
                    if (monitorIndex < 0 || monitorIndex >= _handles.Count) break;
                    IntPtr h = _handles[monitorIndex].hPhysicalMonitor;
                    if (h == IntPtr.Zero) break;
                    ok = GetVCPFeatureAndVCPFeatureReply(h, code, out _, out cur, out max);
                }

                if (ok && (max > 0 || cur > 0))
                {
                    found.Add(new VcpScanResultItem
                    {
                        Code = code,
                        KnownName = DisplayVendorCatalog.GetKnownVcpName(code),
                        CurrentValue = (int)cur,
                        MaxValue = (int)max,
                        AlreadyMapped = mappedCodes.Contains(code)
                    });
                }
            }
            return found;
        }, ct);
    }

    #endregion

    #region Per-Monitor Customization (Nickname, Offsets, Hide/Show & Add Custom VCPs)

    public void UpdateMonitorNicknameAndOffset(string monitorKey, string nickname, int brightnessOffset)
    {
        var custom = GetOrCreateCustomization(monitorKey);
        custom.CustomNickname = nickname?.Trim() ?? "";
        custom.LinkedBrightnessOffset = Math.Clamp(brightnessOffset, -30, 30);
        SaveConfig();

        var mon = Monitors.FirstOrDefault(m => m.MonitorKey == monitorKey);
        if (mon != null)
        {
            mon.CustomNickname = custom.CustomNickname;
            mon.LinkedBrightnessOffset = custom.LinkedBrightnessOffset;
        }
        DisplaysUpdated?.Invoke();
    }

    public void SetFeatureVisibility(string monitorKey, byte vcpCode, bool visible)
    {
        var custom = GetOrCreateCustomization(monitorKey);
        if (visible) custom.HiddenVcpCodes.Remove(vcpCode);
        else if (!custom.HiddenVcpCodes.Contains(vcpCode)) custom.HiddenVcpCodes.Add(vcpCode);
        SaveConfig();

        var mon = Monitors.FirstOrDefault(m => m.MonitorKey == monitorKey);
        var feat = mon?.Features.FirstOrDefault(f => f.Code == vcpCode);
        if (feat != null) feat.IsHiddenByUser = !visible;
        DisplaysUpdated?.Invoke();
    }

    public void AddOrUpdateCustomVcpControl(string monitorKey, CustomVcpDefinition def)
    {
        var custom = GetOrCreateCustomization(monitorKey);
        custom.CustomVcpControls.RemoveAll(x => x.Code == def.Code);
        custom.CustomVcpControls.Add(def);
        custom.HiddenVcpCodes.Remove(def.Code);
        SaveConfig();

        var mon = Monitors.FirstOrDefault(m => m.MonitorKey == monitorKey);
        if (mon != null)
        {
            mon.Features.RemoveAll(f => f.Code == def.Code && f.IsCustomUserAdded);
            mon.Features.Add(new DisplayVcpFeature
            {
                Code = def.Code,
                Name = def.Name,
                Category = string.IsNullOrWhiteSpace(def.Category) ? "Custom" : def.Category,
                Description = $"Custom VCP control (0x{def.Code:X2})",
                Kind = def.Kind,
                CurrentValue = def.MinValue,
                MinValue = def.MinValue,
                MaxValue = Math.Max(def.MinValue + 1, def.MaxValue),
                Options = def.Options ?? new(),
                IsCustomUserAdded = true
            });
        }
        DisplaysUpdated?.Invoke();
    }

    public void RemoveCustomVcpControl(string monitorKey, byte code)
    {
        var custom = GetOrCreateCustomization(monitorKey);
        custom.CustomVcpControls.RemoveAll(x => x.Code == code);
        SaveConfig();

        var mon = Monitors.FirstOrDefault(m => m.MonitorKey == monitorKey);
        mon?.Features.RemoveAll(f => f.Code == code && f.IsCustomUserAdded);
        DisplaysUpdated?.Invoke();
    }

    #endregion

    #region Software Eye-Care (Per-Monitor Kelvin Warmth, Ultra-Dim & Gamma Ramp)

    public bool ApplySoftwareEyeCare(int monitorIndex, int warmthKelvin, int dimPercent, double gamma, bool save = true)
    {
        var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (mon == null || string.IsNullOrWhiteSpace(mon.DeviceName)) return false;

        int k = Math.Clamp(warmthKelvin, 2700, 6500);
        int dim = Math.Clamp(dimPercent, 20, 100);
        double gam = Math.Clamp(gamma, 0.70, 1.40);

        bool ok = ApplyGammaRampForDevice(mon.DeviceName, k, dim, gam);
        mon.SoftwareWarmthKelvin = k;
        mon.SoftwareDimPercent = dim;
        mon.SoftwareGamma = Math.Round(gam, 2);

        if (save)
        {
            var custom = GetOrCreateCustomization(mon.MonitorKey);
            custom.SoftwareWarmthKelvin = k;
            custom.SoftwareDimPercent = dim;
            custom.SoftwareGamma = mon.SoftwareGamma;
            SaveConfig();
        }
        return ok;
    }

    public void ResetSoftwareEyeCare(int monitorIndex)
    {
        var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (mon == null) return;
        ApplySoftwareEyeCare(monitorIndex, 6500, 100, 1.0, save: true);
        DisplaysUpdated?.Invoke();
    }

    private bool ApplyGammaRampForDevice(string gdiDeviceName, int kelvin, int dimPercent, double gamma)
    {
        IntPtr hdc = CreateDC(null, gdiDeviceName, null, IntPtr.Zero);
        if (hdc == IntPtr.Zero) return false;
        try
        {
            if (!_originalGammaRamps.ContainsKey(gdiDeviceName))
            {
                var orig = new RAMP { Red = new ushort[256], Green = new ushort[256], Blue = new ushort[256] };
                if (GetDeviceGammaRamp(hdc, ref orig))
                    _originalGammaRamps[gdiDeviceName] = orig;
            }

            if (kelvin >= 6500 && dimPercent >= 100 && Math.Abs(gamma - 1.0) < 0.01 &&
                _originalGammaRamps.TryGetValue(gdiDeviceName, out var savedOrig))
            {
                return SetDeviceGammaRamp(hdc, ref savedOrig);
            }

            var (rMul, gMul, bMul) = KelvinToRgbMultipliers(kelvin);
            double dimScale = dimPercent / 100.0;
            double invGamma = 1.0 / gamma;

            var ramp = new RAMP { Red = new ushort[256], Green = new ushort[256], Blue = new ushort[256] };
            for (int i = 0; i < 256; i++)
            {
                double norm = Math.Pow(i / 255.0, invGamma) * dimScale;
                ramp.Red[i] = (ushort)Math.Clamp(Math.Round(norm * rMul * 65535.0), 0, 65535);
                ramp.Green[i] = (ushort)Math.Clamp(Math.Round(norm * gMul * 65535.0), 0, 65535);
                ramp.Blue[i] = (ushort)Math.Clamp(Math.Round(norm * bMul * 65535.0), 0, 65535);
            }
            return SetDeviceGammaRamp(hdc, ref ramp);
        }
        catch { return false; }
        finally { DeleteDC(hdc); }
    }

    private void RestoreAllOriginalGammaRamps()
    {
        foreach (var kv in _originalGammaRamps)
        {
            IntPtr hdc = CreateDC(null, kv.Key, null, IntPtr.Zero);
            if (hdc == IntPtr.Zero) continue;
            try
            {
                var r = kv.Value;
                SetDeviceGammaRamp(hdc, ref r);
            }
            catch { }
            finally { DeleteDC(hdc); }
        }
    }

    private static (double R, double G, double B) KelvinToRgbMultipliers(int kelvin)
    {
        double temp = Math.Clamp(kelvin, 2700, 6500) / 100.0;
        double r = 1.0;
        double g = Math.Clamp((99.4708025861 * Math.Log(temp) - 161.1195681661) / 255.0, 0.35, 1.0);
        double b = temp <= 19 ? 0.0 : Math.Clamp((138.5177312231 * Math.Log(temp - 10.0) - 305.0447927307) / 255.0, 0.20, 1.0);
        return (r, g, b);
    }

    #endregion

    #region Live Refresh Rate Switcher & Display Profiles

    public (bool Success, string Message) SetRefreshRate(int monitorIndex, int targetHz)
    {
        var mon = Monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (mon == null || string.IsNullOrWhiteSpace(mon.DeviceName))
            return (false, "Monitor not found.");

        try
        {
            var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            if (!EnumDisplaySettings(mon.DeviceName, ENUM_CURRENT_SETTINGS, ref dm))
                return (false, "Could not read current display mode.");

            dm.dmDisplayFrequency = targetHz;
            dm.dmFields = DM_DISPLAYFREQUENCY;
            int res = ChangeDisplaySettingsEx(mon.DeviceName, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
            if (res == DISP_CHANGE_SUCCESSFUL)
            {
                mon.RefreshRateHz = targetHz;
                DisplaysUpdated?.Invoke();
                return (true, $"{mon.DisplayTitle} switched to {targetHz} Hz.");
            }
            return (false, $"Windows rejected {targetHz} Hz (code {res}).");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public (bool Success, string Message) ApplyProfile(string profileName, int? singleMonitorIndex = null)
    {
        var preset = Config.Profiles.FirstOrDefault(p => p.Name.Equals(profileName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (preset == null) return (false, $"Profile '{profileName}' not found.");

        if (Monitors.Count == 0) RefreshMonitors();
        var targets = singleMonitorIndex.HasValue
            ? Monitors.Where(m => m.Index == singleMonitorIndex.Value).ToList()
            : Monitors;

        if (targets.Count == 0) return (false, "No displays detected.");

        foreach (var mon in targets)
        {
            int targetBrightPct = preset.Brightness;
            if (!singleMonitorIndex.HasValue && preset.DimSecondaryDisplays && !mon.IsPrimary)
                targetBrightPct = Math.Clamp(preset.Brightness + preset.SecondaryBrightnessDelta, 5, 100);
            else if (_settings.Current.DisplayLinkBrightness)
                targetBrightPct = Math.Clamp(preset.Brightness + mon.LinkedBrightnessOffset, 0, 100);

            SetSingleMonitorBrightness(mon, DenormalizeFromPercent(mon, targetBrightPct));

            if (preset.Contrast.HasValue && mon.SupportsContrast)
                SetVcpFeature(mon.Index, 0x12, preset.Contrast.Value);

            if (preset.Sharpness.HasValue && mon.Features.Any(f => f.Code == 0x87))
                SetVcpFeature(mon.Index, 0x87, preset.Sharpness.Value);

            if (preset.ColorTempVcpValue.HasValue && mon.Features.Any(f => f.Code == 0x14))
                SetVcpFeature(mon.Index, 0x14, preset.ColorTempVcpValue.Value);

            if (mon.Brand == MonitorBrand.LG)
            {
                if (preset.LgPictureModeValue.HasValue && mon.Features.Any(f => f.Code == 0xF4))
                    SetVcpFeature(mon.Index, 0xF4, preset.LgPictureModeValue.Value);
                if (preset.LgOverdriveValue.HasValue && mon.Features.Any(f => f.Code == 0xF5))
                    SetVcpFeature(mon.Index, 0xF5, preset.LgOverdriveValue.Value);
            }
            else if (preset.GenericDisplayModeValue.HasValue && mon.Features.Any(f => f.Code == 0xDC))
            {
                SetVcpFeature(mon.Index, 0xDC, preset.GenericDisplayModeValue.Value);
            }

            ApplySoftwareEyeCare(mon.Index, preset.WarmthKelvin, preset.SoftwareDimPercent, preset.SoftwareGamma, save: true);
        }

        ActiveProfileName = preset.Name;
        DisplaysUpdated?.Invoke();
        return (true, $"Applied '{preset.Name}' display profile to {targets.Count} monitor(s).");
    }

    private void CheckNightSchedule()
    {
        var s = _settings.Current;
        if (!s.EnableDdcBrightness || !s.EnableNightDimSchedule) return;

        int hr = DateTime.Now.Hour;
        int start = Math.Clamp(s.NightDimStartHour, 0, 23);
        int end = Math.Clamp(s.DisplayNightEndHour, 0, 23);
        bool isNight = start > end ? (hr >= start || hr < end) : (hr >= start && hr < end);

        if (isNight && !_nightApplied)
        {
            _nightApplied = true;
            SetAllBrightness(s.NightDimBrightness);
            foreach (var mon in Monitors)
                ApplySoftwareEyeCare(mon.Index, s.DisplayNightWarmthKelvin, 100, 1.0, save: false);
        }
        else if (!isNight && _nightApplied)
        {
            _nightApplied = false;
            SetAllBrightness(s.DayBrightness);
            foreach (var mon in Monitors)
                ApplySoftwareEyeCare(mon.Index, 6500, 100, 1.0, save: false);
        }
    }

    #endregion

    #region EDID, WMI & GDI Helpers

    private static List<EdidRecord> ReadWmiEdidRecords()
    {
        var list = new List<EdidRecord>();
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\wmi", "SELECT ManufacturerName, ProductCodeID, UserFriendlyName, SerialNumberID, YearOfManufacture, InstanceName FROM WmiMonitorID");
            foreach (ManagementObject obj in searcher.Get())
            {
                list.Add(new EdidRecord
                {
                    ManufacturerCode = DecodeWmiAscii(obj["ManufacturerName"]),
                    ProductCode = DecodeWmiAscii(obj["ProductCodeID"]),
                    FriendlyName = DecodeWmiAscii(obj["UserFriendlyName"]),
                    SerialNumber = DecodeWmiAscii(obj["SerialNumberID"]),
                    Year = obj["YearOfManufacture"] is ushort y ? y : 0,
                    InstanceName = obj["InstanceName"]?.ToString() ?? ""
                });
            }
        }
        catch { }
        return list;
    }

    private static string DecodeWmiAscii(object? raw)
    {
        if (raw is not ushort[] arr || arr.Length == 0) return "";
        var sb = new StringBuilder(arr.Length);
        foreach (ushort ch in arr)
        {
            if (ch == 0) break;
            if (ch is >= 32 and <= 126) sb.Append((char)ch);
        }
        return sb.ToString().Trim();
    }

    private static (string DeviceId, string DeviceString) ReadGdiMonitorDeviceInfo(string gdiDisplayName)
    {
        try
        {
            var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
            if (EnumDisplayDevices(gdiDisplayName, 0, ref dd, 0))
                return (dd.DeviceID ?? "", dd.DeviceString ?? "");
        }
        catch { }
        return ("", "");
    }

    private static EdidRecord? MatchEdidRecord(string gdiDeviceId, List<EdidRecord> edids)
    {
        if (string.IsNullOrWhiteSpace(gdiDeviceId) || edids.Count == 0) return null;
        // gdiDeviceId looks like: MONITOR\GSM5B35\{4d36e96e-...}\0001
        var m = Regex.Match(gdiDeviceId, @"MONITOR\\([A-Za-z0-9]+)\\", RegexOptions.IgnoreCase);
        if (m.Success)
        {
            string pnpId = m.Groups[1].Value; // e.g., GSM5B35 or SKG1562
            var match = edids.FirstOrDefault(e => e.InstanceName.Contains(pnpId, StringComparison.OrdinalIgnoreCase));
            if (match != null) return match;
        }
        return null;
    }

    private static string ExtractPnpCodeFromDeviceId(string gdiDeviceId)
    {
        var m = Regex.Match(gdiDeviceId ?? "", @"MONITOR\\([A-Za-z]{3})", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
    }

    private static string FormatFriendlyModelName(MonitorBrand brand, string mfgCode, string rawName)
    {
        string n = (rawName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(n)) return $"{brand} Display";
        if (brand == MonitorBrand.LG && !n.StartsWith("LG", StringComparison.OrdinalIgnoreCase))
            return $"LG {n}";
        if (brand == MonitorBrand.Sony && !n.StartsWith("Sony", StringComparison.OrdinalIgnoreCase))
            return $"Sony {n}";
        if (brand == MonitorBrand.Creo && !n.Contains("Creo", StringComparison.OrdinalIgnoreCase) && !n.Contains("Kreo", StringComparison.OrdinalIgnoreCase))
            return $"Creo / {mfgCode} {n}";
        return n;
    }

    private static (int Width, int Height, int CurrentHz, List<int> AvailableHz) ReadDisplayModes(string gdiDeviceName)
    {
        int w = 0, h = 0, curHz = 0;
        var hzSet = new SortedSet<int>();
        try
        {
            var cur = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            if (EnumDisplaySettings(gdiDeviceName, ENUM_CURRENT_SETTINGS, ref cur))
            {
                w = cur.dmPelsWidth;
                h = cur.dmPelsHeight;
                curHz = cur.dmDisplayFrequency;
                if (curHz > 0) hzSet.Add(curHz);
            }

            var mode = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            for (int i = 0; EnumDisplaySettings(gdiDeviceName, i, ref mode); i++)
            {
                if (mode.dmPelsWidth == w && mode.dmPelsHeight == h && mode.dmDisplayFrequency >= 24)
                    hzSet.Add(mode.dmDisplayFrequency);
            }
        }
        catch { }
        return (w, h, curHz, hzSet.ToList());
    }

    private static int? TryReadWmiLaptopBrightness()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["CurrentBrightness"] != null)
                    return Convert.ToInt32(obj["CurrentBrightness"]);
            }
        }
        catch { }
        return null;
    }

    private static bool TrySetWmiLaptopBrightness(int percent)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject obj in searcher.Get())
            {
                obj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)Math.Clamp(percent, 0, 100) });
                return true;
            }
        }
        catch { }
        return false;
    }

    private static int NormalizeToPercent(DisplayMonitorInfo m, int raw)
    {
        int span = Math.Max(1, m.MaxBrightness - m.MinBrightness);
        return Math.Clamp((int)Math.Round((raw - m.MinBrightness) * 100.0 / span), 0, 100);
    }

    private static int DenormalizeFromPercent(DisplayMonitorInfo m, int pct)
    {
        int span = Math.Max(1, m.MaxBrightness - m.MinBrightness);
        return m.MinBrightness + (int)Math.Round(span * Math.Clamp(pct, 0, 100) / 100.0);
    }

    private void ReleaseHandlesLocked()
    {
        var valid = _handles.Where(h => h.hPhysicalMonitor != IntPtr.Zero).ToArray();
        if (valid.Length > 0)
        {
            try { DestroyPhysicalMonitors((uint)valid.Length, valid); } catch { }
        }
        _handles.Clear();
    }

    public void Dispose()
    {
        _scheduleTimer.Stop();
        _scheduleTimer.Dispose();
        RestoreAllOriginalGammaRamps();
        lock (_lock) ReleaseHandlesLocked();
    }

    #endregion
}
