# DruTo Smart Assistant — Complete Customization & Input Reference

Every single feature, visual effect, sound, taskbar pill segment, Gaming HUD metric, RGB behavior, and boot option in **DruTo Smart Assistant v3.0.0** can be customized or turned completely off.

All settings are stored locally in:
```text
%APPDATA%\DruToSmartAssistant\settings.json
```
*(Upgrading from legacy `AniketTools`? DruTo automatically migrates your `settings.json`, `network_usage.json`, and `rgb_profiles.json` on first launch.)*

---

## 1. Quick Master Controls

| Control | Where to Find It | What It Does |
| :--- | :--- | :--- |
| **Settings Search Bar** | Top of **⚙ Settings** tab | Live-filters settings cards by keyword (e.g., `theme`, `boot`, `pill`, `gaming`, `rgb`, `backup`, `hotkey`, `ddc`, `music`). |
| **Zen Mode (Turn Off Extras)** | Bottom of **⚙ Settings** tab | 1-click minimalist preset: disables ambient music, UI SFX, glow effects, animations, companion avatar, and switches to a clean distraction-free layout. |
| **Enable All & Reset** | Bottom of **⚙ Settings** tab | Re-enables all modules and restores factory v3.0 defaults cleanly. |
| **Export Full Backup** | **⚙ Settings → Windows Boot & Backup** | Bundles `settings.json`, `rgb_profiles.json`, and `network_usage.json` into a single portable `DruTo_Backup_*.json` file. |
| **Import Backup** | **⚙ Settings → Windows Boot & Backup** | Restores themes, locations, snippets, RGB profiles, and usage history from any exported backup file. |

---

## 2. Theme Studio (16 Built-In Themes + Custom Builder & Logo Styles)

Switch themes from **⚙ Settings → Theme Studio**, the **Home Dashboard → Switch Theme** button, or the **System Tray → Switch Theme** menu. Includes `WindowsAuto`, `Cyberpunk`, `AnimeSakura`, `CarRacing`, `SunsetSynthwave`, `EmeraldMatrix`, `FluentDark`, `FluentLight`, `MidnightGlass`, `Amoled`, **`NordFrost`**, **`Dracula`**, **`OceanAqua`**, **`RoseGold`**, **`MonoSlate`**, and **`Custom`** (any Background/Accent/Accent2 hex with automatic contrast text), plus **Brand Logo Style** (`BrandLogoStyle`: `Original`, `AccentTinted`, `White`, `Hidden`).

| Theme Enum (`Theme`) | Display Tag | Default Primary Accent | Secondary Accent | Auto-Matched Avatar |
| :--- | :--- | :---: | :---: | :--- |
| `WindowsAuto` | `WINDOWS 11 // AUTO SYNC` | Syncs Windows Light/Dark | `#0EA5E9` / `#818CF8` | Cyberpunk |
| `Cyberpunk` *(Default)* | `CYBERPUNK 2077 // NEON OS` | `#00F0FF` (Neon Cyan) | `#FF2A85` (Hot Magenta) | Cyberpunk Netrunner |
| `AnimeSakura` | `SAKURA ANIME // KAWAII HUD` | `#FF6BB5` (Sakura Pink) | `#A78BFA` (Violet) | Anime Girl Companion |
| `CarRacing` | `APEX RACING // TELEMETRY GT` | `#FF2E3B` (Racing Red) | `#FFB800` (RPM Amber) | Car Racing Hypercar |
| `SunsetSynthwave` | `SUNSET SYNTHWAVE // OUTRUN` | `#FF7A59` (Sunset Coral) | `#D946EF` (Fuchsia) | Cyberpunk Netrunner |
| `EmeraldMatrix` | `EMERALD MATRIX // ZERO-DAY` | `#10B981` (Matrix Green) | `#00F5D4` (Mint Cyan) | Cyberpunk Netrunner |
| `FluentDark` | `WINDOWS 11 // FLUENT DARK` | `#60CDFF` (Fluent Blue) | `#818CF8` (Indigo) | Cyberpunk Netrunner |
| `FluentLight` | `WINDOWS 11 // FLUENT LIGHT` | `#0078D4` (Windows Blue) | `#0EA5E9` (Sky Blue) | Cyberpunk Netrunner |
| `MidnightGlass` | `MIDNIGHT GLASS // DRUTO v3` | `#38BDF8` (Ocean Cyan) | `#6366F1` (Indigo) | Cyberpunk Netrunner |
| `Amoled` | `AMOLED PURE // STEALTH HUD` | `#A855F7` (Electric Purple) | `#22D3EE` (Cyan) | Cyberpunk Netrunner |

### Visual & Glass Input Controls

| UI Control | JSON Key | Type / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Auto-match Accent Color to Theme** | `UseThemeDefaultAccent` | `bool` | `true` | Automatically switches accent color when changing themes. |
| **Custom Accent Swatch** | `AccentHex` | `#RRGGBB` string | `"#00F0FF"` | Custom accent color used when `UseThemeDefaultAccent` is `false`. |
| **Windows 11 Frosted Acrylic Glass Blur** | `EnableAcrylicBlur` | `bool` | `true` | Enables frosted glass transparency depth on the flyout window. |
| **Neon Avatar & Accent Glow Effects** | `EnableGlowEffects` | `bool` | `true` | Toggles neon glow rings around companion avatar and active accents. |
| **Smooth Flyout & UI Micro-Animations** | `EnableAnimations` | `bool` | `true` | Toggles smooth transitions when opening flyout or switching tabs. |
| **Taskbar Pill Opacity** | `PillOpacity` | `0.45` – `1.00` | `0.88` | Controls background transparency of the floating taskbar pill. |
| **Flyout Opacity** | `FlyoutOpacity` | `0.60` – `1.00` | `0.90` | Controls background transparency of the main flyout hub. |

---

## 3. Windows Boot, Updates & Startup Behavior

| UI Control | JSON Key | Allowed Values | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Windows Boot Mode** | `BootMode` | `Off`, `StandardUser`, `AdminNoUacTask` | `Off` | `StandardUser` adds an `HKCU\Run` entry. `AdminNoUacTask` creates Task Scheduler job `DruToSmartAssistant_AutoStart` (`/RL HIGHEST`) for silent zero-UAC boot with full Ryzen CPU °C & ETW FPS sensors. |
| **Boot Silently (`--minimized`)** | `StartMinimizedOnBoot` | `bool` | `true` | Starts directly into the Taskbar Pill & System Tray without popping open the flyout window at logon. |
| **Auto-Check GitHub Releases** | `AutoCheckUpdates` | `bool` | `true` | Checks GitHub Releases asynchronously 5 seconds after startup and notifies when a newer version is available. |
| **Default Opening Tab** | `DefaultTab` | `"Home"`, `"Weather"`, `"Monitor"`, `"Gaming"`, `"RGB"`, `"Audio"`, `"Shelf"`, `"Clipboard"`, `"Power"`, `"Toolbox"`, `"Settings"`, `"PatchNotes"` | `"Home"` | Tab shown when DruTo is launched manually. |
| **Update Repository Slug** | `GitHubRepoSlug` | `owner/repo` string | `"AniketSpecter/DruTo-Smart-Assistant"` | GitHub repository checked by **What's New / Patch Notes**. |

---

## 4. Companion Avatar & Built-In Ambient Audio

| UI Control | JSON Key | Allowed Values / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Show Companion Avatar** | `ShowAvatar` | `bool` | `true` | Shows or hides the avatar portrait on the Home Dashboard hero card. |
| **Avatar Style** | `Avatar` | `AutoByTheme`, `Cyberpunk`, `CarRacing`, `AnimeGirl`, `CustomImage`, `None` | `AutoByTheme` | Choose a built-in companion portrait, match theme automatically, load your own PNG/JPG, or show the DruTo emblem. |
| **Custom Local Avatar Image** | `CustomAvatarPath` | File path string | `""` | Path selected via **Browse…** when `Avatar = CustomImage`. |
| **Greeting Name Source** | `GreetingName` | `Auto`, `FullAccountName`, `PcName`, `CustomName` | `Auto` | Auto-detects Microsoft Account first name → display name → email prefix (`ac@outlook.com` → `Ac`) → Windows username → PC name. |
| **Custom Name** | `CustomDisplayName` | String | `""` | Used when `GreetingName = CustomName`. |
| **Dashboard Greeting Template** | `CompanionGreeting` | String | `"Welcome back, {name}!"` | Supports `{name}`, `{pc}`, `{user}`, and `{timeofday}` dynamic tokens. |
| **Enable Built-in Ambient Music** | `EnableAmbientMusic` | `bool` | `false` | Master toggle for the built-in procedural stereo ambient soundtrack engine (also toggleable via top header Music button or Tray menu). |
| **Music Track Preset** | `MusicTrack` | `Off`, `AnimeLoFi`, `CyberpunkSynth`, `RacingTurbo`, `FocusRain`, `CustomFile` | `AnimeLoFi` | 4 zero-download synthesized soundtracks or loop any local `.mp3`/`.wav` file. |
| **Custom Music File Path** | `CustomMusicPath` | File path string | `""` | Local audio file looped seamlessly when `MusicTrack = CustomFile`. |
| **Ambient Music Volume** | `MusicVolume` | `0.00` – `1.00` | `0.35` | Independent playback volume for the ambient soundtrack. |
| **Enable Subtle UI Click & Chime SFX** | `EnableUiSounds` | `bool` | `true` | Master toggle for subtle tactile click, toggle, notification chime, and Pomodoro bell sounds. |
| **UI SFX Volume** | `UiSoundVolume` | `0.00` – `1.00` | `0.45` | Independent volume for UI sound effects. |

---

## 5. Floating Taskbar Pill Customization

| UI Control | JSON Key | Allowed Values / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Floating Widget Style (7 Styles)** | `PillStyle` | `FluentGlass`, `DynamicIsland`, `BorderlessClear`, `CyberNeon`, `AccentGradient`, `FrostedLight`, `MinimalChip` | `FluentGlass` | Choose between 7 modern widget designs (also switchable via right-click on the pill or in Taskbar Studio). |
| **Taskbar Pill Placement** | `PillPlacementMode` | `OnTaskbar`, `AboveTaskbar` | `OnTaskbar` | `OnTaskbar` uses a real-time Windows focus hook to stay raised above the taskbar; `AboveTaskbar` floats cleanly right over the bar so it is never covered. |
| **Built-In Translucent Taskbar** | `EnableTaskbarStyle`, `TaskbarDesktop`, `TaskbarMaximized`, `TaskbarStartMenu`, `TaskbarBatterySaver`, `TaskbarAutoThemeColor`, `TaskbarAllMonitors`, `TaskbarOverrideOtherTools` | Object / `bool` | `false` (off until enabled) | Full TranslucentTB-style engine supporting `Clear`, `Blur`, `Acrylic`, `Opaque`, and `Normal` per state across all monitors with automatic conflict detection and restore on exit. |
| **Lock Pill Position** | `LockPillPosition` | `bool` | `false` | Disables click-dragging so you cannot accidentally move the pill. |
| **Scroll Mouse Wheel for Volume** | `PillScrollVolume` | `bool` | `true` | Scroll up/down while hovering over the taskbar pill to change Windows Master Volume. |
| **Auto-Hide on Fullscreen** | `PillAutoHideFullscreen` | `bool` | `true` | Automatically hides the pill when watching fullscreen YouTube/movies or playing fullscreen games. |
| **Dock Position** | `PillDock` | `BottomLeft`, `BottomRight`, `FreeDrag` | `BottomLeft` | Snaps the pill to the left/right of the Windows 11 taskbar or lets you place it anywhere (`PillLeft`, `PillTop`). |
| **Density Preset** | `PillDensity` | `Minimal`, `Balanced`, `FullTelemetry` | `Balanced` | 1-click preset configuring how many live telemetry blocks appear on the pill. |
| **Pill: Live Vector Weather** | `PillShowWeather` | `bool` | `true` | Displays current weather icon + temperature + city/condition. |
| **Pill: Color-Coded AQI Badge** | `PillShowAqi` | `bool` | `true` | Shows US AQI pill badge color-coded from Good (green) to Hazardous (purple/maroon). |
| **Pill: Wi-Fi / Ethernet Indicator** | `PillShowConnection` | `bool` | `true` | Displays active connection badge (`Wi-Fi`, `ETH 1G`, etc.). |
| **Pill: Live Download / Upload Speed** | `PillShowNetSpeed` | `bool` | `true` | Displays real-time `↓` / `↑` KB/s or MB/s throughput. |
| **Pill: Today's Data Used Counter** | `PillShowTodayData` | `bool` | `false` | Displays cumulative internet data used today right on the taskbar. |
| **Pill: CPU & RAM Usage** | `PillShowCpuRam` | `bool` | `true` | Displays live CPU % and RAM % readouts. |

---

## 6. Weather, Display DDC/CI & Network Controls

| UI Control | JSON Key | Allowed Values / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Location Mode** | `LocationMode` | `Auto`, `Manual` | `Auto` | `Auto` detects location via GPS/IP; `Manual` uses `ManualLocation` or saved `FavoriteLocations`. |
| **Temperature Unit** | `TempUnit` | `Celsius`, `Fahrenheit` | `Celsius` | Applies across Weather tab, Home card, Taskbar Pill, and System Tray badge. |
| **Wind Speed Unit** | `WindSpeedUnit` | `Kmh`, `Mph` | `Kmh` | Applies to wind speed displays in Weather tab. |
| **Weather Refresh Interval** | `WeatherRefreshMinutes` | `5` – `120` (minutes) | `15` | Background Open-Meteo polling cadence. |
| **Enable Weather / AQI Alerts** | `EnableWeatherAlerts` | `bool` | `true` | Sends Windows tray alerts when thresholds below are crossed (auto-silenced in Gaming Mode if DND booster is enabled). |
| **Rain Probability Threshold (%)** | `RainAlertProbabilityThreshold` | `0` – `100` | `60` | Alerts when upcoming hourly precipitation probability ≥ value. |
| **Heat Alert Threshold (°C)** | `HeatAlertCelsiusThreshold` | Double (°C) | `38.0` | Alerts when ambient temperature ≥ value. |
| **AQI Alert Threshold** | `AqiAlertThreshold` | `0` – `500` | `150` | Alerts when US AQI ≥ value. |
| **Monthly Data Cap (GB)** | `MonthlyDataCapGb` | Double (GB) | `500.0` | Target used by the Monthly Data Usage progress bar in the Monitor tab. |
| **Enable Live Ping Monitor** | `EnablePingMonitor` | `bool` | `true` | Pings `1.1.1.1` for live latency readout in Home, Monitor, and Gaming HUD. |
| **External Monitor DDC/CI Brightness** | `EnableDdcBrightness` | `bool` | `true` | Shows hardware brightness slider + Display Studio shortcut on the Home Dashboard. |
| **Linked Multi-Monitor Brightness Sync** | `DisplayLinkBrightness` | `bool` | `false` | Syncs brightness changes across all monitors using each monitor's calibrated `LinkedBrightnessOffset` (`-30` to `+30%`). |
| **Sync Display Profile with Gaming Mode** | `DisplaySyncWithGamingMode` | `bool` | `true` | Auto-applies `DisplayGamingProfileName` (`"Gaming"`) in Gaming Mode and `DisplayNormalProfileName` (`"Coding"`) in Normal Mode. |
| **Global Display Brightness Hotkeys** | `EnableDisplayHotkeys` | `bool` | `true` | Enables `Ctrl + Alt + Up` (+10%) and `Ctrl + Alt + Down` (-10%) across all displays. |
| **Smart Night Eye-Care Schedule** | `EnableNightDimSchedule` | `bool` | `false` | Auto-dims to `NightDimBrightness` (`45%`) + `DisplayNightWarmthKelvin` (`4000K`) between `NightDimStartHour` (`21`) and `DisplayNightEndHour` (`6`), restoring `DayBrightness` (`85%`) & `6500K`. |
| **Laptop AC ↔ Battery Auto-Pilot** | `LaptopAutoSwitchOnBattery`, `LaptopAuto60HzOnBattery`, `LaptopAutoPowerModeOnBattery`, `LaptopAutoDimOnBattery` | `bool` | `true` | Automatically drops to 60 Hz, Power Efficiency, and `LaptopBatteryBrightness` (`55%`) on battery, restoring max Hz & AC settings when plugged in. |
| **Laptop Battery Charge Guard Alert** | `LaptopChargeLimitAlertEnabled` / `LaptopChargeLimitAlertPercent` | `bool` / `int` | `true` / `80` | Notifies when charging reaches your target health limit (e.g., 80%). |

---

## 7. `[Normal Mode | Gaming Mode]`, HUD & Crosshair Inputs

All Gaming inputs live in the **🎮 Gaming** tab and persist immediately to `settings.json`.

### Gaming Mode & Boosters

| UI Control | JSON Key | Default | Description |
| :--- | :--- | :--- | :--- |
| **Auto-Detect Fullscreen Games** | `AutoDetectGames` | `true` | Automatically enters Gaming Mode when a known game or heavy fullscreen app launches, and restores Normal Mode after exiting. |
| **Show Gaming HUD in Game Mode** | `ShowGamingHudInGameMode` | `true` | Displays the floating click-through telemetry overlay whenever Gaming Mode is active. |
| **High Performance Power Plan** | `GamingBoostHighPerfPower` | `true` | Switches Windows Power Plan to High Performance while gaming, restoring Balanced on exit. |
| **Auto-Mute Ambient Music** | `GamingAutoMuteAmbientMusic` | `true` | Pauses DruTo's built-in ambient music during games and resumes afterward. |
| **Silence Weather/Non-Critical Alerts** | `GamingSilenceNotifications` | `true` | Suppresses weather/AQI tray notifications while in Gaming Mode. |
| **Auto-Hide Taskbar Pill** | `GamingAutoHideTaskbarPill` | `true` | Hides the desktop taskbar pill during gaming sessions. |
| **Pre-Game RAM Trim** | `GamingAutoTrimRam` | `true` | Reclaims standby working-set RAM automatically when entering Gaming Mode. |
| **Thermal Overheat Alert** | `GamingThermalAlert` | `true` | Triggers a warning chime + optional Red RGB flash if GPU ≥ `GpuThermalAlertC` (`83°C`) or CPU ≥ `CpuThermalAlertC` (`88°C`). |

### Floating HUD Layout & Individual Metrics

| UI Control | JSON Key | Allowed Values / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **HUD Layout Style** | `GamingHudLayout` | `ProHud`, `CompactStack`, `MicroBar` | `ProHud` | Choose between full frametime graph + detailed telemetry, stacked compact bars, or a single horizontal strip. |
| **HUD Screen Corner** | `GamingHudCorner` | `TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`, `FreeDrag` | `TopLeft` | Snaps the HUD to any screen corner or persists custom `(GamingHudLeft, GamingHudTop)`. |
| **Lock HUD (Click-Through)** | `LockGamingHud` | `true` / `false` | `true` | When locked, mouse clicks pass transparently into the game (`WS_EX_TRANSPARENT`). Unlock to drag. |
| **HUD Opacity** | `GamingHudOpacity` | `0.40` – `1.00` | `0.86` | Overlay background opacity. |
| **HUD Scale** | `GamingHudScale` | `0.75` – `1.50` | `1.0` | Scales HUD typography and widgets for 1080p / 1440p / 4K monitors. |
| **Individual Metric Toggles** | `HudShowFps`, `HudShowFrametimeGraph`, `HudShowGpu`, `HudShowVram`, `HudShowGpuPowerFan`, `HudShowCpu`, `HudShowRam`, `HudShowNetworkPing`, `HudShowSessionTimer` | `bool` | All `true` | Turn any single line or graph on the Gaming HUD on or off independently. |

### Optional Center-Screen FPS Crosshair

| UI Control | JSON Key | Allowed Values / Range | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Enable Center-Screen Crosshair** | `EnableCrosshair` | `bool` | `false` | Renders a hardware-independent, click-through center-screen aiming crosshair in Gaming Mode. |
| **Crosshair Style** | `CrosshairStyle` | `Cross`, `Dot`, `CircleDot` | `Cross` | Vector geometry rendered at screen center. |
| **Crosshair Color** | `CrosshairColorHex` | `#RRGGBB` | `"#00FF88"` | High-contrast custom crosshair color. |
| **Crosshair Size (px)** | `CrosshairSize` | `6` – `40` | `16` | Pixel diameter/arm size of the crosshair. |

---

## 8. RGB Studio & Local n8n REST API Inputs

*(See **[RGB_AND_N8N_GUIDE.md](RGB_AND_N8N_GUIDE.md)** for full hardware setup, API payloads, and n8n workflow import instructions.)*

| UI Control | JSON Key | Default | Description |
| :--- | :--- | :--- | :--- |
| **Simulated Preview (Mock Mode)** | `RgbMockMode` | `true` *(auto-switches off once live OpenRGB connects)* | Safely preview RGB UI & REST API without hardware connected. |
| **OpenRGB Host / Port** | `OpenRgbHost` / `OpenRgbPort` | `"127.0.0.1"` / `6742` | Local OpenRGB SDK server address managed automatically by DruTo. |
| **OpenRGB Executable Path** | `OpenRgbExePath` | `""` *(auto-discovered)* | Optional manual override if `OpenRGB.exe` is in a custom folder. |
| **Motherboard Cooldown (sec)** | `RgbMotherboardCooldownSec` | `1.5` | Safety write cooldown (`0.2` – `10.0s`) protecting ASRock/motherboard controllers (`HTTP 429` if exceeded). |
| **Sync RGB with DruTo Theme** | `RgbSyncWithTheme` | `true` | Automatically aligns PC hardware RGB when switching DruTo themes. |
| **Sync RGB with Normal / Gaming Mode** | `RgbSyncWithGamingMode` | `true` | Switches hardware lighting between `RgbNormalProfileName` (`"coding"`) and `RgbGamingProfileName` (`"gaming"`). |
| **Thermal Warning Red Flash** | `RgbThermalWarningRed` | `true` | Applies `"alert_red"` profile if GPU/CPU crosses overheat threshold during Gaming Mode. |
| **USB Direct-Mode Reactive RGB** | `RgbReactiveMode` | `Off` (`Off`, `ScreenAmbilight`, `AudioPulse`) | Smooth ~6 FPS reactive lighting strictly targeting USB `Direct`-mode peripherals (never motherboards). |
| **Enable Local n8n REST API** | `RgbEnableRestApi` | `true` | Runs the embedded HTTP bridge at `http://{RgbApiHost}:{RgbApiPort}` (`127.0.0.1:8765`). |
| **REST API Auth Key** | `RgbApiKey` | `"aniket-rgb-local-key"` | Required in `X-API-Key` header for all `/devices`, `/color`, `/mode`, `/profiles`, `/profile/{name}`, and `/off` requests. |

---

## 9. Individual Module Visibility & Global Hotkeys

Every single left-rail module can be independently hidden or disabled in **⚙ Settings → Modules, Hotkeys & Master Controls**:

| Module Toggle | JSON Key | Default |
| :--- | :--- | :---: |
| Home Bento Dashboard | `EnableHomeModule` | `true` |
| Weather & AQI Pro | `EnableWeatherModule` | `true` |
| Network, Data Usage & System Monitor | `EnableMonitorModule` | `true` |
| Gaming Mode, FPS/GPU/CPU HUD & Crosshair | `EnableGamingModule` | `true` |
| RGB Studio (OpenRGB & n8n API) | `EnableRgbModule` | `true` |
| Display Studio (Universal Multi-Monitor DDC/CI & Eye-Care) | `EnableDisplayModule` | `true` |
| Taskbar Studio (Translucent Taskbar & 7 Widget Styles) | `EnableTaskbarModule` | `true` |
| Audio Mixer & Now Playing | `EnableAudioModule` | `true` |
| File Drop Shelf | `EnableShelfModule` | `true` |
| Clipboard & Snippets | `EnableClipboardModule` | `true` |
| Caffeine, Focus & Power Timer | `EnablePowerModule` | `true` |
| All-in-One Toolbox (OCR, Color, Notes, Utils) | `EnableToolboxModule` | `true` |

### System Tray, Clipboard & Hotkey Toggles

| UI Control | JSON Key | Default | Description |
| :--- | :--- | :---: | :--- |
| **Live Temperature Tray Badge** | `ShowTrayTemperature` | `true` | Renders color-coded current temperature directly onto the system tray icon. |
| **Auto-Capture Clipboard History** | `ClipboardCaptureEnabled` | `true` | Listens for text copies up to `MaxClipboardItems` (`50`). |
| **Enable Global Shortcuts** | `EnableGlobalHotkeys` | `true` | Master switch for all 5 Windows-wide hotkeys: `Ctrl+Shift+G` (Gaming Mode), `Ctrl+Alt+V` (Clipboard), `Ctrl+Alt+O` (Screen OCR), `Ctrl+Alt+C` (Color Picker), `Ctrl+Win+T` (Pin Active Window Always-On-Top). |
