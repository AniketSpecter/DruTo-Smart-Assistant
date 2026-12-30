using System.Text.RegularExpressions;
using AniketTools.Models;

namespace AniketTools.Services;

/// <summary>
/// Universal EDID Brand Intelligence, MCCS 2.2 VCP Dictionary & Vendor Gaming Feature Catalog
/// (LG UltraGear, Sony INZONE/Bravia, Creo/Kreo, ASUS ROG/TUF, Dell Alienware, Samsung Odyssey, BenQ, MSI, Gigabyte, etc.).
/// </summary>
public static class DisplayVendorCatalog
{
    public record BrandMetadata(MonitorBrand Brand, string DisplayName, string Badge, string AccentHex);

    private static readonly Dictionary<string, BrandMetadata> PnpVendorMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // LG Electronics & LG UltraGear (GoldStar / LG Display)
        ["GSM"] = new(MonitorBrand.LG, "LG Electronics", "LG ULTRAGEAR", "#E11D48"),
        ["LGD"] = new(MonitorBrand.LG, "LG Display", "LG DISPLAY", "#E11D48"),

        // Sony (INZONE Gaming & Bravia)
        ["SNY"] = new(MonitorBrand.Sony, "Sony Display", "SONY INZONE", "#38BDF8"),

        // Creo / Kreo / Realtek Gaming & Portable Monitors
        ["SKG"] = new(MonitorBrand.Creo, "Creo / Kreo Display", "CREO STUDIO", "#00F0FF"),
        ["KRO"] = new(MonitorBrand.Creo, "Kreo Display", "KREO GAMING", "#00F0FF"),
        ["CRE"] = new(MonitorBrand.Creo, "Creo Display", "CREO DISPLAY", "#00F0FF"),

        // ASUS ROG / TUF / ProArt
        ["ACI"] = new(MonitorBrand.Asus, "ASUS Display", "ASUS ROG / TUF", "#EF4444"),
        ["AUS"] = new(MonitorBrand.Asus, "ASUS Display", "ASUS ROG / TUF", "#EF4444"),
        ["ASU"] = new(MonitorBrand.Asus, "ASUS Display", "ASUS DISPLAY", "#EF4444"),

        // Dell & Alienware
        ["DEL"] = new(MonitorBrand.Dell, "Dell / Alienware", "DELL / ALIENWARE", "#0EA5E9"),

        // Samsung Odyssey
        ["SAM"] = new(MonitorBrand.Samsung, "Samsung Odyssey", "SAMSUNG ODYSSEY", "#3B82F6"),
        ["SDC"] = new(MonitorBrand.Samsung, "Samsung Display", "SAMSUNG OLED", "#3B82F6"),

        // BenQ ZOWIE / MOBIUZ
        ["BNQ"] = new(MonitorBrand.BenQ, "BenQ Display", "BENQ ZOWIE", "#A855F7"),

        // MSI Optix / MAG / MPG
        ["MSI"] = new(MonitorBrand.MSI, "MSI Gaming", "MSI GAMING", "#DC2626"),

        // Gigabyte AORUS
        ["GBT"] = new(MonitorBrand.Gigabyte, "Gigabyte AORUS", "AORUS GAMING", "#F97316"),
        ["GIG"] = new(MonitorBrand.Gigabyte, "Gigabyte Display", "GIGABYTE", "#F97316"),

        // AOC / AGON
        ["AOC"] = new(MonitorBrand.AOC, "AOC / AGON", "AOC AGON", "#F43F5E"),

        // Acer Predator / Nitro
        ["ACR"] = new(MonitorBrand.Acer, "Acer Predator / Nitro", "ACER GAMING", "#22C55E"),

        // HP / OMEN
        ["HWP"] = new(MonitorBrand.HP, "HP / OMEN", "HP OMEN", "#06B6D4"),
        ["HPN"] = new(MonitorBrand.HP, "HP / OMEN", "HP OMEN", "#06B6D4"),

        // Lenovo Legion
        ["LEN"] = new(MonitorBrand.Lenovo, "Lenovo Legion", "LENOVO LEGION", "#E11D48"),

        // ViewSonic / Philips / EIZO / Apple
        ["VSC"] = new(MonitorBrand.ViewSonic, "ViewSonic", "VIEWSONIC", "#F59E0B"),
        ["PHL"] = new(MonitorBrand.Philips, "Philips Display", "PHILIPS", "#2563EB"),
        ["ENC"] = new(MonitorBrand.Eizo, "EIZO ColorEdge", "EIZO PRO", "#10B981"),
        ["APP"] = new(MonitorBrand.Apple, "Apple Studio Display", "APPLE DISPLAY", "#E2E8F0"),
        ["IVM"] = new(MonitorBrand.Unknown, "iiyama Display", "IIYAMA", "#6366F1"),

        // Common Laptop Internal Panel Makers
        ["BOE"] = new(MonitorBrand.InternalLaptop, "BOE Laptop Panel", "LAPTOP PANEL", "#60CDFF"),
        ["AUO"] = new(MonitorBrand.InternalLaptop, "AUO Laptop Panel", "LAPTOP PANEL", "#60CDFF"),
        ["CMN"] = new(MonitorBrand.InternalLaptop, "Innolux Laptop Panel", "LAPTOP PANEL", "#60CDFF"),
        ["SHP"] = new(MonitorBrand.InternalLaptop, "Sharp IGZO Panel", "LAPTOP PANEL", "#60CDFF"),
    };

    public static BrandMetadata ResolveBrand(string manufacturerCode, string modelName, bool isInternalLaptop)
    {
        if (isInternalLaptop)
            return new(MonitorBrand.InternalLaptop, "Built-In Laptop Display", "LAPTOP PANEL", "#60CDFF");

        if (!string.IsNullOrWhiteSpace(manufacturerCode) && PnpVendorMap.TryGetValue(manufacturerCode.Trim(), out var meta))
        {
            // Refine badge when model name contains UltraGear / INZONE / ROG / Odyssey / Alienware / Creo
            string upper = (modelName ?? "").ToUpperInvariant();
            if (meta.Brand == MonitorBrand.LG)
            {
                bool isUltraGear = upper.Contains("GN") || upper.Contains("GP") || upper.Contains("GR") || upper.Contains("GS") || upper.Contains("GL") || upper.Contains("ULTRAGEAR") || upper.Contains("MP59G");
                return meta with { Badge = isUltraGear ? "LG ULTRAGEAR / GAMING" : "LG ELECTRONICS" };
            }
            if (meta.Brand == MonitorBrand.Sony && upper.Contains("BRAVIA"))
                return meta with { Badge = "SONY BRAVIA" };
            if (meta.Brand == MonitorBrand.Creo)
                return meta with { Badge = "CREO / KREO DISPLAY" };
            return meta;
        }

        string m = (modelName ?? "").ToUpperInvariant();
        if (m.Contains("LG ") || m.Contains("ULTRAGEAR")) return new(MonitorBrand.LG, "LG Electronics", "LG ULTRAGEAR", "#E11D48");
        if (m.Contains("SONY") || m.Contains("INZONE") || m.Contains("BRAVIA")) return new(MonitorBrand.Sony, "Sony Display", "SONY INZONE", "#38BDF8");
        if (m.Contains("CREO") || m.Contains("KREO")) return new(MonitorBrand.Creo, "Creo / Kreo Display", "CREO DISPLAY", "#00F0FF");
        if (m.Contains("ROG") || m.Contains("ASUS") || m.Contains("TUF")) return new(MonitorBrand.Asus, "ASUS Display", "ASUS ROG / TUF", "#EF4444");
        if (m.Contains("DELL") || m.Contains("ALIENWARE")) return new(MonitorBrand.Dell, "Dell / Alienware", "DELL / ALIENWARE", "#0EA5E9");
        if (m.Contains("SAMSUNG") || m.Contains("ODYSSEY")) return new(MonitorBrand.Samsung, "Samsung Odyssey", "SAMSUNG ODYSSEY", "#3B82F6");
        if (m.Contains("BENQ") || m.Contains("ZOWIE") || m.Contains("MOBIUZ")) return new(MonitorBrand.BenQ, "BenQ Display", "BENQ ZOWIE", "#A855F7");
        if (m.Contains("MSI")) return new(MonitorBrand.MSI, "MSI Gaming", "MSI GAMING", "#DC2626");
        if (m.Contains("AORUS") || m.Contains("GIGABYTE")) return new(MonitorBrand.Gigabyte, "Gigabyte AORUS", "AORUS GAMING", "#F97316");

        return new(MonitorBrand.Unknown, string.IsNullOrWhiteSpace(manufacturerCode) ? "External Monitor" : $"{manufacturerCode} Display", "DDC/CI MONITOR", "#38BDF8");
    }

    // Standard MCCS 2.2 Discrete Label Tables
    public static readonly Dictionary<int, string> InputSourceLabels = new()
    {
        [0x01] = "VGA-1 (Analog)",
        [0x02] = "VGA-2 (Analog)",
        [0x03] = "DVI-1",
        [0x04] = "DVI-2",
        [0x05] = "Composite 1",
        [0x0F] = "DisplayPort 1",
        [0x10] = "DisplayPort 2",
        [0x11] = "HDMI 1",
        [0x12] = "HDMI 2",
        [0x13] = "HDMI 3",
        [0x14] = "HDMI 4",
        [0x19] = "USB-C / DP Alt 1",
        [0x1A] = "USB-C / DP Alt 2",
        [0x1B] = "USB-C / Thunderbolt"
    };

    public static readonly Dictionary<int, string> ColorTempPresetLabels = new()
    {
        [0x01] = "sRGB",
        [0x02] = "Display Native",
        [0x03] = "4000K (Warm)",
        [0x04] = "5000K (Warm White)",
        [0x05] = "6500K (Daylight)",
        [0x06] = "7500K (Cool)",
        [0x07] = "8200K (Cooler)",
        [0x08] = "9300K (Crisp Cool)",
        [0x09] = "10000K",
        [0x0A] = "11500K",
        [0x0B] = "User 1 (Custom RGB)",
        [0x0C] = "User 2",
        [0x0D] = "User 3"
    };

    public static readonly Dictionary<int, string> PowerModeLabels = new()
    {
        [0x01] = "Power On",
        [0x02] = "Standby",
        [0x03] = "Suspend",
        [0x04] = "DPM Off (Standby)",
        [0x05] = "Hard Power Off"
    };

    public static readonly Dictionary<int, string> DisplayModeLabels = new()
    {
        [0x00] = "Standard / Default",
        [0x01] = "Productivity / Office",
        [0x02] = "Mixed / Balanced",
        [0x03] = "Movie / Cinema",
        [0x04] = "User Custom",
        [0x05] = "Gaming",
        [0x06] = "Sports",
        [0x07] = "Professional / Creator",
        [0x08] = "Low Blue Light / Reader",
        [0x09] = "FPS Mode",
        [0x0A] = "RTS / MOBA Mode"
    };

    public static readonly Dictionary<int, string> LgPictureModeLabels = new()
    {
        [0x00] = "Custom",
        [0x01] = "Vivid",
        [0x02] = "HDR Effect",
        [0x03] = "Reader (Low Blue)",
        [0x04] = "Cinema",
        [0x05] = "FPS Game",
        [0x06] = "RTS / Gamer 1",
        [0x07] = "Color Weakness",
        [0x08] = "sRGB",
        [0x09] = "Gamer 2"
    };

    public static readonly Dictionary<int, string> LgOverdriveLabels = new()
    {
        [0x00] = "Off",
        [0x01] = "Normal",
        [0x02] = "Fast",
        [0x03] = "Faster (1ms)"
    };

    public static readonly Dictionary<int, string> LgFreeSyncLabels = new()
    {
        [0x00] = "Off",
        [0x01] = "Basic",
        [0x02] = "Extended"
    };

    public static readonly Dictionary<int, string> SonyPictureModeLabels = new()
    {
        [0x00] = "Standard",
        [0x01] = "FPS Game",
        [0x02] = "Cinema",
        [0x03] = "Game 1",
        [0x04] = "Game 2",
        [0x05] = "sRGB / Creator"
    };

    public static readonly Dictionary<int, string> SonyDimmingLabels = new()
    {
        [0x00] = "Off",
        [0x01] = "Low",
        [0x02] = "High"
    };

    public static readonly Dictionary<int, string> AudioMuteLabels = new()
    {
        [0x01] = "Muted",
        [0x02] = "Unmuted (Active)"
    };

    /// <summary>
    /// Standard MCCS codes probed on every monitor (even if MCCS capability string is omitted).
    /// </summary>
    public static readonly byte[] UniversalProbeCodes =
    {
        0x10, // Brightness
        0x12, // Contrast
        0x87, // Sharpness
        0x14, // Color Temp Preset
        0x16, // Red Gain
        0x18, // Green Gain
        0x1A, // Blue Gain
        0x8A, // Color Saturation
        0xDC, // Display / Picture Mode
        0x60, // Input Source
        0x62, // Monitor Speaker Volume
        0x8D, // Audio Mute
        0xD6  // Power Mode (DPMS)
    };

    /// <summary>
    /// Vendor-specific VCP codes probed automatically based on detected monitor brand.
    /// </summary>
    public static byte[] GetVendorProbeCodes(MonitorBrand brand) => brand switch
    {
        MonitorBrand.LG => new byte[] { 0xF4, 0xF5, 0xF6, 0xF7, 0xF8 },
        MonitorBrand.Sony => new byte[] { 0xE0, 0xE2, 0xE4 },
        MonitorBrand.Creo => new byte[] { 0xE0, 0xE2, 0xF4 },
        MonitorBrand.Asus => new byte[] { 0xE0, 0xE2, 0xE4 },
        MonitorBrand.Dell => new byte[] { 0xE0, 0xE2 },
        MonitorBrand.Samsung => new byte[] { 0xE0, 0xE2, 0xF0 },
        MonitorBrand.BenQ => new byte[] { 0xE0, 0xE2, 0xE4 },
        MonitorBrand.MSI => new byte[] { 0xE0, 0xE2 },
        MonitorBrand.Gigabyte => new byte[] { 0xE0, 0xE2 },
        _ => Array.Empty<byte>()
    };

    /// <summary>
    /// Parses a VESA MCCS capabilities string like "vcp(10 12 14(01 05 06) 60(0F 11 12) 87 D6(01 04 05))"
    /// into a dictionary of VCP code -> list of advertised discrete option values (empty list for continuous).
    /// </summary>
    public static Dictionary<byte, List<int>> ParseMccsCapabilities(string caps)
    {
        var result = new Dictionary<byte, List<int>>();
        if (string.IsNullOrWhiteSpace(caps)) return result;

        int vcpIdx = caps.IndexOf("vcp(", StringComparison.OrdinalIgnoreCase);
        if (vcpIdx < 0) return result;

        int start = vcpIdx + 4;
        int depth = 1;
        int end = start;
        while (end < caps.Length && depth > 0)
        {
            if (caps[end] == '(') depth++;
            else if (caps[end] == ')') depth--;
            end++;
        }
        if (end <= start) return result;

        string inner = caps[start..(end - 1)];
        int i = 0;
        while (i < inner.Length)
        {
            while (i < inner.Length && char.IsWhiteSpace(inner[i])) i++;
            if (i >= inner.Length) break;

            // Read 2-char hex VCP code
            int tokStart = i;
            while (i < inner.Length && !char.IsWhiteSpace(inner[i]) && inner[i] != '(' && inner[i] != ')') i++;
            string codeStr = inner[tokStart..i];

            var opts = new List<int>();
            while (i < inner.Length && char.IsWhiteSpace(inner[i])) i++;
            if (i < inner.Length && inner[i] == '(')
            {
                int optStart = i + 1;
                int optEnd = inner.IndexOf(')', optStart);
                if (optEnd > optStart)
                {
                    foreach (var part in inner[optStart..optEnd].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(part, System.Globalization.NumberStyles.HexNumber, null, out int val))
                            opts.Add(val);
                    }
                    i = optEnd + 1;
                }
            }

            if (byte.TryParse(codeStr, System.Globalization.NumberStyles.HexNumber, null, out byte vcpCode))
                result[vcpCode] = opts;
        }
        return result;
    }

    public static string ParseMccsVersionFromCaps(string caps)
    {
        if (string.IsNullOrWhiteSpace(caps)) return "";
        var m = Regex.Match(caps, @"mccs_ver\(([^)]+)\)", RegexOptions.IgnoreCase);
        return m.Success ? $"MCCS {m.Groups[1].Value.Trim()}" : "";
    }

    public static DisplayVcpFeature? CreateFeatureMetadata(
        byte code,
        MonitorBrand brand,
        int currentValue,
        int maxValue,
        List<int>? advertisedOptions)
    {
        List<VcpDiscreteOption> BuildOptions(Dictionary<int, string> labelMap, int[] fallbackValues)
        {
            var source = advertisedOptions != null && advertisedOptions.Count > 0
                ? advertisedOptions
                : fallbackValues.ToList();

            if (!source.Contains(currentValue) && currentValue >= 0 && currentValue <= 255)
                source = source.Append(currentValue).Distinct().OrderBy(x => x).ToList();

            return source.Select(v => new VcpDiscreteOption(
                v,
                labelMap.TryGetValue(v, out var lbl) ? lbl : $"Mode 0x{v:X2} ({v})"
            )).ToList();
        }

        switch (code)
        {
            case 0x10:
                return new DisplayVcpFeature
                {
                    Code = 0x10, Name = "Brightness (Backlight)", Category = "Luminance",
                    Description = "Hardware panel backlight luminance (VCP 0x10).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x12:
                return new DisplayVcpFeature
                {
                    Code = 0x12, Name = "Contrast", Category = "Luminance",
                    Description = "Hardware white-level contrast ratio (VCP 0x12).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x87:
                return new DisplayVcpFeature
                {
                    Code = 0x87, Name = "Sharpness", Category = "Luminance",
                    Description = "Hardware edge sharpness enhancement (VCP 0x87).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 10
                };
            case 0x14:
                return new DisplayVcpFeature
                {
                    Code = 0x14, Name = "Color Temp Preset", Category = "Color",
                    Description = "Monitor built-in color temperature & sRGB profile (VCP 0x14).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 1, MaxValue = 13,
                    Options = BuildOptions(ColorTempPresetLabels, new[] { 0x01, 0x02, 0x04, 0x05, 0x06, 0x08, 0x0B })
                };
            case 0x16:
                return new DisplayVcpFeature
                {
                    Code = 0x16, Name = "Red Gain", Category = "Color",
                    Description = "Hardware Red channel gain calibration (VCP 0x16).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x18:
                return new DisplayVcpFeature
                {
                    Code = 0x18, Name = "Green Gain", Category = "Color",
                    Description = "Hardware Green channel gain calibration (VCP 0x18).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x1A:
                return new DisplayVcpFeature
                {
                    Code = 0x1A, Name = "Blue Gain", Category = "Color",
                    Description = "Hardware Blue channel gain calibration (VCP 0x1A).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x8A:
                return new DisplayVcpFeature
                {
                    Code = 0x8A, Name = "Color Saturation", Category = "Color",
                    Description = "Hardware digital color vibrance / saturation (VCP 0x8A).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0x60:
                return new DisplayVcpFeature
                {
                    Code = 0x60, Name = "Input Source", Category = "Input",
                    Description = "Switch active video port (DisplayPort, HDMI, USB-C, DVI, VGA).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 1, MaxValue = 27,
                    Options = BuildOptions(InputSourceLabels, new[] { 0x0F, 0x10, 0x11, 0x12, 0x19 })
                };
            case 0x62:
                if (maxValue == 0) return null;
                return new DisplayVcpFeature
                {
                    Code = 0x62, Name = "Monitor Speaker Volume", Category = "Audio",
                    Description = "Built-in monitor speakers / headphone passthrough volume (VCP 0x62).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue
                };
            case 0x8D:
                return new DisplayVcpFeature
                {
                    Code = 0x8D, Name = "Monitor Audio Mute", Category = "Audio",
                    Description = "Mute or unmute monitor speaker output (VCP 0x8D).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 1, MaxValue = 2,
                    Options = BuildOptions(AudioMuteLabels, new[] { 0x01, 0x02 })
                };
            case 0xD6:
                return new DisplayVcpFeature
                {
                    Code = 0xD6, Name = "Power Mode (DPMS)", Category = "Power",
                    Description = "Put monitor into Standby or Power Off directly via DDC/CI.",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 1, MaxValue = 5,
                    Options = BuildOptions(PowerModeLabels, new[] { 0x01, 0x04, 0x05 })
                };
            case 0xDC:
                return new DisplayVcpFeature
                {
                    Code = 0xDC,
                    Name = brand == MonitorBrand.Sony ? "Sony Picture Preset" : "Display / Picture Mode",
                    Category = "Gaming",
                    Description = "Hardware display preset mode (Gaming, Cinema, Standard, Reader).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 0, MaxValue = 15,
                    Options = BuildOptions(brand == MonitorBrand.Sony ? SonyPictureModeLabels : DisplayModeLabels,
                        brand == MonitorBrand.Sony ? new[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05 } : new[] { 0x00, 0x01, 0x03, 0x04, 0x05, 0x08 })
                };
            case 0x05:
                return new DisplayVcpFeature
                {
                    Code = 0x05, Name = "Restore Brightness & Contrast", Category = "Power",
                    Description = "Hardware reset of monitor brightness & contrast to factory defaults.",
                    Kind = VcpControlKind.ActionButton, CurrentValue = 1, MinValue = 1, MaxValue = 1
                };
            case 0x08:
                return new DisplayVcpFeature
                {
                    Code = 0x08, Name = "Restore Color Defaults", Category = "Color",
                    Description = "Hardware reset of RGB Gains & Color Temp to factory calibration.",
                    Kind = VcpControlKind.ActionButton, CurrentValue = 1, MinValue = 1, MaxValue = 1
                };

            // === LG / LG UltraGear Vendor Gaming Extensions ===
            case 0xF4 when brand == MonitorBrand.LG:
                return new DisplayVcpFeature
                {
                    Code = 0xF4, Name = "LG Game / Picture Mode", Category = "Gaming", IsVendorSpecific = true,
                    Description = "LG UltraGear / Gaming hardware picture mode (FPS, RTS, Reader, Cinema, Vivid).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 0, MaxValue = 15,
                    Options = BuildOptions(LgPictureModeLabels, new[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x08 })
                };
            case 0xF5 when brand == MonitorBrand.LG:
                return new DisplayVcpFeature
                {
                    Code = 0xF5, Name = "LG Response Time (Overdrive)", Category = "Gaming", IsVendorSpecific = true,
                    Description = "Panel pixel overdrive response time (Off / Normal / Fast / Faster 1ms).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 0, MaxValue = 3,
                    Options = BuildOptions(LgOverdriveLabels, new[] { 0x00, 0x01, 0x02, 0x03 })
                };
            case 0xF6 when brand == MonitorBrand.LG:
                return new DisplayVcpFeature
                {
                    Code = 0xF6, Name = "LG Black Stabilizer", Category = "Gaming", IsVendorSpecific = true,
                    Description = "Boosts dark shadow visibility in competitive FPS games (0–100).",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0xF7 when brand == MonitorBrand.LG:
                return new DisplayVcpFeature
                {
                    Code = 0xF7, Name = "LG FreeSync / Adaptive-Sync", Category = "Gaming", IsVendorSpecific = true,
                    Description = "Hardware variable refresh rate mode (Off / Basic / Extended).",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 0, MaxValue = 2,
                    Options = BuildOptions(LgFreeSyncLabels, new[] { 0x00, 0x01, 0x02 })
                };
            case 0xF8 when brand == MonitorBrand.LG:
                return new DisplayVcpFeature
                {
                    Code = 0xF8, Name = "LG 1ms Motion Blur Reduction", Category = "Gaming", IsVendorSpecific = true,
                    Description = "Backlight strobing / Dynamic Action Sync toggle.",
                    Kind = VcpControlKind.DiscreteSelect, CurrentValue = currentValue, MinValue = 0, MaxValue = 1,
                    Options = new() { new(0, "Off"), new(1, "On") }
                };

            // === Sony INZONE / ASUS / Dell / Samsung / BenQ / Creo Vendor Gaming Extensions ===
            case 0xE0:
                return new DisplayVcpFeature
                {
                    Code = 0xE0,
                    Name = brand switch
                    {
                        MonitorBrand.Sony => "Sony Black Equalizer",
                        MonitorBrand.Asus => "ASUS Trace Free (Overdrive)",
                        MonitorBrand.Dell => "Dell Dark Stabilizer",
                        MonitorBrand.BenQ => "BenQ Black eQualizer",
                        _ => "Gaming Black / Overdrive Boost"
                    },
                    Category = "Gaming", IsVendorSpecific = true,
                    Description = $"Vendor gaming control (VCP 0xE0) detected on {brand}.",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 100
                };
            case 0xE2:
                return new DisplayVcpFeature
                {
                    Code = 0xE2,
                    Name = brand switch
                    {
                        MonitorBrand.Sony => "Sony Response Time",
                        MonitorBrand.Asus => "ASUS Shadow Boost",
                        MonitorBrand.Dell => "Dell Response Time",
                        _ => "Gaming Response / Preset (0xE2)"
                    },
                    Category = "Gaming", IsVendorSpecific = true,
                    Description = $"Vendor gaming control (VCP 0xE2) detected on {brand}.",
                    Kind = VcpControlKind.ContinuousSlider, CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 10
                };
            case 0xE4 when brand is MonitorBrand.Sony or MonitorBrand.Asus or MonitorBrand.BenQ:
                return new DisplayVcpFeature
                {
                    Code = 0xE4,
                    Name = brand == MonitorBrand.Sony ? "Sony Local Dimming" : "Low Blue Light / HDR Zone",
                    Category = "Gaming", IsVendorSpecific = true,
                    Description = $"Vendor panel control (VCP 0xE4) detected on {brand}.",
                    Kind = brand == MonitorBrand.Sony ? VcpControlKind.DiscreteSelect : VcpControlKind.ContinuousSlider,
                    CurrentValue = currentValue, MinValue = 0, MaxValue = maxValue > 0 ? maxValue : 4,
                    Options = brand == MonitorBrand.Sony ? BuildOptions(SonyDimmingLabels, new[] { 0, 1, 2 }) : new()
                };
            default:
                return null;
        }
    }

    public static string GetKnownVcpName(byte code) => code switch
    {
        0x04 => "Factory Reset",
        0x05 => "Restore Brightness/Contrast",
        0x08 => "Restore Color Defaults",
        0x10 => "Brightness",
        0x12 => "Contrast",
        0x14 => "Color Temp Preset",
        0x16 => "Red Gain",
        0x18 => "Green Gain",
        0x1A => "Blue Gain",
        0x52 => "Active Control",
        0x60 => "Input Source",
        0x62 => "Speaker Volume",
        0x87 => "Sharpness",
        0x8A => "Color Saturation",
        0x8D => "Audio Mute",
        0xAC => "Horizontal Frequency",
        0xAE => "Vertical Frequency",
        0xB6 => "Display Technology",
        0xC6 => "Application Enable Key",
        0xC8 => "Display Controller Type",
        0xCA => "OSD Enable/Lock",
        0xCC => "OSD Language",
        0xD6 => "Power Mode (DPMS)",
        0xDC => "Display / Picture Mode",
        0xDF => "VCP / MCCS Version",
        0xE0 => "Vendor Gaming Control 1 (Black Eq / Overdrive)",
        0xE2 => "Vendor Gaming Control 2 (Response / Shadow)",
        0xE4 => "Vendor Local Dimming / Low Blue Light",
        0xF4 => "LG Picture / Game Mode",
        0xF5 => "LG Response Time Overdrive",
        0xF6 => "LG Black Stabilizer",
        0xF7 => "LG FreeSync / VRR",
        0xF8 => "LG 1ms MBR / DAS",
        _ => $"Vendor / Custom VCP 0x{code:X2}"
    };

    public static List<DisplayProfilePreset> CreateDefaultProfiles() => new()
    {
        new DisplayProfilePreset
        {
            Name = "Gaming",
            Description = "High brightness, crisp contrast, native 6500K, LG/Sony Gaming Mode & Fast Overdrive",
            Brightness = 95,
            Contrast = 70,
            Sharpness = null,
            WarmthKelvin = 6500,
            SoftwareDimPercent = 100,
            SoftwareGamma = 1.0,
            ColorTempVcpValue = 0x05,
            LgPictureModeValue = 0x05, // FPS Game
            LgOverdriveValue = 0x02,   // Fast
            GenericDisplayModeValue = 0x05, // Gaming
            DimSecondaryDisplays = false,
            IsBuiltIn = true
        },
        new DisplayProfilePreset
        {
            Name = "Coding",
            Description = "Comfortable 72% luminance, mild warm 5800K eye comfort for long dev sessions",
            Brightness = 72,
            Contrast = 55,
            WarmthKelvin = 5800,
            SoftwareDimPercent = 100,
            SoftwareGamma = 1.0,
            ColorTempVcpValue = 0x05,
            LgPictureModeValue = 0x00, // Custom
            LgOverdriveValue = 0x01,   // Normal
            GenericDisplayModeValue = 0x01, // Productivity
            DimSecondaryDisplays = false,
            IsBuiltIn = true
        },
        new DisplayProfilePreset
        {
            Name = "Cinema",
            Description = "Rich contrast, warm 5200K tone, automatically dims secondary monitor",
            Brightness = 82,
            Contrast = 72,
            WarmthKelvin = 5200,
            SoftwareDimPercent = 100,
            SoftwareGamma = 1.05,
            LgPictureModeValue = 0x04, // Cinema
            GenericDisplayModeValue = 0x03, // Movie
            DimSecondaryDisplays = true,
            SecondaryBrightnessDelta = -45,
            IsBuiltIn = true
        },
        new DisplayProfilePreset
        {
            Name = "Night Reader",
            Description = "Low 35% brightness + warm 3800K blue-light filter for late-night eye care",
            Brightness = 35,
            Contrast = 48,
            WarmthKelvin = 3800,
            SoftwareDimPercent = 90,
            SoftwareGamma = 0.96,
            LgPictureModeValue = 0x03, // Reader
            GenericDisplayModeValue = 0x08, // Low Blue Light
            DimSecondaryDisplays = false,
            IsBuiltIn = true
        },
        new DisplayProfilePreset
        {
            Name = "Daylight Max",
            Description = "Full 100% panel brightness & crisp 6500K neutral white for sunlit rooms",
            Brightness = 100,
            Contrast = 65,
            WarmthKelvin = 6500,
            SoftwareDimPercent = 100,
            SoftwareGamma = 1.0,
            ColorTempVcpValue = 0x05,
            LgPictureModeValue = 0x01, // Vivid
            GenericDisplayModeValue = 0x00, // Standard
            DimSecondaryDisplays = false,
            IsBuiltIn = true
        }
    };
}
