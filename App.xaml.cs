using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;
using AniketTools.Windows;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AniketTools;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Global\\DruToSmartAssistant_SingleInstance_Mutex";
    private const string SingleInstancePipeName = "DruToSmartAssistant_IPC_Show";

    private const int HotkeyClipboardId = 9001;
    private const int HotkeyGamingId = 9002;
    private const int HotkeyOcrId = 9003;
    private const int HotkeyColorId = 9004;
    private const int HotkeyAlwaysOnTopId = 9005;
    private const int HotkeyBrightUpId = 9006;
    private const int HotkeyBrightDownId = 9007;

    private Mutex? _singleInstanceMutex;
    private CancellationTokenSource? _ipcCts;
    private HwndSource? _hotkeyHost;

    private SettingsService _settingsService = null!;
    private WeatherService _weatherService = null!;
    private SystemMonitorService _monitorService = null!;
    private GamingModeService _gamingService = null!;
    private RgbProfileService _rgbProfileService = null!;
    private RgbService _rgbService = null!;
    private RgbHttpBridgeService _rgbHttpBridge = null!;
    private RgbReactiveService _rgbReactive = null!;
    private MonitorBrightnessService _brightnessService = null!;
    private TaskbarStyleService _taskbarStyleService = null!;
    private UpdateAndPatchNotesService _updateService = null!;
    private ThemePreset _lastAppliedTheme;
    private PowerCaffeineService _powerService = null!;
    private PomodoroService _pomodoroService = null!;
    private LaptopControlService _laptopService = null!;
    private AudioService _audioService = null!;
    private MediaControlService _mediaService = null!;
    private SoundAndMusicService _musicService = null!;
    private ClipboardService _clipboardService = null!;
    private FileShelfService _shelfService = null!;
    private UtilityService _utilityService = null!;

    private Forms.NotifyIcon _trayIcon = null!;
    private Drawing.Icon? _currentTrayIcon;
    private TaskbarPillWindow _pillWindow = null!;
    private FlyoutHubWindow _flyoutWindow = null!;
    private GamingHudWindow _gamingHudWindow = null!;
    private CrosshairOverlayWindow _crosshairWindow = null!;
    private MiniShelfWindow? _miniShelfWindow;
    private DispatcherTimer _weatherTimer = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        bool startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase) || a.Equals("/minimized", StringComparison.OrdinalIgnoreCase));

        DispatcherUnhandledException += (_, exArgs) =>
        {
            try
            {
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DruToSmartAssistant");
                Directory.CreateDirectory(logDir);
                File.AppendAllText(Path.Combine(logDir, "crash.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exArgs.Exception}\n\n");
            }
            catch { }
            MessageBox.Show($"DruTo Smart Assistant encountered an error:\n\n{exArgs.Exception.Message}", "DruTo Smart Assistant", MessageBoxButton.OK, MessageBoxImage.Error);
            exArgs.Handled = true;
        };

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool isNew);
        if (!isNew)
        {
            // Silently wake up the existing running instance instead of popping an annoying dialog!
            SignalExistingInstanceToShow();
            Shutdown();
            return;
        }

        StartSingleInstancePipeListener();

        // 1. Initialize Services
        UserIdentityService.DetectAsync();
        _settingsService = new SettingsService();
        _lastAppliedTheme = _settingsService.Current.Theme;
        ThemeService.ApplyTheme(_settingsService.Current);

        _weatherService = new WeatherService(_settingsService);
        _monitorService = new SystemMonitorService(_settingsService);
        _powerService = new PowerCaffeineService();
        _pomodoroService = new PomodoroService();
        _audioService = new AudioService();
        _mediaService = new MediaControlService();
        _musicService = new SoundAndMusicService(_settingsService);
        _brightnessService = new MonitorBrightnessService(_settingsService);
        _taskbarStyleService = new TaskbarStyleService(_settingsService);
        _laptopService = new LaptopControlService(_settingsService, _brightnessService);
        _clipboardService = new ClipboardService(_settingsService);
        _shelfService = new FileShelfService();
        _utilityService = new UtilityService();
        _updateService = new UpdateAndPatchNotesService(_settingsService);
        _gamingService = new GamingModeService(_settingsService, _monitorService, _powerService, _musicService);
        _rgbProfileService = new RgbProfileService(_settingsService);
        _rgbService = new RgbService(_settingsService, _rgbProfileService);
        _rgbHttpBridge = new RgbHttpBridgeService(_settingsService, _rgbService, _rgbProfileService);
        _rgbReactive = new RgbReactiveService(_settingsService, _rgbService);

        // 2. Initialize UI Windows
        _pillWindow = new TaskbarPillWindow(_settingsService, _shelfService, _audioService);
        _gamingHudWindow = new GamingHudWindow(_settingsService, _gamingService.FpsService);
        _crosshairWindow = new CrosshairOverlayWindow(_settingsService);
        _flyoutWindow = new FlyoutHubWindow(
            _settingsService,
            _weatherService,
            _monitorService,
            _gamingService,
            _rgbService,
            _rgbProfileService,
            _rgbHttpBridge,
            _rgbReactive,
            _shelfService,
            _powerService,
            _pomodoroService,
            _laptopService,
            _audioService,
            _mediaService,
            _musicService,
            _brightnessService,
            _taskbarStyleService,
            _clipboardService,
            _utilityService,
            _updateService,
            PopOutMiniShelf,
            LaunchScreenOcr,
            LaunchColorPicker);

        // 3. Setup Tray Icon & Global Hotkeys
        SetupTrayIcon();
        SetupGlobalHotkeys();

        // Populate Pill immediately from instant cached weather if available!
        if (_weatherService.Latest != null)
        {
            _pillWindow.UpdateWeather(_weatherService.Latest);
            UpdateTrayVisuals(_weatherService.Latest, _monitorService.Latest);
        }

        // 4. Wire Events
        _pillWindow.PillClicked += () =>
        {
            _musicService.PlaySfx(UiSfxKind.Click);
            ToggleFlyout(_pillWindow.Left);
        };
        _pillWindow.OpenSpecificTabRequested += tab =>
        {
            _flyoutWindow.SelectTab(tab);
            _flyoutWindow.ShowAtAnchor(_pillWindow.Left);
        };
        _pillWindow.HidePillRequested += () =>
        {
            _settingsService.Current.ShowTaskbarPill = false;
            _settingsService.Save();
        };

        _weatherService.WeatherUpdated += bundle =>
        {
            _pillWindow.UpdateWeather(bundle);
            Dispatcher.Invoke(() => UpdateTrayVisuals(bundle, _monitorService.Latest));
        };

        _weatherService.AlertTriggered += (title, msg) =>
            Dispatcher.Invoke(() =>
            {
                if (_gamingService.IsGamingModeActive && _settingsService.Current.GamingSilenceNotifications) return;
                _musicService.PlaySfx(UiSfxKind.Chime);
                ShowTrayNotification(title, msg, Forms.ToolTipIcon.Warning);
            });

        _powerService.NotificationRequested += (title, msg) =>
            Dispatcher.Invoke(() => ShowTrayNotification(title, msg, Forms.ToolTipIcon.Info));

        _pomodoroService.PhaseCompleted += (title, msg) =>
            Dispatcher.Invoke(() =>
            {
                _musicService.PlaySfx(UiSfxKind.Bell);
                ShowTrayNotification(title, msg, Forms.ToolTipIcon.Info);
            });

        _laptopService.LaptopNotificationRequested += (title, msg) =>
            Dispatcher.Invoke(() => ShowTrayNotification(title, msg, Forms.ToolTipIcon.Info));

        _monitorService.StatsUpdated += stats =>
        {
            _pillWindow.UpdateSystemStats(stats);
            Dispatcher.Invoke(() => UpdateTrayTooltip(_weatherService.Latest, stats));
        };

        _gamingService.TelemetryUpdated += snap => _gamingHudWindow.UpdateTelemetry(snap);

        _gamingService.ModeChanged += (isGaming, gameName) => Dispatcher.Invoke(() =>
        {
            SyncGamingOverlays();
            ApplyPillVisibility(_settingsService.Current);
            if (_settingsService.Current.RgbSyncWithGamingMode && _rgbService.IsConnected)
            {
                string prof = isGaming ? _settingsService.Current.RgbGamingProfileName : _settingsService.Current.RgbNormalProfileName;
                _ = Task.Run(() => _rgbService.ApplyProfile(prof));
            }
            if (_settingsService.Current.DisplaySyncWithGamingMode && _brightnessService.Monitors.Count > 0)
            {
                string dProf = isGaming ? _settingsService.Current.DisplayGamingProfileName : _settingsService.Current.DisplayNormalProfileName;
                _ = Task.Run(() => _brightnessService.ApplyProfile(dProf));
            }
            ShowTrayNotification(
                isGaming ? "Gaming Mode Active" : "Normal Mode Restored",
                isGaming ? $"Boosters & HUD enabled ({gameName}). Press Ctrl+Shift+G to toggle." : "Returned to Normal desktop mode.",
                Forms.ToolTipIcon.Info);
        });

        _gamingService.ThermalAlertTriggered += (title, msg) => Dispatcher.Invoke(() =>
        {
            _musicService.PlaySfx(UiSfxKind.Bell);
            if (_settingsService.Current.RgbThermalWarningRed && _rgbService.IsConnected)
                _ = Task.Run(() => _rgbService.ApplyProfile("alert_red"));
            ShowTrayNotification(title, msg, Forms.ToolTipIcon.Warning);
        });

        void SyncPillBadges() => _pillWindow.UpdateBadges(
            _powerService.IsCaffeineActive,
            _settingsService.Current.EnableAmbientMusic && _settingsService.Current.MusicTrack != MusicTrackPreset.Off,
            _shelfService.Items.Count);

        _powerService.StateChanged += SyncPillBadges;
        _shelfService.ShelfChanged += SyncPillBadges;

        _settingsService.SettingsChanged += s => Dispatcher.Invoke(() =>
        {
            ThemeService.ApplyTheme(s);
            if (s.Theme != _lastAppliedTheme)
            {
                _lastAppliedTheme = s.Theme;
                if (s.RgbSyncWithTheme && _rgbService.IsConnected)
                    _ = Task.Run(() => SyncRgbToTheme(s));
            }
            _rgbHttpBridge.ApplySettings();
            _rgbReactive.ApplySettings();
            _taskbarStyleService.ApplySettingsNow();
            ApplyPillVisibility(s);
            _pillWindow.ApplyBackdrop();
            _pillWindow.ApplyVisibilitySettings();
            if (s.PillDock != PillDockPreset.FreeDrag) _pillWindow.PositionFromSettings();
            SyncPillBadges();
            SyncGamingOverlays();
            if (_weatherService.Latest != null)
            {
                _pillWindow.UpdateWeather(_weatherService.Latest);
                UpdateTrayVisuals(_weatherService.Latest, _monitorService.Latest);
            }
            _weatherTimer.Interval = TimeSpan.FromMinutes(Math.Clamp(s.WeatherRefreshMinutes, 5, 120));
            RefreshHotkeyRegistrations();
        });

        // 5. Start Background Services
        _monitorService.Start();
        _gamingService.Start();
        _laptopService.Start();
        _taskbarStyleService.Start();
        _clipboardService.StartListening();
        _musicService.ApplySettings();
        _rgbHttpBridge.ApplySettings();
        _rgbReactive.ApplySettings();
        _ = _rgbService.EnsureServerRunningAndConnectAsync();
        ApplyPillVisibility(_settingsService.Current);
        SyncPillBadges();
        SyncGamingOverlays();

        _weatherTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(Math.Clamp(_settingsService.Current.WeatherRefreshMinutes, 5, 120))
        };
        _weatherTimer.Tick += async (_, _) => await _weatherService.RefreshAsync();
        _weatherTimer.Start();

        _ = _utilityService.RefreshExchangeRatesAsync();
        _ = _weatherService.RefreshAsync();

        // Background update check on startup
        if (_settingsService.Current.AutoCheckUpdates)
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(5000);
                var upd = await _updateService.CheckGitHubUpdatesAsync();
                if (upd.UpdateAvailable)
                    Dispatcher.Invoke(() => ShowTrayNotification("Update Available", $"DruTo Smart Assistant v{upd.LatestVersion} is available! Open What's New to update.", Forms.ToolTipIcon.Info));
            });
        }

        // Only open Flyout on manual launch; stay completely silent on Windows boot (--minimized)!
        if (!startMinimized)
        {
            _flyoutWindow.SelectTab(_settingsService.Current.DefaultTab);
            _flyoutWindow.ShowAtAnchor(null);
        }
    }

    private void StartSingleInstancePipeListener()
    {
        _ipcCts = new CancellationTokenSource();
        var ct = _ipcCts.Token;
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(SingleInstancePipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(ct);
                    using var reader = new StreamReader(server);
                    string? msg = await reader.ReadLineAsync(ct);
                    if (msg == "SHOW")
                        Dispatcher.Invoke(() => _flyoutWindow?.ShowAtAnchor(null));
                }
                catch { if (ct.IsCancellationRequested) break; await Task.Delay(250, ct); }
            }
        }, ct);
    }

    private static void SignalExistingInstanceToShow()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", SingleInstancePipeName, PipeDirection.Out);
            client.Connect(800);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine("SHOW");
        }
        catch { }
    }

    private void SyncGamingOverlays()
    {
        var s = _settingsService.Current;
        bool showHud = _gamingService.IsGamingModeActive && s.ShowGamingHudInGameMode;

        if (showHud)
        {
            if (!_gamingHudWindow.IsVisible) _gamingHudWindow.Show();
            _gamingHudWindow.ApplyLayoutAndStyle();
        }
        else if (_gamingHudWindow.IsVisible)
        {
            _gamingHudWindow.Hide();
        }

        bool showCrosshair = _gamingService.IsGamingModeActive && s.EnableCrosshair;
        if (showCrosshair)
        {
            if (!_crosshairWindow.IsVisible) _crosshairWindow.Show();
            _crosshairWindow.CenterOnScreen();
            _crosshairWindow.Redraw();
        }
        else if (_crosshairWindow.IsVisible)
        {
            _crosshairWindow.Hide();
        }
    }

    private void SetupGlobalHotkeys()
    {
        var p = new HwndSourceParameters("DruToHotkeyHost") { Width = 0, Height = 0, WindowStyle = 0 };
        _hotkeyHost = new HwndSource(p);
        _hotkeyHost.AddHook(HotkeyWndProc);
        RefreshHotkeyRegistrations();
    }

    private void RefreshHotkeyRegistrations()
    {
        if (_hotkeyHost == null) return;
        foreach (int id in new[] { HotkeyClipboardId, HotkeyGamingId, HotkeyOcrId, HotkeyColorId, HotkeyAlwaysOnTopId, HotkeyBrightUpId, HotkeyBrightDownId })
            Win32Helper.UnregisterHotKey(_hotkeyHost.Handle, id);

        if (_settingsService.Current.EnableGlobalHotkeys)
        {
            Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyClipboardId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_ALT, 0x56);     // Ctrl+Alt+V
            Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyGamingId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_SHIFT, 0x47);      // Ctrl+Shift+G
            Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyOcrId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_ALT, 0x4F);           // Ctrl+Alt+O
            Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyColorId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_ALT, 0x43);         // Ctrl+Alt+C
            Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyAlwaysOnTopId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_WIN, 0x54);   // Ctrl+Win+T
            if (_settingsService.Current.EnableDisplayHotkeys)
            {
                Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyBrightUpId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_ALT, 0x26);   // Ctrl+Alt+Up
                Win32Helper.RegisterHotKey(_hotkeyHost.Handle, HotkeyBrightDownId, Win32Helper.MOD_CONTROL | Win32Helper.MOD_ALT, 0x28); // Ctrl+Alt+Down
            }
        }
    }

    private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Helper.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyClipboardId)
            {
                _flyoutWindow.SelectTab("Clipboard");
                _flyoutWindow.ShowAtAnchor(null);
                handled = true;
            }
            else if (id == HotkeyGamingId)
            {
                _musicService.PlaySfx(UiSfxKind.Toggle);
                _gamingService.ToggleGamingMode();
                handled = true;
            }
            else if (id == HotkeyOcrId)
            {
                LaunchScreenOcr();
                handled = true;
            }
            else if (id == HotkeyColorId)
            {
                LaunchColorPicker();
                handled = true;
            }
            else if (id == HotkeyAlwaysOnTopId)
            {
                var (pinned, title) = Win32Helper.ToggleForegroundAlwaysOnTop();
                if (!string.IsNullOrEmpty(title))
                {
                    _musicService.PlaySfx(UiSfxKind.Toggle);
                    ShowTrayNotification(pinned ? "Window Pinned On Top" : "Window Unpinned", title, Forms.ToolTipIcon.Info);
                }
                handled = true;
            }
            else if (id == HotkeyBrightUpId || id == HotkeyBrightDownId)
            {
                int delta = id == HotkeyBrightUpId ? 10 : -10;
                _ = Task.Run(() => _brightnessService.StepAllBrightness(delta));
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void SetupTrayIcon()
    {
        _currentTrayIcon = TrayIconRenderer.CreateTemperatureIcon(null, _settingsService.Current.TempUnit, _settingsService.Current.ShowTrayTemperature);
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = _currentTrayIcon,
            Visible = true,
            Text = "DruTo Smart Assistant v3.0"
        };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open DruTo Smart Assistant", null, (_, _) => Dispatcher.Invoke(() => _flyoutWindow.ShowAtAnchor(null)));
        menu.Items.Add("Toggle Normal / Gaming Mode (Ctrl+Shift+G)", null, (_, _) => Dispatcher.Invoke(() => _gamingService.ToggleGamingMode()));
        menu.Items.Add("RGB Studio", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("RGB"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("Display Studio (Monitors)", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("Display"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("Taskbar Studio (Translucent Taskbar)", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("Taskbar"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("Power & Laptop Center", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("Power"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("RGB All Off (Stealth)", null, (_, _) => _ = Task.Run(() => _rgbService.TurnAllOff()));
        menu.Items.Add("Refresh Weather", null, async (_, _) => await _weatherService.RefreshAsync());
        menu.Items.Add(new Forms.ToolStripSeparator());

        var themeMenu = new Forms.ToolStripMenuItem("Switch Theme");
        foreach (var preset in Enum.GetValues<ThemePreset>())
        {
            var captured = preset;
            themeMenu.DropDownItems.Add(preset.ToString(), null, (_, _) => Dispatcher.Invoke(() =>
            {
                _settingsService.Current.Theme = captured;
                _settingsService.Save();
            }));
        }
        menu.Items.Add(themeMenu);

        menu.Items.Add("Play / Mute Ambient Music", null, (_, _) => Dispatcher.Invoke(() =>
        {
            if (_settingsService.Current.MusicTrack == MusicTrackPreset.Off)
                _settingsService.Current.MusicTrack = MusicTrackPreset.AnimeLoFi;
            _settingsService.Current.EnableAmbientMusic = !_settingsService.Current.EnableAmbientMusic;
            _settingsService.Save();
            _musicService.ApplySettings();
        }));
        menu.Items.Add("Show / Hide Floating Pill", null, (_, _) => Dispatcher.Invoke(() =>
        {
            _settingsService.Current.ShowTaskbarPill = !_settingsService.Current.ShowTaskbarPill;
            _settingsService.Save();
        }));
        menu.Items.Add("Toggle Caffeine (Keep-Awake)", null, (_, _) => Dispatcher.Invoke(() => _powerService.ToggleCaffeine()));
        menu.Items.Add("Pop-Out File Drop Shelf", null, (_, _) => Dispatcher.Invoke(PopOutMiniShelf));
        menu.Items.Add("Screen Text OCR (Ctrl+Alt+O)", null, (_, _) => Dispatcher.Invoke(LaunchScreenOcr));
        menu.Items.Add("Screen Color Picker (Ctrl+Alt+C)", null, (_, _) => Dispatcher.Invoke(LaunchColorPicker));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("What's New / Patch Notes", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("PatchNotes"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("Customize & Boot Settings", null, (_, _) => Dispatcher.Invoke(() => { _flyoutWindow.SelectTab("Settings"); _flyoutWindow.ShowAtAnchor(null); }));
        menu.Items.Add("Exit DruTo Smart Assistant", null, (_, _) => Dispatcher.Invoke(ExitApplication));

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                Dispatcher.Invoke(() => ToggleFlyout(null));
        };
    }

    private void UpdateTrayVisuals(WeatherBundle? weather, SystemStatsSnapshot stats)
    {
        var newIcon = TrayIconRenderer.CreateTemperatureIcon(
            weather?.Current.TemperatureC,
            _settingsService.Current.TempUnit,
            _settingsService.Current.ShowTrayTemperature);

        _trayIcon.Icon = newIcon;
        _currentTrayIcon?.Dispose();
        _currentTrayIcon = newIcon;
        UpdateTrayTooltip(weather, stats);
    }

    private void UpdateTrayTooltip(WeatherBundle? weather, SystemStatsSnapshot stats)
    {
        string modePrefix = _gamingService.IsGamingModeActive ? "[GAMING] " : "";
        string tip = weather != null
            ? $"{modePrefix}DruTo • {WmoWeatherHelper.FormatTemp(weather.Current.TemperatureC, _settingsService.Current.TempUnit)} • {stats.ConnectionShortBadge}\n↓{stats.DownloadFormatted} ↑{stats.UploadFormatted}"
            : $"{modePrefix}DruTo • {stats.ConnectionShortBadge}\n↓{stats.DownloadFormatted} ↑{stats.UploadFormatted}";

        if (tip.Length > 62) tip = tip[..62];
        _trayIcon.Text = tip;
    }

    private void ShowTrayNotification(string title, string message, Forms.ToolTipIcon icon)
    {
        try { _trayIcon.ShowBalloonTip(4500, $"DruTo — {title}", message, icon); } catch { }
    }

    private void ApplyPillVisibility(AppSettings s)
    {
        bool hideForGaming = _gamingService.IsGamingModeActive && s.GamingAutoHideTaskbarPill;
        if (s.ShowTaskbarPill && !hideForGaming)
        {
            if (!_pillWindow.IsVisible) _pillWindow.Show();
            _pillWindow.ApplyBackdrop();
            _pillWindow.PositionFromSettings();
        }
        else if (_pillWindow.IsVisible)
        {
            _pillWindow.Hide();
        }
    }

    private void ToggleFlyout(double? anchorLeft)
    {
        if (_flyoutWindow.IsVisible) _flyoutWindow.Hide();
        else _flyoutWindow.ShowAtAnchor(anchorLeft);
    }

    private void PopOutMiniShelf()
    {
        _miniShelfWindow ??= new MiniShelfWindow(_shelfService);
        _miniShelfWindow.Show();
        _miniShelfWindow.Activate();
    }

    private async void LaunchScreenOcr()
    {
        _flyoutWindow.Hide();
        await Task.Delay(180);

        var overlay = new ScreenOcrOverlayWindow();
        if (overlay.ShowDialog() == true && overlay.CroppedResult != null)
        {
            using var cropped = overlay.CroppedResult;
            string text = await OcrAndCaptureService.ExtractTextFromBitmapAsync(cropped);
            if (!string.IsNullOrWhiteSpace(text))
            {
                _clipboardService.CopyText(text);
                _musicService.PlaySfx(UiSfxKind.Chime);
                ShowTrayNotification("Text Extracted (OCR)", "Copied extracted screen text to your clipboard!", Forms.ToolTipIcon.Info);
            }
            _flyoutWindow.ToolboxTabView.ShowOcrText(text);
            _flyoutWindow.SelectTab("Toolbox");
            _flyoutWindow.ShowAtAnchor(null);
        }
    }

    private async void LaunchColorPicker()
    {
        _flyoutWindow.Hide();
        await Task.Delay(180);

        var overlay = new ColorPickerOverlayWindow();
        if (overlay.ShowDialog() == true && overlay.PickedColor != null)
        {
            _clipboardService.CopyText(overlay.PickedColor.Hex);
            _musicService.PlaySfx(UiSfxKind.Chime);
            _flyoutWindow.ToolboxTabView.ShowPickedColor(overlay.PickedColor);
            ShowTrayNotification("Color Picked", $"Copied {overlay.PickedColor.Hex} ({overlay.PickedColor.Rgb}) to clipboard!", Forms.ToolTipIcon.Info);
            _flyoutWindow.SelectTab("Toolbox");
            _flyoutWindow.ShowAtAnchor(null);
        }
    }

    private void SyncRgbToTheme(AppSettings s)
    {
        switch (s.Theme)
        {
            case ThemePreset.Cyberpunk:
                _rgbService.ApplyProfile("gaming");
                break;
            case ThemePreset.AnimeSakura:
                _rgbService.ApplyProfile("anime_sakura");
                break;
            case ThemePreset.CarRacing:
                _rgbService.ApplyProfile("car_racing");
                break;
            default:
                string hex = s.UseThemeDefaultAccent ? ThemeService.GetThemeDefaultAccent(s.Theme) : s.AccentHex;
                _rgbService.SetColor(null, null, hex);
                break;
        }
    }

    private void ExitApplication()
    {
        try { _ipcCts?.Cancel(); } catch { }
        if (_hotkeyHost != null)
        {
            foreach (int id in new[] { HotkeyClipboardId, HotkeyGamingId, HotkeyOcrId, HotkeyColorId, HotkeyAlwaysOnTopId, HotkeyBrightUpId, HotkeyBrightDownId })
                Win32Helper.UnregisterHotKey(_hotkeyHost.Handle, id);
            _hotkeyHost.Dispose();
        }
        _weatherTimer?.Stop();
        _rgbReactive?.Dispose();
        _rgbHttpBridge?.Dispose();
        _rgbService?.Dispose();
        _taskbarStyleService?.Dispose();
        _laptopService?.Dispose();
        _brightnessService?.Dispose();
        _gamingService?.Dispose();
        _monitorService?.Dispose();
        _powerService?.Dispose();
        _pomodoroService?.Dispose();
        _musicService?.Dispose();
        _clipboardService?.Dispose();

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _currentTrayIcon?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }
}
