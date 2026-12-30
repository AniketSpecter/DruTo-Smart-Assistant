using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AniketTools.Controls;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class RgbStudioView : UserControl
{
    private readonly RgbService _rgb;
    private readonly RgbProfileService _profiles;
    private readonly RgbHttpBridgeService _httpBridge;
    private readonly RgbReactiveService _reactive;
    private readonly SettingsService _settings;
    private readonly SoundAndMusicService _sfx;
    private bool _loading = true;

    private static readonly string[] QuickSwatches =
    {
        "#00F0FF", "#FF2A85", "#FF6BB5", "#FF2E3B", "#10B981", "#A855F7", "#F59E0B", "#FFFFFF"
    };

    public RgbStudioView(
        RgbService rgb,
        RgbProfileService profiles,
        RgbHttpBridgeService httpBridge,
        RgbReactiveService reactive,
        SettingsService settings,
        SoundAndMusicService sfx)
    {
        _rgb = rgb;
        _profiles = profiles;
        _httpBridge = httpBridge;
        _reactive = reactive;
        _settings = settings;
        _sfx = sfx;
        InitializeComponent();

        _rgb.DevicesUpdated += () => Dispatcher.Invoke(RefreshView);
        _profiles.ProfilesChanged += () => Dispatcher.Invoke(BuildPresets);

        BuildMasterSwatches();
        BuildPresets();
        RefreshView();
    }

    private void BuildMasterSwatches()
    {
        MasterSwatchesPanel.Children.Clear();
        foreach (var hex in QuickSwatches)
        {
            var btn = new Button
            {
                Width = 22, Height = 22,
                Margin = new Thickness(0, 0, 5, 0),
                Background = new SolidColorBrush(ThemeService.ParseColor(hex, Colors.Cyan)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1),
                ToolTip = $"Sync all RGB to {hex}",
                Cursor = System.Windows.Input.Cursors.Hand
            };
            string captured = hex;
            btn.Click += (_, _) =>
            {
                MasterHexBox.Text = captured;
                ApplyResult(_rgb.SetColor(null, null, captured));
            };
            MasterSwatchesPanel.Children.Add(btn);
        }
    }

    private void BuildPresets()
    {
        PresetsPanel.Children.Clear();
        foreach (var p in _profiles.Profiles)
        {
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 9, Height = 9,
                Fill = new SolidColorBrush(ThemeService.ParseColor(p.DefaultHex, Colors.Cyan)),
                Stroke = Brushes.White,
                StrokeThickness = 0.6,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(new TextBlock { Text = FormatPresetTitle(p.Name), FontSize = 11 });

            var btn = new Button
            {
                Content = sp,
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(0, 0, 5, 5),
                ToolTip = p.Description
            };
            string name = p.Name;
            btn.Click += (_, _) =>
            {
                _sfx.PlaySfx(UiSfxKind.Toggle);
                ApplyResult(_rgb.ApplyProfile(name));
            };
            PresetsPanel.Children.Add(btn);
        }
    }

    public void RefreshView()
    {
        _loading = true;
        try
        {
            var s = _settings.Current;
            SyncThemeCheck.IsChecked = s.RgbSyncWithTheme;
            SyncGamingCheck.IsChecked = s.RgbSyncWithGamingMode;
            ThermalRedCheck.IsChecked = s.RgbThermalWarningRed;
            EnableApiCheck.IsChecked = s.RgbEnableRestApi;
            foreach (ComboBoxItem item in ReactiveModeCombo.Items)
            {
                if (item.Tag?.ToString() == s.RgbReactiveMode.ToString())
                {
                    ReactiveModeCombo.SelectedItem = item;
                    break;
                }
            }

            ApiStatusText.Text = _httpBridge.IsRunning
                ? $"REST API LIVE: {_httpBridge.BaseUrl}"
                : $"REST API OFF ({_httpBridge.BaseUrl})";
            ApiKeyDisplayText.Text = $"X-API-Key: {s.RgbApiKey}";

            MockModeBtn.Content = _rgb.IsMockMode ? "Preview Mode: ON" : "Preview Mode: Off";
            MockModeBtn.Style = (Style)FindResource(_rgb.IsMockMode ? "AccentButton" : "SoftButton");

            StatusTitleText.Text = _rgb.ConnectionStatusText;
            StatusDot.Fill = (Brush)FindResource(_rgb.IsConnected ? "SuccessBrush" : "WarningBrush");

            var devices = _rgb.GetDevices();
            DevicesHeaderText.Text = $"DETECTED RGB HARDWARE ({devices.Count})";

            if (devices.Count == 0)
            {
                StatusSubText.Text = "Click 'Start OpenRGB Server' to detect your ASRock B550 Pro4, ASUS TUF K3 & Logitech G502 HERO — or toggle 'Mock Mode' to test now!";
                RenderEmptyState();
            }
            else
            {
                StatusSubText.Text = _rgb.IsMockMode
                    ? "Simulated ASRock B550 Pro4 (+ Cooler Master ARGB), ASUS TUF K3 & Logitech G502 HERO active. Turn Mock Mode off once OpenRGB Server is running."
                    : "Live hardware synchronized via OpenRGB SDK. Per-device capabilities & motherboard cooldown guard active.";
                RenderDeviceCards(devices);
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private void RenderEmptyState()
    {
        DevicesStack.Children.Clear();
        var card = new Border
        {
            Style = (Style)FindResource("BentoCard"),
            Padding = new Thickness(16),
            Child = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = "No Live RGB Devices Connected Yet", FontSize = 13.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock
                    {
                        Text = "1. Click 'Start OpenRGB Server' above (ensure G HUB Dynamic Lighting & ASRock Polychrome are off).\n2. Then click 'Reconnect / Scan' — or enable 'Mock Mode' to preview your rig right away.",
                        FontSize = 11.5,
                        Foreground = (Brush)FindResource("TextSecondaryBrush"),
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 6, 0, 0)
                    }
                }
            }
        };
        DevicesStack.Children.Add(card);
    }

    private void RenderDeviceCards(List<RgbDeviceInfo> devices)
    {
        DevicesStack.Children.Clear();
        foreach (var dev in devices)
        {
            DevicesStack.Children.Add(BuildDeviceCard(dev));
        }
    }

    private Border BuildDeviceCard(RgbDeviceInfo dev)
    {
        var outer = new StackPanel();

        // Top Row: Dynamic Glowing Hardware Avatar + Name + Badges
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var avatarBorder = new Border
        {
            Width = 58, Height = 58,
            CornerRadius = new CornerRadius(14),
            Background = (Brush)FindResource("SurfaceBrush"),
            BorderBrush = new SolidColorBrush(ThemeService.ParseColor(dev.CurrentHex, Colors.Cyan)),
            BorderThickness = new Thickness(1.3),
            Margin = new Thickness(0, 0, 12, 0),
            Child = new DeviceAvatarIcon { Category = dev.Category, GlowHex = dev.CurrentHex, Width = 50, Height = 50 }
        };

        var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = dev.Name, FontSize = 13.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        titleRow.Children.Add(new Border
        {
            Background = (Brush)FindResource("AccentSoftBrush"),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(6, 1.5, 6, 1.5),
            Margin = new Thickness(8, 0, 0, 0),
            Child = new TextBlock { Text = dev.Type.ToUpperInvariant(), FontSize = 9, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("AccentBrush") }
        });

        infoStack.Children.Add(titleRow);
        infoStack.Children.Add(new TextBlock { Text = dev.CapabilitySummary, FontSize = 10.5, Foreground = (Brush)FindResource("TextSecondaryBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });

        var statusRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        statusRight.Children.Add(new Border
        {
            Background = (Brush)FindResource("SurfaceBrush"),
            BorderBrush = (Brush)FindResource("BorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(7, 3, 7, 3),
            Child = new TextBlock { Text = dev.CurrentHex, FontSize = 10.5, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Consolas") }
        });
        if (dev.HasCooldownGuard)
        {
            statusRight.Children.Add(new TextBlock
            {
                Text = "1.5s Safe Guard",
                FontSize = 9,
                Foreground = (Brush)FindResource("WarningBrush"),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 3, 0, 0)
            });
        }

        Grid.SetColumn(avatarBorder, 0);
        Grid.SetColumn(infoStack, 1);
        Grid.SetColumn(statusRight, 2);
        headerGrid.Children.Add(avatarBorder);
        headerGrid.Children.Add(infoStack);
        headerGrid.Children.Add(statusRight);
        outer.Children.Add(headerGrid);

        // Controls Row 1: Zone Selector + Supported Mode Selector
        var ctrlRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var zoneCombo = new ComboBox();
        zoneCombo.Items.Add(new ComboBoxItem { Content = $"All Zones ({dev.Zones.Count})", Tag = -1 });
        foreach (var z in dev.Zones)
            zoneCombo.Items.Add(new ComboBoxItem { Content = $"{z.Name} ({z.LedCount} LEDs)", Tag = z.Id });
        zoneCombo.SelectedIndex = 0;

        var modeCombo = new ComboBox();
        int activeIdx = 0;
        for (int i = 0; i < dev.Modes.Count; i++)
        {
            var m = dev.Modes[i];
            modeCombo.Items.Add(new ComboBoxItem { Content = $"Mode: {m.Name}", Tag = m });
            if (m.Name.Equals(dev.ActiveMode, StringComparison.OrdinalIgnoreCase)) activeIdx = i;
        }
        if (modeCombo.Items.Count > 0) modeCombo.SelectedIndex = activeIdx;

        int capturedDevId = dev.Id;
        modeCombo.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            if ((modeCombo.SelectedItem as ComboBoxItem)?.Tag is RgbModeInfo selectedMode)
            {
                _sfx.PlaySfx(UiSfxKind.Click);
                string? colorToSend = selectedMode.AcceptsColor ? dev.CurrentHex : null;
                ApplyResult(_rgb.SetMode(capturedDevId, selectedMode.Name, colorToSend));
            }
        };

        Grid.SetColumn(zoneCombo, 0);
        Grid.SetColumn(modeCombo, 2);
        ctrlRow.Children.Add(zoneCombo);
        ctrlRow.Children.Add(modeCombo);
        outer.Children.Add(ctrlRow);

        // Controls Row 2: Per-Device Color Swatches + Hex Input + Apply
        var activeModeInfo = dev.Modes.FirstOrDefault(m => m.Name.Equals(dev.ActiveMode, StringComparison.OrdinalIgnoreCase));
        bool acceptsColor = activeModeInfo?.AcceptsColor ?? true;

        var colorRow = new Grid();
        colorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        colorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(84) });
        colorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var swatchWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var hexBox = new TextBox
        {
            Style = (Style)FindResource("ModernTextBox"),
            Text = dev.CurrentHex,
            FontFamily = new FontFamily("Consolas"),
            Margin = new Thickness(6, 0, 6, 0),
            IsEnabled = acceptsColor
        };

        int? GetSelectedZoneId()
        {
            if ((zoneCombo.SelectedItem as ComboBoxItem)?.Tag is int zid && zid >= 0) return zid;
            return null;
        }

        foreach (var hex in QuickSwatches.Take(7))
        {
            var sb = new Button
            {
                Width = 20, Height = 20,
                Margin = new Thickness(0, 0, 4, 0),
                Background = new SolidColorBrush(ThemeService.ParseColor(hex, Colors.Cyan)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(0.8),
                IsEnabled = acceptsColor,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = hex
            };
            string cHex = hex;
            sb.Click += (_, _) =>
            {
                hexBox.Text = cHex;
                _sfx.PlaySfx(UiSfxKind.Click);
                ApplyResult(_rgb.SetColor(capturedDevId, GetSelectedZoneId(), cHex));
            };
            swatchWrap.Children.Add(sb);
        }

        var applyBtn = new Button
        {
            Content = acceptsColor ? "Apply" : "Auto Mode",
            Style = (Style)FindResource(acceptsColor ? "AccentButton" : "SoftButton"),
            Padding = new Thickness(10, 5, 10, 5),
            FontSize = 11,
            IsEnabled = acceptsColor
        };
        applyBtn.Click += (_, _) =>
        {
            _sfx.PlaySfx(UiSfxKind.Click);
            ApplyResult(_rgb.SetColor(capturedDevId, GetSelectedZoneId(), hexBox.Text.Trim()));
        };

        Grid.SetColumn(swatchWrap, 0);
        Grid.SetColumn(hexBox, 1);
        Grid.SetColumn(applyBtn, 2);
        colorRow.Children.Add(swatchWrap);
        colorRow.Children.Add(hexBox);
        colorRow.Children.Add(applyBtn);
        outer.Children.Add(colorRow);

        // Dynamic Speed Slider (only shown if device's active mode supports Speed!)
        if (activeModeInfo != null && activeModeInfo.SupportsSpeed && activeModeInfo.SpeedMax != activeModeInfo.SpeedMin)
        {
            int minSpd = Math.Min(activeModeInfo.SpeedMin, activeModeInfo.SpeedMax);
            int maxSpd = Math.Max(activeModeInfo.SpeedMin, activeModeInfo.SpeedMax);
            var spdRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            spdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
            spdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            spdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lbl = new TextBlock { Text = "Effect Speed", FontSize = 10.5, Foreground = (Brush)FindResource("TextSecondaryBrush"), VerticalAlignment = VerticalAlignment.Center };
            var slider = new Slider { Minimum = minSpd, Maximum = maxSpd, Value = Math.Clamp(activeModeInfo.Speed, minSpd, maxSpd), VerticalAlignment = VerticalAlignment.Center };
            var setSpdBtn = new Button { Content = "Set", Style = (Style)FindResource("SoftButton"), Padding = new Thickness(8, 3, 8, 3), FontSize = 10.5, Margin = new Thickness(6, 0, 0, 0) };
            string mName = activeModeInfo.Name;
            setSpdBtn.Click += (_, _) => ApplyResult(_rgb.SetMode(capturedDevId, mName, activeModeInfo.AcceptsColor ? dev.CurrentHex : null, speed: (int)Math.Round(slider.Value)));

            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(slider, 1);
            Grid.SetColumn(setSpdBtn, 2);
            spdRow.Children.Add(lbl);
            spdRow.Children.Add(slider);
            spdRow.Children.Add(setSpdBtn);
            outer.Children.Add(spdRow);
        }

        // Dynamic ARGB Zone Resize helper (for ASRock ARGB headers reporting 0 LEDs)
        var unconfiguredArgb = dev.Zones.FirstOrDefault(z => z.IsResizable && z.LedCount == 0);
        if (unconfiguredArgb != null)
        {
            var resizeRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            resizeRow.Children.Add(new TextBlock
            {
                Text = $"'{unconfiguredArgb.Name}' has 0 LEDs configured — resize to enable ARGB:",
                FontSize = 10.5,
                Foreground = (Brush)FindResource("WarningBrush"),
                VerticalAlignment = VerticalAlignment.Center
            });
            var resizeBtn = new Button
            {
                Content = "Set 24 LEDs",
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(8, 3, 8, 3),
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            int zid = unconfiguredArgb.Id;
            resizeBtn.Click += (_, _) => ApplyResult(_rgb.ResizeZone(capturedDevId, zid, 24));
            resizeRow.Children.Add(resizeBtn);
            outer.Children.Add(resizeRow);
        }

        return new Border
        {
            Style = (Style)FindResource("BentoCard"),
            Margin = new Thickness(0, 0, 0, 8),
            Child = outer
        };
    }

    private void ApplyResult(RgbOperationResult res)
    {
        FeedbackBanner.Visibility = Visibility.Visible;
        FeedbackText.Text = res.Message;
        FeedbackText.Foreground = (Brush)FindResource(res.Success ? "SuccessBrush" : (res.StatusCode == 429 ? "WarningBrush" : "DangerBrush"));
    }

    private static string FormatPresetTitle(string name) =>
        string.Join(' ', name.Split('_').Select(w => w.Length > 0 ? char.ToUpperInvariant(w[0]) + w[1..] : w));

    private async void LaunchOpenRgb_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        var (ok, msg) = _rgb.LaunchOpenRgbServerHeadless();
        FeedbackBanner.Visibility = Visibility.Visible;
        FeedbackText.Text = msg;
        FeedbackText.Foreground = (Brush)FindResource(ok ? "AccentBrush" : "WarningBrush");
        if (ok)
        {
            _settings.Current.RgbMockMode = false;
            _settings.Save();
            await Task.Delay(2500);
            _rgb.TryConnect();
            RefreshView();
        }
    }

    private async void Reconnect_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        FeedbackBanner.Visibility = Visibility.Visible;
        FeedbackText.Text = "Scanning connected RGB hardware…";
        FeedbackText.Foreground = (Brush)FindResource("AccentBrush");
        bool ok = await _rgb.EnsureServerRunningAndConnectAsync();
        RefreshView();
        FeedbackText.Text = ok ? "All connected RGB hardware synchronized." : "Could not reach RGB engine. Click 'Restart RGB Engine' or enable Preview Mode.";
        FeedbackText.Foreground = (Brush)FindResource(ok ? "SuccessBrush" : "WarningBrush");
    }

    private void ToggleMock_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        _settings.Current.RgbMockMode = !_settings.Current.RgbMockMode;
        _settings.Save();
        _rgb.TryConnect();
        RefreshView();
    }

    private void AllOff_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        ApplyResult(_rgb.TurnAllOff());
    }

    private void SyncAllHex_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        ApplyResult(_rgb.SetColor(null, null, MasterHexBox.Text.Trim()));
    }

    private void AnySyncCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var s = _settings.Current;
        s.RgbSyncWithTheme = SyncThemeCheck.IsChecked == true;
        s.RgbSyncWithGamingMode = SyncGamingCheck.IsChecked == true;
        s.RgbThermalWarningRed = ThermalRedCheck.IsChecked == true;
        s.RgbEnableRestApi = EnableApiCheck.IsChecked == true;
        _settings.Save();
        _httpBridge.ApplySettings();
        RefreshView();
    }

    private void ReactiveMode_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _reactive == null) return;
        string tag = (ReactiveModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Off";
        if (Enum.TryParse<RgbReactiveMode>(tag, out var mode))
        {
            _settings.Current.RgbReactiveMode = mode;
            _settings.Save();
            _reactive.ApplySettings();
        }
    }

    private void CopyApiKey_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_settings.Current.RgbApiKey);
            FeedbackBanner.Visibility = Visibility.Visible;
            FeedbackText.Text = "Copied X-API-Key to clipboard!";
            FeedbackText.Foreground = (Brush)FindResource("SuccessBrush");
        }
        catch { }
    }
}
