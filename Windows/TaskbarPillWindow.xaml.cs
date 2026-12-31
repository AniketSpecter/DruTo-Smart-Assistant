using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AniketTools.Controls;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Windows;

public partial class TaskbarPillWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly FileShelfService _shelfService;
    private readonly AudioService _audioService;
    private readonly DispatcherTimer _topmostTimer;
    private bool _hiddenByFullscreen;
    private Win32Helper.ForegroundWatcher? _fgWatcher;
    private string _lastTaskbarSignature = "";

    private Point _mouseDownPoint;
    private bool _isDragging;

    public event Action? PillClicked;
    public event Action<string>? OpenSpecificTabRequested;
    public event Action? HidePillRequested;

    public TaskbarPillWindow(SettingsService settingsService, FileShelfService shelfService, AudioService audioService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _shelfService = shelfService;
        _audioService = audioService;

        Loaded += OnLoaded;
        PreviewMouseLeftButtonDown += OnMouseDown;
        PreviewMouseMove += OnMouseMove;
        PreviewMouseLeftButtonUp += OnMouseUp;
        MouseRightButtonUp += OnRightClick;
        PreviewMouseWheel += OnMouseWheel;
        DragEnter += OnDragEnterOver;
        DragOver += OnDragEnterOver;
        DragLeave += OnDragLeave;
        Drop += OnFileDrop;
        SizeChanged += (_, _) =>
        {
            if (_settingsService.Current.PillDock != PillDockPreset.FreeDrag)
                PositionFromSettings();
        };

        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _topmostTimer.Tick += (_, _) =>
        {
            if (_settingsService.Current.PillAutoHideFullscreen && _settingsService.Current.ShowTaskbarPill)
            {
                bool fs = Win32Helper.IsForegroundFullscreen();
                if (fs && IsVisible) { _hiddenByFullscreen = true; Hide(); return; }
                if (!fs && _hiddenByFullscreen) { _hiddenByFullscreen = false; Show(); }
            }
            if (!IsVisible) return;

            // Taskbar moved / auto-hide toggled / resolution or DPI changed -> re-dock the pill automatically.
            var (rect, edge, auto) = Win32Helper.GetTaskbarInfo();
            string sig = $"{rect.Left},{rect.Top},{rect.Right},{rect.Bottom},{(int)edge},{auto}";
            if (sig != _lastTaskbarSignature)
            {
                _lastTaskbarSignature = sig;
                if (_settingsService.Current.PillDock != PillDockPreset.FreeDrag) PositionFromSettings();
            }
            Win32Helper.EnsureTopmostNoActivate(this);
        };
        _topmostTimer.Start();

        Closed += (_, _) => { _topmostTimer.Stop(); _fgWatcher?.Dispose(); };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(() => { if (_settingsService.Current.PillDock != PillDockPreset.FreeDrag) PositionFromSettings(); });
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!_settingsService.Current.PillScrollVolume) return;
        var (vol, _, _) = _audioService.GetDefaultDeviceVolume();
        float delta = e.Delta > 0 ? 0.04f : -0.04f;
        _audioService.SetDefaultDeviceVolume(Math.Clamp(vol + delta, 0f, 1f));
        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Win32Helper.HideFromAltTab(this);
        ApplyBackdrop();
        ApplyVisibilitySettings();
        PositionFromSettings();

        // The instant the taskbar / Start menu / any app takes focus, re-raise the pill above it (fixes "pill hides behind taskbar").
        _fgWatcher ??= new Win32Helper.ForegroundWatcher(() => Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible) Win32Helper.EnsureTopmostNoActivate(this);
        }));
    }

    public void ApplyBackdrop()
    {
        // Pure WPF rounded translucent glass renders pixel-perfect smooth pill edges at any DPI.
        Win32Helper.SetAcrylicBlur(this, false, Colors.Transparent, 0);
        Win32Helper.ClearWindowRegion(this);
        ApplyVisualStyle();
    }

    public void ApplyVisualStyle()
    {
        if (PillBorder == null || _settingsService == null) return;
        var s = _settingsService.Current;
        byte alpha = (byte)Math.Clamp(s.PillOpacity * 255, 110, 255);
        Color accent = ThemeService.CurrentAccent;

        // Reset text foreground to theme default first
        TempText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        ConditionShortText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        CpuText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        RamText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");

        switch (s.PillStyle)
        {
            case PillVisualStyle.DynamicIsland:
                PillBorder.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Max(225, (int)alpha), 6, 7, 11));
                PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(140, accent.R, accent.G, accent.B));
                PillBorder.BorderThickness = new Thickness(1.2);
                PillBorder.CornerRadius = new CornerRadius(22);
                PillBorder.Padding = new Thickness(13, 5, 13, 5);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = 0.55, Color = Colors.Black };
                TempText.Foreground = Brushes.White;
                ConditionShortText.Foreground = new SolidColorBrush(Color.FromRgb(165, 178, 198));
                CpuText.Foreground = Brushes.White;
                RamText.Foreground = new SolidColorBrush(Color.FromRgb(165, 178, 198));
                break;

            case PillVisualStyle.BorderlessClear:
                PillBorder.Background = Brushes.Transparent;
                PillBorder.BorderBrush = Brushes.Transparent;
                PillBorder.BorderThickness = new Thickness(0);
                PillBorder.CornerRadius = new CornerRadius(8);
                PillBorder.Padding = new Thickness(6, 3, 6, 3);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.70, Color = Colors.Black };
                break;

            case PillVisualStyle.CyberNeon:
                PillBorder.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Max(215, (int)alpha), 9, 10, 22));
                PillBorder.BorderBrush = (Brush)Application.Current.Resources["AccentGradientBrush"];
                PillBorder.BorderThickness = new Thickness(1.7);
                PillBorder.CornerRadius = new CornerRadius(8);
                PillBorder.Padding = new Thickness(11, 5, 11, 5);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 0, Opacity = 0.60, Color = accent };
                TempText.Foreground = new SolidColorBrush(Color.FromRgb(240, 252, 255));
                CpuText.Foreground = new SolidColorBrush(Color.FromRgb(240, 252, 255));
                break;

            case PillVisualStyle.AccentGradient:
                PillBorder.Background = (Brush)Application.Current.Resources["HeroCardBrush"];
                PillBorder.BorderBrush = (Brush)Application.Current.Resources["AccentBorderBrush"];
                PillBorder.BorderThickness = new Thickness(1.3);
                PillBorder.CornerRadius = new CornerRadius(20);
                PillBorder.Padding = new Thickness(12, 5, 12, 5);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 1, Opacity = 0.38, Color = Colors.Black };
                break;

            case PillVisualStyle.FrostedLight:
                PillBorder.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Max(220, (int)alpha), 244, 248, 253));
                PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(90, 15, 23, 42));
                PillBorder.BorderThickness = new Thickness(1.1);
                PillBorder.CornerRadius = new CornerRadius(20);
                PillBorder.Padding = new Thickness(11, 5, 11, 5);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 10, ShadowDepth = 1, Opacity = 0.25, Color = Colors.Black };
                TempText.Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42));
                ConditionShortText.Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105));
                CpuText.Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42));
                RamText.Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105));
                break;

            case PillVisualStyle.MinimalChip:
                PillBorder.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
                PillBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                PillBorder.BorderThickness = new Thickness(1.0);
                PillBorder.CornerRadius = new CornerRadius(12);
                PillBorder.Padding = new Thickness(7, 3, 7, 3);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = 0.24, Color = Colors.Black };
                break;

            default: // FluentGlass
                PillBorder.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
                PillBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                PillBorder.BorderThickness = new Thickness(1.15);
                PillBorder.CornerRadius = new CornerRadius(20);
                PillBorder.Padding = new Thickness(11, 5, 11, 5);
                PillBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 10, ShadowDepth = 1, Opacity = 0.32, Color = Colors.Black };
                break;
        }
    }

    public void ApplyVisibilitySettings()
    {
        var s = _settingsService.Current;

        WeatherPanel.Visibility = s.PillShowWeather ? Visibility.Visible : Visibility.Collapsed;
        AqiBadge.Visibility = (s.PillShowWeather && s.PillShowAqi && !string.IsNullOrEmpty(AqiBadgeText.Text) && AqiBadgeText.Text != "AQI 0")
            ? Visibility.Visible : Visibility.Collapsed;

        ConnPanel.Visibility = s.PillShowConnection ? Visibility.Visible : Visibility.Collapsed;
        NetPanel.Visibility = s.PillShowNetSpeed ? Visibility.Visible : Visibility.Collapsed;
        TodayDataPill.Visibility = s.PillShowTodayData ? Visibility.Visible : Visibility.Collapsed;
        bool hasNetSection = s.PillShowConnection || s.PillShowNetSpeed || s.PillShowTodayData;
        NetSection.Visibility = hasNetSection ? Visibility.Visible : Visibility.Collapsed;

        SysPanel.Visibility = s.PillShowCpuRam ? Visibility.Visible : Visibility.Collapsed;

        if (!s.PillShowWeather && !hasNetSection && !s.PillShowCpuRam)
            WeatherPanel.Visibility = Visibility.Visible;

        bool w = WeatherPanel.Visibility == Visibility.Visible;
        bool n = NetSection.Visibility == Visibility.Visible;
        bool c = SysPanel.Visibility == Visibility.Visible;

        Div1.Visibility = (w && (n || c)) ? Visibility.Visible : Visibility.Collapsed;
        Div2.Visibility = (n && c) ? Visibility.Visible : Visibility.Collapsed;
    }

    public void PositionFromSettings()
    {
        var s = _settingsService.Current;
        var dpi = VisualTreeHelper.GetDpi(this);
        double sx = dpi.DpiScaleX <= 0 ? 1 : dpi.DpiScaleX;
        double sy = dpi.DpiScaleY <= 0 ? 1 : dpi.DpiScaleY;

        var workArea = SystemParameters.WorkArea;
        double screenW = SystemParameters.PrimaryScreenWidth;
        double screenH = SystemParameters.PrimaryScreenHeight;

        double pillW = ActualWidth > 20 ? ActualWidth : 340;
        double pillH = ActualHeight > 20 ? ActualHeight : 38;

        // Real taskbar rectangle (physical px -> DIPs)
        var (rect, edge, autoHide) = Win32Helper.GetTaskbarInfo();
        bool haveRect = rect.Right > rect.Left && rect.Bottom > rect.Top;
        double tbL = rect.Left / sx, tbT = rect.Top / sy, tbR = rect.Right / sx, tbB = rect.Bottom / sy;
        bool above = s.PillPlacementMode == PillPlacement.AboveTaskbar;

        double top;
        double leftBase = 12;
        double rightBase = Math.Max(12, screenW - pillW - 230);

        if (!haveRect || autoHide)
        {
            // Taskbar hidden or unknown -> float safely at the bottom edge so it is never lost.
            top = screenH - pillH - 6;
        }
        else if (edge == Win32Helper.TaskbarEdge.Bottom)
        {
            top = above ? tbT - pillH - 4 : tbT + Math.Max(0, ((tbB - tbT) - pillH) / 2.0);
        }
        else if (edge == Win32Helper.TaskbarEdge.Top)
        {
            top = above ? tbB + 4 : tbT + Math.Max(0, ((tbB - tbT) - pillH) / 2.0);
        }
        else
        {
            // Vertical taskbar (left/right): a horizontal pill cannot sit inside it -> dock in the free corner next to it.
            top = workArea.Bottom - pillH - 8;
            leftBase = edge == Win32Helper.TaskbarEdge.Left ? tbR + 8 : 12;
            rightBase = edge == Win32Helper.TaskbarEdge.Right ? tbL - pillW - 8 : rightBase;
        }

        top = Math.Clamp(top, 0, Math.Max(0, screenH - pillH));

        if (s.PillDock == PillDockPreset.BottomLeft)
        {
            Left = leftBase;
            Top = top;
        }
        else if (s.PillDock == PillDockPreset.BottomRight)
        {
            Left = Math.Max(12, rightBase);
            Top = top;
        }
        else
        {
            double x = s.PillLeft;
            double y = s.PillTop < 0 ? top : s.PillTop;
            Left = Math.Clamp(x, 0, Math.Max(0, screenW - pillW));
            Top = Math.Clamp(y, 0, Math.Max(0, screenH - pillH));
        }
    }

    public void UpdateWeather(WeatherBundle bundle)
    {
        Dispatcher.Invoke(() =>
        {
            var s = _settingsService.Current;
            PillWeatherArt.WeatherCode = bundle.Current.WeatherCode;
            PillWeatherArt.IsDay = bundle.Current.IsDay;
            TempText.Text = WmoWeatherHelper.FormatTemp(bundle.Current.TemperatureC, s.TempUnit);
            ConditionShortText.Text = $"{bundle.Location.Name} • {bundle.Current.ConditionText}";

            if (bundle.AirQuality.UsAqi > 0)
            {
                AqiBadgeText.Text = $"AQI {bundle.AirQuality.UsAqi}";
                AqiBadge.Background = new SolidColorBrush(ThemeService.ParseColor(bundle.AirQuality.ColorHex, Colors.LimeGreen));
                AqiBadge.Visibility = (s.PillShowWeather && s.PillShowAqi) ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                AqiBadge.Visibility = Visibility.Collapsed;
            }
        });
    }

    public void UpdateSystemStats(SystemStatsSnapshot stats)
    {
        Dispatcher.Invoke(() =>
        {
            ConnIcon.Text = stats.ConnectionType switch
            {
                ConnectionKind.WiFi => stats.WifiSignalPercent >= 75 ? FluentGlyphs.Wifi4 : stats.WifiSignalPercent >= 50 ? FluentGlyphs.Wifi3 : FluentGlyphs.Wifi2,
                ConnectionKind.Ethernet => FluentGlyphs.Ethernet,
                ConnectionKind.Offline => FluentGlyphs.Offline,
                _ => FluentGlyphs.Globe
            };
            ConnLabel.Text = stats.ConnectionShortBadge;
            NetDownText.Text = $"↓ {stats.DownloadFormatted}";
            NetUpText.Text = $"↑ {stats.UploadFormatted}";
            TodayDataText.Text = SystemStatsSnapshot.FormatBytes(stats.TodayTotalBytes);
            CpuText.Text = $"CPU {stats.CpuPercent:0}%";
            RamText.Text = $"RAM {stats.RamPercent:0}%";
        });
    }

    public void UpdateBadges(bool caffeineActive, bool musicPlaying, int shelfCount)
    {
        Dispatcher.Invoke(() =>
        {
            MusicBadge.Visibility = musicPlaying ? Visibility.Visible : Visibility.Collapsed;
            CaffeineBadge.Visibility = caffeineActive ? Visibility.Visible : Visibility.Collapsed;
            ShelfBadge.Visibility = shelfCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            ShelfBadgeText.Text = $"{shelfCount} files";
        });
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _mouseDownPoint = e.GetPosition(this);
        _isDragging = false;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _settingsService.Current.LockPillPosition) return;
        var pos = e.GetPosition(this);
        if (Math.Abs(pos.X - _mouseDownPoint.X) > 6 || Math.Abs(pos.Y - _mouseDownPoint.Y) > 6)
        {
            _isDragging = true;
            try
            {
                DragMove();
                _settingsService.Current.PillDock = PillDockPreset.FreeDrag;
                _settingsService.Current.PillLeft = Left;
                _settingsService.Current.PillTop = Top;
                _settingsService.Save();
            }
            catch { }
        }
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) PillClicked?.Invoke();
        _isDragging = false;
    }

    private void OnRightClick(object sender, MouseButtonEventArgs e)
    {
        var menu = new ContextMenu();
        var openItem = new MenuItem { Header = "Open DruTo Smart Assistant" };
        openItem.Click += (_, _) => PillClicked?.Invoke();
        menu.Items.Add(openItem);

        var snapLeft = new MenuItem { Header = "Dock: Bottom-Left" };
        snapLeft.Click += (_, _) => { _settingsService.Current.PillDock = PillDockPreset.BottomLeft; _settingsService.Save(); PositionFromSettings(); };
        menu.Items.Add(snapLeft);

        var snapRight = new MenuItem { Header = "Dock: Bottom-Right" };
        snapRight.Click += (_, _) => { _settingsService.Current.PillDock = PillDockPreset.BottomRight; _settingsService.Save(); PositionFromSettings(); };
        menu.Items.Add(snapRight);

        var placeItem = new MenuItem
        {
            Header = _settingsService.Current.PillPlacementMode == PillPlacement.AboveTaskbar
                ? "Placement: Move Onto Taskbar"
                : "Placement: Float Above Taskbar (Never Covered)"
        };
        placeItem.Click += (_, _) =>
        {
            _settingsService.Current.PillPlacementMode = _settingsService.Current.PillPlacementMode == PillPlacement.AboveTaskbar
                ? PillPlacement.OnTaskbar : PillPlacement.AboveTaskbar;
            _settingsService.Save();
            PositionFromSettings();
        };
        menu.Items.Add(placeItem);

        var styleMenu = new MenuItem { Header = "Widget Style (7 Styles)" };
        foreach (var st in Enum.GetValues<PillVisualStyle>())
        {
            var cap = st;
            var mi = new MenuItem
            {
                Header = (st == _settingsService.Current.PillStyle ? "✓ " : "   ") + st.ToString()
            };
            mi.Click += (_, _) => { _settingsService.Current.PillStyle = cap; _settingsService.Save(); ApplyVisualStyle(); };
            styleMenu.Items.Add(mi);
        }
        menu.Items.Add(styleMenu);

        var taskbarStudioItem = new MenuItem { Header = "Open Taskbar Studio (Translucent Taskbar)…" };
        taskbarStudioItem.Click += (_, _) => OpenSpecificTabRequested?.Invoke("Taskbar");
        menu.Items.Add(taskbarStudioItem);

        var toggleToday = new MenuItem { Header = _settingsService.Current.PillShowTodayData ? "Hide Today's Data Badge" : "Show Today's Data Badge" };
        toggleToday.Click += (_, _) => { _settingsService.Current.PillShowTodayData = !_settingsService.Current.PillShowTodayData; _settingsService.Save(); };
        menu.Items.Add(toggleToday);

        var lockItem = new MenuItem { Header = _settingsService.Current.LockPillPosition ? "Unlock Pill Position" : "Lock Pill Position" };
        lockItem.Click += (_, _) => { _settingsService.Current.LockPillPosition = !_settingsService.Current.LockPillPosition; _settingsService.Save(); };
        menu.Items.Add(lockItem);

        menu.Items.Add(new Separator());
        var customizeItem = new MenuItem { Header = "Customize Themes, Avatars & Pill…" };
        customizeItem.Click += (_, _) => OpenSpecificTabRequested?.Invoke("Settings");
        menu.Items.Add(customizeItem);

        var hideItem = new MenuItem { Header = "Hide Floating Pill (Keep Tray Icon)" };
        hideItem.Click += (_, _) => HidePillRequested?.Invoke();
        menu.Items.Add(hideItem);

        menu.IsOpen = true;
    }

    private void OnDragEnterOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            PillBorder.BorderBrush = (Brush)Application.Current.Resources["AccentBrush"];
            PillBorder.BorderThickness = new Thickness(2);
        }
        else e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        PillBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        PillBorder.BorderThickness = new Thickness(1.1);
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        OnDragLeave(sender, e);
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            _shelfService.AddPaths(files);
            OpenSpecificTabRequested?.Invoke("Shelf");
        }
    }
}
