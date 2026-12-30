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

        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
        _topmostTimer.Tick += (_, _) =>
        {
            if (_settingsService.Current.PillAutoHideFullscreen && _settingsService.Current.ShowTaskbarPill)
            {
                bool fs = Win32Helper.IsForegroundFullscreen();
                if (fs && IsVisible) { _hiddenByFullscreen = true; Hide(); return; }
                if (!fs && _hiddenByFullscreen) { _hiddenByFullscreen = false; Show(); }
            }
            if (IsVisible) Win32Helper.EnsureTopmostNoActivate(this);
        };
        _topmostTimer.Start();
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
    }

    public void ApplyBackdrop()
    {
        // Do NOT apply rectangular Win32 ACCENT_ENABLE_ACRYLICBLURBEHIND on the pill:
        // it paints sharp rectangular dark corners outside WPF's CornerRadius="20".
        // Pure WPF rounded translucent glass renders pixel-perfect smooth pill edges at any DPI.
        Win32Helper.SetAcrylicBlur(this, false, Colors.Transparent, 0);
        Win32Helper.ClearWindowRegion(this);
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
        var workArea = SystemParameters.WorkArea;
        var screenW = SystemParameters.PrimaryScreenWidth;
        var screenH = SystemParameters.PrimaryScreenHeight;
        double taskbarHeight = Math.Max(40, screenH - workArea.Bottom);

        double pillW = ActualWidth > 20 ? ActualWidth : 340;
        double pillH = ActualHeight > 20 ? ActualHeight : 38;

        double taskbarTop = workArea.Bottom + Math.Max(2, (taskbarHeight - pillH) / 2.0);
        if (taskbarTop + pillH > screenH) taskbarTop = screenH - pillH - 2;

        if (s.PillDock == PillDockPreset.BottomLeft)
        {
            Left = 12;
            Top = taskbarTop;
        }
        else if (s.PillDock == PillDockPreset.BottomRight)
        {
            Left = Math.Max(12, screenW - pillW - 230);
            Top = taskbarTop;
        }
        else
        {
            double x = s.PillLeft;
            double y = s.PillTop < 0 ? taskbarTop : s.PillTop;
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
