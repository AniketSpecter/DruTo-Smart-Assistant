using System.IO;
using System.Text.Json;
using AniketTools.Models;

namespace AniketTools.Services;

public class RgbProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _profilesPath;

    public List<RgbProfilePreset> Profiles { get; private set; }
    public event Action? ProfilesChanged;

    public RgbProfileService(SettingsService settingsService)
    {
        _profilesPath = Path.Combine(settingsService.DataDirectory, "rgb_profiles.json");
        Profiles = Load();
    }

    private List<RgbProfilePreset> Load()
    {
        try
        {
            if (File.Exists(_profilesPath))
            {
                var json = File.ReadAllText(_profilesPath);
                var list = JsonSerializer.Deserialize<List<RgbProfilePreset>>(json, JsonOptions);
                if (list != null && list.Count > 0) return list;
            }
        }
        catch { }

        var defaults = CreateDefaultProfiles();
        Save(defaults);
        return defaults;
    }

    private static List<RgbProfilePreset> CreateDefaultProfiles() => new()
    {
        new RgbProfilePreset
        {
            Name = "gaming",
            Description = "High-energy Cyberpunk Neon Cyan + Magenta",
            DefaultHex = "#00F0FF",
            DefaultMode = "Static",
            CategoryHexOverrides = new()
            {
                ["Motherboard"] = "#FF2A85",
                ["Keyboard"] = "#00F0FF",
                ["Mouse"] = "#FF2A85"
            }
        },
        new RgbProfilePreset
        {
            Name = "coding",
            Description = "Calm Ocean Cyan for long coding sessions",
            DefaultHex = "#38BDF8",
            DefaultMode = "Static",
            CategoryHexOverrides = new()
            {
                ["Motherboard"] = "#0EA5E9",
                ["Keyboard"] = "#38BDF8",
                ["Mouse"] = "#6366F1"
            }
        },
        new RgbProfilePreset
        {
            Name = "focus",
            Description = "Soft Emerald & Warm White concentration",
            DefaultHex = "#10B981",
            DefaultMode = "Static",
            CategoryHexOverrides = new()
            {
                ["Motherboard"] = "#059669",
                ["Keyboard"] = "#34D399",
                ["Mouse"] = "#10B981"
            }
        },
        new RgbProfilePreset
        {
            Name = "anime_sakura",
            Description = "Sakura Pink & Twilight Violet glow",
            DefaultHex = "#FF6BB5",
            DefaultMode = "Static",
            CategoryHexOverrides = new()
            {
                ["Motherboard"] = "#A855F7",
                ["Keyboard"] = "#FF6BB5",
                ["Mouse"] = "#FF6BB5"
            }
        },
        new RgbProfilePreset
        {
            Name = "car_racing",
            Description = "Apex Racing Red & Amber RPM glow",
            DefaultHex = "#FF2E3B",
            DefaultMode = "Static",
            CategoryHexOverrides = new()
            {
                ["Motherboard"] = "#FF2E3B",
                ["Keyboard"] = "#FF2E3B",
                ["Mouse"] = "#FFB800"
            }
        },
        new RgbProfilePreset
        {
            Name = "alert_red",
            Description = "High-visibility crimson thermal/alert glow",
            DefaultHex = "#EF4444",
            DefaultMode = "Breathing"
        },
        new RgbProfilePreset
        {
            Name = "stealth",
            Description = "All RGB LEDs off (#000000)",
            DefaultHex = "#000000",
            DefaultMode = "Static"
        }
    };

    public RgbProfilePreset? Find(string name) =>
        Profiles.FirstOrDefault(p => p.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    public void Upsert(RgbProfilePreset preset)
    {
        preset.Name = preset.Name.Trim().ToLowerInvariant().Replace(' ', '_');
        var existing = Find(preset.Name);
        if (existing != null)
        {
            existing.Description = preset.Description;
            existing.DefaultHex = preset.DefaultHex;
            existing.DefaultMode = preset.DefaultMode;
            existing.CategoryHexOverrides = preset.CategoryHexOverrides;
        }
        else
        {
            Profiles.Add(preset);
        }
        Save(Profiles);
        ProfilesChanged?.Invoke();
    }

    private void Save(List<RgbProfilePreset> list)
    {
        try
        {
            File.WriteAllText(_profilesPath, JsonSerializer.Serialize(list, JsonOptions));
        }
        catch { }
    }
}
