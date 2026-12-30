using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using AniketTools.Models;
using Forms = System.Windows.Forms;

namespace AniketTools.Services;

/// <summary>
/// Universal Windows 11 Laptop & Power Hardware Control Engine:
/// - Auto-detects OEM Laptop/Desktop identity (Lenovo Legion/IdeaPad/ThinkPad, HP OMEN/Victus, ASUS ROG/TUF, Dell/Alienware, Acer, MSI, Surface).
/// - Exact Battery Health/Wear (mWh), Charge/Discharge Watts, Voltage, Cycle Count & 1-Click Windows Battery Report.
/// - Windows 11 Native Power Mode Slider (Efficiency / Balanced / Best Performance via powrprof.dll).
/// - Quiet CPU Thermal Cap (AC & Battery Max Processor State %) + 1-Click Lid-Close Dock Mode ("Do Nothing" on AC).
/// - Smart AC ↔ Battery Automation (Auto 60Hz on Battery / Max Hz on AC, Auto Power Mode & Brightness, Charge Limit Alert).
/// - Safe OEM WMI Detection & Controls (Lenovo LENOVO_GAMEZONE_DATA Quiet/Balanced/Performance, WinKey/Touchpad Lock, Overdrive; HP/ASUS/Dell detection).
/// </summary>
public class LaptopControlService : IDisposable
{
    [DllImport("powrprof.dll", EntryPoint = "PowerSetActiveOverlayScheme")]
    private static extern uint PowerSetActiveOverlayScheme(Guid overlaySchemeGuid);

    [DllImport("powrprof.dll", EntryPoint = "PowerGetActualOverlayScheme")]
    private static extern uint PowerGetActualOverlayScheme(out Guid actualOverlayGuid);

    private static readonly Guid OverlayBetterBattery = new("961cc777-2547-4f9d-8174-7d86181b8a7a");
    private static readonly Guid OverlayBalanced = new("00000000-0000-0000-0000-000000000000");
    private static readonly Guid OverlayBestPerformance = new("ded574b5-45a0-4f42-8737-46345c09c238");

    private static readonly int[] LaptopChassisTypes = { 8, 9, 10, 11, 14, 30, 31, 32 };

    private readonly SettingsService _settings;
    private readonly MonitorBrightnessService _display;
    private readonly System.Timers.Timer _pollTimer;

    private bool? _lastAcPowerState;
    private DateTime _lastChargeAlert = DateTime.MinValue;
    private DateTime _lastLowBatAlert = DateTime.MinValue;
    private int _savedMaxAcRefreshRate = 0;

    public LaptopHardwareSnapshot Latest { get; private set; } = new();
    public bool SimulateLaptopPreview { get; set; }

    public event Action<LaptopHardwareSnapshot>? SnapshotUpdated;
    public event Action<string, string>? LaptopNotificationRequested;

    public LaptopControlService(SettingsService settings, MonitorBrightnessService display)
    {
        _settings = settings;
        _display = display;

        _pollTimer = new System.Timers.Timer(5000);
        _pollTimer.Elapsed += (_, _) => PollTick();
    }

    public void Start()
    {
        Task.Run(() =>
        {
            DetectStaticMachineInfo();
            PollTick();
            _pollTimer.Start();
        });
    }

    public LaptopHardwareSnapshot RefreshNow()
    {
        DetectStaticMachineInfo();
        PollTick();
        return Latest;
    }

    private void DetectStaticMachineInfo()
    {
        try
        {
            string mfg = "";
            string model = "";
            bool isLaptop = false;

            using (var cs = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem"))
            {
                foreach (ManagementObject obj in cs.Get())
                {
                    mfg = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    model = obj["Model"]?.ToString()?.Trim() ?? "";
                    break;
                }
            }

            using (var enc = new ManagementObjectSearcher("SELECT ChassisTypes FROM Win32_SystemEnclosure"))
            {
                foreach (ManagementObject obj in enc.Get())
                {
                    if (obj["ChassisTypes"] is ushort[] types && types.Any(t => LaptopChassisTypes.Contains(t)))
                        isLaptop = true;
                }
            }

            var ps = Forms.SystemInformation.PowerStatus;
            bool hasBat = ps.BatteryChargeStatus != Forms.BatteryChargeStatus.NoSystemBattery &&
                          ps.BatteryChargeStatus != Forms.BatteryChargeStatus.Unknown;
            if (hasBat) isLaptop = true;

            var oem = ResolveOemBrand(mfg, model);

            Latest.Manufacturer = mfg;
            Latest.ModelName = model;
            Latest.IsLaptop = isLaptop;
            Latest.OemBrand = oem;
            Latest.BrandBadgeText = BuildBrandBadge(oem, model, isLaptop);

            // Safely probe OEM-exposed WMI / ACPI interfaces (read-only discovery!)
            Latest.HasLenovoGameZoneWmi = ProbeWmiClassExists(@"root\WMI", "LENOVO_GAMEZONE_DATA");
            Latest.HasLenovoEnergyDriver = File.Exists(@"\\.\EnergyDrv");
            Latest.HasHpWmiInterface = ProbeWmiClassExists(@"root\WMI", "hpqBIntM") || ProbeWmiClassExists(@"root\HP\InstrumentedBIOS", "HP_BIOSSetting");
            Latest.HasAsusAcpiInterface = ProbeWmiClassExists(@"root\WMI", "AsusAtkWmi_WMNB");
            Latest.HasDellBiosWmi = ProbeWmiClassExists(@"root\dcim\sysman", "DCIM_BIOSService");

            Latest.OemCapabilitySummary = BuildOemCapabilitySummary(Latest);
        }
        catch { }
    }

    private void PollTick()
    {
        try
        {
            if (SimulateLaptopPreview && !Latest.HasBattery)
            {
                ApplySimulatedLaptopMetrics();
                SnapshotUpdated?.Invoke(Latest);
                return;
            }

            var ps = Forms.SystemInformation.PowerStatus;
            bool hasBat = ps.BatteryChargeStatus != Forms.BatteryChargeStatus.NoSystemBattery &&
                          ps.BatteryChargeStatus != Forms.BatteryChargeStatus.Unknown;
            bool onAc = ps.PowerLineStatus == Forms.PowerLineStatus.Online;
            bool charging = (ps.BatteryChargeStatus & Forms.BatteryChargeStatus.Charging) != 0;
            int pct = Math.Clamp((int)Math.Round(ps.BatteryLifePercent * 100), 0, 100);

            Latest.IsSimulatedPreview = false;
            Latest.HasBattery = hasBat;
            Latest.IsOnAcPower = onAc;
            Latest.IsCharging = charging;
            Latest.BatteryPercent = hasBat ? pct : 100;
            Latest.EstimatedRemaining = ps.BatteryLifeRemaining > 0
                ? TimeSpan.FromSeconds(ps.BatteryLifeRemaining)
                : null;

            if (hasBat)
                ReadWmiBatteryTelemetry(Latest);

            Latest.ActiveOverlayMode = ReadWindowsPowerOverlay();

            if (Latest.HasLenovoGameZoneWmi)
                ReadLenovoGameZoneState(Latest);

            // Detect AC <-> Battery transitions for Smart Laptop Auto-Pilot!
            if (hasBat && _lastAcPowerState.HasValue && _lastAcPowerState.Value != onAc)
                HandlePowerSourceTransition(onAc);
            _lastAcPowerState = onAc;

            // Check Charge Limit Alert (e.g. "Battery reached 80% — unplug to extend lifespan") & Low Battery Alert
            if (hasBat) CheckBatteryCareAlerts(pct, onAc, charging);

            SnapshotUpdated?.Invoke(Latest);
        }
        catch { }
    }

    private void ApplySimulatedLaptopMetrics()
    {
        Latest.IsSimulatedPreview = true;
        Latest.IsLaptop = true;
        Latest.HasBattery = true;
        Latest.IsOnAcPower = true;
        Latest.IsCharging = true;
        Latest.BatteryPercent = 78;
        Latest.DesignCapacityMwh = 80000;
        Latest.FullChargedCapacityMwh = 76400;
        Latest.RemainingCapacityMwh = 59592;
        Latest.HealthPercent = 95.5;
        Latest.ChargeDischargeWatts = 42.6;
        Latest.VoltageVolts = 16.42;
        Latest.CycleCount = 64;
        Latest.EstimatedRemaining = TimeSpan.FromMinutes(38);
        Latest.ActiveOverlayMode = ReadWindowsPowerOverlay();
        Latest.BrandBadgeText = "LAPTOP PREVIEW // UNIVERSAL";
        Latest.OemCapabilitySummary = "Preview Mode — Real Lenovo Legion / HP OMEN / ASUS ROG / Dell WMI controls auto-activate on supported laptops";
    }

    private void HandlePowerSourceTransition(bool nowOnAc)
    {
        var s = _settings.Current;
        if (!s.LaptopAutoSwitchOnBattery) return;

        if (!nowOnAc)
        {
            // Switched to Battery -> Power Saving Auto-Pilot (like G-Helper & Legion Toolkit!)
            if (s.LaptopAutoPowerModeOnBattery)
                SetWindowsPowerOverlay(WindowsPowerOverlayMode.BetterBattery);

            if (s.LaptopAuto60HzOnBattery)
            {
                var primary = _display.Monitors.FirstOrDefault(m => m.IsPrimary) ?? _display.Monitors.FirstOrDefault();
                if (primary != null && primary.RefreshRateHz > 60 && primary.AvailableRefreshRates.Contains(60))
                {
                    _savedMaxAcRefreshRate = primary.RefreshRateHz;
                    _display.SetRefreshRate(primary.Index, 60);
                }
            }

            if (s.LaptopAutoDimOnBattery)
                _display.SetAllBrightness(s.LaptopBatteryBrightness);

            LaptopNotificationRequested?.Invoke("Battery Eco Auto-Pilot Active",
                "Switched to Power Efficiency" + (s.LaptopAuto60HzOnBattery ? " + 60Hz" : "") + (s.LaptopAutoDimOnBattery ? $" + {s.LaptopBatteryBrightness}% brightness" : "") + ".");
        }
        else
        {
            // Plugged back into AC -> Restore Performance & Max Hz
            if (s.LaptopAutoPowerModeOnBattery)
                SetWindowsPowerOverlay(WindowsPowerOverlayMode.Balanced);

            if (s.LaptopAuto60HzOnBattery)
            {
                var primary = _display.Monitors.FirstOrDefault(m => m.IsPrimary) ?? _display.Monitors.FirstOrDefault();
                if (primary != null && primary.AvailableRefreshRates.Count > 0)
                {
                    int targetHz = _savedMaxAcRefreshRate > 60 ? _savedMaxAcRefreshRate : primary.AvailableRefreshRates.Max();
                    if (targetHz > primary.RefreshRateHz)
                        _display.SetRefreshRate(primary.Index, targetHz);
                }
            }

            if (s.LaptopAutoDimOnBattery)
                _display.SetAllBrightness(s.DayBrightness);

            LaptopNotificationRequested?.Invoke("AC Power Connected", "Restored AC performance mode, refresh rate, and display brightness.");
        }
    }

    private void CheckBatteryCareAlerts(int pct, bool onAc, bool charging)
    {
        var s = _settings.Current;
        if (s.LaptopChargeLimitAlertEnabled && onAc && charging && pct >= s.LaptopChargeLimitAlertPercent)
        {
            if ((DateTime.Now - _lastChargeAlert).TotalMinutes >= 15)
            {
                _lastChargeAlert = DateTime.Now;
                LaptopNotificationRequested?.Invoke(
                    $"Battery Charge Guard ({pct}%)",
                    $"Reached your {s.LaptopChargeLimitAlertPercent}% battery health target. Unplug or enable Conservation Mode to prolong battery lifespan.");
            }
        }
        else if (!onAc && pct <= 20 && pct > 0)
        {
            if ((DateTime.Now - _lastLowBatAlert).TotalMinutes >= 10)
            {
                _lastLowBatAlert = DateTime.Now;
                LaptopNotificationRequested?.Invoke(
                    $"Low Battery ({pct}%)",
                    "Plug in your charger or switch to Best Power Efficiency mode.");
            }
        }
    }

    #region Universal Windows 11 Controls (Power Slider, CPU Max State, Lid Close, Battery Report)

    public bool SetWindowsPowerOverlay(WindowsPowerOverlayMode mode)
    {
        try
        {
            Guid guid = mode switch
            {
                WindowsPowerOverlayMode.BetterBattery => OverlayBetterBattery,
                WindowsPowerOverlayMode.BestPerformance => OverlayBestPerformance,
                _ => OverlayBalanced
            };
            uint res = PowerSetActiveOverlayScheme(guid);
            if (res == 0)
            {
                Latest.ActiveOverlayMode = mode;
                SnapshotUpdated?.Invoke(Latest);
                return true;
            }
        }
        catch { }
        return false;
    }

    private static WindowsPowerOverlayMode ReadWindowsPowerOverlay()
    {
        try
        {
            if (PowerGetActualOverlayScheme(out Guid g) == 0)
            {
                if (g == OverlayBetterBattery) return WindowsPowerOverlayMode.BetterBattery;
                if (g == OverlayBestPerformance) return WindowsPowerOverlayMode.BestPerformance;
            }
        }
        catch { }
        return WindowsPowerOverlayMode.Balanced;
    }

    /// <summary>
    /// Sets Windows CPU Maximum Processor State % for AC or Battery via official powercfg.
    /// Setting 75-85% on battery keeps laptop fans whisper-quiet & drastically lowers temps!
    /// </summary>
    public (bool Success, string Message) SetCpuMaxProcessorState(int acPercent, int dcPercent)
    {
        int ac = Math.Clamp(acPercent, 30, 100);
        int dc = Math.Clamp(dcPercent, 30, 100);
        try
        {
            // SUB_PROCESSOR = 54533251-82be-4824-96c1-47b60b740d00, PROCTHROTTLEMAX = bc5038f7-23e0-4960-96da-33abaf5935ec
            RunPowerCfg($"/setacvalueindex SCHEME_CURRENT 54533251-82be-4824-96c1-47b60b740d00 bc5038f7-23e0-4960-96da-33abaf5935ec {ac}");
            RunPowerCfg($"/setdcvalueindex SCHEME_CURRENT 54533251-82be-4824-96c1-47b60b740d00 bc5038f7-23e0-4960-96da-33abaf5935ec {dc}");
            RunPowerCfg("/setactive SCHEME_CURRENT");

            Latest.CpuMaxStateAcPercent = ac;
            Latest.CpuMaxStateDcPercent = dc;
            SnapshotUpdated?.Invoke(Latest);
            return (true, $"CPU Max State set to AC {ac}% / Battery {dc}%.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Configures Laptop Lid Close Action when plugged in (0 = Do Nothing for Clamshell Dock Mode with External Monitors, 1 = Sleep, 2 = Hibernate).
    /// </summary>
    public (bool Success, string Message) SetLidCloseActionOnAc(LidCloseAction action)
    {
        try
        {
            // SUB_BUTTONS = 4f971e89-eebd-4455-a8de-9e59040e7347, LIDACTION = 5ca83367-6e45-459f-a27b-476b1d01c936
            RunPowerCfg($"/setacvalueindex SCHEME_CURRENT 4f971e89-eebd-4455-a8de-9e59040e7347 5ca83367-6e45-459f-a27b-476b1d01c936 {(int)action}");
            RunPowerCfg("/setactive SCHEME_CURRENT");
            Latest.LidCloseAcAction = action;
            SnapshotUpdated?.Invoke(Latest);
            return (true, $"Lid Close on AC set to: {action}");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public (bool Success, string Message) GenerateAndOpenBatteryReport()
    {
        try
        {
            string outPath = Path.Combine(_settings.DataDirectory, "battery_report.html");
            RunPowerCfg($"/batteryreport /output \"{outPath}\"");
            if (File.Exists(outPath))
            {
                Process.Start(new ProcessStartInfo(outPath) { UseShellExecute = true });
                return (true, "Opened official Windows Battery Health Report.");
            }
            return (false, "No battery present on this PC to generate a battery report.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    #endregion

    #region Safe OEM WMI Controls (Lenovo Legion / IdeaPad GameZone)

    public (bool Success, string Message) SetLenovoThermalMode(LenovoThermalMode mode)
    {
        if (!Latest.HasLenovoGameZoneWmi)
            return (false, "Lenovo GameZone WMI interface not present on this device.");

        if (InvokeLenovoGameZoneMethod("SetSmartFanMode", (uint)mode))
        {
            Latest.LenovoThermalMode = mode;
            SnapshotUpdated?.Invoke(Latest);
            return (true, $"Lenovo Thermal Mode switched to {mode}.");
        }
        return (false, "Failed to switch Lenovo Thermal Mode (may require Admin privileges).");
    }

    public (bool Success, string Message) SetLenovoWinKeyLock(bool locked)
    {
        if (!Latest.HasLenovoGameZoneWmi) return (false, "Lenovo GameZone WMI not available.");
        if (InvokeLenovoGameZoneMethod("SetWinKeyStatus", locked ? 1u : 0u))
        {
            Latest.LenovoWinKeyLocked = locked;
            SnapshotUpdated?.Invoke(Latest);
            return (true, locked ? "Lenovo Win-Key Locked for Gaming." : "Lenovo Win-Key Unlocked.");
        }
        return (false, "Could not update Lenovo Win-Key status.");
    }

    public (bool Success, string Message) SetLenovoTouchpadLock(bool locked)
    {
        if (!Latest.HasLenovoGameZoneWmi) return (false, "Lenovo GameZone WMI not available.");
        if (InvokeLenovoGameZoneMethod("SetTouchPadLock", locked ? 1u : 0u))
        {
            Latest.LenovoTouchpadLocked = locked;
            SnapshotUpdated?.Invoke(Latest);
            return (true, locked ? "Lenovo Touchpad Locked." : "Lenovo Touchpad Enabled.");
        }
        return (false, "Could not update Lenovo Touchpad lock.");
    }

    public (bool Success, string Message) SetLenovoPanelOverdrive(bool enable)
    {
        if (!Latest.HasLenovoGameZoneWmi) return (false, "Lenovo GameZone WMI not available.");
        if (InvokeLenovoGameZoneMethod("SetOverDriveStatus", enable ? 1u : 0u))
        {
            Latest.LenovoOverdriveOn = enable;
            SnapshotUpdated?.Invoke(Latest);
            return (true, enable ? "Lenovo Panel Overdrive Enabled." : "Lenovo Panel Overdrive Disabled.");
        }
        return (false, "Could not update Lenovo Panel Overdrive.");
    }

    private static void ReadLenovoGameZoneState(LaptopHardwareSnapshot snap)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_GAMEZONE_DATA");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (TryInvokeUintGetter(obj, "GetSmartFanMode", out uint fanMode) && fanMode is >= 1 and <= 3)
                    snap.LenovoThermalMode = (LenovoThermalMode)fanMode;
                if (TryInvokeUintGetter(obj, "GetWinKeyStatus", out uint wk))
                    snap.LenovoWinKeyLocked = wk == 1;
                if (TryInvokeUintGetter(obj, "GetTouchPadLockStatus", out uint tp))
                    snap.LenovoTouchpadLocked = tp == 1;
                if (TryInvokeUintGetter(obj, "GetOverDriveStatus", out uint od))
                    snap.LenovoOverdriveOn = od == 1;
                break;
            }
        }
        catch { }
    }

    private static bool InvokeLenovoGameZoneMethod(string methodName, uint data)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM LENOVO_GAMEZONE_DATA");
            foreach (ManagementObject obj in searcher.Get())
            {
                var inParams = obj.GetMethodParameters(methodName);
                inParams["Data"] = data;
                obj.InvokeMethod(methodName, inParams, null);
                return true;
            }
        }
        catch { }
        return false;
    }

    private static bool TryInvokeUintGetter(ManagementObject obj, string method, out uint val)
    {
        val = 0;
        try
        {
            var outParams = obj.InvokeMethod(method, null, null);
            if (outParams?["Data"] != null)
            {
                val = Convert.ToUInt32(outParams["Data"]);
                return true;
            }
        }
        catch { }
        return false;
    }

    #endregion

    #region WMI Battery Telemetry & Helpers

    private static void ReadWmiBatteryTelemetry(LaptopHardwareSnapshot snap)
    {
        try
        {
            int design = 0, full = 0, remaining = 0, cycles = 0;
            double watts = 0, volts = 0;

            using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT DesignedCapacity FROM BatteryStaticData"))
            {
                foreach (ManagementObject o in s.Get())
                {
                    if (o["DesignedCapacity"] != null) design += Convert.ToInt32(o["DesignedCapacity"]);
                }
            }

            using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity"))
            {
                foreach (ManagementObject o in s.Get())
                {
                    if (o["FullChargedCapacity"] != null) full += Convert.ToInt32(o["FullChargedCapacity"]);
                }
            }

            using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT RemainingCapacity, ChargeRate, DischargeRate, Voltage, Charging, Discharging FROM BatteryStatus"))
            {
                foreach (ManagementObject o in s.Get())
                {
                    if (o["RemainingCapacity"] != null) remaining += Convert.ToInt32(o["RemainingCapacity"]);
                    if (o["Voltage"] != null && volts == 0) volts = Convert.ToDouble(o["Voltage"]) / 1000.0;

                    bool isChg = o["Charging"] is bool cb && cb;
                    bool isDis = o["Discharging"] is bool db && db;
                    int cRate = o["ChargeRate"] != null ? Convert.ToInt32(o["ChargeRate"]) : 0;
                    int dRate = o["DischargeRate"] != null ? Convert.ToInt32(o["DischargeRate"]) : 0;

                    if (isChg && cRate > 0 && cRate < 500000) watts += cRate / 1000.0;
                    else if (isDis && dRate > 0 && dRate < 500000) watts -= dRate / 1000.0;
                }
            }

            try
            {
                using var s = new ManagementObjectSearcher(@"root\wmi", "SELECT CycleCount FROM BatteryCycleCount");
                foreach (ManagementObject o in s.Get())
                {
                    if (o["CycleCount"] != null) cycles = Convert.ToInt32(o["CycleCount"]);
                    break;
                }
            }
            catch { }

            if (design > 0)
            {
                snap.DesignCapacityMwh = design;
                snap.FullChargedCapacityMwh = full > 0 ? full : design;
                snap.HealthPercent = Math.Clamp(Math.Round((double)snap.FullChargedCapacityMwh / design * 100.0, 1), 1, 100);
            }
            snap.RemainingCapacityMwh = remaining;
            snap.ChargeDischargeWatts = Math.Round(watts, 1);
            snap.VoltageVolts = Math.Round(volts, 2);
            snap.CycleCount = cycles;
        }
        catch { }
    }

    private static bool ProbeWmiClassExists(string ns, string className)
    {
        try
        {
            using var s = new ManagementObjectSearcher(ns, $"SELECT * FROM {className}");
            using var results = s.Get();
            return results.Count > 0;
        }
        catch { return false; }
    }

    private static LaptopOemBrand ResolveOemBrand(string mfg, string model)
    {
        string all = $"{mfg} {model}".ToUpperInvariant();
        if (all.Contains("LENOVO") || all.Contains("LEGION") || all.Contains("THINKPAD") || all.Contains("IDEAPAD")) return LaptopOemBrand.Lenovo;
        if (all.Contains("HP") || all.Contains("HEWLETT") || all.Contains("OMEN") || all.Contains("VICTUS") || all.Contains("ELITEBOOK")) return LaptopOemBrand.HP;
        if (all.Contains("ASUS") || all.Contains("ROG") || all.Contains("TUF") || all.Contains("ZENBOOK") || all.Contains("VIVOBOOK")) return LaptopOemBrand.Asus;
        if (all.Contains("DELL") || all.Contains("ALIENWARE") || all.Contains("XPS")) return LaptopOemBrand.Dell;
        if (all.Contains("ACER") || all.Contains("PREDATOR") || all.Contains("NITRO")) return LaptopOemBrand.Acer;
        if (all.Contains("MSI") || all.Contains("MICRO-STAR")) return LaptopOemBrand.MSI;
        if (all.Contains("RAZER")) return LaptopOemBrand.Razer;
        if (all.Contains("SAMSUNG")) return LaptopOemBrand.Samsung;
        if (all.Contains("SURFACE")) return LaptopOemBrand.MicrosoftSurface;
        return LaptopOemBrand.DesktopOrGeneric;
    }

    private static string BuildBrandBadge(LaptopOemBrand oem, string model, bool isLaptop)
    {
        if (!isLaptop) return "DESKTOP PC // AC POWER";
        return oem switch
        {
            LaptopOemBrand.Lenovo => model.Contains("Legion", StringComparison.OrdinalIgnoreCase) ? "LENOVO LEGION" : "LENOVO LAPTOP",
            LaptopOemBrand.HP => model.Contains("OMEN", StringComparison.OrdinalIgnoreCase) ? "HP OMEN" : (model.Contains("Victus", StringComparison.OrdinalIgnoreCase) ? "HP VICTUS" : "HP LAPTOP"),
            LaptopOemBrand.Asus => model.Contains("ROG", StringComparison.OrdinalIgnoreCase) ? "ASUS ROG" : (model.Contains("TUF", StringComparison.OrdinalIgnoreCase) ? "ASUS TUF" : "ASUS LAPTOP"),
            LaptopOemBrand.Dell => model.Contains("Alienware", StringComparison.OrdinalIgnoreCase) ? "ALIENWARE" : "DELL LAPTOP",
            LaptopOemBrand.Acer => "ACER PREDATOR / NITRO",
            LaptopOemBrand.MSI => "MSI GAMING LAPTOP",
            LaptopOemBrand.Razer => "RAZER BLADE",
            LaptopOemBrand.Samsung => "SAMSUNG GALAXY BOOK",
            LaptopOemBrand.MicrosoftSurface => "MICROSOFT SURFACE",
            _ => "WINDOWS 11 LAPTOP"
        };
    }

    private static string BuildOemCapabilitySummary(LaptopHardwareSnapshot snap)
    {
        var parts = new List<string>();
        if (snap.HasLenovoGameZoneWmi) parts.Add("Lenovo GameZone WMI (Thermal Modes, WinKey, Touchpad, Overdrive)");
        if (snap.HasLenovoEnergyDriver) parts.Add("Lenovo EnergyDrv ACPI");
        if (snap.HasHpWmiInterface) parts.Add("HP BIOS/OMEN WMI Detected");
        if (snap.HasAsusAcpiInterface) parts.Add("ASUS ATK WMI Detected");
        if (snap.HasDellBiosWmi) parts.Add("Dell BIOS WMI Detected");
        if (parts.Count == 0)
            return snap.IsLaptop
                ? "Universal Windows 11 Laptop Engine (Battery Health, Power Slider, Quiet CPU Cap, AC/Battery Auto-Pilot)"
                : "Desktop PC Detected — Universal Power Slider, CPU Quiet Cap, Caffeine & Pomodoro Active";
        return string.Join(" • ", parts);
    }

    private static void RunPowerCfg(string args)
    {
        var psi = new ProcessStartInfo("powercfg", args)
        {
            CreateNoWindow = true,
            UseShellExecute = false
        };
        using var p = Process.Start(psi);
        p?.WaitForExit(3000);
    }

    #endregion

    public void Dispose()
    {
        _pollTimer.Stop();
        _pollTimer.Dispose();
    }
}
