using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;
using AniketTools.Views;

namespace AniketTools.Windows;

public partial class FlyoutHubWindow : Window
{
    private readonly SettingsService _settings;
    private readonly WeatherService _weather;
    private readonly SystemMonitorService _monitor;
    private readonly GamingModeService _gaming;
    private readonly RgbService _rgb;
    private readonly RgbProfileService _rgbProfiles;
    private readonly RgbHttpBridgeService _rgbHttpBridge;
    private readonly RgbReactiveService _rgbReactive;
    private readonly FileShelfService _shelf;
    private readonly PowerCaffeineService _power;
    private readonly PomodoroService _pomodoro;
    private readonly LaptopControlService _laptop;
    private readonly AudioService _audio;
    private readonly MediaControlService _media;
    private readonly SoundAndMusicService _music;
    private readonly MonitorBrightnessService _brightness;
    private readonly TaskbarStyleService _taskbar;
    private readonly ClipboardService _clipboard;
    private readonly UtilityService _utility;
    private readonly UpdateAndPatchNotesService _updates;

    private readonly Action _popOutShelf;
    private readonly Action _launchOcr;
    private readonly Action _launchColor;

    // Lazy-loaded views for ultra-fast startup & lower baseline RAM!
    private HomeView? _homeView;
    private WeatherView? _weatherView;
    private MonitorView? _monitorView;
    private GamingView? _gamingView;
    private RgbStudioView? _rgbView;
    private DisplayStudioView? _displayView;
    private TaskbarStudioView? _taskbarView;
    private AudioView? _audioView;
    private ShelfView? _shelfView;
    private ClipboardView? _clipboardView;
    private PowerView? _powerView;
    private ToolboxView? _toolboxView;
    private PatchNotesView? _patchNotesView;
    private SettingsView? _settingsView;

    public bool IsPinned { get; private set; }
    public ToolboxView ToolboxTabView => _toolboxView ??= new ToolboxView(_utility, _settings, _clipboard, _launchOcr, _launchColor);

    public FlyoutHubWindow(
        SettingsService settings,
        WeatherService weather,
        SystemMonitorService monitor,
        GamingModeService gaming,
        RgbService rgb,
        RgbProfileService rgbProfiles,
        RgbHttpBridgeService rgbHttpBridge,
        RgbReactiveService rgbReactive,
        FileShelfService shelf,
        PowerCaffeineService power,
        PomodoroService pomodoro,
        LaptopControlService laptop,
        AudioService audio,
        MediaControlService media,
        SoundAndMusicService music,
        MonitorBrightnessService brightness,
        TaskbarStyleService taskbar,
        ClipboardService clipboard,
        UtilityService utility,
        UpdateAndPatchNotesService updates,
        Action popOutShelf,
        Action launchOcr,
        Action launchColor)
    {
        _settings = settings;
        _weather = weather;
        _monitor = monitor;
        _gaming = gaming;
        _rgb = rgb;
        _rgbProfiles = rgbProfiles;
        _rgbHttpBridge = rgbHttpBridge;
        _rgbReactive = rgbReactive;
        _shelf = shelf;
        _power = power;
        _pomodoro = pomodoro;
        _laptop = laptop;
        _audio = audio;
        _media = media;
        _music = music;
        _brightness = brightness;
        _taskbar = taskbar;
        _clipboard = clipboard;
        _utility = utility;
        _updates = updates;
        _popOutShelf = popOutShelf;
        _launchOcr = launchOcr;
        _launchColor = launchColor;

        InitializeComponent();

        // Only construct HomeView at startup — all other tabs load lazily on first click!
        _homeView = new HomeView(settings, weather, monitor, power, audio, music, brightness, SelectTab, launchOcr, launchColor, popOutShelf);
        ModuleHost.Content = _homeView;
        RefreshBrandLogo();

        Loaded += (_, _) =>
        {
            Win32Helper.HideFromAltTab(this);
            ApplyBackdrop();
            RefreshRailVisuals();
            UpdateHeaderModeButtons();
        };

        SizeChanged += (_, _) => ApplyBackdrop();
        IsVisibleChanged += (_, _) => _monitor.DetailedTelemetryActive = IsVisible;
        _gaming.ModeChanged += (_, _) => Dispatcher.Invoke(UpdateHeaderModeButtons);

        Deactivated += (_, _) =>
        {
            if (!IsPinned && IsVisible) Hide();
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Hide();
        };

        _settings.SettingsChanged += _ => Dispatcher.Invoke(() =>
        {
            ApplyModuleVisibility();
            ApplyBackdrop();
            RefreshRailVisuals();
        });

        ApplyModuleVisibility();
    }

    public void ApplyBackdrop()
    {
        var s = _settings.Current;
        Win32Helper.ApplyWindows11Corners(this, !ThemeService.IsLightTheme(s.Theme, s));
        var tint = ThemeService.GetAcrylicTintColor(s.Theme, s);
        Win32Helper.SetAcrylicBlur(this, s.EnableAcrylicBlur, tint, 155);
        if (s.EnableAcrylicBlur)
            Win32Helper.ApplyRoundedWindowRegion(this, 18);
        else
            Win32Helper.ClearWindowRegion(this);
    }

    private void RefreshBrandLogo()
    {
        var s = _settings.Current;
        if (s.BrandLogoStyle == LogoStyle.Hidden)
        {
            RailBrandLogoBorder.Visibility = Visibility.Collapsed;
            return;
        }
        RailBrandLogoBorder.Visibility = Visibility.Visible;
        RailBrandLogo.Source = ThemeService.LoadBrandLogo(96, s.BrandLogoStyle, s);
    }

    private void UpdateHeaderModeButtons()
    {
        bool isGaming = _gaming.IsGamingModeActive;
        HeaderNormalBtn.Style = (Style)FindResource(!isGaming ? "AccentButton" : "SoftButton");
        HeaderGamingBtn.Style = (Style)FindResource(isGaming ? "AccentButton" : "SoftButton");
    }

    private void HeaderNormal_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Toggle); _gaming.SetGamingMode(false); }
    private void HeaderGaming_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Chime); _gaming.SetGamingMode(true); SelectTab("Gaming"); }

    private void RefreshRailVisuals()
    {
        var s = _settings.Current;
        bool musicOn = s.EnableAmbientMusic && s.MusicTrack != MusicTrackPreset.Off;
        HeaderMusicBtn.Style = (Style)FindResource(musicOn ? "HeaderAccentIconButton" : "HeaderIconButton");
        RefreshBrandLogo();
    }

    public void ApplyModuleVisibility()
    {
        var s = _settings.Current;
        TabHome.Visibility = s.EnableHomeModule ? Visibility.Visible : Visibility.Collapsed;
        TabWeather.Visibility = s.EnableWeatherModule ? Visibility.Visible : Visibility.Collapsed;
        TabMonitor.Visibility = s.EnableMonitorModule ? Visibility.Visible : Visibility.Collapsed;
        TabGaming.Visibility = s.EnableGamingModule ? Visibility.Visible : Visibility.Collapsed;
        TabRgb.Visibility = s.EnableRgbModule ? Visibility.Visible : Visibility.Collapsed;
        TabDisplay.Visibility = s.EnableDisplayModule ? Visibility.Visible : Visibility.Collapsed;
        TabTaskbar.Visibility = s.EnableTaskbarModule ? Visibility.Visible : Visibility.Collapsed;
        TabAudio.Visibility = s.EnableAudioModule ? Visibility.Visible : Visibility.Collapsed;
        TabShelf.Visibility = s.EnableShelfModule ? Visibility.Visible : Visibility.Collapsed;
        TabClipboard.Visibility = s.EnableClipboardModule ? Visibility.Visible : Visibility.Collapsed;
        TabPower.Visibility = s.EnablePowerModule ? Visibility.Visible : Visibility.Collapsed;
        TabToolbox.Visibility = s.EnableToolboxModule ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ShowAtAnchor(double? anchorLeft = null)
    {
        var wa = SystemParameters.WorkArea;
        double targetLeft = anchorLeft.HasValue ? anchorLeft.Value : wa.Right - Width - 14;
        Left = Math.Clamp(targetLeft, wa.Left + 8, Math.Max(wa.Left + 8, wa.Right - Width - 8));
        double finalTop = Math.Max(wa.Top + 8, wa.Bottom - Height - 10);

        if (_settings.Current.EnableAnimations)
        {
            Opacity = 0;
            Top = finalTop + 14;
            Show();
            Activate();
            Focus();
            ApplyBackdrop();

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            var slideUp = new DoubleAnimation(finalTop + 14, finalTop, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            BeginAnimation(OpacityProperty, fadeIn);
            BeginAnimation(TopProperty, slideUp);
        }
        else
        {
            Opacity = 1;
            Top = finalTop;
            Show();
            Activate();
            Focus();
            ApplyBackdrop();
        }

        if (ModuleHost.Content == _audioView) _audioView?.RefreshAudio();
    }

    public void SelectTab(string tabName)
    {
        RadioButton? target = tabName switch
        {
            "Home" => TabHome,
            "Weather" => TabWeather,
            "Monitor" => TabMonitor,
            "Gaming" => TabGaming,
            "RGB" => TabRgb,
            "Display" => TabDisplay,
            "Taskbar" => TabTaskbar,
            "Audio" => TabAudio,
            "Shelf" => TabShelf,
            "Clipboard" => TabClipboard,
            "Power" => TabPower,
            "Toolbox" or "Capture" or "Utilities" => TabToolbox,
            "PatchNotes" => TabPatchNotes,
            "Settings" => TabSettings,
            _ => TabHome
        };

        if (target != null)
        {
            target.IsChecked = true;
            SwitchToTag(target.Tag?.ToString() ?? "Home");
        }
    }

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is string tag)
        {
            if (_music != null && IsVisible) _music.PlaySfx(UiSfxKind.Click);
            SwitchToTag(tag);
        }
    }

    private void SwitchToTag(string tag)
    {
        if (ModuleHost == null || _homeView == null) return;

        (UserControl view, string title, string subtitle) = tag switch
        {
            "Home" => ((UserControl)_homeView, "Home Dashboard", "Weather, Internet, Monitor Brightness, Telemetry & Quick Controls"),
            "Weather" => (_weatherView ??= new WeatherView(_weather, _settings), "Weather & Air Quality Pro", "Open-Meteo Live Forecast, AQI Pollutants & Smart Alerts"),
            "Monitor" => (_monitorView ??= new MonitorView(_monitor, _settings), "Network, Internet Usage & PC Telemetry", "Wi-Fi/Ethernet, Session/Today/Month Usage, CPU/RAM/Disk & Processes"),
            "Gaming" => (_gamingView ??= new GamingView(_gaming, _settings, _music), "Gaming Mode & Telemetry HUD", "Normal / Gaming Switch, RTX GPU, CPU Temp, Live FPS, Crosshair & Boosters"),
            "RGB" => (_rgbView ??= new RgbStudioView(_rgb, _rgbProfiles, _rgbHttpBridge, _rgbReactive, _settings, _music), "RGB Studio & Hardware Sync", "Dynamic Hardware Avatars, USB Reactive Modes, Safety Guard & n8n API"),
            "Display" => (_displayView ??= new DisplayStudioView(_brightness, _settings, _music), "Universal Display Studio", "LG UltraGear, Sony, Creo & Multi-Monitor DDC/CI, Eye-Care, Hz & VCP Lab"),
            "Taskbar" => (_taskbarView ??= new TaskbarStudioView(_taskbar, _settings, _music), "Taskbar Studio & Widget Styles", "Translucent Taskbar (Clear/Blur/Acrylic/Opaque), Per-State Styles & 7 Widget Themes"),
            "Audio" => (_audioView ??= new AudioView(_audio, _media, _music, _settings), "Audio Mixer & Ambient Soundtrack", "Windows Now Playing, Built-in Music, Output Switcher & Per-App Volume"),
            "Shelf" => (_shelfView ??= new ShelfView(_shelf, _popOutShelf), "File Drop Shelf", "Temporary Drag-and-Drop Parking Lot + 1-Click Zip"),
            "Clipboard" => (_clipboardView ??= new ClipboardView(_clipboard, _settings), "Clipboard & Snippets", "Searchable History, Plain-Text Strip & Pinned Templates"),
            "Power" => (_powerView ??= new PowerView(_power, _pomodoro, _laptop, _settings, _music), "Power, Laptop & Focus Center", "Battery Health, Lenovo/HP/ASUS Auto-Pilot, Power Slider, Caffeine & Timer"),
            "Toolbox" => (ToolboxTabView, "All-in-One Toolbox", "Screen OCR, Color Picker, Scratchpad, Converters, Image Tool & QR"),
            "PatchNotes" => (_patchNotesView ??= new PatchNotesView(_updates, _settings), "What's New & Updates", "DruTo Smart Assistant Release History & GitHub Auto-Update Check"),
            "Settings" => (_settingsView ??= new SettingsView(_settings, _music), "Customize DruTo Smart Assistant", "10 Themes, Windows Boot, Avatars, Music, Pill, Hotkeys & Backup"),
            _ => (_homeView, "Home Dashboard", "DruTo Smart Assistant v3.0")
        };

        HeaderTitleText.Text = title;
        HeaderSubtitleText.Text = subtitle;
        ModuleHost.Content = view;

        if (tag == "Audio") _audioView?.RefreshAudio();
        if (tag == "Gaming") _gamingView?.LoadSettingsToUi();
        if (tag == "RGB") _rgbView?.RefreshView();
        if (tag == "Display") _displayView?.RefreshView();
        if (tag == "Taskbar") _taskbarView?.RefreshView();
        if (tag == "Settings") _settingsView?.LoadFromSettings();
    }

    private void BrandLogo_Click(object sender, MouseButtonEventArgs e) => SelectTab("Home");
    private void Header_MouseDown(object sender, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); }

    private void QuickMusic_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        if (_settings.Current.MusicTrack == MusicTrackPreset.Off)
            _settings.Current.MusicTrack = MusicTrackPreset.AnimeLoFi;
        _settings.Current.EnableAmbientMusic = !_settings.Current.EnableAmbientMusic;
        _settings.Save();
        _music.ApplySettings();
        RefreshRailVisuals();
    }

    private void TogglePin_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        IsPinned = !IsPinned;
        PinBtn.Style = (Style)FindResource(IsPinned ? "HeaderAccentIconButton" : "HeaderIconButton");
    }

    private void QuickOcr_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _launchOcr(); }
    private void QuickColor_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _launchColor(); }
    private void Close_Click(object sender, RoutedEventArgs e) => Hide();
}
