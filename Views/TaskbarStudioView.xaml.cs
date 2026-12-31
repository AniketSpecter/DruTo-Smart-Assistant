using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class TaskbarStudioView : UserControl
{
    private static readonly string[] TintSwatches =
    {
        "#000000", "#0B0F1A", "#141824", "#1E293B", "#FFFFFF",
        "#00F0FF", "#FF2A85", "#A855F7", "#10B981", "#FF7A59", "#3B82F6", "#F4A29E"
    };

    private readonly TaskbarStyleService _taskbar;
    private readonly SettingsService _settings;
    private readonly SoundAndMusicService _sfx;
    private bool _loading = true;
    private string _selectedState = "Desktop";

    public TaskbarStudioView(TaskbarStyleService taskbar, SettingsService settings, SoundAndMusicService sfx)
    {
        _loading = true;
        _taskbar = taskbar;
        _settings = settings;
        _sfx = sfx;

        InitializeComponent();
        BuildTintSwatches();
        BuildWidgetStyleButtons();

        _taskbar.StatusChanged += () => Dispatcher.Invoke(UpdateLiveStatus);
        RefreshView();
    }

    private static readonly (PillVisualStyle Style, string Label)[] WidgetStyleItems =
    {
        (PillVisualStyle.FluentGlass, "Fluent Glass"),
        (PillVisualStyle.DynamicIsland, "Dynamic Island"),
        (PillVisualStyle.BorderlessClear, "Borderless Clear"),
        (PillVisualStyle.CyberNeon, "Cyber Neon HUD"),
        (PillVisualStyle.AccentGradient, "Accent Gradient"),
        (PillVisualStyle.FrostedLight, "Frosted Light"),
        (PillVisualStyle.MinimalChip, "Minimal Chip")
    };

    private void BuildWidgetStyleButtons()
    {
        WidgetStylesPanel.Children.Clear();
        foreach (var item in WidgetStyleItems)
        {
            var btn = new Button
            {
                Content = item.Label,
                Tag = item.Style,
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(9, 5, 9, 5),
                FontSize = 10.5,
                Margin = new Thickness(0, 0, 5, 5)
            };
            var captured = item.Style;
            btn.Click += (_, _) =>
            {
                _sfx.PlaySfx(UiSfxKind.Toggle);
                _settings.Current.PillStyle = captured;
                _settings.Save();
                HighlightActiveWidgetStyle();
            };
            WidgetStylesPanel.Children.Add(btn);
        }
    }

    private void HighlightActiveWidgetStyle()
    {
        foreach (var child in WidgetStylesPanel.Children)
        {
            if (child is Button b && b.Tag is PillVisualStyle st)
                b.Style = (Style)FindResource(st == _settings.Current.PillStyle ? "AccentButton" : "SoftButton");
        }
    }

    private void BuildTintSwatches()
    {
        TintSwatchesPanel.Children.Clear();
        foreach (var hex in TintSwatches)
        {
            var btn = new Button
            {
                Width = 24, Height = 24,
                Margin = new Thickness(0, 0, 6, 4),
                Background = new SolidColorBrush(ThemeService.ParseColor(hex, Colors.Black)),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1),
                ToolTip = hex,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            string cap = hex;
            btn.Click += (_, _) =>
            {
                _sfx.PlaySfx(UiSfxKind.Click);
                GetSelectedStateStyle().ColorHex = cap;
                _settings.Current.TaskbarAutoThemeColor = false;
                StateColorHexBox.Text = cap;
                AutoThemeColorCheck.IsChecked = false;
                _settings.Save();
                _taskbar.ApplySettingsNow();
            };
            TintSwatchesPanel.Children.Add(btn);
        }
    }

    public void RefreshView()
    {
        _loading = true;
        try
        {
            var s = _settings.Current;
            EnableTaskbarCheck.IsChecked = s.EnableTaskbarStyle;
            AutoThemeColorCheck.IsChecked = s.TaskbarAutoThemeColor;
            AllMonitorsCheck.IsChecked = s.TaskbarAllMonitors;
            OverrideToolCheck.IsChecked = s.TaskbarOverrideOtherTools;

            SelectComboByTag(PillPlacementCombo, s.PillPlacementMode.ToString());
            SelectComboByTag(PillDockCombo, s.PillDock.ToString());
            HighlightActiveWidgetStyle();

            LoadStateControls();
            UpdateLiveStatus();
        }
        finally { _loading = false; }
    }

    private void UpdateLiveStatus()
    {
        LiveStateBadge.Text = _taskbar.ActiveStateName.ToUpperInvariant();
        LiveModeBadge.Text = _taskbar.ActiveModeName;
        StatusLineText.Text = _taskbar.StatusText;

        bool hasConflict = !string.IsNullOrEmpty(_taskbar.ConflictingTool) && _settings.Current.EnableTaskbarStyle;
        ConflictBanner.Visibility = hasConflict ? Visibility.Visible : Visibility.Collapsed;
        if (hasConflict)
            ConflictBannerText.Text = TaskbarStyleService.DescribeConflictAdvice(_taskbar.ConflictingTool!);
    }

    private TaskbarStateStyle GetSelectedStateStyle() => _selectedState switch
    {
        "Maximized" => _settings.Current.TaskbarMaximized,
        "Start" => _settings.Current.TaskbarStartMenu,
        "Battery" => _settings.Current.TaskbarBatterySaver,
        _ => _settings.Current.TaskbarDesktop
    };

    private void LoadStateControls()
    {
        bool wasLoading = _loading;
        _loading = true;
        try
        {
            StateDesktopBtn.Style = (Style)FindResource(_selectedState == "Desktop" ? "AccentButton" : "SoftButton");
            StateMaxBtn.Style = (Style)FindResource(_selectedState == "Maximized" ? "AccentButton" : "SoftButton");
            StateStartBtn.Style = (Style)FindResource(_selectedState == "Start" ? "AccentButton" : "SoftButton");
            StateBatteryBtn.Style = (Style)FindResource(_selectedState == "Battery" ? "AccentButton" : "SoftButton");

            var st = GetSelectedStateStyle();
            StateEnabledCheck.Visibility = _selectedState == "Desktop" ? Visibility.Collapsed : Visibility.Visible;
            StateEnabledCheck.IsChecked = st.Enabled;
            SelectComboByTag(StateModeCombo, st.Mode.ToString());
            StateColorHexBox.Text = st.ColorHex;
            StateOpacitySlider.Value = Math.Clamp(st.Opacity, 0, 100);
            StateOpacityLabel.Text = $"{st.Opacity}%";
        }
        finally { _loading = wasLoading; }
    }

    private void StateTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string tab) return;
        _sfx.PlaySfx(UiSfxKind.Click);
        _selectedState = tab;
        LoadStateControls();
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string tag) return;
        _sfx.PlaySfx(UiSfxKind.Toggle);
        var s = _settings.Current;

        switch (tag)
        {
            case "Clear":
                s.EnableTaskbarStyle = true;
                s.TaskbarAutoThemeColor = false;
                s.TaskbarDesktop = new() { Enabled = true, Mode = TaskbarAppearance.Clear, ColorHex = "#000000", Opacity = 0 };
                s.TaskbarMaximized = new() { Enabled = false, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0B0F1A", Opacity = 72 };
                s.TaskbarStartMenu = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0B0F1A", Opacity = 85 };
                break;
            case "Acrylic":
                s.EnableTaskbarStyle = true;
                s.TaskbarAutoThemeColor = false;
                s.TaskbarDesktop = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0D111C", Opacity = 46 };
                s.TaskbarMaximized = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0D111C", Opacity = 78 };
                s.TaskbarStartMenu = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0D111C", Opacity = 88 };
                break;
            case "Blur":
                s.EnableTaskbarStyle = true;
                s.TaskbarAutoThemeColor = false;
                s.TaskbarDesktop = new() { Enabled = true, Mode = TaskbarAppearance.Blur, ColorHex = "#000000", Opacity = 25 };
                s.TaskbarMaximized = new() { Enabled = true, Mode = TaskbarAppearance.Blur, ColorHex = "#0B0F1A", Opacity = 68 };
                s.TaskbarStartMenu = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#0B0F1A", Opacity = 82 };
                break;
            case "ThemeTint":
                s.EnableTaskbarStyle = true;
                s.TaskbarAutoThemeColor = true;
                s.TaskbarDesktop = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#00F0FF", Opacity = 45 };
                s.TaskbarMaximized = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#00F0FF", Opacity = 72 };
                s.TaskbarStartMenu = new() { Enabled = true, Mode = TaskbarAppearance.Acrylic, ColorHex = "#00F0FF", Opacity = 82 };
                break;
            case "Stealth":
                s.EnableTaskbarStyle = true;
                s.TaskbarAutoThemeColor = false;
                s.TaskbarDesktop = new() { Enabled = true, Mode = TaskbarAppearance.Opaque, ColorHex = "#080A10", Opacity = 100 };
                s.TaskbarMaximized = new() { Enabled = true, Mode = TaskbarAppearance.Opaque, ColorHex = "#080A10", Opacity = 100 };
                s.TaskbarStartMenu = new() { Enabled = true, Mode = TaskbarAppearance.Opaque, ColorHex = "#080A10", Opacity = 100 };
                break;
            default:
                s.EnableTaskbarStyle = false;
                break;
        }

        _settings.Save();
        _taskbar.ApplySettingsNow();
        RefreshView();
    }

    private void RestoreDefault_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        _settings.Current.EnableTaskbarStyle = false;
        _settings.Save();
        _taskbar.RestoreNow();
        _taskbar.ApplySettingsNow();
        RefreshView();
    }

    private void MasterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        var s = _settings.Current;
        s.EnableTaskbarStyle = EnableTaskbarCheck.IsChecked == true;
        if (s.EnableTaskbarStyle && s.TaskbarDesktop.Mode == TaskbarAppearance.Normal)
        {
            s.TaskbarDesktop.Mode = TaskbarAppearance.Clear;
            s.TaskbarDesktop.Opacity = 0;
            LoadStateControls();
        }
        s.TaskbarAutoThemeColor = AutoThemeColorCheck.IsChecked == true;
        s.TaskbarAllMonitors = AllMonitorsCheck.IsChecked == true;
        s.TaskbarOverrideOtherTools = OverrideToolCheck.IsChecked == true;
        _settings.Save();
        _taskbar.ApplySettingsNow();
        UpdateLiveStatus();
    }

    private void StateControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        GetSelectedStateStyle().Enabled = StateEnabledCheck.IsChecked == true;
        _settings.Save();
        _taskbar.ApplySettingsNow();
    }

    private void StateCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _settings == null || StateModeCombo == null) return;
        string tag = (StateModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        if (Enum.TryParse<TaskbarAppearance>(tag, out var mode))
        {
            GetSelectedStateStyle().Mode = mode;
            _settings.Save();
            _taskbar.ApplySettingsNow();
        }
    }

    private void StateOpacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _settings == null || StateOpacityLabel == null) return;
        int op = (int)Math.Round(e.NewValue);
        StateOpacityLabel.Text = $"{op}%";
        GetSelectedStateStyle().Opacity = op;
        _settings.Save();
        _taskbar.ApplySettingsNow();
    }

    private void StateHex_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        string hex = StateColorHexBox.Text.Trim();
        if (!hex.StartsWith('#')) hex = "#" + hex;
        if (hex.Length == 7)
        {
            GetSelectedStateStyle().ColorHex = hex.ToUpperInvariant();
            StateColorHexBox.Text = hex.ToUpperInvariant();
            _settings.Current.TaskbarAutoThemeColor = false;
            AutoThemeColorCheck.IsChecked = false;
            _settings.Save();
            _taskbar.ApplySettingsNow();
        }
    }

    private void PillCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _settings == null) return;
        string pTag = (PillPlacementCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        if (Enum.TryParse<PillPlacement>(pTag, out var pm)) _settings.Current.PillPlacementMode = pm;
        string dTag = (PillDockCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        if (Enum.TryParse<PillDockPreset>(dTag, out var dp)) _settings.Current.PillDock = dp;
        _settings.Save();
    }

    private static void SelectComboByTag(ComboBox cb, string tag)
    {
        foreach (ComboBoxItem item in cb.Items)
            if (item.Tag?.ToString() == tag) { cb.SelectedItem = item; return; }
    }
}
