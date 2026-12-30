using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AniketTools.Controls;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class DisplayStudioView : UserControl
{
    private readonly MonitorBrightnessService _display;
    private readonly SettingsService _settings;
    private readonly SoundAndMusicService _sfx;

    private bool _loading = true;
    private int _selectedIndex = 0;
    private string _activeSubTab = "Hardware";

    public DisplayStudioView(MonitorBrightnessService display, SettingsService settings, SoundAndMusicService sfx)
    {
        _loading = true;
        _display = display;
        _settings = settings;
        _sfx = sfx;

        InitializeComponent();

        NewProfileNameBox.TextChanged += (_, _) =>
            NewProfileHint.Visibility = string.IsNullOrEmpty(NewProfileNameBox.Text) ? Visibility.Visible : Visibility.Collapsed;

        _display.DisplaysUpdated += () => Dispatcher.Invoke(() => RenderMonitorStripAndHeaderOnly());
        _display.ProfilesChanged += () => Dispatcher.Invoke(RenderProfiles);

        RefreshView();
    }

    public async void RefreshView()
    {
        _loading = true;
        try
        {
            LoadAutomationSettings();
            RenderProfiles();

            if (_display.Monitors.Count == 0)
            {
                DisplaySummaryText.Text = "Probing connected monitors (EDID + MCCS + VCP)…";
                await Task.Run(() => _display.RefreshMonitors());
            }

            if (_selectedIndex >= _display.Monitors.Count) _selectedIndex = 0;
            RenderMonitorCards();
            RenderSelectedMonitor();
        }
        finally
        {
            _loading = false;
        }
    }

    private void LoadAutomationSettings()
    {
        var s = _settings.Current;
        SyncAllBtn.Content = s.DisplayLinkBrightness ? "Link Sync: ON" : "Link Sync: Off";
        SyncAllBtn.Style = (Style)FindResource(s.DisplayLinkBrightness ? "AccentButton" : "SoftButton");
        SyncWithGamingCheck.IsChecked = s.DisplaySyncWithGamingMode;
        DisplayHotkeysCheck.IsChecked = s.EnableDisplayHotkeys;
        NightScheduleCheck.IsChecked = s.EnableNightDimSchedule;
        NightStartBox.Text = s.NightDimStartHour.ToString();
        NightEndBox.Text = s.DisplayNightEndHour.ToString();
        NightBrightBox.Text = s.NightDimBrightness.ToString();
        NightWarmthBox.Text = s.DisplayNightWarmthKelvin.ToString();
    }

    private void RenderMonitorStripAndHeaderOnly()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            RenderMonitorCards();
            var mon = GetSelectedMonitor();
            if (mon != null)
            {
                SelectedAvatar.BrightnessPercent = mon.Brightness;
                SelectedSpecsText.Text = mon.SpecsSummary;
            }
            ActiveProfileLabel.Text = $"Active: {_display.ActiveProfileName}";
        }
        finally { _loading = false; }
    }

    private DisplayMonitorInfo? GetSelectedMonitor() =>
        _display.Monitors.FirstOrDefault(m => m.Index == _selectedIndex) ?? _display.Monitors.FirstOrDefault();

    private void RenderMonitorCards()
    {
        MonitorCardsPanel.Children.Clear();
        var mons = _display.Monitors;
        if (mons.Count == 0)
        {
            DisplaySummaryText.Text = "No active monitors found. Click Rescan.";
            SelectedMonitorCard.Visibility = Visibility.Collapsed;
            return;
        }

        SelectedMonitorCard.Visibility = Visibility.Visible;
        DisplaySummaryText.Text = $"{mons.Count} display(s) active • Auto-detected brands, EDID & hardware controls";

        foreach (var mon in mons)
        {
            bool selected = mon.Index == _selectedIndex;
            var card = new Border
            {
                Width = mons.Count == 1 ? 300 : 258,
                Margin = new Thickness(0, 0, 8, 6),
                Padding = new Thickness(10, 8, 10, 8),
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceBrush"),
                BorderBrush = selected
                    ? new SolidColorBrush(ThemeService.ParseColor(mon.BrandAccentHex, Colors.Cyan))
                    : (Brush)FindResource("BorderBrush"),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var avatar = new MonitorAvatarIcon
            {
                Width = 44, Height = 36,
                Brand = mon.Brand,
                GlowHex = mon.BrandAccentHex,
                BrightnessPercent = mon.Brightness,
                IsInternalLaptop = mon.IsInternalLaptop,
                Margin = new Thickness(0, 0, 9, 0)
            };
            Grid.SetColumn(avatar, 0);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = mon.DisplayTitle,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            info.Children.Add(new TextBlock
            {
                Text = $"{mon.BrandBadgeText} • {mon.RefreshRateHz}Hz",
                FontSize = 9.5,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetColumn(info, 1);

            var brightTag = new TextBlock
            {
                Text = $"{mon.Brightness}%",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                FontFamily = new FontFamily("Consolas"),
                Foreground = (Brush)FindResource("AccentBrush"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            Grid.SetColumn(brightTag, 2);

            grid.Children.Add(avatar);
            grid.Children.Add(info);
            grid.Children.Add(brightTag);
            card.Child = grid;

            int capIdx = mon.Index;
            card.MouseLeftButtonUp += (_, _) =>
            {
                _sfx.PlaySfx(UiSfxKind.Click);
                _selectedIndex = capIdx;
                _loading = true;
                try
                {
                    RenderMonitorCards();
                    RenderSelectedMonitor();
                }
                finally { _loading = false; }
            };
            MonitorCardsPanel.Children.Add(card);
        }
    }

    private void RenderProfiles()
    {
        ProfileButtonsPanel.Children.Clear();
        ActiveProfileLabel.Text = $"Active: {_display.ActiveProfileName}";

        foreach (var prof in _display.Config.Profiles)
        {
            bool active = prof.Name.Equals(_display.ActiveProfileName, StringComparison.OrdinalIgnoreCase);
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var lbl = new TextBlock { Text = prof.Name, FontSize = 11 };
            lbl.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
            sp.Children.Add(lbl);

            var btn = new Button
            {
                Content = sp,
                Style = (Style)FindResource(active ? "AccentButton" : "SoftButton"),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 0, 6, 6),
                ToolTip = $"{prof.Description} (Right-click custom profile to delete)"
            };
            string pName = prof.Name;
            bool isBuiltIn = prof.IsBuiltIn;
            btn.Click += async (_, _) =>
            {
                _sfx.PlaySfx(UiSfxKind.Toggle);
                var (_, msg) = await Task.Run(() => _display.ApplyProfile(pName));
                ShowStatus(msg);
                RefreshView();
            };
            if (!isBuiltIn)
            {
                btn.MouseRightButtonUp += (_, _) =>
                {
                    if (_display.DeleteCustomProfile(pName))
                        ShowStatus($"Deleted custom profile '{pName}'.");
                };
            }
            ProfileButtonsPanel.Children.Add(btn);
        }
    }

    private void RenderSelectedMonitor()
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;

        SelectedAvatar.Brand = mon.Brand;
        SelectedAvatar.GlowHex = mon.BrandAccentHex;
        SelectedAvatar.BrightnessPercent = mon.Brightness;
        SelectedAvatar.IsInternalLaptop = mon.IsInternalLaptop;

        BrandBadgeText.Text = mon.BrandBadgeText;
        BrandBadgeBorder.BorderBrush = new SolidColorBrush(ThemeService.ParseColor(mon.BrandAccentHex, Colors.Cyan));
        PrimaryTagText.Visibility = mon.IsPrimary ? Visibility.Visible : Visibility.Collapsed;
        SelectedModelText.Text = mon.DisplayTitle;

        string yr = mon.ManufactureYear > 2000 ? $" • {mon.ManufactureYear}" : "";
        SelectedSpecsText.Text = $"{mon.SpecsSummary}{yr} • {mon.Features.Count} controls";

        StandbyBtn.Visibility = mon.Features.Any(f => f.Code == 0xD6) ? Visibility.Visible : Visibility.Collapsed;

        // Refresh Rates Combo
        RefreshRateCombo.Items.Clear();
        foreach (int hz in mon.AvailableRefreshRates)
            RefreshRateCombo.Items.Add(new ComboBoxItem { Content = $"{hz} Hz", Tag = hz });
        SelectComboByIntTag(RefreshRateCombo, mon.RefreshRateHz);

        // Input Source Combo (VCP 0x60)
        var inputFeat = mon.Features.FirstOrDefault(f => f.Code == 0x60 && !f.IsHiddenByUser);
        if (inputFeat != null && inputFeat.Options.Count > 0)
        {
            InputSourcePanel.Visibility = Visibility.Visible;
            InputSourceCombo.Items.Clear();
            foreach (var opt in inputFeat.Options)
                InputSourceCombo.Items.Add(new ComboBoxItem { Content = opt.Label, Tag = opt.Value });
            SelectComboByIntTag(InputSourceCombo, inputFeat.CurrentValue);
        }
        else
        {
            InputSourcePanel.Visibility = Visibility.Collapsed;
        }

        // Render Dynamic Feature Panels
        RenderDynamicCategoryPanel(HardwareControlsHost, mon, new[] { "Luminance", "Audio", "Power" },
            "No DDC/CI hardware controls exposed on this panel — use Software Eye-Care tab or enable DDC/CI in your monitor OSD menu.");

        BrandGamingTitle.Text = $"{mon.BrandBadgeText} — GAMING & PRO OSD FEATURES";
        RenderDynamicCategoryPanel(GamingControlsHost, mon, new[] { "Gaming", "Custom" },
            $"No dedicated gaming/vendor VCP codes auto-detected on {mon.DisplayTitle}. Open the 'Customize' tab to run the VCP Hardware Bus Scanner and add any hidden monitor feature!");

        RenderDynamicCategoryPanel(ColorControlsHost, mon, new[] { "Color" },
            "Monitor did not expose hardware RGB gain/color presets — Universal Software Eye-Care above works on every monitor.");

        // Software Eye-Care values
        WarmthSlider.Value = mon.SoftwareWarmthKelvin;
        WarmthValLabel.Text = mon.SoftwareWarmthKelvin >= 6500 ? "6500K (Neutral)" : $"{mon.SoftwareWarmthKelvin}K (Warm)";
        SoftDimSlider.Value = mon.SoftwareDimPercent;
        SoftDimValLabel.Text = $"{mon.SoftwareDimPercent}%";
        GammaSlider.Value = mon.SoftwareGamma;
        GammaValLabel.Text = $"{mon.SoftwareGamma:0.00}";

        // Customize Panel
        NicknameBox.Text = string.IsNullOrWhiteSpace(mon.CustomNickname) ? mon.ModelName : mon.CustomNickname;
        OffsetSlider.Value = mon.LinkedBrightnessOffset;
        OffsetValLabel.Text = mon.LinkedBrightnessOffset >= 0 ? $"+{mon.LinkedBrightnessOffset}%" : $"{mon.LinkedBrightnessOffset}%";
        RenderFeatureVisibilityList(mon);
    }

    private void RenderDynamicCategoryPanel(StackPanel host, DisplayMonitorInfo mon, string[] categories, string emptyMessage)
    {
        host.Children.Clear();
        var visibleFeats = mon.Features
            .Where(f => !f.IsHiddenByUser && categories.Contains(f.Category) && f.Code != 0x60)
            .ToList();

        // Add WMI Laptop Brightness Slider automatically if laptop internal panel without DDC 0x10
        if (categories.Contains("Luminance") && !mon.SupportsDdc && mon.SupportsWmiBrightness)
        {
            visibleFeats.Insert(0, new DisplayVcpFeature
            {
                Code = 0x10, Name = "Laptop Panel Backlight (WMI)", Category = "Luminance",
                Description = "Native Windows WMI internal laptop brightness.",
                Kind = VcpControlKind.ContinuousSlider, CurrentValue = mon.Brightness, MinValue = 0, MaxValue = 100
            });
        }

        if (visibleFeats.Count == 0)
        {
            host.Children.Add(new TextBlock
            {
                Text = emptyMessage,
                FontSize = 11,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        foreach (var feat in visibleFeats)
        {
            var rowContainer = new Border
            {
                Background = (Brush)FindResource("SurfaceBrush"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 7)
            };

            var sp = new StackPanel();
            var header = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            var leftTitle = new StackPanel { Orientation = Orientation.Horizontal };
            leftTitle.Children.Add(new TextBlock { Text = feat.Name, FontSize = 11.5, FontWeight = FontWeights.SemiBold });
            if (feat.IsVendorSpecific || feat.IsCustomUserAdded)
            {
                leftTitle.Children.Add(new Border
                {
                    Background = (Brush)FindResource("AccentSoftBrush"),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(6, 0, 0, 0),
                    Child = new TextBlock
                    {
                        Text = feat.IsCustomUserAdded ? $"CUSTOM {feat.CodeHex}" : $"PRO {feat.CodeHex}",
                        FontSize = 8.5, FontWeight = FontWeights.Bold,
                        Foreground = (Brush)FindResource("AccentBrush")
                    }
                });
            }
            header.Children.Add(leftTitle);

            var valLabel = new TextBlock
            {
                Text = feat.Kind == VcpControlKind.ContinuousSlider ? $"{feat.CurrentValue} / {feat.MaxValue}" : feat.CodeHex,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                FontFamily = new FontFamily("Consolas"),
                Foreground = (Brush)FindResource("AccentBrush"),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            header.Children.Add(valLabel);
            sp.Children.Add(header);

            byte capCode = feat.Code;
            int capMonIdx = mon.Index;

            if (feat.Kind == VcpControlKind.ContinuousSlider)
            {
                var slider = new Slider
                {
                    Minimum = feat.MinValue,
                    Maximum = Math.Max(feat.MinValue + 1, feat.MaxValue),
                    Value = Math.Clamp(feat.CurrentValue, feat.MinValue, Math.Max(feat.MinValue + 1, feat.MaxValue)),
                    IsSnapToTickEnabled = true,
                    TickFrequency = 1
                };
                slider.ValueChanged += (_, e) =>
                {
                    if (_loading) return;
                    int v = (int)Math.Round(e.NewValue);
                    valLabel.Text = $"{v} / {feat.MaxValue}";
                    _ = Task.Run(() => _display.SetVcpFeature(capMonIdx, capCode, v));
                };
                sp.Children.Add(slider);
            }
            else if (feat.Kind == VcpControlKind.DiscreteSelect)
            {
                var cb = new ComboBox();
                foreach (var opt in feat.Options)
                    cb.Items.Add(new ComboBoxItem { Content = opt.Label, Tag = opt.Value });
                SelectComboByIntTag(cb, feat.CurrentValue);

                cb.SelectionChanged += (_, _) =>
                {
                    if (_loading) return;
                    if (cb.SelectedItem is ComboBoxItem ci && ci.Tag is int targetVal)
                    {
                        _sfx.PlaySfx(UiSfxKind.Toggle);
                        _ = Task.Run(() =>
                        {
                            bool ok = _display.SetVcpFeature(capMonIdx, capCode, targetVal);
                            Dispatcher.Invoke(() => ShowStatus(ok ? $"{feat.Name} → {ci.Content}" : $"Monitor rejected {feat.Name} change."));
                        });
                    }
                };
                sp.Children.Add(cb);
            }
            else // ActionButton
            {
                var btn = new Button
                {
                    Content = $"Execute {feat.Name}",
                    Style = (Style)FindResource("SoftButton"),
                    Padding = new Thickness(10, 5, 10, 5),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                btn.Click += (_, _) =>
                {
                    _sfx.PlaySfx(UiSfxKind.Chime);
                    _ = Task.Run(() =>
                    {
                        bool ok = _display.SetVcpFeature(capMonIdx, capCode, 1);
                        Dispatcher.Invoke(() => ShowStatus(ok ? $"Sent {feat.Name} ({feat.CodeHex})." : $"Could not execute {feat.Name}."));
                    });
                };
                sp.Children.Add(btn);
            }

            if (feat.IsCustomUserAdded)
            {
                var delBtn = new Button
                {
                    Content = "Remove Custom Control",
                    Style = (Style)FindResource("SoftButton"),
                    Padding = new Thickness(7, 2, 7, 2),
                    FontSize = 9.5,
                    Margin = new Thickness(0, 5, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                string capKey = mon.MonitorKey;
                delBtn.Click += (_, _) =>
                {
                    _display.RemoveCustomVcpControl(capKey, capCode);
                    RenderSelectedMonitor();
                };
                sp.Children.Add(delBtn);
            }

            rowContainer.Child = sp;
            host.Children.Add(rowContainer);
        }
    }

    private void RenderFeatureVisibilityList(DisplayMonitorInfo mon)
    {
        FeatureVisibilityPanel.Children.Clear();
        foreach (var feat in mon.Features)
        {
            var chk = new CheckBox
            {
                Content = $"{feat.Name} ({feat.CodeHex} • {feat.Category})",
                IsChecked = !feat.IsHiddenByUser,
                FontSize = 11.5
            };
            string key = mon.MonitorKey;
            byte code = feat.Code;
            chk.Click += (_, _) =>
            {
                _display.SetFeatureVisibility(key, code, chk.IsChecked == true);
                RenderSelectedMonitor();
            };
            FeatureVisibilityPanel.Children.Add(chk);
        }
    }

    private void SubTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string tab) return;
        _sfx.PlaySfx(UiSfxKind.Click);
        _activeSubTab = tab;

        PanelHardware.Visibility = tab == "Hardware" ? Visibility.Visible : Visibility.Collapsed;
        PanelGaming.Visibility = tab == "Gaming" ? Visibility.Visible : Visibility.Collapsed;
        PanelColor.Visibility = tab == "Color" ? Visibility.Visible : Visibility.Collapsed;
        PanelCustom.Visibility = tab == "Custom" ? Visibility.Visible : Visibility.Collapsed;

        SubTabHardwareBtn.Style = (Style)FindResource(tab == "Hardware" ? "AccentButton" : "SoftButton");
        SubTabGamingBtn.Style = (Style)FindResource(tab == "Gaming" ? "AccentButton" : "SoftButton");
        SubTabColorBtn.Style = (Style)FindResource(tab == "Color" ? "AccentButton" : "SoftButton");
        SubTabCustomBtn.Style = (Style)FindResource(tab == "Custom" ? "AccentButton" : "SoftButton");
    }

    private async void RescanDisplays_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Click);
        DisplaySummaryText.Text = "Rescanning monitors, EDID & DDC/CI capabilities…";
        await Task.Run(() => _display.RefreshMonitors());
        RefreshView();
        ShowStatus($"Detected {_display.Monitors.Count} active monitor(s).");
    }

    private void ToggleLinkSync_Click(object sender, RoutedEventArgs e)
    {
        _sfx.PlaySfx(UiSfxKind.Toggle);
        _settings.Current.DisplayLinkBrightness = !_settings.Current.DisplayLinkBrightness;
        _settings.Save();
        LoadAutomationSettings();
    }

    private void SaveCustomProfile_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        string name = NewProfileNameBox.Text.Trim();
        if (mon == null || string.IsNullOrWhiteSpace(name))
        {
            ShowStatus("Enter a profile name first (e.g., Valorant, Video Editing).");
            return;
        }
        _sfx.PlaySfx(UiSfxKind.Chime);
        _display.SaveCustomProfile(name, $"Saved from {mon.DisplayTitle}", mon);
        NewProfileNameBox.Text = "";
        ShowStatus($"Saved custom display profile '{name}'.");
    }

    private void RefreshRate_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var mon = GetSelectedMonitor();
        if (mon == null || RefreshRateCombo.SelectedItem is not ComboBoxItem ci || ci.Tag is not int hz || hz == mon.RefreshRateHz) return;

        _sfx.PlaySfx(UiSfxKind.Toggle);
        var (ok, msg) = _display.SetRefreshRate(mon.Index, hz);
        ShowStatus(msg);
        if (!ok) RenderSelectedMonitor();
    }

    private void InputSource_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var mon = GetSelectedMonitor();
        if (mon == null || InputSourceCombo.SelectedItem is not ComboBoxItem ci || ci.Tag is not int val) return;

        _sfx.PlaySfx(UiSfxKind.Toggle);
        _ = Task.Run(() =>
        {
            bool ok = _display.SetVcpFeature(mon.Index, 0x60, val);
            Dispatcher.Invoke(() => ShowStatus(ok ? $"Switched {mon.DisplayTitle} input → {ci.Content}" : "Monitor rejected input source switch."));
        });
    }

    private void StandbyMonitor_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;
        _sfx.PlaySfx(UiSfxKind.Toggle);
        _ = Task.Run(() => _display.SetVcpFeature(mon.Index, 0xD6, 0x04));
        ShowStatus($"Sent DPMS Standby to {mon.DisplayTitle}.");
    }

    private void EyeCareSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || WarmthSlider == null || SoftDimSlider == null || GammaSlider == null) return;
        var mon = GetSelectedMonitor();
        if (mon == null) return;

        int k = (int)Math.Round(WarmthSlider.Value);
        int dim = (int)Math.Round(SoftDimSlider.Value);
        double gam = Math.Round(GammaSlider.Value, 2);

        WarmthValLabel.Text = k >= 6500 ? "6500K (Neutral)" : $"{k}K (Warm)";
        SoftDimValLabel.Text = $"{dim}%";
        GammaValLabel.Text = $"{gam:0.00}";

        _display.ApplySoftwareEyeCare(mon.Index, k, dim, gam, save: true);
    }

    private void ResetEyeCare_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;
        _sfx.PlaySfx(UiSfxKind.Click);
        _display.ResetSoftwareEyeCare(mon.Index);
        RenderSelectedMonitor();
        ShowStatus($"Restored neutral color & gamma on {mon.DisplayTitle}.");
    }

    private void SaveNickname_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;
        _sfx.PlaySfx(UiSfxKind.Chime);
        _display.UpdateMonitorNicknameAndOffset(mon.MonitorKey, NicknameBox.Text, (int)Math.Round(OffsetSlider.Value));
        RenderMonitorCards();
        RenderSelectedMonitor();
        ShowStatus($"Saved monitor name '{mon.DisplayTitle}'.");
    }

    private void OffsetSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || OffsetValLabel == null) return;
        var mon = GetSelectedMonitor();
        if (mon == null) return;
        int off = (int)Math.Round(e.NewValue);
        OffsetValLabel.Text = off >= 0 ? $"+{off}%" : $"{off}%";
        _display.UpdateMonitorNicknameAndOffset(mon.MonitorKey, mon.CustomNickname, off);
    }

    private void AddCustomVcp_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;

        string hexStr = CustomVcpHexBox.Text.Trim().Replace("0x", "", StringComparison.OrdinalIgnoreCase);
        if (!byte.TryParse(hexStr, NumberStyles.HexNumber, null, out byte code))
        {
            ShowStatus("Enter a valid 2-digit hex VCP code (e.g., 0xF6 or E0).");
            return;
        }
        string name = string.IsNullOrWhiteSpace(CustomVcpNameBox.Text) ? $"Custom VCP 0x{code:X2}" : CustomVcpNameBox.Text.Trim();
        int maxVal = int.TryParse(CustomVcpMaxBox.Text, out int mv) && mv > 0 ? mv : 100;
        var kindTag = (CustomVcpKindCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "ContinuousSlider";
        Enum.TryParse<VcpControlKind>(kindTag, out var kind);

        var opts = new List<VcpDiscreteOption>();
        if (kind == VcpControlKind.DiscreteSelect && !string.IsNullOrWhiteSpace(CustomVcpOptsBox.Text))
        {
            foreach (var token in CustomVcpOptsBox.Text.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = token.Split('=', 2);
                if (kv.Length == 2 && int.TryParse(kv[0].Trim(), out int v))
                    opts.Add(new VcpDiscreteOption(v, kv[1].Trim()));
            }
        }
        if (kind == VcpControlKind.DiscreteSelect && opts.Count == 0)
            opts = new() { new(0, "Off (0)"), new(1, "Level 1"), new(2, "Level 2"), new(3, "Level 3") };

        _sfx.PlaySfx(UiSfxKind.Chime);
        _display.AddOrUpdateCustomVcpControl(mon.MonitorKey, new CustomVcpDefinition
        {
            Code = code, Name = name, Category = "Custom", Kind = kind, MinValue = 0, MaxValue = maxVal, Options = opts
        });
        RenderSelectedMonitor();
        ShowStatus($"Added custom control '{name}' (0x{code:X2}) to {mon.DisplayTitle} — open 'Gaming / Pro' tab to control it!");
    }

    private async void ScanVcpBus_Click(object sender, RoutedEventArgs e)
    {
        var mon = GetSelectedMonitor();
        if (mon == null) return;

        _sfx.PlaySfx(UiSfxKind.Click);
        ScanVcpBtn.IsEnabled = false;
        VcpScanStatusText.Text = $"Scanning hardware VCP bus (0x10–0xFE) on {mon.DisplayTitle}… (~4 seconds)";
        VcpScanResultsPanel.Children.Clear();

        var results = await _display.ScanMonitorVcpBusAsync(mon.Index);
        ScanVcpBtn.IsEnabled = true;
        VcpScanStatusText.Text = $"Found {results.Count} active hardware VCP registers on {mon.DisplayTitle}.";

        foreach (var r in results)
        {
            var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            row.Children.Add(new TextBlock { Text = r.CodeHex, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11, Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center });

            var nameTb = new TextBlock { Text = r.KnownName, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(nameTb, 1);
            row.Children.Add(nameTb);

            var valTb = new TextBlock { Text = $"val={r.CurrentValue} max={r.MaxValue}", FontSize = 10, FontFamily = new FontFamily("Consolas"), Foreground = (Brush)FindResource("TextSecondaryBrush"), Margin = new Thickness(6, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(valTb, 2);
            row.Children.Add(valTb);

            if (!r.AlreadyMapped)
            {
                var addBtn = new Button { Content = "+ Add", Style = (Style)FindResource("SoftButton"), Padding = new Thickness(7, 2, 7, 2), FontSize = 10 };
                var captured = r;
                string key = mon.MonitorKey;
                addBtn.Click += (_, _) =>
                {
                    _display.AddOrUpdateCustomVcpControl(key, new CustomVcpDefinition
                    {
                        Code = captured.Code,
                        Name = captured.KnownName,
                        Category = "Custom",
                        Kind = VcpControlKind.ContinuousSlider,
                        MinValue = 0,
                        MaxValue = Math.Max(10, captured.MaxValue)
                    });
                    addBtn.Content = "Added ✓";
                    addBtn.IsEnabled = false;
                    RenderSelectedMonitor();
                };
                Grid.SetColumn(addBtn, 3);
                row.Children.Add(addBtn);
            }
            else
            {
                var mappedTb = new TextBlock { Text = "Mapped ✓", FontSize = 10, Foreground = (Brush)FindResource("SuccessBrush"), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(mappedTb, 3);
                row.Children.Add(mappedTb);
            }

            VcpScanResultsPanel.Children.Add(row);
        }
    }

    private void DisplayAutomation_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        var s = _settings.Current;
        s.DisplaySyncWithGamingMode = SyncWithGamingCheck.IsChecked == true;
        s.EnableDisplayHotkeys = DisplayHotkeysCheck.IsChecked == true;
        s.EnableNightDimSchedule = NightScheduleCheck.IsChecked == true;
        _settings.Save();
    }

    private void ScheduleField_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings == null) return;
        var s = _settings.Current;
        if (int.TryParse(NightStartBox.Text, out int sh)) s.NightDimStartHour = Math.Clamp(sh, 0, 23);
        if (int.TryParse(NightEndBox.Text, out int eh)) s.DisplayNightEndHour = Math.Clamp(eh, 0, 23);
        if (int.TryParse(NightBrightBox.Text, out int nb)) s.NightDimBrightness = Math.Clamp(nb, 10, 100);
        if (int.TryParse(NightWarmthBox.Text, out int nw)) s.DisplayNightWarmthKelvin = Math.Clamp(nw, 2700, 6500);
        _settings.Save();
    }

    private void ShowStatus(string message)
    {
        MonitorActionStatus.Text = message;
        MonitorActionStatus.Visibility = Visibility.Visible;
    }

    private static void SelectComboByIntTag(ComboBox cb, int target)
    {
        foreach (ComboBoxItem ci in cb.Items)
            if (ci.Tag is int v && v == target) { cb.SelectedItem = ci; return; }
        if (cb.Items.Count > 0) cb.SelectedIndex = 0;
    }
}
