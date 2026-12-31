using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace AniketTools.Services;

public class PatchReleaseEntry
{
    public string Version { get; set; } = "";
    public string Date { get; set; } = "";
    public string Title { get; set; } = "";
    public List<string> Highlights { get; set; } = new();
}

public class UpdateCheckResult
{
    public bool UpdateAvailable { get; set; }
    public string LatestVersion { get; set; } = UpdateAndPatchNotesService.CurrentVersion;
    public string ReleaseUrl { get; set; } = "";
    public string ReleaseNotes { get; set; } = "";
    public string StatusMessage { get; set; } = "You are up to date!";
}

public class UpdateAndPatchNotesService
{
    public const string CurrentVersion = "3.1.2";
    private readonly SettingsService _settings;
    private readonly HttpClient _http;

    public UpdateAndPatchNotesService(SettingsService settings)
    {
        _settings = settings;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("DruToSmartAssistant/3.1.2");
    }

    public static List<PatchReleaseEntry> GetBuiltInPatchNotes() => new()
    {
        new PatchReleaseEntry
        {
            Version = "v3.1.2",
            Date = "2026-12-31",
            Title = "Native Windows 11 22H2–26H2 XAML Taskbar Engine (True Crystal-Clear Transparency)",
            Highlights = new()
            {
                "FIXED Translucent Taskbar on Windows 11 22H2 / 23H2 / 24H2 / 26H2 (Build 26300): Added our native open-source DruToTaskbarTap.dll using Microsoft's official InitializeXamlDiagnosticsEx + IVisualTreeService3 pipeline (same architecture as TranslucentTB).",
                "Cleanly hides Windows 11's opaque XAML BackgroundFill & BackgroundStroke elements across all monitors so Crystal Clear, Soft Blur, Frosted Acrylic, and Opaque tint styles render 100% transparently without needing TranslucentTB installed.",
                "Auto-restores Windows 11's default taskbar immediately on disable, exit, or crash via kernel process-exit monitoring, and automatically switches Desktop mode to Clear when toggling Taskbar Studio ON."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v3.1.1",
            Date = "2026-12-31",
            Title = "Taskbar Studio (Translucent Taskbar), 7 Widget Styles, 16 Themes & Dynamic User Greeting",
            Highlights = new()
            {
                "FIXED Floating Pill Hiding Behind Taskbar: Added real-time Windows focus hook (EVENT_SYSTEM_FOREGROUND) + 400ms keep-alive, real Shell_TrayWnd edge/auto-hide geometry, and new 'Above Taskbar (Never Covered)' placement option.",
                "NEW Taskbar Studio Tab (Built-In TranslucentTB): Make your Windows 11 taskbar Clear, Blur, Acrylic, Opaque, or Normal across all monitors with dynamic Per-State Styles (Desktop, Maximized Window, Start/Search, Battery Saver), 1-click presets, theme-accent tint sync, safe auto-restore on exit, and conflict detection.",
                "NEW 7 Floating Widget Styles: Fluent Glass, Dynamic Island, Borderless Clear (blends directly into a Clear taskbar!), Cyber Neon HUD, Accent Gradient, Frosted Light, and Minimal Chip — switchable from Taskbar Studio, Settings, or pill right-click.",
                "NEW 16 Themes + Custom Theme Builder + Brand Logo Styles: Added Nord Frost, Dracula, Ocean Aqua, Rose Gold, Mono Slate, and Custom Hex Palette Builder plus adaptive Logo Styles (Original, Accent-Tinted, Monochrome, Hidden).",
                "NEW Smart User Identity Greeting: Automatically greets each user by their Microsoft Account first name, e-mail prefix (e.g. ac@outlook.com -> 'Ac'), Windows username, or PC name — fully customizable with {name}, {pc}, {user}, {timeofday} templates (legacy default auto-migrated)."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v3.1.0",
            Date = "2026-12-30",
            Title = "Universal Display Studio (LG/Sony/Creo/All Monitors) & Laptop Control Center",
            Highlights = new()
            {
                "NEW Display Studio Tab: Auto-detects any connected monitor via EDID (LG UltraGear/Gaming, Sony INZONE/Bravia, Creo/Kreo, ASUS ROG/TUF, Dell Alienware, Samsung Odyssey, BenQ, MSI, Gigabyte & Laptop Panels) with custom glowing brand Monitor Avatars.",
                "2-Stage DDC/CI Engine: Parses MCCS 2.2 manifests AND directly probes standard + brand-specific VCP features (Brightness, Contrast, Sharpness, Color Temp Presets, RGB Gains, Input Source Switcher, Monitor Speaker Volume, DPMS Standby, plus LG 0xF4 Game/Picture Mode, 0xF5 Overdrive, 0xF6 Black Stabilizer, 0xF7 FreeSync & Sony/ASUS/Dell gaming presets).",
                "Universal Software Eye-Care (works on 100% of displays): Per-monitor Kelvin Warmth (2700K–6500K), Ultra-Dim below hardware 0%, Gamma calibration, Smart Night Schedule, Live Refresh Rate (Hz) Switcher & Global Brightness Hotkeys (Ctrl+Alt+Up / Down).",
                "Total Monitor Customization: Custom nicknames, linked brightness offset calibration, hide/show any feature, 5 built-in + unlimited Custom Display Profiles synced with Gaming Mode, Live VCP Bus Scanner (0x10–0xFE), and Custom VCP Control Builder.",
                "NEW Universal Laptop & Power Center (Lenovo Legion/IdeaPad/ThinkPad, HP OMEN/Victus, ASUS ROG/TUF, Dell/Alienware, Acer, MSI, Surface): Exact WMI Battery Health/Wear (mWh), Charge/Discharge Watts, Cycle Count, 1-Click Windows Battery Report, Windows 11 Power Slider (powrprof.dll), Quiet CPU Thermal Cap, Lid-Close Dock Mode, AC ↔ Battery Auto-Pilot (Auto 60Hz/Eco/Dim + 80% Charge Guard Alert), and safe Lenovo GameZone WMI controls."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v3.0.0",
            Date = "2026-12-30",
            Title = "DruTo Smart Assistant Launch, Setup.exe & Performance Overhaul",
            Highlights = new()
            {
                "Rebranded to DruTo Smart Assistant with custom glassmorphic DruTo logo & multi-size Windows .ico.",
                "Added UAC-Free Windows Boot Mode via Task Scheduler (starts --minimized with full Ryzen CPU °C, Live ETW FPS & hidden RGB engine).",
                "Added 3 new themes (Windows Auto Light/Dark Sync, Sunset Synthwave, Emerald Matrix) — now 10 total themes with frozen GPU-friendly brushes.",
                "Added External Monitor Hardware Brightness & Night Dim Schedule (native DDC/CI via dxva2.dll — zero external apps).",
                "Added USB Direct-Mode Reactive RGB (Screen Ambilight & Audio Pulse for ASUS TUF K3 / G502 HERO, strictly keeping motherboard safe).",
                "Added Global Hotkeys: Ctrl+Win+T (Always-on-Top Pin), Ctrl+Alt+O (OCR), Ctrl+Alt+C (Color Picker), Ctrl+Shift+G (Gaming Mode), Ctrl+Alt+V (Clipboard).",
                "Added Scroll-Wheel Volume on the Floating Taskbar Pill + Auto-Hide Pill on fullscreen video/games.",
                "Added Searchable Settings Hub, 1-Click Full Backup/Restore, Lazy-Loaded Tabs, Idle Process Polling Throttle & Instant Cached Weather on boot.",
                "Added Built-in Patch Notes viewer & GitHub Releases Update Checker."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v2.2.0",
            Date = "2026-12-26",
            Title = "Dynamic RGB Studio, Glowing Hardware Avatars & n8n Local API",
            Highlights = new()
            {
                "Integrated invisible auto-managed OpenRGB SDK bridge with dynamic glowing hardware avatars (ASRock B550 Pro4, ASUS TUF K3, Logitech G502 HERO).",
                "Added ASRock 1.5s Motherboard safety guard, strict hex/mode validation, Theme-to-RGB sync, and built-in http://127.0.0.1:8765 n8n REST API.",
                "Replaced classic WPF ComboBoxes, ToolTips, and ContextMenus with theme-matched Fluent dark/light popups."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v2.1.0",
            Date = "2026-12-26",
            Title = "Normal / Gaming Mode, RTX NVML Telemetry & Click-Through HUD",
            Highlights = new()
            {
                "Added instant Normal Mode / Gaming Mode switcher (Ctrl+Shift+G) with click-through In-Game HUD (Micro, Compact, Pro + Frametime Graph) and FPS Crosshair.",
                "Added zero-overhead native NVIDIA NVML GPU telemetry, LibreHardwareMonitor CPU temps, anti-cheat-safe Windows ETW FPS, and 6 toggleable Game Boosters.",
                "Fixed Taskbar Pill rounded corners so zero square Win32 backdrop corners ever appear."
            }
        },
        new PatchReleaseEntry
        {
            Version = "v2.0.0",
            Date = "2026-12-25",
            Title = "Fluent Glass Bento Redesign, Avatars, Ambient Music & Data Tracker",
            Highlights = new()
            {
                "Complete Fluent Bento UI remake with Left Vertical Icon Rail, multi-color vector weather artwork, radial gauges, and dual-line bandwidth charts.",
                "Added Cyberpunk, Anime Sakura, and Car Racing themes + Companion Avatars + Built-in offline Ambient Soundtrack & UI SFX.",
                "Added Wi-Fi SSID/Signal & Ethernet intelligence, live Ping, persistent Session/Today/Month internet data tracker, and 7-day bar chart."
            }
        }
    };

    public async Task<UpdateCheckResult> CheckGitHubUpdatesAsync()
    {
        string repo = string.IsNullOrWhiteSpace(_settings.Current.GitHubRepoSlug)
            ? "AniketSpecter/DruTo-Smart-Assistant"
            : _settings.Current.GitHubRepoSlug.Trim();

        try
        {
            var json = await _http.GetStringAsync($"https://api.github.com/repos/{repo}/releases/latest");
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string tag = root.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? CurrentVersion).TrimStart('v', 'V') : CurrentVersion;
            string url = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? $"https://github.com/{repo}/releases" : "";
            string body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";

            bool newer = IsVersionNewer(tag, CurrentVersion);
            return new UpdateCheckResult
            {
                UpdateAvailable = newer,
                LatestVersion = tag,
                ReleaseUrl = url,
                ReleaseNotes = body,
                StatusMessage = newer
                    ? $"New version v{tag} is available on GitHub!"
                    : $"You are running the latest version (v{CurrentVersion})."
            };
        }
        catch
        {
            return new UpdateCheckResult
            {
                UpdateAvailable = false,
                LatestVersion = CurrentVersion,
                ReleaseUrl = $"https://github.com/{repo}/releases",
                StatusMessage = $"Running DruTo Smart Assistant v{CurrentVersion} (offline or no newer release published)."
            };
        }
    }

    public static bool IsVersionNewer(string remote, string local)
    {
        if (Version.TryParse(remote, out var r) && Version.TryParse(local, out var l))
            return r > l;
        return false;
    }

    public static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}
