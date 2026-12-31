using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AniketTools.Controls;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class HomeView : UserControl
{
    private readonly SettingsService _settings;
    private readonly WeatherService _weather;
    private readonly SystemMonitorService _monitor;
    private readonly PowerCaffeineService _power;
    private readonly AudioService _audio;
    private readonly SoundAndMusicService _music;
    private readonly MonitorBrightnessService _brightness;
    private readonly Action<string> _navigate;
    private readonly Action _launchOcr;
    private readonly Action _launchColor;
    private readonly Action _popOutShelf;
    private readonly DispatcherTimer _clockTimer;
    private bool _loadingBrightness = true;

    public HomeView(
        SettingsService settings,
        WeatherService weather,
        SystemMonitorService monitor,
        PowerCaffeineService power,
        AudioService audio,
        SoundAndMusicService music,
        MonitorBrightnessService brightness,
        Action<string> navigate,
        Action launchOcr,
        Action launchColor,
        Action popOutShelf)
    {
        InitializeComponent();
        _settings = settings;
        _weather = weather;
        _monitor = monitor;
        _power = power;
        _audio = audio;
        _music = music;
        _brightness = brightness;
        _navigate = navigate;
        _launchOcr = launchOcr;
        _launchColor = launchColor;
        _popOutShelf = popOutShelf;

        _weather.WeatherUpdated += b => Dispatcher.Invoke(() => RenderWeather(b));
        _monitor.StatsUpdated += s => Dispatcher.Invoke(() => RenderStats(s));
        _power.StateChanged += () => Dispatcher.Invoke(UpdateQuickStates);
        _brightness.DisplaysUpdated += () => Dispatcher.Invoke(SyncHomeDisplayCard);
        _settings.SettingsChanged += _ => Dispatcher.Invoke(RefreshThemeAndCompanion);
        UserIdentityService.Detected += () => Dispatcher.Invoke(RefreshThemeAndCompanion);

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();

        UpdateClock();
        RefreshThemeAndCompanion();
        UpdateQuickStates();
        if (_weather.Latest != null) RenderWeather(_weather.Latest);
        RenderStats(_monitor.Latest);
        _ = InitDdcBrightnessAsync();
    }

    private async Task InitDdcBrightnessAsync()
    {
        if (!_settings.Current.EnableDdcBrightness)
        {
            BrightnessCard.Visibility = Visibility.Collapsed;
            return;
        }
        await Task.Run(() => _brightness.RefreshMonitors());
        Dispatcher.Invoke(SyncHomeDisplayCard);
    }

    private void SyncHomeDisplayCard()
    {
        if (!_settings.Current.EnableDdcBrightness)
        {
            BrightnessCard.Visibility = Visibility.Collapsed;
            return;
        }
        var mons = _brightness.Monitors;
        var primary = mons.FirstOrDefault(m => m.IsPrimary) ?? mons.FirstOrDefault();
        _loadingBrightness = true;
        if (primary != null)
        {
            BrightnessCard.Visibility = Visibility.Visible;
            MonitorNameSubText.Text = mons.Count > 1 ? $"{primary.DisplayTitle} (+{mons.Count - 1})" : primary.DisplayTitle;
            HomeBrightnessSlider.Value = Math.Clamp(primary.Brightness, 0, 100);
            HomeBrightnessPct.Text = $"{primary.Brightness}%";
        }
        else
        {
            BrightnessCard.Visibility = Visibility.Collapsed;
        }
        _loadingBrightness = false;
    }

    private void OpenDisplayStudio_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Click);
        _navigate("Display");
    }

    private void HomeBrightness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loadingBrightness || _brightness == null) return;
        int val = (int)Math.Round(e.NewValue);
        HomeBrightnessPct.Text = $"{val}%";
        _ = Task.Run(() => _brightness.SetAllBrightness(val));
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        LiveClockText.Text = now.ToString("HH:mm");
        LiveDateText.Text = $"{now:dddd, MMM dd} • All Systems Nominal";
        if (_settings != null)
            GreetingText.Text = UserIdentityService.BuildGreeting(_settings.Current, now);
    }

    public void RefreshThemeAndCompanion()
    {
        var s = _settings.Current;
        ThemeTagText.Text = ThemeService.GetThemeDisplayTag(s.Theme);
        GreetingText.Text = UserIdentityService.BuildGreeting(s, DateTime.Now);
        string resolvedName = UserIdentityService.ResolveName(s);
        AvatarFallbackText.Text = !string.IsNullOrWhiteSpace(resolvedName) ? resolvedName[0].ToString().ToUpperInvariant() : "D";

        var img = ThemeService.LoadAvatarImage(s);
        if (img != null && s.ShowAvatar)
        {
            AvatarRing.Visibility = Visibility.Visible;
            AvatarImageBrush.ImageSource = img;
            AvatarEllipse.Visibility = Visibility.Visible;
            AvatarFallbackText.Visibility = Visibility.Collapsed;
        }
        else if (s.ShowAvatar)
        {
            AvatarRing.Visibility = Visibility.Visible;
            AvatarEllipse.Visibility = Visibility.Collapsed;
            AvatarFallbackText.Visibility = Visibility.Visible;
        }
        else
        {
            AvatarRing.Visibility = Visibility.Collapsed;
        }

        // Glow effect toggle
        AvatarRing.Effect = s.EnableGlowEffects
            ? new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = ThemeService.ParseColor(s.UseThemeDefaultAccent ? ThemeService.GetThemeDefaultAccent(s.Theme) : s.AccentHex, Colors.Cyan),
                BlurRadius = 15,
                ShadowDepth = 0,
                Opacity = 0.5
            }
            : null;

        UpdateMusicBanner();
    }

    private void UpdateMusicBanner()
    {
        var s = _settings.Current;
        string trackLabel = s.MusicTrack switch
        {
            MusicTrackPreset.AnimeLoFi => "Anime Lo-Fi Chill",
            MusicTrackPreset.CyberpunkSynth => "Cyberpunk Synthwave",
            MusicTrackPreset.RacingTurbo => "Racing Turbo Drive",
            MusicTrackPreset.FocusRain => "Focus Rain Ambient",
            MusicTrackPreset.CustomFile => "Custom Local Track",
            _ => "Off"
        };

        bool playing = s.EnableAmbientMusic && s.MusicTrack != MusicTrackPreset.Off;
        MusicTitleText.Text = trackLabel;
        MusicSubText.Text = playing ? $"Playing • Volume {Math.Round(s.MusicVolume * 100)}%" : "Muted • Click Play for ambient audio";
        MusicPlayIcon.Text = playing ? FluentGlyphs.Pause : FluentGlyphs.Play;
        MusicPlayLabel.Text = playing ? "Mute" : "Play";
        MusicPlayBtn.Style = (Style)FindResource(playing ? "SoftButton" : "AccentButton");
    }

    private void UpdateQuickStates()
    {
        bool caff = _power.IsCaffeineActive;
        QuickCaffeineText.Text = caff ? "Caffeine: ON" : "Caffeine: Off";
        QuickCaffeineBtn.Style = (Style)FindResource(caff ? "AccentButton" : "SoftButton");
    }

    private void RenderWeather(WeatherBundle b)
    {
        var s = _settings.Current;
        HomeWeatherArt.WeatherCode = b.Current.WeatherCode;
        HomeWeatherArt.IsDay = b.Current.IsDay;
        HomeTempText.Text = WmoWeatherHelper.FormatTemp(b.Current.TemperatureC, s.TempUnit);
        HomeCondText.Text = b.Current.ConditionText;
        HomeCityText.Text = b.Location.Name;

        if (b.AirQuality.UsAqi > 0)
        {
            HomeAqiText.Text = $"AQI {b.AirQuality.UsAqi}";
            HomeAqiPill.Background = new SolidColorBrush(ThemeService.ParseColor(b.AirQuality.ColorHex, Colors.LimeGreen));
        }
        else
        {
            HomeAqiText.Text = "AQI --";
        }
    }

    private void RenderStats(SystemStatsSnapshot st)
    {
        HomeNetIcon.Text = st.ConnectionType switch
        {
            ConnectionKind.WiFi => st.WifiSignalPercent >= 75 ? FluentGlyphs.Wifi4 : st.WifiSignalPercent >= 50 ? FluentGlyphs.Wifi3 : FluentGlyphs.Wifi2,
            ConnectionKind.Ethernet => FluentGlyphs.Ethernet,
            ConnectionKind.Offline => FluentGlyphs.Offline,
            _ => FluentGlyphs.Globe
        };
        HomeNetTypeText.Text = st.ConnectionDisplayTitle;
        HomePingText.Text = st.PingMs.HasValue ? $"{st.PingMs} ms" : "-- ms";
        HomeDownText.Text = st.DownloadFormatted;
        HomeUpText.Text = st.UploadFormatted;
        HomeTodayUsageText.Text = SystemStatsSnapshot.FormatBytes(st.TodayTotalBytes);

        HomeCpuGauge.Value = st.CpuPercent;
        HomeCpuGauge.CenterValueText = $"{st.CpuPercent:0}%";
        HomeCpuGauge.SubLabel = st.CpuTempC.HasValue ? $"{st.CpuTempC:0}°C" : "CPU Load";

        HomeRamGauge.Value = st.RamPercent;
        HomeRamGauge.CenterValueText = $"{st.RamPercent:0}%";
        HomeRamGauge.SubLabel = $"{st.RamUsedGb:0.0}/{st.RamTotalGb:0}G";

        var sysDrive = st.Drives.FirstOrDefault();
        if (sysDrive != null)
        {
            HomeDiskGauge.Value = sysDrive.UsedPercent;
            HomeDiskGauge.Title = $"DISK {sysDrive.Name}";
            HomeDiskGauge.CenterValueText = $"{sysDrive.UsedPercent:0}%";
            HomeDiskGauge.SubLabel = $"{sysDrive.FreeGb:0} GB free";
        }

        string bat = st.HasBattery ? $"Battery {st.BatteryPercent}%{(st.IsCharging ? " ⚡" : "")}" : "AC Power";
        string up = $"{(int)st.SystemUptime.TotalHours}h {st.SystemUptime.Minutes}m";
        HomeHardwareFooter.Text = $"{bat} • Uptime {up}";
    }

    private void Avatar_Click(object sender, MouseButtonEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Click);
        _navigate("Settings");
    }

    private void CycleTheme_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        var values = Enum.GetValues<ThemePreset>();
        int idx = Array.IndexOf(values, _settings.Current.Theme);
        _settings.Current.Theme = values[(idx + 1) % values.Length];
        _settings.Save();
    }

    private void CycleMusic_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Click);
        var tracks = new[] { MusicTrackPreset.AnimeLoFi, MusicTrackPreset.CyberpunkSynth, MusicTrackPreset.RacingTurbo, MusicTrackPreset.FocusRain };
        int idx = Array.IndexOf(tracks, _settings.Current.MusicTrack);
        _settings.Current.MusicTrack = tracks[(idx + 1) % tracks.Length];
        _settings.Current.EnableAmbientMusic = true;
        _settings.Save();
        _music.ApplySettings();
        UpdateMusicBanner();
    }

    private void ToggleMusic_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        if (_settings.Current.MusicTrack == MusicTrackPreset.Off)
            _settings.Current.MusicTrack = MusicTrackPreset.AnimeLoFi;
        _settings.Current.EnableAmbientMusic = !_settings.Current.EnableAmbientMusic;
        _settings.Save();
        _music.ApplySettings();
        UpdateMusicBanner();
    }

    private void OpenWeather_Click(object sender, MouseButtonEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _navigate("Weather"); }
    private void OpenMonitor_Click(object sender, MouseButtonEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _navigate("Monitor"); }
    private void QuickCaffeine_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Toggle); _power.ToggleCaffeine(); }
    private void QuickOcr_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _launchOcr(); }
    private void QuickColor_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _launchColor(); }
    private void QuickShelf_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _popOutShelf(); }
    private void QuickMute_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); _audio.ToggleDefaultMute(); }

    private async void QuickTrimRam_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Chime);
        QuickRamTrimText.Text = "Trimming…";
        int count = await Task.Run(Win32Helper.TrimSystemRam);
        QuickRamTrimText.Text = $"Freed ({count})";
        await Task.Delay(2200);
        QuickRamTrimText.Text = "Trim RAM";
    }
}
