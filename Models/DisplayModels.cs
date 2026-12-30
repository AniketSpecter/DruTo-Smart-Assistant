using System.Text.Json.Serialization;

namespace AniketTools.Models;

public enum MonitorBrand
{
    Unknown,
    LG,
    Sony,
    Creo,
    Asus,
    Dell,
    Samsung,
    BenQ,
    MSI,
    Gigabyte,
    AOC,
    Acer,
    HP,
    Lenovo,
    ViewSonic,
    Philips,
    Apple,
    Eizo,
    InternalLaptop
}

public enum VcpControlKind
{
    ContinuousSlider,
    DiscreteSelect,
    ActionButton
}

public class VcpDiscreteOption
{
    public int Value { get; set; }
    public string Label { get; set; } = "";

    public VcpDiscreteOption() { }
    public VcpDiscreteOption(int value, string label)
    {
        Value = value;
        Label = label;
    }

    public override string ToString() => Label;
}

public class DisplayVcpFeature
{
    public byte Code { get; set; }
    public string CodeHex => $"0x{Code:X2}";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Luminance"; // Luminance | Gaming | Color | Input | Audio | Power | Custom
    public string Description { get; set; } = "";
    public VcpControlKind Kind { get; set; } = VcpControlKind.ContinuousSlider;
    public int CurrentValue { get; set; }
    public int MinValue { get; set; }
    public int MaxValue { get; set; } = 100;
    public List<VcpDiscreteOption> Options { get; set; } = new();
    public bool IsVendorSpecific { get; set; }
    public bool IsCustomUserAdded { get; set; }
    public bool IsHiddenByUser { get; set; }
    public bool IsReadOnly { get; set; }
}

public class DisplayMonitorInfo
{
    public int Index { get; set; }
    public string MonitorKey { get; set; } = ""; // Stable key e.g. "GSM5B35_0" or "SKG1562_0"
    public string DeviceName { get; set; } = ""; // \\.\DISPLAY1
    public string DeviceId { get; set; } = "";   // MONITOR\GSM5B35\...
    public string ManufacturerCode { get; set; } = ""; // GSM, SKG, SNY...
    public MonitorBrand Brand { get; set; } = MonitorBrand.Unknown;
    public string BrandDisplayName { get; set; } = "Generic Display";
    public string BrandBadgeText { get; set; } = "DISPLAY";
    public string BrandAccentHex { get; set; } = "#38BDF8";
    public string ModelName { get; set; } = "Display";
    public string CustomNickname { get; set; } = "";
    public string SerialNumber { get; set; } = "";
    public int ManufactureYear { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsInternalLaptop { get; set; }

    // Live Mode & Capabilities
    public int Width { get; set; }
    public int Height { get; set; }
    public int RefreshRateHz { get; set; }
    public List<int> AvailableRefreshRates { get; set; } = new();
    public string MccsVersion { get; set; } = "";
    public string RawCapabilities { get; set; } = "";
    public bool SupportsDdc { get; set; }
    public bool SupportsWmiBrightness { get; set; }

    // Quick Luminance properties (kept synced with VCP 0x10 / 0x12 / WMI)
    public int Brightness { get; set; } = 75;
    public int MinBrightness { get; set; }
    public int MaxBrightness { get; set; } = 100;
    public int Contrast { get; set; } = 50;
    public bool SupportsContrast { get; set; }

    // Per-monitor Software Eye-Care & Calibration (works on 100% of monitors!)
    public int SoftwareWarmthKelvin { get; set; } = 6500;
    public int SoftwareDimPercent { get; set; } = 100;
    public double SoftwareGamma { get; set; } = 1.0;
    public int LinkedBrightnessOffset { get; set; } // -30 to +30

    // Dynamically discovered hardware features + custom user VCP controls
    public List<DisplayVcpFeature> Features { get; set; } = new();

    [JsonIgnore]
    public string DisplayTitle => !string.IsNullOrWhiteSpace(CustomNickname)
        ? CustomNickname
        : (!string.IsNullOrWhiteSpace(ModelName) ? ModelName : $"Display {Index + 1}");

    [JsonIgnore]
    public string SpecsSummary
    {
        get
        {
            string res = Width > 0 && Height > 0 ? $"{Width}×{Height}" : "Active";
            string hz = RefreshRateHz > 0 ? $" @ {RefreshRateHz}Hz" : "";
            string proto = SupportsDdc
                ? (string.IsNullOrEmpty(MccsVersion) ? "DDC/CI" : $"DDC/CI {MccsVersion}")
                : (SupportsWmiBrightness ? "WMI Panel" : "Software Eye-Care");
            return $"{res}{hz} • {proto}";
        }
    }
}

public class CustomVcpDefinition
{
    public byte Code { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Custom";
    public VcpControlKind Kind { get; set; } = VcpControlKind.ContinuousSlider;
    public int MinValue { get; set; }
    public int MaxValue { get; set; } = 100;
    public List<VcpDiscreteOption> Options { get; set; } = new();
}

public class MonitorUserCustomization
{
    public string MonitorKey { get; set; } = "";
    public string CustomNickname { get; set; } = "";
    public int LinkedBrightnessOffset { get; set; }
    public int SoftwareWarmthKelvin { get; set; } = 6500;
    public int SoftwareDimPercent { get; set; } = 100;
    public double SoftwareGamma { get; set; } = 1.0;
    public List<byte> HiddenVcpCodes { get; set; } = new();
    public List<CustomVcpDefinition> CustomVcpControls { get; set; } = new();
}

public class DisplayProfilePreset
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Brightness { get; set; } = 80;
    public int? Contrast { get; set; }
    public int? Sharpness { get; set; }
    public int WarmthKelvin { get; set; } = 6500;
    public int SoftwareDimPercent { get; set; } = 100;
    public double SoftwareGamma { get; set; } = 1.0;
    public int? ColorTempVcpValue { get; set; }
    public int? LgPictureModeValue { get; set; }
    public int? LgOverdriveValue { get; set; }
    public int? GenericDisplayModeValue { get; set; }
    public bool DimSecondaryDisplays { get; set; }
    public int SecondaryBrightnessDelta { get; set; } = -20;
    public bool IsBuiltIn { get; set; }
}

public class DisplayStudioConfig
{
    public List<MonitorUserCustomization> MonitorCustomizations { get; set; } = new();
    public List<DisplayProfilePreset> Profiles { get; set; } = new();
}

public class VcpScanResultItem
{
    public byte Code { get; set; }
    public string CodeHex => $"0x{Code:X2}";
    public string KnownName { get; set; } = "Vendor / Custom Feature";
    public int CurrentValue { get; set; }
    public int MaxValue { get; set; }
    public bool AlreadyMapped { get; set; }
}
