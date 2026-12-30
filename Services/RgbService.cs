using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using AniketTools.Models;
using OpenRGB.NET;
using OrgbColor = OpenRGB.NET.Color;

namespace AniketTools.Services;

public class RgbService : IDisposable
{
    private static readonly Regex HexRegex = new(@"^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    private readonly SettingsService _settings;
    private readonly RgbProfileService _profiles;
    private readonly object _sync = new();
    private readonly Dictionary<int, DateTime> _motherboardLastWrite = new();

    private OpenRgbClient? _client;
    private Process? _managedServerProcess;
    private List<RgbDeviceInfo> _mockDevices;
    private List<RgbDeviceInfo> _cachedDevices = new();

    public bool IsMockMode => _settings.Current.RgbMockMode;
    public bool IsConnected => IsMockMode || (_client?.Connected == true);
    public string ConnectionStatusText => IsMockMode
        ? "Simulated Preview Mode"
        : (_client?.Connected == true
            ? $"RGB Hardware Engine Live ({_cachedDevices.Count} devices)"
            : "Starting Integrated RGB Engine…");

    public event Action? DevicesUpdated;

    public RgbService(SettingsService settings, RgbProfileService profiles)
    {
        _settings = settings;
        _profiles = profiles;
        _mockDevices = CreateSimulatedAniketPcDevices();
    }

    private static List<RgbDeviceInfo> CreateSimulatedAniketPcDevices() => new()
    {
        new RgbDeviceInfo
        {
            Id = 0,
            Name = "ASRock B550 Pro4",
            Vendor = "ASRock (26CE:01A2)",
            Type = "Motherboard",
            Category = RgbDeviceCategory.Motherboard,
            ActiveMode = "Static",
            ActiveModeIndex = 0,
            CurrentHex = "#00F0FF",
            CapabilitySummary = "ARGB Headers (Cooler Master CPU Cooler + Case Fans) & 12V RGB • 1.5s Safety Guard",
            Modes = new()
            {
                new RgbModeInfo { Index = 0, Name = "Static", SupportsPerLedColor = true, SupportsModeColor = true },
                new RgbModeInfo { Index = 1, Name = "Breathing", SupportsPerLedColor = true, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 10, Speed = 5 },
                new RgbModeInfo { Index = 2, Name = "Strobe", SupportsPerLedColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 10, Speed = 5 },
                new RgbModeInfo { Index = 3, Name = "Cycling", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 10, Speed = 5 },
                new RgbModeInfo { Index = 4, Name = "Wave", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 10, Speed = 5 },
                new RgbModeInfo { Index = 5, Name = "Rainbow", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 10, Speed = 5 },
                new RgbModeInfo { Index = 6, Name = "Off", SupportsPerLedColor = false, SupportsModeColor = false }
            },
            Zones = new()
            {
                new RgbZoneInfo { Id = 0, Name = "ARGB Header 1 (Cooler Master CPU)", LedCount = 16, LedsMin = 0, LedsMax = 80, CurrentHex = "#00F0FF" },
                new RgbZoneInfo { Id = 1, Name = "ARGB Header 2 (Case Fans)", LedCount = 24, LedsMin = 0, LedsMax = 80, CurrentHex = "#00F0FF" },
                new RgbZoneInfo { Id = 2, Name = "12V RGB Header", LedCount = 1, LedsMin = 1, LedsMax = 1, CurrentHex = "#00F0FF" }
            }
        },
        new RgbDeviceInfo
        {
            Id = 1,
            Name = "ASUS TUF GAMING K3",
            Vendor = "ASUSTek (0B05:194B)",
            Type = "Keyboard",
            Category = RgbDeviceCategory.Keyboard,
            ActiveMode = "Static",
            ActiveModeIndex = 1,
            CurrentHex = "#00F0FF",
            CapabilitySummary = "Per-Key Mechanical RGB • Brightness & Speed • Direct Mode Supported",
            Modes = new()
            {
                new RgbModeInfo { Index = 0, Name = "Direct", SupportsPerLedColor = true, SupportsModeColor = false },
                new RgbModeInfo { Index = 1, Name = "Static", SupportsPerLedColor = true, SupportsModeColor = true, SupportsBrightness = true, BrightnessMin = 0, BrightnessMax = 100, Brightness = 100 },
                new RgbModeInfo { Index = 2, Name = "Breathing", SupportsPerLedColor = false, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 50, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 3, Name = "Color Cycle", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 50, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 4, Name = "Rainbow", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 50, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 5, Name = "Reactive", SupportsPerLedColor = false, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 60, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 6, Name = "Ripple", SupportsPerLedColor = false, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 55, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 7, Name = "Raindrop", SupportsPerLedColor = false, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 0, SpeedMax = 100, Speed = 50, SupportsBrightness = true, Brightness = 100 }
            },
            Zones = new()
            {
                new RgbZoneInfo { Id = 0, Name = "Full Keyboard Matrix", LedCount = 104, LedsMin = 104, LedsMax = 104, CurrentHex = "#00F0FF" }
            }
        },
        new RgbDeviceInfo
        {
            Id = 2,
            Name = "Logitech G502 HERO",
            Vendor = "Logitech (046D:C08B)",
            Type = "Mouse",
            Category = RgbDeviceCategory.Mouse,
            ActiveMode = "Static",
            ActiveModeIndex = 1,
            CurrentHex = "#FF2A85",
            CapabilitySummary = "2 Independent Zones (Primary G Logo + DPI LEDs) • LIGHTSYNC",
            Modes = new()
            {
                new RgbModeInfo { Index = 0, Name = "Direct", SupportsPerLedColor = true, SupportsModeColor = false },
                new RgbModeInfo { Index = 1, Name = "Static", SupportsPerLedColor = true, SupportsModeColor = true, SupportsBrightness = true, BrightnessMin = 0, BrightnessMax = 100, Brightness = 100 },
                new RgbModeInfo { Index = 2, Name = "Cycle", SupportsPerLedColor = false, SupportsModeColor = false, SupportsSpeed = true, SpeedMin = 1000, SpeedMax = 20000, Speed = 5000, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 3, Name = "Breathing", SupportsPerLedColor = false, SupportsModeColor = true, SupportsSpeed = true, SpeedMin = 1000, SpeedMax = 20000, Speed = 4000, SupportsBrightness = true, Brightness = 100 },
                new RgbModeInfo { Index = 4, Name = "Off", SupportsPerLedColor = false, SupportsModeColor = false }
            },
            Zones = new()
            {
                new RgbZoneInfo { Id = 0, Name = "DPI Indicator LEDs", LedCount = 1, LedsMin = 1, LedsMax = 1, CurrentHex = "#FF2A85" },
                new RgbZoneInfo { Id = 1, Name = "Primary G Logo", LedCount = 1, LedsMin = 1, LedsMax = 1, CurrentHex = "#FF2A85" }
            }
        }
    };

    public bool TryConnect()
    {
        if (IsMockMode)
        {
            DevicesUpdated?.Invoke();
            return true;
        }

        lock (_sync)
        {
            if (_client?.Connected == true) return true;

            DisposeClientInternal();
            try
            {
                _client = new OpenRgbClient(
                    _settings.Current.OpenRgbHost,
                    _settings.Current.OpenRgbPort,
                    "AniketTools v2.2",
                    true,
                    1200);

                if (_client.Connected)
                {
                    _cachedDevices = ReadHardwareDevicesLocked();
                    DevicesUpdated?.Invoke();
                    return true;
                }
            }
            catch
            {
                DisposeClientInternal();
            }
            return false;
        }
    }

    public List<RgbDeviceInfo> GetDevices(bool refresh = false)
    {
        if (IsMockMode)
            return _mockDevices;

        lock (_sync)
        {
            if (!EnsureConnectedLocked())
                return new List<RgbDeviceInfo>();

            if (refresh || _cachedDevices.Count == 0)
            {
                try
                {
                    _cachedDevices = ReadHardwareDevicesLocked();
                }
                catch
                {
                    DisposeClientInternal();
                    return new List<RgbDeviceInfo>();
                }
            }
            return _cachedDevices;
        }
    }

    public RgbOperationResult SetColor(int? deviceId, int? zoneId, string hex, bool bypassCooldown = false)
    {
        if (!IsValidHex(hex, out var color))
            return new RgbOperationResult { Success = false, StatusCode = 422, Message = $"Invalid hex color '{hex}'. Expected format #RRGGBB." };

        string normHex = hex.ToUpperInvariant();
        var devices = GetDevices();
        if (devices.Count == 0)
            return new RgbOperationResult { Success = false, StatusCode = 503, Message = "No RGB devices connected. Start OpenRGB SDK server or enable Mock Mode." };

        var targets = deviceId.HasValue
            ? devices.Where(d => d.Id == deviceId.Value).ToList()
            : devices;

        if (targets.Count == 0)
            return new RgbOperationResult { Success = false, StatusCode = 404, Message = $"Device ID {deviceId} not found." };

        foreach (var dev in targets)
        {
            if (!bypassCooldown && CheckMotherboardCooldown(dev, out double retryAfter))
            {
                return new RgbOperationResult
                {
                    Success = false,
                    StatusCode = 429,
                    RetryAfterSeconds = Math.Round(retryAfter, 2),
                    Message = $"ASRock/Motherboard safety cooldown active on '{dev.Name}'. Retry in {retryAfter:0.0}s."
                };
            }
        }

        foreach (var dev in targets)
        {
            if (zoneId.HasValue && dev.Zones.All(z => z.Id != zoneId.Value))
                return new RgbOperationResult { Success = false, StatusCode = 404, Message = $"Zone {zoneId} not found on '{dev.Name}'." };

            if (IsMockMode)
            {
                if (zoneId.HasValue)
                {
                    var z = dev.Zones.First(z => z.Id == zoneId.Value);
                    z.CurrentHex = normHex;
                    if (dev.Zones.All(x => x.CurrentHex == normHex)) dev.CurrentHex = normHex;
                }
                else
                {
                    dev.CurrentHex = normHex;
                    foreach (var z in dev.Zones) z.CurrentHex = normHex;
                }
                RecordMotherboardWrite(dev);
            }
            else
            {
                lock (_sync)
                {
                    if (!EnsureConnectedLocked() || _client == null)
                        return new RgbOperationResult { Success = false, StatusCode = 503, Message = "Lost connection to OpenRGB server." };

                    try
                    {
                        var rawDev = _client.GetControllerData(dev.Id);

                        // Ensure device is in a color-accepting mode (prefer Direct or Static if current mode doesn't accept color)
                        var activeMode = rawDev.ActiveMode;
                        bool acceptsColor = activeMode.ColorMode is ColorMode.PerLed or ColorMode.ModeSpecific ||
                                            activeMode.Flags.HasFlag(ModeFlags.HasPerLedColor) ||
                                            activeMode.Flags.HasFlag(ModeFlags.HasModeSpecificColor);
                        if (!acceptsColor)
                        {
                            var fallbackMode = rawDev.Modes.FirstOrDefault(m => m.Name.Equals("Static", StringComparison.OrdinalIgnoreCase))
                                ?? rawDev.Modes.FirstOrDefault(m => m.Name.Equals("Direct", StringComparison.OrdinalIgnoreCase));
                            if (fallbackMode != null)
                            {
                                _client.UpdateMode(dev.Id, fallbackMode.Index, colors: new[] { color });
                                rawDev = _client.GetControllerData(dev.Id);
                            }
                        }

                        if (zoneId.HasValue && zoneId.Value >= 0 && zoneId.Value < rawDev.Zones.Length)
                        {
                            var z = rawDev.Zones[zoneId.Value];
                            if (z.LedCount > 0)
                            {
                                var arr = Enumerable.Repeat(color, (int)z.LedCount).ToArray();
                                _client.UpdateZoneLeds(dev.Id, zoneId.Value, arr);
                            }
                        }
                        else
                        {
                            if (rawDev.ActiveMode.ColorMode == ColorMode.ModeSpecific && !rawDev.ActiveMode.Flags.HasFlag(ModeFlags.HasPerLedColor))
                            {
                                _client.UpdateMode(dev.Id, rawDev.ActiveModeIndex, colors: new[] { color });
                            }
                            else if (rawDev.Leds.Length > 0)
                            {
                                var arr = Enumerable.Repeat(color, rawDev.Leds.Length).ToArray();
                                _client.UpdateLeds(dev.Id, arr);
                            }
                        }

                        RecordMotherboardWrite(dev);
                        dev.CurrentHex = normHex;
                        if (zoneId.HasValue)
                        {
                            var zi = dev.Zones.FirstOrDefault(z => z.Id == zoneId.Value);
                            if (zi != null) zi.CurrentHex = normHex;
                        }
                        else
                        {
                            foreach (var zi in dev.Zones) zi.CurrentHex = normHex;
                        }
                    }
                    catch (Exception ex)
                    {
                        DisposeClientInternal();
                        return new RgbOperationResult { Success = false, StatusCode = 502, Message = $"OpenRGB error on '{dev.Name}': {ex.Message}" };
                    }
                }
            }
        }

        DevicesUpdated?.Invoke();
        return new RgbOperationResult { Success = true, StatusCode = 200, Message = $"Applied {normHex} to {targets.Count} device(s)." };
    }

    public RgbOperationResult SetMode(int? deviceId, string modeName, string? hex = null, int? speed = null, int? brightness = null, bool bypassCooldown = false)
    {
        OrgbColor? parsedColor = null;
        if (!string.IsNullOrWhiteSpace(hex))
        {
            if (!IsValidHex(hex, out var c))
                return new RgbOperationResult { Success = false, StatusCode = 422, Message = $"Invalid hex color '{hex}'. Expected #RRGGBB." };
            parsedColor = c;
        }

        var devices = GetDevices();
        if (devices.Count == 0)
            return new RgbOperationResult { Success = false, StatusCode = 503, Message = "No RGB devices connected." };

        var targets = deviceId.HasValue
            ? devices.Where(d => d.Id == deviceId.Value).ToList()
            : devices;

        if (targets.Count == 0)
            return new RgbOperationResult { Success = false, StatusCode = 404, Message = $"Device ID {deviceId} not found." };

        // Strictly validate mode against every target device's supported modes FIRST
        foreach (var dev in targets)
        {
            var matched = dev.Modes.FirstOrDefault(m => m.Name.Equals(modeName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (matched == null)
            {
                string supported = string.Join(", ", dev.Modes.Select(m => m.Name));
                return new RgbOperationResult
                {
                    Success = false,
                    StatusCode = 400,
                    Message = $"Mode '{modeName}' is not supported by '{dev.Name}'. Supported modes: {supported}"
                };
            }

            if (!bypassCooldown && CheckMotherboardCooldown(dev, out double retryAfter))
            {
                return new RgbOperationResult
                {
                    Success = false,
                    StatusCode = 429,
                    RetryAfterSeconds = Math.Round(retryAfter, 2),
                    Message = $"Motherboard safety cooldown active on '{dev.Name}'. Retry in {retryAfter:0.0}s."
                };
            }
        }

        foreach (var dev in targets)
        {
            var matched = dev.Modes.First(m => m.Name.Equals(modeName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (IsMockMode)
            {
                dev.ActiveMode = matched.Name;
                dev.ActiveModeIndex = matched.Index;
                if (speed.HasValue && matched.SupportsSpeed)
                    matched.Speed = Math.Clamp(speed.Value, Math.Min(matched.SpeedMin, matched.SpeedMax), Math.Max(matched.SpeedMin, matched.SpeedMax));
                if (brightness.HasValue && matched.SupportsBrightness)
                    matched.Brightness = Math.Clamp(brightness.Value, matched.BrightnessMin, matched.BrightnessMax);
                if (!string.IsNullOrWhiteSpace(hex) && matched.AcceptsColor)
                {
                    dev.CurrentHex = hex.ToUpperInvariant();
                    foreach (var z in dev.Zones) z.CurrentHex = dev.CurrentHex;
                }
                RecordMotherboardWrite(dev);
            }
            else
            {
                lock (_sync)
                {
                    if (!EnsureConnectedLocked() || _client == null)
                        return new RgbOperationResult { Success = false, StatusCode = 503, Message = "Lost connection to OpenRGB server." };

                    try
                    {
                        uint? spd = speed.HasValue && matched.SupportsSpeed
                            ? (uint)Math.Clamp(speed.Value, Math.Min(matched.SpeedMin, matched.SpeedMax), Math.Max(matched.SpeedMin, matched.SpeedMax))
                            : null;
                        OrgbColor[]? colors = parsedColor.HasValue && matched.SupportsModeColor ? new[] { parsedColor.Value } : null;

                        _client.UpdateMode(dev.Id, matched.Index, speed: spd, colors: colors);

                        if (parsedColor.HasValue && matched.SupportsPerLedColor)
                        {
                            var rawDev = _client.GetControllerData(dev.Id);
                            if (rawDev.Leds.Length > 0)
                                _client.UpdateLeds(dev.Id, Enumerable.Repeat(parsedColor.Value, rawDev.Leds.Length).ToArray());
                        }

                        dev.ActiveMode = matched.Name;
                        dev.ActiveModeIndex = matched.Index;
                        if (!string.IsNullOrWhiteSpace(hex) && matched.AcceptsColor)
                        {
                            dev.CurrentHex = hex.ToUpperInvariant();
                            foreach (var z in dev.Zones) z.CurrentHex = dev.CurrentHex;
                        }
                        RecordMotherboardWrite(dev);
                    }
                    catch (Exception ex)
                    {
                        DisposeClientInternal();
                        return new RgbOperationResult { Success = false, StatusCode = 502, Message = $"OpenRGB mode update failed: {ex.Message}" };
                    }
                }
            }
        }

        DevicesUpdated?.Invoke();
        return new RgbOperationResult { Success = true, StatusCode = 200, Message = $"Set mode '{modeName}' on {targets.Count} device(s)." };
    }

    public RgbOperationResult ResizeZone(int deviceId, int zoneId, int newLedCount)
    {
        if (newLedCount is < 0 or > 200)
            return new RgbOperationResult { Success = false, StatusCode = 422, Message = "LED count must be between 0 and 200." };

        var dev = GetDevices().FirstOrDefault(d => d.Id == deviceId);
        if (dev == null) return new RgbOperationResult { Success = false, StatusCode = 404, Message = "Device not found." };
        var zone = dev.Zones.FirstOrDefault(z => z.Id == zoneId);
        if (zone == null) return new RgbOperationResult { Success = false, StatusCode = 404, Message = "Zone not found." };

        if (IsMockMode)
        {
            zone.LedCount = Math.Clamp(newLedCount, zone.LedsMin, Math.Max(zone.LedsMax, 80));
            DevicesUpdated?.Invoke();
            return new RgbOperationResult { Success = true, StatusCode = 200, Message = $"Resized '{zone.Name}' to {zone.LedCount} LEDs." };
        }

        lock (_sync)
        {
            if (!EnsureConnectedLocked() || _client == null)
                return new RgbOperationResult { Success = false, StatusCode = 503, Message = "OpenRGB not connected." };
            try
            {
                _client.ResizeZone(deviceId, zoneId, newLedCount);
                _cachedDevices = ReadHardwareDevicesLocked();
                DevicesUpdated?.Invoke();
                return new RgbOperationResult { Success = true, StatusCode = 200, Message = $"Resized '{zone.Name}' to {newLedCount} LEDs." };
            }
            catch (Exception ex)
            {
                return new RgbOperationResult { Success = false, StatusCode = 502, Message = ex.Message };
            }
        }
    }

    public RgbOperationResult ApplyProfile(string profileName, bool bypassCooldown = false)
    {
        var preset = _profiles.Find(profileName);
        if (preset == null)
            return new RgbOperationResult { Success = false, StatusCode = 404, Message = $"Profile '{profileName}' not found." };

        var devices = GetDevices();
        if (devices.Count == 0)
            return new RgbOperationResult { Success = false, StatusCode = 503, Message = "No RGB devices connected." };

        foreach (var dev in devices)
        {
            string hex = preset.CategoryHexOverrides.TryGetValue(dev.Category.ToString(), out var ov)
                ? ov
                : preset.DefaultHex;

            // Choose requested mode if supported, else fall back cleanly to Static / Direct
            string modeToUse = dev.Modes.Any(m => m.Name.Equals(preset.DefaultMode, StringComparison.OrdinalIgnoreCase))
                ? preset.DefaultMode
                : (dev.Modes.FirstOrDefault(m => m.Name.Equals("Static", StringComparison.OrdinalIgnoreCase))?.Name
                   ?? dev.Modes.FirstOrDefault(m => m.Name.Equals("Direct", StringComparison.OrdinalIgnoreCase))?.Name
                   ?? dev.Modes.FirstOrDefault()?.Name ?? "Static");

            var res = SetMode(dev.Id, modeToUse, hex, bypassCooldown: bypassCooldown);
            if (!res.Success && res.StatusCode == 429) return res;
        }

        return new RgbOperationResult { Success = true, StatusCode = 200, Message = $"Applied profile '{preset.Name}'." };
    }

    public RgbOperationResult TurnAllOff(bool bypassCooldown = false) => SetColor(null, null, "#000000", bypassCooldown);

    public string? FindOpenRgbExecutable()
    {
        if (!string.IsNullOrWhiteSpace(_settings.Current.OpenRgbExePath) && File.Exists(_settings.Current.OpenRgbExePath))
            return _settings.Current.OpenRgbExePath;

        string[] candidates =
        {
            @"C:\Program Files\OpenRGB\OpenRGB.exe",
            @"C:\Program Files\OpenRGB\OpenRGB Windows 64-bit\OpenRGB.exe",
            @"C:\Program Files (x86)\OpenRGB\OpenRGB.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\OpenRGB\OpenRGB.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Links\OpenRGB.exe")
        };

        foreach (var path in candidates)
            if (File.Exists(path)) return path;

        // Also search winget packages folder if installed portable
        try
        {
            string wingetPkgs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Packages");
            if (Directory.Exists(wingetPkgs))
            {
                var found = Directory.GetFiles(wingetPkgs, "OpenRGB.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (!string.IsNullOrEmpty(found)) return found;
            }
        }
        catch { }

        return null;
    }

    public async Task<bool> EnsureServerRunningAndConnectAsync()
    {
        if (IsMockMode)
        {
            DevicesUpdated?.Invoke();
            return true;
        }

        if (TryConnect()) return true;

        // Automatically start the background RGB hardware daemon completely hidden — zero user action needed!
        var (launched, _) = LaunchOpenRgbServerHeadless(silentHidden: true);
        if (!launched) return false;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            await Task.Delay(900);
            if (TryConnect()) return true;
        }
        return false;
    }

    public (bool Launched, string Message) LaunchOpenRgbServerHeadless(bool silentHidden = false)
    {
        var exe = FindOpenRgbExecutable();
        if (exe == null)
            return (false, "RGB driver engine (OpenRGB) not found. Install once via: winget install --id OpenRGB.OpenRGB -e");

        try
        {
            // Avoid duplicating if OpenRGB is already running
            var existing = Process.GetProcessesByName("OpenRGB").FirstOrDefault();
            if (existing != null)
                return (true, "RGB hardware engine is already active.");

            var psi = new ProcessStartInfo(exe, $"--server --server-port {_settings.Current.OpenRgbPort} --startminimized")
            {
                UseShellExecute = !silentHidden,
                CreateNoWindow = silentHidden,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? ""
            };
            _managedServerProcess = Process.Start(psi);
            return (true, "Integrated RGB hardware engine started silently in background.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not start RGB engine: {ex.Message}");
        }
    }

    public static bool IsValidHex(string? hex, out OrgbColor color)
    {
        color = new OrgbColor(0, 0, 0);
        if (string.IsNullOrWhiteSpace(hex) || !HexRegex.IsMatch(hex)) return false;
        byte r = Convert.ToByte(hex.Substring(1, 2), 16);
        byte g = Convert.ToByte(hex.Substring(3, 2), 16);
        byte b = Convert.ToByte(hex.Substring(5, 2), 16);
        color = new OrgbColor(r, g, b);
        return true;
    }

    private bool CheckMotherboardCooldown(RgbDeviceInfo dev, out double retryAfter)
    {
        retryAfter = 0;
        if (dev.Category != RgbDeviceCategory.Motherboard) return false;
        double cooldown = Math.Clamp(_settings.Current.RgbMotherboardCooldownSec, 0.2, 10.0);
        if (_motherboardLastWrite.TryGetValue(dev.Id, out var last))
        {
            double elapsed = (DateTime.UtcNow - last).TotalSeconds;
            if (elapsed < cooldown)
            {
                retryAfter = cooldown - elapsed;
                return true;
            }
        }
        return false;
    }

    private void RecordMotherboardWrite(RgbDeviceInfo dev)
    {
        if (dev.Category == RgbDeviceCategory.Motherboard)
            _motherboardLastWrite[dev.Id] = DateTime.UtcNow;
    }

    private bool EnsureConnectedLocked()
    {
        if (_client?.Connected == true) return true;
        DisposeClientInternal();
        try
        {
            _client = new OpenRgbClient(_settings.Current.OpenRgbHost, _settings.Current.OpenRgbPort, "AniketTools v2.2", true, 1200);
            return _client.Connected;
        }
        catch
        {
            DisposeClientInternal();
            return false;
        }
    }

    private List<RgbDeviceInfo> ReadHardwareDevicesLocked()
    {
        var list = new List<RgbDeviceInfo>();
        if (_client == null || !_client.Connected) return list;

        var raw = _client.GetAllControllerData();
        foreach (var d in raw)
        {
            var cat = MapCategory(d.Type, d.Name);
            string currentHex = d.Colors.Length > 0
                ? $"#{d.Colors[0].R:X2}{d.Colors[0].G:X2}{d.Colors[0].B:X2}"
                : "#00F0FF";

            var modes = d.Modes.Select(m => new RgbModeInfo
            {
                Index = m.Index,
                Name = m.Name,
                SupportsPerLedColor = m.Flags.HasFlag(ModeFlags.HasPerLedColor) || m.ColorMode == ColorMode.PerLed,
                SupportsModeColor = m.Flags.HasFlag(ModeFlags.HasModeSpecificColor) || m.ColorMode == ColorMode.ModeSpecific,
                SupportsSpeed = m.SupportsSpeed,
                SpeedMin = (int)Math.Min(m.SpeedMin, int.MaxValue),
                SpeedMax = (int)Math.Min(m.SpeedMax, int.MaxValue),
                Speed = (int)Math.Min(m.Speed, int.MaxValue),
                SupportsBrightness = m.SupportsBrightness,
                BrightnessMin = (int)Math.Min(m.BrightnessMin, int.MaxValue),
                BrightnessMax = (int)Math.Min(m.BrightnessMax, int.MaxValue),
                Brightness = (int)Math.Min(m.Brightness, int.MaxValue)
            }).ToList();

            var zones = d.Zones.Select(z => new RgbZoneInfo
            {
                Id = z.Index,
                Name = z.Name,
                LedCount = (int)z.LedCount,
                LedsMin = (int)z.LedsMin,
                LedsMax = (int)z.LedsMax,
                CurrentHex = currentHex
            }).ToList();

            bool hasDirect = modes.Any(m => m.Name.Equals("Direct", StringComparison.OrdinalIgnoreCase));
            string cap = $"{zones.Count} zone(s) • {d.Leds.Length} LEDs • {modes.Count} modes" +
                         (hasDirect ? " • Direct RGB" : "") +
                         (cat == RgbDeviceCategory.Motherboard ? " • 1.5s Safety Guard" : "");

            string displayName = string.IsNullOrWhiteSpace(d.Name) ? $"USB RGB {d.Type} #{d.Index}" : d.Name.Trim();
            list.Add(new RgbDeviceInfo
            {
                Id = d.Index,
                Name = displayName,
                Vendor = string.IsNullOrWhiteSpace(d.Vendor) ? d.Type.ToString() : d.Vendor,
                Type = d.Type.ToString(),
                Category = cat,
                ActiveMode = d.ActiveMode?.Name ?? "Static",
                ActiveModeIndex = d.ActiveModeIndex,
                Modes = modes,
                Zones = zones,
                CurrentHex = currentHex,
                CapabilitySummary = cap
            });
        }
        return list;
    }

    private static RgbDeviceCategory MapCategory(DeviceType type, string name) => type switch
    {
        DeviceType.Motherboard => RgbDeviceCategory.Motherboard,
        DeviceType.Keyboard => RgbDeviceCategory.Keyboard,
        DeviceType.Mouse => RgbDeviceCategory.Mouse,
        DeviceType.Cooler => RgbDeviceCategory.Cooler,
        DeviceType.Gpu => RgbDeviceCategory.Gpu,
        DeviceType.Dram => RgbDeviceCategory.Dram,
        DeviceType.Ledstrip => RgbDeviceCategory.LedStrip,
        DeviceType.Headset or DeviceType.HeadsetStand => RgbDeviceCategory.Headset,
        DeviceType.Mousemat => RgbDeviceCategory.Mousemat,
        _ => name.Contains("keyboard", StringComparison.OrdinalIgnoreCase) ? RgbDeviceCategory.Keyboard
            : name.Contains("mouse", StringComparison.OrdinalIgnoreCase) ? RgbDeviceCategory.Mouse
            : RgbDeviceCategory.Accessory
    };

    private void DisposeClientInternal()
    {
        try { _client?.Dispose(); } catch { }
        _client = null;
    }

    public void Dispose()
    {
        lock (_sync) DisposeClientInternal();
        try
        {
            if (_managedServerProcess != null && !_managedServerProcess.HasExited)
                _managedServerProcess.Kill();
        }
        catch { }
        _managedServerProcess = null;
    }
}
