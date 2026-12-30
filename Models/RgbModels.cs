using System.Text.Json.Serialization;

namespace AniketTools.Models;

public enum RgbDeviceCategory
{
    Motherboard,
    Keyboard,
    Mouse,
    Cooler,
    Gpu,
    Dram,
    LedStrip,
    Headset,
    Mousemat,
    Accessory,
    Unknown
}

public class RgbModeInfo
{
    public int Index { get; set; }
    public string Name { get; set; } = "Static";
    public bool SupportsPerLedColor { get; set; } = true;
    public bool SupportsModeColor { get; set; } = true;
    public bool SupportsSpeed { get; set; }
    public int SpeedMin { get; set; }
    public int SpeedMax { get; set; } = 100;
    public int Speed { get; set; }
    public bool SupportsBrightness { get; set; }
    public int BrightnessMin { get; set; }
    public int BrightnessMax { get; set; } = 100;
    public int Brightness { get; set; } = 100;

    [JsonIgnore]
    public bool AcceptsColor => SupportsPerLedColor || SupportsModeColor;
}

public class RgbZoneInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = "Zone 0";
    public int LedCount { get; set; }
    public int LedsMin { get; set; }
    public int LedsMax { get; set; }
    public bool IsResizable => LedsMax > LedsMin;
    public string CurrentHex { get; set; } = "#00F0FF";
}

public class RgbDeviceInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string Type { get; set; } = "Unknown";
    public RgbDeviceCategory Category { get; set; } = RgbDeviceCategory.Unknown;
    public string ActiveMode { get; set; } = "Static";
    public int ActiveModeIndex { get; set; }
    public List<RgbModeInfo> Modes { get; set; } = new();
    public List<RgbZoneInfo> Zones { get; set; } = new();
    public string CurrentHex { get; set; } = "#00F0FF";
    public bool HasCooldownGuard => Category == RgbDeviceCategory.Motherboard;
    public string CapabilitySummary { get; set; } = "";
}

public class RgbProfilePreset
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string DefaultHex { get; set; } = "#00F0FF";
    public string DefaultMode { get; set; } = "Static";
    public Dictionary<string, string> CategoryHexOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class RgbOperationResult
{
    public bool Success { get; set; }
    public int StatusCode { get; set; } = 200;
    public string Message { get; set; } = "OK";
    public double? RetryAfterSeconds { get; set; }
}
