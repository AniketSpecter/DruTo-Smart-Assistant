using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class SettingsView : UserControl
{
    private readonly SettingsService _settingsService;
    private readonly SoundAndMusicService _music;
    private bool _loading = true;

    private static readonly (ThemePreset Preset, string Label, string Swatch)[] ThemeItems =
    {
        (ThemePreset.WindowsAuto, "Windows Auto", "#60CDFF"),
        (ThemePreset.Cyberpunk, "Cyberpunk", "#00F0FF"),
        (ThemePreset.AnimeSakura, "Anime Sakura", "#FF6BB5"),
        (ThemePreset.CarRacing, "Car Racing", "#FF2E3B"),
        (ThemePreset.SunsetSynthwave, "Synthwave", "#FF7A59"),
        (ThemePreset.EmeraldMatrix, "Emerald Matrix", "#10B981"),
        (ThemePreset.FluentDark, "Fluent Dark", "#60CDFF"),
        (ThemePreset.FluentLight, "Fluent Light", "#0078D4"),
        (ThemePreset.MidnightGlass, "Midnight Glass", "#38BDF8"),
        (ThemePreset.Amoled, "AMOLED Pure", "#A855F7"),
        (ThemePreset.NordFrost, "Nord Frost", "#88C0D0"),
        (ThemePreset.Dracula, "Dracula", "#BD93F9"),
        (ThemePreset.OceanAqua, "Ocean Aqua", "#06B6D4"),
        (ThemePreset.RoseGold, "Rose Gold", "#F4A29E"),
        (ThemePreset.MonoSlate, "Mono Slate", "#E2E8F0"),
        (ThemePreset.Custom, "Custom", "#4F8CFF")
    };

    private static readonly string[] AccentPresets =
    {
        "#00F0FF", "#FF6BB5", "#FF2E3B", "#FF7A59", "#38BDF8", "#6366F1", "#A855F7",
        "#10B981", "#F59E0B", "#88C0D0", "#BD93F9", "#06B6D4", "#F4A29E", "#E2E8F0"
    };

    public SettingsView(SettingsService settingsService, SoundAndMusicService music)
    {
        _settingsService = settingsService;
        _music = music;
        InitializeComponent();
        BuildThemeButtons();
        BuildAccentSwatches();
        LoadFromSettings();
    }

    private void BuildThemeButtons()
    {
        ThemeButtonsPanel.Children.Clear();
        foreach (var item in ThemeItems)
        {
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 10, Height = 10,
                Fill = new SolidColorBrush(ThemeService.ParseColor(item.Swatch, Colors.Cyan)),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var lbl = new TextBlock { Text = item.Label, FontSize = 11.5 };
            lbl.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(lbl);

            var btn = new Button
            {
                Content = sp,
                Tag = item.Preset,
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 6, 6)
            };
            var preset = item.Preset;
            btn.Click += (_, _) =>
            {
                _music.PlaySfx(UiSfxKind.Toggle);
                _settingsService.Current.Theme = preset;
                ThemeService.ApplyTheme(_settingsService.Current);
                _settingsService.Save();
                HighlightActiveTheme();
            };
            ThemeButtonsPanel.Children.Add(btn);
        }
    }

    private void HighlightActiveTheme()
    {
        foreach (var child in ThemeButtonsPanel.Children)
        {
            if (child is Button b && b.Tag is ThemePreset p)
                b.Style = (Style)FindResource(p == _settingsService.Current.Theme ? "AccentButton" : "SoftButton");
        }
    }

    private void BuildAccentSwatches()
    {
        AccentSwatchesPanel.Children.Clear();
        foreach (var hex in AccentPresets)
        {
            var btn = new Button
            {
                Width = 26, Height = 26,
                Margin = new Thickness(0, 0, 6, 0),
                Background = new SolidColorBrush(ThemeService.ParseColor(hex, Colors.Cyan)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1),
                ToolTip = hex,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            string captured = hex;
            btn.Click += (_, _) =>
            {
                _music.PlaySfx(UiSfxKind.Click);
                _settingsService.Current.UseThemeDefaultAccent = false;
                _settingsService.Current.AccentHex = captured;
                ThemeService.ApplyTheme(_settingsService.Current);
                _settingsService.Save();
                LoadFromSettings();
            };
            AccentSwatchesPanel.Children.Add(btn);
        }
    }

    public void LoadFromSettings()
    {
        _loading = true;
        try
        {
            var s = _settingsService.Current;
            HighlightActiveTheme();

            UseThemeAccentCheck.IsChecked = s.UseThemeDefaultAccent;
            CustomBgHexBox.Text = s.CustomThemeBgHex;
            CustomAccHexBox.Text = s.CustomThemeAccentHex;
            CustomAcc2HexBox.Text = s.CustomThemeAccent2Hex;
            SelectComboByTag(LogoStyleCombo, s.BrandLogoStyle.ToString());
            AcrylicBlurCheck.IsChecked = s.EnableAcrylicBlur;
            GlowEffectsCheck.IsChecked = s.EnableGlowEffects;
            AnimationsCheck.IsChecked = s.EnableAnimations;

            PillOpacitySlider.Value = s.PillOpacity;
            FlyoutOpacitySlider.Value = s.FlyoutOpacity;
            PillOpacityLabel.Text = $"{Math.Round(s.PillOpacity * 100)}%";
            FlyoutOpacityLabel.Text = $"{Math.Round(s.FlyoutOpacity * 100)}%";

            SelectComboByTag(BootModeCombo, _settingsService.DetectActiveBootMode().ToString());
            StartMinimizedCheck.IsChecked = s.StartMinimizedOnBoot;
            AutoUpdateCheck.IsChecked = s.AutoCheckUpdates;

            ShowAvatarCheck.IsChecked = s.ShowAvatar;
            SelectComboByTag(AvatarStyleCombo, s.Avatar.ToString());
            SelectComboByTag(GreetingNameModeCombo, s.GreetingName.ToString());
            CustomNameBox.Text = s.CustomDisplayName;
            GreetingBox.Text = s.CompanionGreeting;
            var id = UserIdentityService.Info;
            string accPart = !string.IsNullOrWhiteSpace(id.MicrosoftEmail) ? id.MicrosoftEmail : id.UserName;
            DetectedIdentityText.Text = $"Auto Name: \"{UserIdentityService.GetAutoName()}\"  •  Account: {accPart}  •  PC: {id.PcName}";

            EnableMusicCheck.IsChecked = s.EnableAmbientMusic;
            SelectComboByTag(MusicPresetCombo, s.MusicTrack.ToString());
            EnableUiSfxCheck.IsChecked = s.EnableUiSounds;

            ShowPillCheck.IsChecked = s.ShowTaskbarPill;
            LockPillCheck.IsChecked = s.LockPillPosition;
            PillScrollVolCheck.IsChecked = s.PillScrollVolume;
            PillAutoHideFsCheck.IsChecked = s.PillAutoHideFullscreen;
            SelectComboByTag(PillStyleCombo, s.PillStyle.ToString());
            SelectComboByTag(PillPlacementCombo, s.PillPlacementMode.ToString());
            SelectComboByTag(PillDockCombo, s.PillDock.ToString());
            SelectComboByTag(PillDensityCombo, s.PillDensity.ToString());
            PillWeatherCheck.IsChecked = s.PillShowWeather;
            PillAqiCheck.IsChecked = s.PillShowAqi;
            PillConnCheck.IsChecked = s.PillShowConnection;
            PillNetCheck.IsChecked = s.PillShowNetSpeed;
            PillTodayDataCheck.IsChecked = s.PillShowTodayData;
            PillSysCheck.IsChecked = s.PillShowCpuRam;

            SelectComboByTag(TempUnitCombo, s.TempUnit.ToString());
            SelectComboByTag(SpeedUnitCombo, s.WindSpeedUnit.ToString());
            EnableAlertsCheck.IsChecked = s.EnableWeatherAlerts;
            EnablePingCheck.IsChecked = s.EnablePingMonitor;
            EnableDdcCheck.IsChecked = s.EnableDdcBrightness;
            EnableNightDimCheck.IsChecked = s.EnableNightDimSchedule;
            RainThreshBox.Text = s.RainAlertProbabilityThreshold.ToString();
            HeatThreshBox.Text = s.HeatAlertCelsiusThreshold.ToString("0.#");
            AqiThreshBox.Text = s.AqiAlertThreshold.ToString();
            DataCapBox.Text = s.MonthlyDataCapGb.ToString("0");

            TrayTempCheck.IsChecked = s.ShowTrayTemperature;
            ClipCaptureCheck.IsChecked = s.ClipboardCaptureEnabled;
            GlobalHotkeyCheck.IsChecked = s.EnableGlobalHotkeys;

            ModHome.IsChecked = s.EnableHomeModule;
            ModWeather.IsChecked = s.EnableWeatherModule;
            ModMonitor.IsChecked = s.EnableMonitorModule;
            ModGaming.IsChecked = s.EnableGamingModule;
            ModRgb.IsChecked = s.EnableRgbModule;
            ModDisplay.IsChecked = s.EnableDisplayModule;
            ModTaskbar.IsChecked = s.EnableTaskbarModule;
            ModAudio.IsChecked = s.EnableAudioModule;
            ModShelf.IsChecked = s.EnableShelfModule;
            ModClipboard.IsChecked = s.EnableClipboardModule;
            ModPower.IsChecked = s.EnablePowerModule;
            ModToolbox.IsChecked = s.EnableToolboxModule;
        }
        finally
        {
            _loading = false;
        }
    }

    private void SaveFromUi()
    {
        if (_loading || _settingsService == null || PillOpacitySlider == null) return;
        var s = _settingsService.Current;

        s.UseThemeDefaultAccent = UseThemeAccentCheck.IsChecked == true;
        if (Enum.TryParse<LogoStyle>(GetSelectedTag(LogoStyleCombo), out var ls)) s.BrandLogoStyle = ls;
        s.EnableAcrylicBlur = AcrylicBlurCheck.IsChecked == true;
        s.EnableGlowEffects = GlowEffectsCheck.IsChecked == true;
        s.EnableAnimations = AnimationsCheck.IsChecked == true;
        s.PillOpacity = Math.Round(PillOpacitySlider.Value, 2);
        s.FlyoutOpacity = Math.Round(FlyoutOpacitySlider.Value, 2);

        s.StartMinimizedOnBoot = StartMinimizedCheck.IsChecked == true;
        s.AutoCheckUpdates = AutoUpdateCheck.IsChecked == true;

        s.ShowAvatar = ShowAvatarCheck.IsChecked == true;
        if (Enum.TryParse<AvatarStyle>(GetSelectedTag(AvatarStyleCombo), out var av)) s.Avatar = av;
        if (Enum.TryParse<GreetingNameMode>(GetSelectedTag(GreetingNameModeCombo), out var gm)) s.GreetingName = gm;
        s.CustomDisplayName = CustomNameBox.Text.Trim();
        s.CompanionGreeting = GreetingBox.Text;

        s.EnableAmbientMusic = EnableMusicCheck.IsChecked == true;
        if (Enum.TryParse<MusicTrackPreset>(GetSelectedTag(MusicPresetCombo), out var tr)) s.MusicTrack = tr;
        s.EnableUiSounds = EnableUiSfxCheck.IsChecked == true;

        s.ShowTaskbarPill = ShowPillCheck.IsChecked == true;
        s.LockPillPosition = LockPillCheck.IsChecked == true;
        s.PillScrollVolume = PillScrollVolCheck.IsChecked == true;
        s.PillAutoHideFullscreen = PillAutoHideFsCheck.IsChecked == true;
        if (Enum.TryParse<PillVisualStyle>(GetSelectedTag(PillStyleCombo), out var ps)) s.PillStyle = ps;
        if (Enum.TryParse<PillPlacement>(GetSelectedTag(PillPlacementCombo), out var pm)) s.PillPlacementMode = pm;
        if (Enum.TryParse<PillDockPreset>(GetSelectedTag(PillDockCombo), out var dock)) s.PillDock = dock;

        if (Enum.TryParse<PillDensityPreset>(GetSelectedTag(PillDensityCombo), out var density) && density != s.PillDensity)
        {
            s.PillDensity = density;
            if (density == PillDensityPreset.Minimal)
            {
                s.PillShowWeather = true; s.PillShowAqi = false; s.PillShowConnection = false; s.PillShowNetSpeed = true; s.PillShowTodayData = false; s.PillShowCpuRam = false;
            }
            else if (density == PillDensityPreset.Balanced)
            {
                s.PillShowWeather = true; s.PillShowAqi = true; s.PillShowConnection = true; s.PillShowNetSpeed = true; s.PillShowTodayData = false; s.PillShowCpuRam = true;
            }
            else
            {
                s.PillShowWeather = true; s.PillShowAqi = true; s.PillShowConnection = true; s.PillShowNetSpeed = true; s.PillShowTodayData = true; s.PillShowCpuRam = true;
            }
            LoadFromSettings();
        }
        else
        {
            s.PillShowWeather = PillWeatherCheck.IsChecked == true;
            s.PillShowAqi = PillAqiCheck.IsChecked == true;
            s.PillShowConnection = PillConnCheck.IsChecked == true;
            s.PillShowNetSpeed = PillNetCheck.IsChecked == true;
            s.PillShowTodayData = PillTodayDataCheck.IsChecked == true;
            s.PillShowCpuRam = PillSysCheck.IsChecked == true;
        }

        if (Enum.TryParse<TemperatureUnit>(GetSelectedTag(TempUnitCombo), out var tu)) s.TempUnit = tu;
        if (Enum.TryParse<SpeedUnit>(GetSelectedTag(SpeedUnitCombo), out var su)) s.WindSpeedUnit = su;
        s.EnableWeatherAlerts = EnableAlertsCheck.IsChecked == true;
        s.EnablePingMonitor = EnablePingCheck.IsChecked == true;
        s.EnableDdcBrightness = EnableDdcCheck.IsChecked == true;
        s.EnableNightDimSchedule = EnableNightDimCheck.IsChecked == true;

        if (int.TryParse(RainThreshBox.Text, out int rain)) s.RainAlertProbabilityThreshold = Math.Clamp(rain, 10, 100);
        if (double.TryParse(HeatThreshBox.Text, out double heat)) s.HeatAlertCelsiusThreshold = Math.Clamp(heat, 20, 60);
        if (int.TryParse(AqiThreshBox.Text, out int aqi)) s.AqiAlertThreshold = Math.Clamp(aqi, 50, 500);
        if (double.TryParse(DataCapBox.Text, out double cap)) s.MonthlyDataCapGb = Math.Clamp(cap, 10, 10000);

        s.ShowTrayTemperature = TrayTempCheck.IsChecked == true;
        s.ClipboardCaptureEnabled = ClipCaptureCheck.IsChecked == true;
        s.EnableGlobalHotkeys = GlobalHotkeyCheck.IsChecked == true;

        s.EnableHomeModule = ModHome.IsChecked == true;
        s.EnableWeatherModule = ModWeather.IsChecked == true;
        s.EnableMonitorModule = ModMonitor.IsChecked == true;
        s.EnableGamingModule = ModGaming.IsChecked == true;
        s.EnableRgbModule = ModRgb.IsChecked == true;
        s.EnableDisplayModule = ModDisplay.IsChecked == true;
        s.EnableTaskbarModule = ModTaskbar.IsChecked == true;
        s.EnableAudioModule = ModAudio.IsChecked == true;
        s.EnableShelfModule = ModShelf.IsChecked == true;
        s.EnableClipboardModule = ModClipboard.IsChecked == true;
        s.EnablePowerModule = ModPower.IsChecked == true;
        s.EnableToolboxModule = ModToolbox.IsChecked == true;

        ThemeService.ApplyTheme(s);
        _music.ApplySettings();
        _settingsService.Save();
    }

    private void SettingsSearch_Changed(object sender, TextChangedEventArgs e)
    {
        if (SectionsPanel == null || SettingsSearchBox == null) return;
        string q = SettingsSearchBox.Text.Trim().ToLowerInvariant();
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

        foreach (var child in SectionsPanel.Children)
        {
            if (child is Border card && card.Tag is string keywords)
                card.Visibility = string.IsNullOrEmpty(q) || keywords.Contains(q) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void ApplyBootMode_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        if (Enum.TryParse<BootStartupMode>(GetSelectedTag(BootModeCombo), out var mode))
        {
            var (ok, msg) = _settingsService.ApplyBootMode(mode);
            BootStatusText.Text = msg;
            BootStatusText.Foreground = (Brush)FindResource(ok ? "SuccessBrush" : "WarningBrush");
            LoadFromSettings();
        }
    }

    private void ExportBackup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { FileName = $"DruTo_Backup_{DateTime.Now:yyyyMMdd}.json", Filter = "JSON Backup|*.json" };
        if (dlg.ShowDialog() == true)
        {
            _settingsService.ExportFullBackup(dlg.FileName);
            BackupStatusText.Text = $"Exported full backup to {System.IO.Path.GetFileName(dlg.FileName)} ✓";
        }
    }

    private void ImportBackup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "JSON Backup|*.json|All Files|*.*" };
        if (dlg.ShowDialog() == true)
        {
            var (ok, msg) = _settingsService.ImportFullBackup(dlg.FileName);
            BackupStatusText.Text = msg;
            BackupStatusText.Foreground = (Brush)FindResource(ok ? "SuccessBrush" : "DangerBrush");
            if (ok) LoadFromSettings();
        }
    }

    private void BrowseAvatar_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Image Files|*.png;*.jpg;*.jpeg;*.webp|All Files|*.*", Title = "Select Custom Avatar Image" };
        if (dlg.ShowDialog() == true)
        {
            _settingsService.Current.CustomAvatarPath = dlg.FileName;
            _settingsService.Current.Avatar = AvatarStyle.CustomImage;
            _settingsService.Current.ShowAvatar = true;
            _settingsService.Save();
            LoadFromSettings();
        }
    }

    private void ZenMode_Click(object sender, RoutedEventArgs e)
    {
        var s = _settingsService.Current;
        s.EnableAmbientMusic = false;
        s.EnableUiSounds = false;
        s.ShowAvatar = false;
        s.EnableGlowEffects = false;
        s.EnableAnimations = false;
        s.EnableWeatherAlerts = false;
        s.EnablePingMonitor = false;
        s.ClipboardCaptureEnabled = false;
        s.RgbReactiveMode = RgbReactiveMode.Off;
        s.PillDensity = PillDensityPreset.Minimal;
        s.PillShowAqi = false;
        s.PillShowConnection = false;
        s.PillShowTodayData = false;
        s.PillShowCpuRam = false;
        ThemeService.ApplyTheme(s);
        _music.ApplySettings();
        _settingsService.Save();
        LoadFromSettings();
    }

    private void ResetAll_Click(object sender, RoutedEventArgs e)
    {
        var s = _settingsService.Current;
        s.EnableHomeModule = s.EnableWeatherModule = s.EnableMonitorModule = s.EnableGamingModule = s.EnableRgbModule = s.EnableDisplayModule = s.EnableTaskbarModule = s.EnableAudioModule =
            s.EnableShelfModule = s.EnableClipboardModule = s.EnablePowerModule = s.EnableToolboxModule = true;
        s.BrandLogoStyle = LogoStyle.Original;
        s.GreetingName = GreetingNameMode.Auto;
        s.CompanionGreeting = "Welcome back, {name}!";
        s.ShowAvatar = true;
        s.Avatar = AvatarStyle.AutoByTheme;
        s.EnableAcrylicBlur = true;
        s.EnableGlowEffects = true;
        s.EnableAnimations = true;
        s.EnableUiSounds = true;
        s.EnableWeatherAlerts = true;
        s.EnablePingMonitor = true;
        s.EnableDdcBrightness = true;
        s.ClipboardCaptureEnabled = true;
        s.ShowTaskbarPill = true;
        s.PillScrollVolume = true;
        s.PillDensity = PillDensityPreset.Balanced;
        s.PillShowWeather = s.PillShowAqi = s.PillShowConnection = s.PillShowNetSpeed = s.PillShowCpuRam = true;
        s.PillShowTodayData = false;
        ThemeService.ApplyTheme(s);
        _music.ApplySettings();
        _settingsService.Save();
        LoadFromSettings();
    }

    private void ApplyCustomTheme_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        var s = _settingsService.Current;
        string Norm(string txt, string fallback)
        {
            string t = (txt ?? "").Trim();
            if (!t.StartsWith('#')) t = "#" + t;
            return t.Length == 7 ? t.ToUpperInvariant() : fallback;
        }
        s.CustomThemeBgHex = Norm(CustomBgHexBox.Text, "#10131C");
        s.CustomThemeAccentHex = Norm(CustomAccHexBox.Text, "#4F8CFF");
        s.CustomThemeAccent2Hex = Norm(CustomAcc2HexBox.Text, "#C084FC");
        s.Theme = ThemePreset.Custom;
        s.UseThemeDefaultAccent = true;
        ThemeService.ApplyTheme(s);
        _settingsService.Save();
        LoadFromSettings();
    }

    private void AnySetting_Changed(object sender, SelectionChangedEventArgs e) => SaveFromUi();
    private void AnyCheck_Changed(object sender, RoutedEventArgs e) => SaveFromUi();
    private void Threshold_LostFocus(object sender, RoutedEventArgs e) => SaveFromUi();

    private void Opacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        if (PillOpacityLabel != null && PillOpacitySlider != null) PillOpacityLabel.Text = $"{Math.Round(PillOpacitySlider.Value * 100)}%";
        if (FlyoutOpacityLabel != null && FlyoutOpacitySlider != null) FlyoutOpacityLabel.Text = $"{Math.Round(FlyoutOpacitySlider.Value * 100)}%";
        SaveFromUi();
    }

    private static void SelectComboByTag(ComboBox cb, string tag)
    {
        foreach (ComboBoxItem item in cb.Items)
            if (item.Tag?.ToString() == tag) { cb.SelectedItem = item; return; }
    }

    private static string GetSelectedTag(ComboBox cb) => (cb.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
}
