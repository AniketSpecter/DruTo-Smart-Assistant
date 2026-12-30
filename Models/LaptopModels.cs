namespace AniketTools.Models;

public enum LaptopOemBrand
{
    DesktopOrGeneric,
    Lenovo,
    HP,
    Asus,
    Dell,
    Acer,
    MSI,
    Razer,
    Samsung,
    MicrosoftSurface
}

public enum WindowsPowerOverlayMode
{
    BetterBattery,
    Balanced,
    BestPerformance
}

public enum LidCloseAction
{
    DoNothing = 0,
    Sleep = 1,
    Hibernate = 2,
    ShutDown = 3
}

public enum LenovoThermalMode
{
    Unknown = 0,
    Quiet = 1,
    Balanced = 2,
    Performance = 3
}

public class LaptopHardwareSnapshot
{
    // System & OEM Identity
    public bool IsLaptop { get; set; }
    public bool IsSimulatedPreview { get; set; }
    public LaptopOemBrand OemBrand { get; set; } = LaptopOemBrand.DesktopOrGeneric;
    public string Manufacturer { get; set; } = "";
    public string ModelName { get; set; } = "";
    public string BrandBadgeText { get; set; } = "WINDOWS PC";

    // Power & Battery Health (from root\wmi BatteryStaticData / FullChargedCapacity / BatteryStatus)
    public bool HasBattery { get; set; }
    public bool IsOnAcPower { get; set; } = true;
    public bool IsCharging { get; set; }
    public int BatteryPercent { get; set; } = 100;
    public int DesignCapacityMwh { get; set; }
    public int FullChargedCapacityMwh { get; set; }
    public int RemainingCapacityMwh { get; set; }
    public double HealthPercent { get; set; } = 100.0;
    public double WearPercent => Math.Max(0, Math.Round(100.0 - HealthPercent, 1));
    public double ChargeDischargeWatts { get; set; } // +Watts charging, -Watts discharging
    public double VoltageVolts { get; set; }
    public int CycleCount { get; set; }
    public TimeSpan? EstimatedRemaining { get; set; }

    // Universal Windows Controls
    public WindowsPowerOverlayMode ActiveOverlayMode { get; set; } = WindowsPowerOverlayMode.Balanced;
    public int CpuMaxStateAcPercent { get; set; } = 100;
    public int CpuMaxStateDcPercent { get; set; } = 80;
    public LidCloseAction LidCloseAcAction { get; set; } = LidCloseAction.Sleep;

    // OEM-Specific Safe WMI Capabilities (dynamically discovered!)
    public bool HasLenovoGameZoneWmi { get; set; }
    public LenovoThermalMode LenovoThermalMode { get; set; } = LenovoThermalMode.Unknown;
    public bool LenovoWinKeyLocked { get; set; }
    public bool LenovoTouchpadLocked { get; set; }
    public bool LenovoOverdriveOn { get; set; }
    public bool HasLenovoEnergyDriver { get; set; }

    public bool HasHpWmiInterface { get; set; }
    public bool HasAsusAcpiInterface { get; set; }
    public bool HasDellBiosWmi { get; set; }
    public string OemCapabilitySummary { get; set; } = "";
}
