# DruTo Smart Assistant — Architecture & How It Works

This document explains **how DruTo Smart Assistant works internally**, which Windows 11 native APIs and hardware interfaces power every feature, how it keeps memory usage around **~82 MB RAM**, and how hardware and anti-cheat safety are enforced by design.

---

## 1. High-Level System Architecture

DruTo Smart Assistant is a **100% native Windows 11 C# (.NET 8 WPF)** desktop application — no Electron, no Chromium webview, no cloud telemetry, and no background Node/Python runtime.

```mermaid
flowchart TB
    subgraph UI["Presentation Layer (WPF Fluent Glass + Win32)"]
        Tray["System Tray Icon<br/>(Live Temp Badge + Quick Menu)"]
        Pill["Floating Taskbar Pill<br/>(Anti-Aliased Rounded Glass,<br/>Scroll Volume, Drag-and-Drop)"]
        Flyout["Fluent Left-Rail Flyout Hub<br/>(Lazy-Loaded Bento Views +<br/>DPI-Synced Rounded Clip Region)"]
        HUD["Click-Through Gaming HUD<br/>(Pro / Compact / Micro +<br/>Frametime Graph & Crosshair)"]
        Overlays["Fullscreen Overlays<br/>(Screen OCR Snip, Magnifier Color Picker,<br/>Pop-Out Mini File Shelf)"]
    end

    subgraph Core["Application Services Layer (C# / .NET 8)"]
        Settings["SettingsService<br/>(%APPDATA%\\DruToSmartAssistant\\settings.json)"]
        Theme["ThemeService<br/>(10 Themes + Frozen Brushes)"]
        Weather["WeatherService<br/>(Open-Meteo + Boot Cache)"]
        Monitor["SystemMonitorService<br/>(WLAN, Net Speed, Data Tracker, CPU/RAM/Disk)"]
        Gaming["GamingModeService<br/>(Auto-Detect, Boosters, Thermal Alerts)"]
        Audio["AudioService + MediaControlService +<br/>SoundAndMusicService (NAudio Synth)"]
        Display["MonitorBrightnessService<br/>(DDC/CI + Night Auto-Dim)"]
        Tools["ClipboardService + FileShelfService +<br/>PowerCaffeine + Pomodoro + Ocr/Utility"]
        RGB["RgbService + RgbProfileService +<br/>RgbReactiveService + RgbHttpBridgeService"]
        IPC["Named-Pipe IPC & Global Hotkeys<br/>(Single-Instance Wake + 5 Shortcuts)"]
    end

    subgraph OS["OS, Hardware & External Interfaces"]
        Win32["Win32 P/Invoke<br/>(user32, dwmapi, gdi32, kernel32,<br/>wlanapi, dxva2, psapi)"]
        WinRT["Windows 11 WinRT<br/>(Windows.Media.Ocr,<br/>GlobalSystemMediaTransportControls)"]
        Sensors["Hardware Telemetry<br/>(nvml.dll, LibreHardwareMonitorLib,<br/>Windows ETW DXGI Present)"]
        CoreAudio["Windows CoreAudio<br/>(NAudio + IPolicyConfig COM)"]
        OpenRGB["Managed Headless OpenRGB SDK<br/>(TCP 127.0.0.1:6742)"]
        RestAPI["Local REST API Bridge<br/>(HTTP 127.0.0.1:8765 → n8n AI Agent)"]
        OpenMeteo["Open-Meteo Public APIs<br/>(Forecast, AQI, Geocoding)"]
    end

    UI <--> Core
    Weather --> OpenMeteo
    Monitor --> Win32
    Display --> Win32
    IPC --> Win32
    Tools --> Win32
    Tools --> WinRT
    Audio --> CoreAudio
    Audio --> WinRT
    Gaming --> Sensors
    RGB --> OpenRGB
    RestAPI <--> RGB
```

---

## 2. Startup Lifecycle, Single-Instance IPC & UAC-Free Boot

When DruTo launches (either manually or silently at Windows logon via `--minimized`), it runs through a deterministic, fast startup sequence:

```mermaid
sequenceDiagram
    participant User as Windows Boot / User Click
    participant App as App.xaml.cs
    participant Mutex as Global Named Mutex
    participant Pipe as Named Pipe (DruToSmartAssistant_IPC_Show)
    participant Cache as Local Disk Cache
    participant Bg as Background Engines

    User->>App: Launch DruToSmartAssistant.exe [--minimized]
    App->>Mutex: Acquire Global\DruToSmartAssistant_SingleInstance_Mutex
    alt Already Running
        App->>Pipe: Send "SHOW" to running instance
        App-->>User: Exit duplicate process silently
    else First Instance
        App->>Pipe: Start async NamedPipeServerStream listener
        App->>Cache: Load settings.json (auto-migrate legacy AniketTools data)
        App->>Cache: Load weather_cache.json (instant pill & tray temp!)
        App->>Bg: Start SystemMonitor, GamingMode, Clipboard, Music, RGB API & OpenRGB
        alt Launched with --minimized (Windows Boot)
            App-->>User: Stay silent in Taskbar Pill & System Tray
        else Manual Launch
            App-->>User: Open Flyout Hub to DefaultTab
        end
    end
```

### How UAC-Free Admin Windows Boot Works
Standard Windows Registry `Run` keys (`HKCU\...\Run`) cannot launch an app with elevated permissions (needed for Ryzen/Intel CPU Package temperatures via LibreHardwareMonitor and Windows ETW DXGI FPS events) without either failing or triggering a disruptive UAC popup on every login.

DruTo solves this cleanly using **Windows Task Scheduler**:
- **Task Name:** `DruToSmartAssistant_AutoStart`
- **Trigger:** `ONLOGON`
- **Privilege Level:** `/RL HIGHEST` (zero UAC prompt at logon)
- **Arguments:** `--minimized` (so the flyout never steals focus on startup — only the Taskbar Pill and System Tray icon appear)

Users who don't need elevated CPU/ETW sensors can choose **Standard Boot** (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) or **Off** at any time in **Settings → Windows Boot & Backup**.

---

## 3. How Every Subsystem Works Under the Hood

### 3.1 Floating Taskbar Pill & Fluent Flyout Glass (`Windows/`)
- **Anti-Aliased Rounded Pill (`TaskbarPillWindow`):** Uses a layered transparent WPF window (`AllowsTransparency="True"`, `CornerRadius="20"`) rather than Win32 `ACCENT_ENABLE_ACRYLICBLURBEHIND`, which historically painted dark square corners outside rounded WPF borders on Windows 11.
- **DPI-Synced Flyout Clip Region (`FlyoutHubWindow`):** Applies a Win32 `CreateRoundRectRgn` + `SetWindowRgn` clip scaled by current monitor DPI alongside Windows 11 dark backdrop framing so every corner stays razor-sharp at 100%, 125%, 150%, or 200% scaling.
- **Scroll-Wheel Volume:** Intercepts `MouseWheel` events over the pill and steps Windows Master Audio volume via `AudioService` (CoreAudio).
- **Drag-and-Drop onto Pill:** Accepts `DataFormats.FileDrop` directly on the taskbar pill and parks dropped paths into `FileShelfService`.
- **Fullscreen Auto-Hide:** Checks whether the active foreground window spans the full monitor dimensions (excluding desktop shell processes) and hides the pill during fullscreen games and videos.

### 3.2 Weather & Air Quality (`Services/WeatherService.cs`)
- Fetches live forecast, hourly/7-day series, and US AQI (`PM2.5`, `PM10`, `O₃`, `NO₂`) from **Open-Meteo** — completely free with zero API key or account required.
- **Auto Location** resolves coordinates via lightweight IP geolocation with graceful fallback to the user's saved manual city.
- **Instant Boot Cache (`weather_cache.json`):** Stores the last valid weather bundle locally so the taskbar pill and tray temperature icon display immediately on boot before the first network request finishes.
- **Vector Artwork (`Controls/VectorWeatherIcon.cs`):** Pure WPF vector paths mapped to WMO weather codes (day/night variants) for crisp rendering at every DPI.

### 3.3 Network Intelligence, Data Tracker & System Telemetry (`Services/SystemMonitorService.cs`)
- **Active Connection Detection:** Queries native Windows `wlanapi.dll` (`WlanEnumInterfaces` + `WlanQueryInterface`) to read live **Wi-Fi SSID**, **Signal Quality %**, and **Transmit Link Rate (Mbps)**, or falls back to `NetworkInterface` Ethernet link speed (`1 Gbps`, `2.5 Gbps`, etc.).
- **Live Bandwidth & Persistent Usage (`network_usage.json`):** Samples active adapter byte counters every second, computes real-time download/upload throughput, tracks peak rates, splits daily totals cleanly into **Wi-Fi vs. Ethernet**, and persists a rolling **7-day + monthly history** compared against the user's configurable **Monthly Data Cap**.
- **Latency Monitor:** Asynchronous ICMP ping to `1.1.1.1` (can be disabled in Settings).
- **CPU / RAM / Disk Telemetry:** Uses native `GetSystemTimes`, `GlobalMemoryStatusEx`, and `DriveInfo` instead of heavy WMI polling.
- **1-Click RAM Trim:** Calls Win32 `EmptyWorkingSet` across eligible user processes to reclaim standby working-set memory safely.

### 3.4 Gaming Mode, Live FPS & Hardware Sensors (`Services/GamingModeService.cs`)
- **NVIDIA GPU Telemetry (`Services/NvidiaNvmlService.cs`):** Directly P/Invokes `C:\Windows\System32\nvml.dll` (`nvmlInit_v2`, `nvmlDeviceGetTemperature`, `nvmlDeviceGetUtilizationRates`, `nvmlDeviceGetMemoryInfo`, `nvmlDeviceGetClockInfo`, `nvmlDeviceGetPowerUsage`, `nvmlDeviceGetFanSpeed`). Zero external MSI Afterburner / RTSS dependency.
- **CPU & Non-NVIDIA Fallback (`Services/HardwareSensorService.cs`):** Uses `LibreHardwareMonitorLib` (`Computer` with CPU/GPU sensors) to read AMD Ryzen / Intel Core package temperatures, boost clocks, and package watts.
- **Anti-Cheat-Safe Live FPS & 1% Low (`Services/FpsMonitorService.cs`):** Subscribes to the official Windows kernel ETW provider **`Microsoft-Windows-DXGI`** (`{CA11C036-0102-4A2D-A6AD-F03CFED5D3C9}`), listening for `Present` events (Event ID `42`) — the exact same read-only telemetry mechanism used by Intel PresentMon and Xbox Game Bar.
  - **Zero DLL injection**, **zero DirectX/Vulkan hooking**, **zero memory tampering** — completely safe with Vanguard, EAC, BattlEye, and VAC.
  - Computes real-time FPS, rolling 50-sample frametime graph (ms), and **1% Low FPS** (99th percentile slowest frametime delta).
- **Auto Game Detection:** Inspects foreground window process against known game executables *and* fullscreen borderless windows consuming `> 350 MB` RAM (excluding browsers, IDEs, media players, and shell windows), with hysteresis ticks to prevent flickering on `Alt+Tab`.
- **Click-Through Overlays (`GamingHudWindow`, `CrosshairOverlayWindow`):** When locked, sets Win32 `WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` so mouse clicks pass straight through into the game without ever stealing focus.

### 3.5 Dynamic RGB Studio & Local n8n REST API (`Services/Rgb*.cs`)
- **Invisible Managed Driver Architecture:** DruTo connects to the OpenRGB SDK over local TCP (`127.0.0.1:6742`) using `OpenRGB.NET`. If OpenRGB is installed locally and not running, `RgbService.EnsureServerRunningAndConnectAsync()` automatically launches `OpenRGB.exe --server --server-port 6742 --startminimized` hidden in the background and cleanly terminates its managed child process on exit.
- **Zero Raw Hardware Registers:** DruTo **never** contains raw SMBus, I2C, or WinRing0 register code. All hardware writes pass strictly through OpenRGB's validated controller layer.
- **Hardware Safety Guards:**
  1. **Motherboard Cooldown Guard:** Tracks last write timestamp per `Motherboard` device and enforces `RgbMotherboardCooldownSec` (default `1.5s`), returning `HTTP 429` with `retry_after` if spammed.
  2. **Strict Hex Validation:** Regex `^#[0-9A-Fa-f]{6}$` enforced before any SDK call (`HTTP 422` on invalid input).
  3. **Strict Mode Validation:** Validates requested mode names against the specific device's reported `Modes` list (`HTTP 400` on unsupported modes like sending `Direct` to an ASRock B550 Pro4).
  4. **USB Direct-Only Reactive RGB (`RgbReactiveService`):** Screen Ambilight (16×9 screen center downsample) and Audio Peak Pulse (`NAudio` `MasterPeakValue`) run at ~6 FPS (`160ms` interval) and strictly filter out `Motherboard` devices and any device lacking `Direct` mode.
- **Local REST API Bridge (`RgbHttpBridgeService`):** Embedded `System.Net.HttpListener` bound to `127.0.0.1:8765` with `X-API-Key` authentication (exempting `/health`) so local n8n AI Agents or scripts can control PC lighting safely.

### 3.6 Universal Display Studio (`Services/MonitorBrightnessService.cs`, `Services/DisplayVendorCatalog.cs`)
- **EDID Brand & Model Detection:** Correlates `EnumDisplayMonitors` + `EnumDisplayDevices` (`MONITOR\PNPXXXX\...`) with WMI `WmiMonitorID` (`ManufacturerName`, `UserFriendlyName`, `SerialNumberID`, `YearOfManufacture`) and `EnumDisplaySettings` (exact live resolution + all supported Hz refresh rates), plus WMI `WmiMonitorBrightness` for laptop internal panels.
- **2-Stage DDC/CI Hardware Control (`dxva2.dll`):**
  1. Parses the monitor's live MCCS 2.2 capabilities string (`GetCapabilitiesStringLength` + `CapabilitiesRequestAndCapabilitiesReply`) to discover exact supported VCP controls and dropdown options.
  2. Directly probes universal MCCS codes (`0x10` Brightness, `0x12` Contrast, `0x14` Color Temp, `0x16/18/1A` RGB Gains, `0x60` Input Source, `0x62` Speaker Volume, `0x87` Sharpness, `0x8A` Saturation, `0x8D` Mute, `0xD6` Power Mode, `0xDC` Display Mode) **plus** vendor-specific extensions (e.g., LG `0xF4` Game/Picture Mode, `0xF5` Overdrive, `0xF6` Black Stabilizer, `0xF7` FreeSync; Sony `0xE0`/`0xE2`/`0xE4`; ASUS/Dell/BenQ/Samsung/Creo).
- **Universal Software Eye-Care (`gdi32.dll` `SetDeviceGammaRamp`):** Independent per-monitor Kelvin Warmth (`2700K–6500K`), Ultra-Dim (`25%–100%`), and Gamma (`0.75–1.35`) with original gamma ramp capture and clean restoration on reset or exit.
- **Live Refresh Rate Switching (`ChangeDisplaySettingsEx`), Display Profiles & VCP Hardware Bus Scanner (`0x10–0xFE`):** Persisted in `%APPDATA%\DruToSmartAssistant\display_config.json`.

### 3.6b Universal Laptop & Power Control Engine (`Services/LaptopControlService.cs`)
- **OEM & Chassis Auto-Detection:** Inspects `Win32_ComputerSystem` + `Win32_SystemEnclosure` to identify Desktop PC vs. Laptop OEMs (**Lenovo Legion/IdeaPad/ThinkPad, HP OMEN/Victus, ASUS ROG/TUF, Dell/Alienware, Acer, MSI, Razer, Surface**).
- **Exact Battery Health & Telemetry (`root\wmi`):** Queries `BatteryStaticData`, `BatteryFullChargedCapacity`, `BatteryStatus`, and `BatteryCycleCount` for exact Design vs. Full Capacity (mWh), Health/Wear %, live Charge/Discharge Watts, Voltage, and Cycle Count, plus 1-click `powercfg /batteryreport`.
- **Windows 11 Power Slider & Universal Controls:** Uses `powrprof.dll` `PowerSetActiveOverlayScheme` (*Power Efficiency / Balanced / Best Performance*), `powercfg` CPU Max Processor State quiet thermal cap, Clamshell Lid-Close Dock Mode (`Do Nothing` on AC), and **Smart AC ↔ Battery Auto-Pilot** (automatic `60 Hz` / Efficiency / Dimming on battery, restoring max Hz on AC).
- **Safe OEM WMI Probing (Zero Unsafe Kernel Drivers):** Dynamically detects and exposes official ACPI/WMI classes such as Lenovo `LENOVO_GAMEZONE_DATA` (`SetSmartFanMode`, Win-Key Lock, Touchpad Lock, Panel Overdrive), HP `hpqBIntM`, ASUS `AsusAtkWmi_WMNB`, and Dell `DCIM_BIOSService`.

### 3.7 Audio, Now Playing & Procedural Ambient Music (`Services/AudioService.cs`, `MediaControlService.cs`, `SoundAndMusicService.cs`)
- **Default Audio Switching:** Uses CoreAudio `IPolicyConfig` COM interop + `NAudio` `MMDeviceEnumerator` for 1-click speaker/headphone switching and per-application `AudioSessionControl` volume sliders.
- **Now Playing Controls:** Uses Windows 11 WinRT `GlobalSystemMediaTransportControlsSessionManager` to display track title, artist, album art, and Play/Pause/Next/Previous for Spotify, Chrome, Edge, YouTube Music, VLC, etc.
- **Built-in Offline Synth Engine (`SoundAndMusicService`):** Zero bundled megabyte audio assets — generates real-time 44.1 kHz stereo procedural audio (`AnimeLoFi`, `CyberpunkSynth`, `RacingTurbo`, `FocusRain`) and short tactile UI SFX (`Click`, `Toggle`, `Chime`, `Bell`) in C# via `NAudio.Wave.ISampleProvider`, plus seamless looping for custom `.mp3`/`.wav` files.

### 3.8 Offline OCR, Color Picker, Clipboard, Shelf & Utilities
- **Screen Text Extractor (`Services/OcrAndCaptureService.cs`, `ScreenOcrOverlayWindow`):** Captures a screen region snip and feeds it straight into Windows 11's built-in offline **`Windows.Media.Ocr.OcrEngine`** — 100% local, zero cloud upload.
- **Color Picker (`ColorPickerOverlayWindow`):** Fullscreen live screenshot canvas with an interactive pixel-grid magnifier loupe outputting `HEX`, `RGB`, and `HSL`.
- **Clipboard History (`Services/ClipboardService.cs`):** Uses a native Win32 `AddClipboardFormatListener` (`WM_CLIPBOARDUPDATE`) hidden message window — zero polling overhead.
- **File Drop Shelf (`Services/FileShelfService.cs`):** Stores parked file paths, supports dragging out to any Windows app, Pop-Out Mini Shelf, and 1-click `.zip` bundling to Desktop via `System.IO.Compression`.
- **Caffeine (`Services/PowerCaffeineService.cs`):** Uses official Win32 `SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED)` — zero fake mouse jiggling.

---

## 4. Performance & Memory Architecture (~82 MB RAM)

Unlike Electron desktop utilities that easily consume 300–600 MB RAM, DruTo Smart Assistant runs at **~82 MB RAM** in live production (including OpenRGB integration, live telemetry, and Fluent Glass UI) thanks to six intentional optimizations:

1. **Lazy-Loaded Flyout Views:** Tab views (`WeatherView`, `MonitorView`, `GamingView`, `RgbStudioView`, `AudioView`, `ShelfView`, `ClipboardView`, `PowerView`, `ToolboxView`, `SettingsView`, `PatchNotesView`) are instantiated **on first visit** rather than all at startup.
2. **Idle Process-Polling Throttling:** Expensive `Process.GetProcesses()` scanning for the "Top 5 Apps" widget only runs when the Flyout Hub is actually open and viewing the Monitor tab.
3. **Frozen WPF Brushes & Gradients:** `ThemeService.ApplyTheme()` calls `.Freeze()` on every `SolidColorBrush` and `LinearGradientBrush`, making them immutable, thread-safe, and free of WPF dependency-property change-tracking overhead.
4. **Scaled Image Decoding:** Companion avatars and the brand logo use `BitmapImage.DecodePixelWidth = 128` + `.Freeze()`, cutting bitmap memory by >90% compared to full-resolution decoding.
5. **ReadyToRun (R2R) AOT Compilation:** Release builds compile with `-p:PublishReadyToRun=true` for instant cold startup.
6. **Zero-Polling Native Hooks:** Clipboard updates (`WM_CLIPBOARDUPDATE`), Global Hotkeys (`WM_HOTKEY`), Single-Instance Wake (`NamedPipeServerStream`), and FPS (`ETW` callback) are all event-driven.

---

## 5. Project Directory Map

```text
DruTo-Smart-Assistant/
├── App.xaml / App.xaml.cs          # App entry, DI wiring, Mutex/IPC, Tray, 5 Global Hotkeys
├── DruToSmartAssistant.csproj      # .NET 8 WPF x64 project & NuGet packages
├── Assets/
│   ├── Brand/                      # druto_logo.png (512px) & multi-size druto_logo.ico
│   └── Avatars/                    # Cyberpunk, Car Racing & Anime companion portraits
├── Controls/                       # Custom WPF vector controls (RadialGauge, VectorWeatherIcon, DeviceAvatarIcon)
├── Interop/                        # Win32Helper P/Invoke (SetWindowRgn, Hotkeys, Caffeine, WLAN, AlwaysOnTop)
├── Models/                         # AppSettings, WeatherModels, SystemStats, GamingTelemetry, RgbModels
├── Services/                       # Core background engines (18 modular services)
├── Views/                          # 12 Fluent Bento UserControls (Home, Weather, Monitor, Gaming, RGB, etc.)
├── Windows/                        # TaskbarPill, FlyoutHub, GamingHud, Crosshair, MiniShelf, OCR & Color Picker
├── n8n/                            # Ready-to-import rgb_agent_workflow.json for n8n AI Agents
├── installer/                      # Inno Setup 6 script (DruToSmartAssistant.iss)
├── scripts/                        # build_release.ps1 & publish_to_github.ps1
├── docs/                           # Architecture, Customization & RGB/n8n guides
└── .github/                        # Issue/PR templates & GitHub Actions CI workflow
```

---

## 6. Local Storage & Privacy Guarantee

All user data stays **100% on your PC** inside `%APPDATA%\DruToSmartAssistant\`:

| File | Contents |
| :--- | :--- |
| `settings.json` | All preferences, themes, hotkeys, favorites, snippets, scratchpad, and module toggles |
| `weather_cache.json` | Last fetched Open-Meteo bundle for instant offline boot display |
| `network_usage.json` | Persistent daily (Wi-Fi / Ethernet split) and monthly internet usage totals |
| `display_config.json` | Per-monitor nicknames, brightness offsets, hidden/custom VCP controls, and saved Display Profiles |
| `rgb_profiles.json` | Built-in and custom RGB lighting presets |
| `crash.log` | Local exception trace (only created if an unhandled error occurs) |

**Zero analytics, zero telemetry, zero ads, and zero cloud sync accounts.** Network calls are strictly user-facing: Open-Meteo (weather/AQI), optional live exchange rates, optional `1.1.1.1` ping, and optional GitHub Releases version check (all toggleable).
