using System.Text.Json.Serialization;

namespace AniketTools.Models;

public enum LocationMode
{
    Auto,
    Manual
}

public enum TemperatureUnit
{
    Celsius,
    Fahrenheit
}

public enum SpeedUnit
{
    Kmh,
    Mph
}

public enum ThemePreset
{
    WindowsAuto,
    FluentDark,
    FluentLight,
    MidnightGlass,
    Cyberpunk,
    AnimeSakura,
    CarRacing,
    SunsetSynthwave,
    EmeraldMatrix,
    Amoled,
    NordFrost,
    Dracula,
    OceanAqua,
    RoseGold,
    MonoSlate,
    Custom
}

public enum GreetingNameMode
{
    Auto,            // Microsoft/Windows account first name -> e-mail prefix -> username -> PC name
    FullAccountName, // Full Windows / Microsoft account display name
    PcName,          // Computer name
    CustomName       // User typed name
}

public enum TaskbarAppearance
{
    Normal,
    Clear,
    Blur,
    Acrylic,
    Opaque
}

public enum PillPlacement
{
    OnTaskbar,
    AboveTaskbar
}

public enum PillVisualStyle
{
    FluentGlass,
    DynamicIsland,
    BorderlessClear,
    CyberNeon,
    AccentGradient,
    FrostedLight,
    MinimalChip
}

public enum LogoStyle
{
    Original,
    AccentTinted,
    White,
    Hidden
}

public class TaskbarStateStyle
{
    public bool Enabled { get; set; } = true;
    public TaskbarAppearance Mode { get; set; } = TaskbarAppearance.Clear;
    public string ColorHex { get; set; } = "#000000";
    public int Opacity { get; set; } = 0; // 0-100 (tint strength / opacity)
}

public enum BootStartupMode
{
    Off,
    StandardUser,
    AdminNoUacTask
}

public enum RgbReactiveMode
{
    Off,
    ScreenAmbilight,
    AudioPulse
}

public enum AvatarStyle
{
    AutoByTheme,
    None,
    AnimeGirl,
    Cyberpunk,
    CarRacing,
    CustomImage
}

public enum MusicTrackPreset
{
    Off,
    AnimeLoFi,
    CyberpunkSynth,
    RacingTurbo,
    FocusRain,
    CustomFile
}

public enum PillDockPreset
{
    BottomLeft,
    BottomRight,
    FreeDrag
}

public enum PillDensityPreset
{
    Minimal,
    Balanced,
    FullTelemetry
}

public enum OperatingMode
{
    Normal,
    Gaming
}

public enum GamingHudLayout
{
    MicroBar,
    CompactStack,
    ProHud
}

public enum GamingHudCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
    FreeDrag
}

public enum CrosshairStyle
{
    Dot,
    Cross,
    CircleDot
}

public class SavedLocation
{
    public string Name { get; set; } = "New Delhi";
    public string Admin1 { get; set; } = "";
    public string Country { get; set; } = "India";
    public double Latitude { get; set; } = 28.6139;
    public double Longitude { get; set; } = 77.2090;

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Admin1)
        ? $"{Name}, {Country}"
        : $"{Name}, {Admin1}, {Country}";
}

public class SnippetItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class PickedColorInfo
{
    public string Hex { get; set; } = "#38BDF8";
    public string Rgb { get; set; } = "rgb(56, 189, 248)";
    public string Hsl { get; set; } = "hsl(199, 93%, 60%)";
    public DateTime PickedAt { get; set; } = DateTime.Now;
}

public class AppSettings
{
    // Startup & Default Tab
    public string DefaultTab { get; set; } = "Home";

    // Weather & Location
    public LocationMode LocationMode { get; set; } = LocationMode.Auto;
    public SavedLocation ManualLocation { get; set; } = new();
    public List<SavedLocation> FavoriteLocations { get; set; } = new()
    {
        new SavedLocation { Name = "Kolkata", Admin1 = "West Bengal", Country = "India", Latitude = 22.5726, Longitude = 88.3639 },
        new SavedLocation { Name = "New Delhi", Admin1 = "Delhi", Country = "India", Latitude = 28.6139, Longitude = 77.2090 },
        new SavedLocation { Name = "Mumbai", Admin1 = "Maharashtra", Country = "India", Latitude = 19.0760, Longitude = 72.8777 },
        new SavedLocation { Name = "Bengaluru", Admin1 = "Karnataka", Country = "India", Latitude = 12.9716, Longitude = 77.5946 }
    };
    public TemperatureUnit TempUnit { get; set; } = TemperatureUnit.Celsius;
    public SpeedUnit WindSpeedUnit { get; set; } = SpeedUnit.Kmh;
    public int WeatherRefreshMinutes { get; set; } = 15;

    // Weather & AQI Alerts
    public bool EnableWeatherAlerts { get; set; } = true;
    public int RainAlertProbabilityThreshold { get; set; } = 60;
    public double HeatAlertCelsiusThreshold { get; set; } = 38.0;
    public int AqiAlertThreshold { get; set; } = 150;

    // Appearance, Theme & Avatar Customization
    public ThemePreset Theme { get; set; } = ThemePreset.Cyberpunk;
    public string AccentHex { get; set; } = "#00F0FF";
    public bool UseThemeDefaultAccent { get; set; } = true;
    public bool EnableAcrylicBlur { get; set; } = true;
    public bool EnableGlowEffects { get; set; } = true;
    public bool EnableAnimations { get; set; } = true;
    public double PillOpacity { get; set; } = 0.88;
    public double FlyoutOpacity { get; set; } = 0.90;

    // Avatar Companion
    public bool ShowAvatar { get; set; } = true;
    public AvatarStyle Avatar { get; set; } = AvatarStyle.AutoByTheme;
    public string CustomAvatarPath { get; set; } = "";
    public string CompanionGreeting { get; set; } = "Welcome back, {name}!";
    public GreetingNameMode GreetingName { get; set; } = GreetingNameMode.Auto;
    public string CustomDisplayName { get; set; } = "";
    public LogoStyle BrandLogoStyle { get; set; } = LogoStyle.Original;

    // Custom Theme Builder
    public string CustomThemeBgHex { get; set; } = "#10131C";
    public string CustomThemeAccentHex { get; set; } = "#4F8CFF";
    public string CustomThemeAccent2Hex { get; set; } = "#C084FC";

    // Taskbar Studio (translucent taskbar) + pill placement
    public bool EnableTaskbarStyle { get; set; } = false;
    public bool TaskbarAutoThemeColor { get; set; } = false;
    public bool TaskbarAllMonitors { get; set; } = true;
    public bool TaskbarOverrideOtherTools { get; set; } = false;
    public TaskbarStateStyle TaskbarDesktop { get; set; } = new() { Mode = TaskbarAppearance.Clear, ColorHex = "#000000", Opacity = 0 };
    public TaskbarStateStyle TaskbarMaximized { get; set; } = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0B0F1A", Opacity = 70 };
    public TaskbarStateStyle TaskbarStartMenu { get; set; } = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0B0F1A", Opacity = 85 };
    public TaskbarStateStyle TaskbarBatterySaver { get; set; } = new() { Enabled = false, Mode = TaskbarAppearance.Opaque, ColorHex = "#1A1205", Opacity = 100 };
    public PillPlacement PillPlacementMode { get; set; } = PillPlacement.OnTaskbar;
    public PillVisualStyle PillStyle { get; set; } = PillVisualStyle.FluentGlass;

    // Built-in Ambient Music & UI SFX
    public bool EnableAmbientMusic { get; set; } = false;
    public MusicTrackPreset MusicTrack { get; set; } = MusicTrackPreset.AnimeLoFi;
    public string CustomMusicPath { get; set; } = "";
    public double MusicVolume { get; set; } = 0.35;
    public bool EnableUiSounds { get; set; } = true;
    public double UiSoundVolume { get; set; } = 0.45;

    // Network & Data Cap Settings
    public double MonthlyDataCapGb { get; set; } = 500.0;
    public bool EnablePingMonitor { get; set; } = true;

    // Floating Taskbar Pill Customization
    public bool ShowTaskbarPill { get; set; } = true;
    public PillDockPreset PillDock { get; set; } = PillDockPreset.BottomLeft;
    public PillDensityPreset PillDensity { get; set; } = PillDensityPreset.Balanced;
    public double PillLeft { get; set; } = 16;
    public double PillTop { get; set; } = -1;
    public bool LockPillPosition { get; set; } = false;
    public bool PillShowWeather { get; set; } = true;
    public bool PillShowAqi { get; set; } = true;
    public bool PillShowConnection { get; set; } = true;
    public bool PillShowNetSpeed { get; set; } = true;
    public bool PillShowTodayData { get; set; } = false;
    public bool PillShowCpuRam { get; set; } = true;

    // System Behavior & Boot
    public bool StartWithWindows { get; set; } = false;
    public BootStartupMode BootMode { get; set; } = BootStartupMode.Off;
    public bool StartMinimizedOnBoot { get; set; } = true;
    public bool ShowTrayTemperature { get; set; } = true;
    public bool PillScrollVolume { get; set; } = true;
    public bool PillAutoHideFullscreen { get; set; } = true;
    public bool ClipboardCaptureEnabled { get; set; } = true;
    public bool EnableGlobalHotkeys { get; set; } = true;
    public int MaxClipboardItems { get; set; } = 50;
    public string LastSeenPatchVersion { get; set; } = "";
    public bool AutoCheckUpdates { get; set; } = true;
    public string GitHubRepoSlug { get; set; } = "AniketSpecter/DruTo-Smart-Assistant";

    // Display Studio (Universal Multi-Monitor DDC/CI, Eye-Care & Profiles)
    public bool EnableDdcBrightness { get; set; } = true;
    public bool DisplayLinkBrightness { get; set; } = false;
    public bool DisplaySyncWithGamingMode { get; set; } = true;
    public string DisplayGamingProfileName { get; set; } = "Gaming";
    public string DisplayNormalProfileName { get; set; } = "Coding";
    public bool EnableNightDimSchedule { get; set; } = false;
    public int NightDimStartHour { get; set; } = 21;
    public int DisplayNightEndHour { get; set; } = 6;
    public int NightDimBrightness { get; set; } = 45;
    public int DisplayNightWarmthKelvin { get; set; } = 4000;
    public int DayBrightness { get; set; } = 85;
    public bool EnableDisplayHotkeys { get; set; } = true;

    // Universal Laptop & Power Automation (Lenovo, HP, ASUS, Dell, Acer, MSI, Surface)
    public bool LaptopAutoSwitchOnBattery { get; set; } = true;
    public bool LaptopAuto60HzOnBattery { get; set; } = true;
    public bool LaptopAutoPowerModeOnBattery { get; set; } = true;
    public bool LaptopAutoDimOnBattery { get; set; } = true;
    public int LaptopBatteryBrightness { get; set; } = 55;
    public bool LaptopChargeLimitAlertEnabled { get; set; } = true;
    public int LaptopChargeLimitAlertPercent { get; set; } = 80;

    // USB Direct-Mode Reactive RGB (ASUS TUF K3 / G502 HERO only - never touches Motherboard)
    public RgbReactiveMode RgbReactiveMode { get; set; } = RgbReactiveMode.Off;

    // Module Visibility (Every single module can be toggled off!)
    public bool EnableHomeModule { get; set; } = true;
    public bool EnableWeatherModule { get; set; } = true;
    public bool EnableMonitorModule { get; set; } = true;
    public bool EnableAudioModule { get; set; } = true;
    public bool EnableShelfModule { get; set; } = true;
    public bool EnableClipboardModule { get; set; } = true;
    public bool EnablePowerModule { get; set; } = true;
    public bool EnableToolboxModule { get; set; } = true;
    public bool EnableGamingModule { get; set; } = true;
    public bool EnableRgbModule { get; set; } = true;
    public bool EnableDisplayModule { get; set; } = true;
    public bool EnableTaskbarModule { get; set; } = true;

    // RGB Studio & OpenRGB SDK Settings
    public string OpenRgbHost { get; set; } = "127.0.0.1";
    public int OpenRgbPort { get; set; } = 6742;
    public string OpenRgbExePath { get; set; } = "";
    public bool RgbMockMode { get; set; } = true;
    public double RgbMotherboardCooldownSec { get; set; } = 1.5;
    public bool RgbSyncWithTheme { get; set; } = true;
    public bool RgbSyncWithGamingMode { get; set; } = true;
    public string RgbGamingProfileName { get; set; } = "gaming";
    public string RgbNormalProfileName { get; set; } = "coding";
    public bool RgbThermalWarningRed { get; set; } = true;

    // Built-in Local REST API Bridge for n8n AI Agent
    public bool RgbEnableRestApi { get; set; } = true;
    public string RgbApiHost { get; set; } = "127.0.0.1";
    public int RgbApiPort { get; set; } = 8765;
    public string RgbApiKey { get; set; } = "aniket-rgb-local-key";

    // Normal Mode vs Gaming Mode Settings
    public bool AutoDetectGames { get; set; } = true;
    public bool ShowGamingHudInGameMode { get; set; } = true;
    public GamingHudLayout GamingHudLayout { get; set; } = GamingHudLayout.ProHud;
    public GamingHudCorner GamingHudCorner { get; set; } = GamingHudCorner.TopLeft;
    public double GamingHudLeft { get; set; } = 18;
    public double GamingHudTop { get; set; } = 18;
    public bool LockGamingHud { get; set; } = true; // Click-through when locked
    public double GamingHudOpacity { get; set; } = 0.86;
    public double GamingHudScale { get; set; } = 1.0;

    // Individual Gaming HUD Metrics
    public bool HudShowFps { get; set; } = true;
    public bool HudShowFrametimeGraph { get; set; } = true;
    public bool HudShowGpu { get; set; } = true;
    public bool HudShowVram { get; set; } = true;
    public bool HudShowGpuPowerFan { get; set; } = true;
    public bool HudShowCpu { get; set; } = true;
    public bool HudShowRam { get; set; } = true;
    public bool HudShowNetworkPing { get; set; } = true;
    public bool HudShowSessionTimer { get; set; } = true;

    // Gaming Mode Boosters
    public bool GamingBoostHighPerfPower { get; set; } = true;
    public bool GamingAutoMuteAmbientMusic { get; set; } = true;
    public bool GamingSilenceNotifications { get; set; } = true;
    public bool GamingAutoHideTaskbarPill { get; set; } = true;
    public bool GamingAutoTrimRam { get; set; } = true;
    public bool GamingThermalAlert { get; set; } = true;
    public double GpuThermalAlertC { get; set; } = 83.0;
    public double CpuThermalAlertC { get; set; } = 88.0;

    // Optional Center-Screen Crosshair Overlay
    public bool EnableCrosshair { get; set; } = false;
    public CrosshairStyle CrosshairStyle { get; set; } = CrosshairStyle.Cross;
    public string CrosshairColorHex { get; set; } = "#00FF88";
    public int CrosshairSize { get; set; } = 16;

    // Persisted User Data
    public string ScratchpadText { get; set; } = "Quick Notes — auto-saved locally.\n• Type ideas, links, or reminders here!";
    public List<SnippetItem> PinnedSnippets { get; set; } = new()
    {
        new SnippetItem { Title = "Email Sign-off", Content = "Best regards,\n" + Services.UserIdentityService.GetQuickFriendlyName() }
    };
    public List<PickedColorInfo> RecentColors { get; set; } = new();
    public List<string> WorldClockZones { get; set; } = new()
    {
        "India Standard Time",
        "UTC",
        "Eastern Standard Time",
        "Pacific Standard Time",
        "GMT Standard Time",
        "Tokyo Standard Time"
    };
}
