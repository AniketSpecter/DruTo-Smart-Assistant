<div align="center">
  <img src="Assets/Brand/druto_logo.png" alt="DruTo Smart Assistant Logo" width="144" height="144" />
  <h1>DruTo Smart Assistant</h1>
  <p><strong>A fast, open-source, all-in-one Windows 11 Fluent Glass Taskbar Weather, Internet Telemetry, Gaming Mode HUD, Universal Display Studio, Laptop Control &amp; Dynamic RGB Suite — crafted by Aniket.</strong></p>

  <p>
    <a href="https://github.com/AniketSpecter/DruTo-Smart-Assistant/releases/latest"><img src="https://img.shields.io/badge/Version-3.1.2-00F0FF?style=for-the-badge" alt="Version 3.1.2" /></a>
    <a href="https://github.com/AniketSpecter/DruTo-Smart-Assistant/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/AniketSpecter/DruTo-Smart-Assistant/ci.yml?branch=main&style=for-the-badge&label=CI%20Build" alt="CI Build" /></a>
    <img src="https://img.shields.io/badge/Windows%2011-x64-0078D4?style=for-the-badge&logo=windows11" alt="Windows 11 x64" />
    <img src="https://img.shields.io/badge/.NET%208-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet" alt=".NET 8 WPF Native" />
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge" alt="MIT License" /></a>
    <a href="CONTRIBUTING.md"><img src="https://img.shields.io/badge/PRs-Welcome-FF6BB5?style=for-the-badge" alt="PRs Welcome" /></a>
  </p>

  <p>
    <a href="#why-druto-benefits">Benefits</a> •
    <a href="#how-it-works">How It Works</a> •
    <a href="#complete-feature-suite">Features</a> •
    <a href="#10-themes--full-customization">Themes &amp; Inputs</a> •
    <a href="#installation-guide">Install</a> •
    <a href="#documentation-index">Docs</a> •
    <a href="#contributing">Contribute</a>
  </p>
</div>

---

## Why DruTo? (Benefits)

*"DruTo"* means **fast / swift**. Most Windows 11 PCs end up running 6–8 disconnected background tools (Windows Widgets full of news ads, a separate net-speed monitor, MSI Afterburner + RTSS, Monitorian, Dropover/PowerToys, plus 3 vendor RGB suites like Polychrome, Armoury Crate & G HUB) that eat **600 MB – 1.5 GB of RAM** and fight over hardware.

**DruTo Smart Assistant** unifies everything into **one native C# (.NET 8 WPF) app running at ~82 MB RAM** — zero ads, zero telemetry, zero mandatory cloud accounts, anti-cheat safe, and **100% customizable** (every module, sound, theme, avatar, and overlay can be toggled off).

| Capability | Stock Windows 11 + Separate Vendor Apps | DruTo Smart Assistant v3.0 |
| :--- | :--- | :--- |
| **Memory Footprint** | 600 MB – 1.5 GB across 6+ background apps | **~82 MB RAM** (native .NET 8 WPF, lazy-loaded views, frozen brushes) |
| **Taskbar Weather & AQI** | MSN news feed, ads, tracking, limited AQI | **Open-Meteo (free, no key)** + US AQI (`PM2.5/PM10/O₃/NO₂`) + instant boot cache |
| **Live Net Speed & Data Tracker** | Not built into Windows 11 taskbar | **Live `↓`/`↑` speed**, Wi-Fi SSID/Signal & Ethernet link, **Wi-Fi vs. Ethernet daily/monthly data tracker** |
| **In-Game FPS, GPU & CPU HUD** | Requires RTSS DLL injection (can trigger anti-cheats) or heavy overlays | **Anti-cheat-safe Windows ETW DXGI FPS/1% Low + native `nvml.dll` GPU + Ryzen/Intel CPU °C** |
| **Multi-Vendor PC RGB Control** | 3–4 conflicting vendor suites (Polychrome, Armoury Crate, G HUB) | **1 unified RGB Studio** (invisible managed OpenRGB SDK + `1.5s` motherboard safety guard + **n8n AI Agent REST API**) |
| **External Monitor Brightness** | Physical monitor buttons or separate app | **Native DDC/CI (`dxva2.dll`) slider on Home** + optional Night Auto-Dim schedule |
| **Daily Productivity Utilities** | Scattered across multiple tools | **File Drop Shelf**, Clipboard/Snippets, Offline OCR, Magnifier Color Picker, Caffeine, Pomodoro, Converters, QR |
| **Windows Boot Experience** | UAC prompts or missing admin sensors | **Silent UAC-Free Admin Boot (`--minimized`)** via Task Scheduler — or Standard Boot / Off |
| **Privacy & Licensing** | Closed-source, telemetry, ads | **100% Open Source (MIT)** — local JSON storage, zero tracking, community contributions welcome |

---

## How It Works

DruTo talks directly to official **Windows 11 Win32 / WinRT APIs** and hardware-safe drivers — with no Electron browser engine, no game DLL hooks, and no raw SMBus/I2C register hacks:

```mermaid
flowchart LR
    Pill["Floating Taskbar Pill<br/>&amp; System Tray"] <--> Core["DruTo Core Engine<br/>(.NET 8 WPF • ~82 MB RAM)"]
    Flyout["Fluent Left-Rail<br/>Bento Flyout Hub"] <--> Core
    HUD["Click-Through Gaming HUD<br/>&amp; FPS Crosshair"] <--> Core

    Core --> Net["Win32 Native APIs<br/>WLAN • DDC/CI • CoreAudio<br/>Clipboard • Hotkeys • Caffeine"]
    Core --> WinRT["Windows 11 WinRT<br/>Offline OCR • SMTC Now Playing"]
    Core --> Game["Gaming Sensors<br/>nvml.dll • LibreHardwareMonitor<br/>Windows ETW DXGI FPS"]
    Core --> Weather["Open-Meteo API<br/>(Free Weather &amp; AQI + Cache)"]
    Core <--> OpenRGB["Managed Headless OpenRGB<br/>(127.0.0.1:6742 + 1.5s Guard)"]
    Agent["n8n AI Agent / Scripts"] <-->|"HTTP + X-API-Key<br/>127.0.0.1:8765"| Core
```

> Deep technical dive: Read **[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)** for the full Win32/WinRT/ETW breakdown, startup IPC sequence, and memory optimizations.

---

## Complete Feature Suite

### 1. Built-In Translucent Taskbar Studio & 7 Floating Widget Styles
- **Built-In TranslucentTB Engine (Taskbar Studio Tab):** Style Windows 11 taskbars across all monitors with **Clear (100% Transparent)**, **Blur**, **Acrylic**, **Opaque**, or **Normal**, with dynamic **Per-State Styles** (*Desktop*, *Window Maximized*, *Start/Search Open*, *Battery Saver*), 6 one-click presets, **Theme-Accent Tint Sync**, safe default restore on exit, and conflict detection.
- **7 Floating Widget Styles:** Choose from **Fluent Glass**, **Dynamic Island**, **Borderless Clear** (blends directly into a translucent taskbar), **Cyber Neon HUD**, **Accent Gradient**, **Frosted Light**, and **Minimal Chip** — switchable from Taskbar Studio, Settings, or right-click on the pill.
- **Never Hides Behind the Taskbar:** Instant Win32 `EVENT_SYSTEM_FOREGROUND` re-raise hook + real taskbar geometry + optional **Above Taskbar** placement.
- Shows live **Vector Weather + AQI**, **Wi-Fi / Ethernet badge**, **`↓`/`↑` Net Speed**, optional **Today's Data Used**, **CPU/RAM %**, **Scroll-Wheel Master Volume**, **Drag & Drop to File Shelf**, **Fullscreen Auto-Hide**, and live **Temperature System Tray Icon**.

### 2. Weather & Air Quality Pro (Open-Meteo — Free, Zero API Key)
- Multi-color custom vector weather artwork, **Auto GPS/IP** or **Manual City Search + Saved Favorites**.
- Full **US AQI Radial Gauge** + `PM2.5`, `PM10`, `Ozone (O₃)`, and `NO₂` breakdown.
- 24-hour hourly forecast strip, 7-day temperature range bars, humidity, wind, UV, pressure, visibility, sunrise/sunset.
- Configurable Windows **Rain, High Heat, and Unhealthy AQI alerts** + instant offline boot cache (`weather_cache.json`).

### 3. Network Intelligence, Internet Data Usage & PC Telemetry
- **Active Connection Intelligence:** Native Windows `wlanapi.dll` detects exact **Wi-Fi SSID + Signal % + Mbps** or **Ethernet Link Speed**, Local IP, and live **Ping (`1.1.1.1`)**.
- **Persistent Internet Data Tracker:** Real-time `↓`/`↑` graph, peak speeds, **Session / Today (Wi-Fi vs. Ethernet split) / This Month** totals, **Monthly Data Cap** bar, and **7-Day usage chart**.
- **PC Telemetry:** Circular radial gauges for **CPU %**, **RAM %**, and **Disk %**, drive space bars, **Top 5 Resource-Hungry Apps** (with 1-click End Task, paused when hidden), and **1-Click Trim Unused RAM**.

### 4. `[Normal Mode | Gaming Mode]` + Click-Through In-Game HUD
- Switch anytime via the flyout header pill, **🎮 Gaming** tab, Tray menu, **`Ctrl + Shift + G`**, or **Auto Game Detection**.
- **Zero-Injection Hardware Telemetry:** Direct **NVIDIA NVML (`nvml.dll`)** GPU Temp, Load %, VRAM, Clocks, Watts & Fan %; **LibreHardwareMonitor** Ryzen/Intel CPU Package Temp & Clocks; and **anti-cheat-safe Windows ETW DXGI Live FPS, 1% Low FPS & Frametime (ms) Graph**.
- **3 Click-Through HUD Layouts** (`Pro HUD`, `Compact Stack`, `Micro Bar`) + optional **Center-Screen Crosshair** (`Cross`, `Dot`, `Circle + Dot`).
- **6 Toggleable Game Boosters:** High-Performance Power Plan, Auto-Hide Taskbar Pill, Auto-Mute Ambient Music, Silence Notifications (DND), Pre-Game RAM Trim, and GPU/CPU Thermal Overheat Alerts.

### 5. Dynamic RGB Studio & Built-In n8n AI Agent REST API
- **Invisible Managed OpenRGB Engine:** Auto-launches OpenRGB headless in the background (`127.0.0.1:6742`) and closes it cleanly on exit — no separate RGB window needed.
- **Dynamic Glowing Hardware Avatars:** Auto-detects Motherboards, ARGB Coolers, Keyboards, Mice, GPUs, DRAM, and LED strips, dynamically showing each device's supported modes and zones.
- **Hardware Safety Guards:** Built-in `1.5s` motherboard write cooldown (`HTTP 429`), `#RRGGBB` regex validation (`422`), strict supported-mode validation (`400`), and **USB Direct-only** Screen Ambilight & Audio Pulse reactive lighting.
- **Local REST API (`http://127.0.0.1:8765`)** with `X-API-Key` auth + ready-to-import **[n8n/rgb_agent_workflow.json](n8n/rgb_agent_workflow.json)**.

### 6. Universal Display Studio (LG, Sony, Creo, ASUS, Dell, Samsung & Laptop Panels)
- **Auto-Detects Any Monitor via EDID:** Displays real brand badges & glowing custom **Monitor Avatars** for **LG UltraGear/Gaming**, **Sony INZONE/Bravia**, **Creo/Kreo**, **ASUS ROG/TUF**, **Dell/Alienware**, **Samsung Odyssey**, **BenQ**, **MSI**, **Gigabyte**, and **Laptop Internal Panels (WMI)**.
- **Full Hardware DDC/CI Control:** Brightness, Contrast, Sharpness, Color Temp Presets, RGB Gains, 1-Click **Input Source Switcher (`DP/HDMI/USB-C`)**, Built-in Monitor Speaker Volume, DPMS Standby, plus brand gaming extensions (**LG `0xF4` Game Mode, `0xF5` Overdrive, `0xF6` Black Stabilizer, `0xF7` FreeSync**; **Sony/ASUS/Dell/BenQ** presets).
- **Universal Software Eye-Care + Live Hz Switcher:** Per-monitor Kelvin Warmth (`2700K–6500K`), Ultra-Dim (`25%–100%`), Gamma calibration, Smart Night Schedule, Live **Refresh Rate (Hz)** switching, Linked Brightness Sync with offsets, 5 built-in + unlimited **Custom Display Profiles** synced with Gaming Mode, **VCP Hardware Bus Scanner (`0x10–0xFE`)**, and **Custom VCP Control Builder**.

### 7. Universal Laptop Control Center (Lenovo, HP, ASUS, Dell, Acer, MSI) & Productivity Suite
- **Battery Health & Smart Auto-Pilot:** Exact WMI Design vs. Full Capacity (mWh), Health/Wear %, live Watts/Voltage/Cycles, 80% Charge Guard Alert, 1-Click **Windows Battery Report**, **Windows 11 Power Slider** (*Efficiency / Balanced / Best Performance*), Quiet CPU Thermal Cap, **Lid-Close External Monitor Dock Mode**, **AC ↔ Battery Auto-Pilot** (Auto 60Hz + Eco + Dim on battery → Max Hz on AC), and safe **Lenovo GameZone WMI** thermal/WinKey/Touchpad/Overdrive controls (inspired by *Lenovo Legion Toolkit*, *G-Helper*, and *OmenMon*).
- **Audio, Now Playing & Offline Ambient Synth Music:** Windows SMTC Now Playing controls, 1-click Output Switcher, Per-App Volume Mixer, plus 4 procedural stereo **Ambient Soundtracks** (*Anime Lo-Fi*, *Cyberpunk Synthwave*, *Car Racing Turbo*, *Focus Rain*, or custom `.mp3`/`.wav`) & toggleable UI SFX.
- **File Drop Shelf ("Parking Lot"):** Drag-and-drop holding tray + Pop-Out Mini Shelf + 1-click **Zip All to Desktop**.
- **Clipboard & Snippets (`Ctrl+Alt+V`):** Searchable clipboard history, plain-text copy, and persistent pinned snippets.
- **Caffeine, Pomodoro Focus & Power Timer:** Keep-Awake presets, 25m/5m Focus timer, Power Plan switcher, and Shutdown/Restart/Sleep/Lock countdowns.
- **All-in-One Toolbox:** Offline **Windows 11 Screen OCR (`Ctrl+Alt+O`)**, **Magnifier Color Picker (`Ctrl+Alt+C`)**, **Auto-Saved Scratchpad**, **Unit & Currency Converters**, **World Clocks**, **Image Compressor/Converter**, and **Offline QR Generator**.

---

## 16 Themes, Custom Palette Builder & Full Personalization

Every visual element, module, logo style, user greeting, sound, threshold, and overlay has a dedicated toggle or control inside the searchable **⚙ Settings** tab — plus **Auto-Detected User Greeting** (Microsoft Account name, email prefix like `ac@outlook.com` → `Ac`, Windows username, or PC name with `{name}`, `{pc}`, `{user}`, `{timeofday}` templates), **Adaptive Brand Logo Styles** (*Original*, *Accent-Tinted*, *Monochrome*, *Hidden*), **Custom Hex Theme Builder**, **1-Click Zen Mode**, and **1-Click Full Backup / Restore (`DruTo_Backup_*.json`)**.

Includes **16 Built-in Themes**: `Windows Auto`, `Cyberpunk`, `Anime Sakura`, `Car Racing`, `Sunset Synthwave`, `Emerald Matrix`, `Fluent Dark`, `Fluent Light`, `Midnight Glass`, `AMOLED Pure`, `Nord Frost`, `Dracula`, `Ocean Aqua`, `Rose Gold`, `Mono Slate`, and `Custom`.

| Theme | Style | Default Accent |
| :--- | :--- | :---: |
| **Windows Auto** | Syncs dynamically with Windows 11 Light/Dark mode | Auto |
| **Cyberpunk** *(Default)* | Deep neon night with cyan/magenta edge accents | `#00F0FF` |
| **Anime Sakura** | Twilight violet & soft sakura pink companion HUD | `#FF6BB5` |
| **Car Racing** | Apex carbon charcoal with crimson & RPM amber | `#FF2E3B` |
| **Sunset Synthwave** | Outrun plum with coral & fuchsia gradients | `#FF7A59` |
| **Emerald Matrix** | Zero-day dark emerald & mint terminal glow | `#10B981` |
| **Fluent Dark / Light** | Authentic Windows 11 Mica/Acrylic dark & light palettes | `#60CDFF` / `#0078D4` |
| **Midnight Glass** | Deep navy glass with ocean cyan highlights | `#38BDF8` |
| **AMOLED Pure** | True pitch-black stealth contrast | `#A855F7` |

> Every single UI input, slider, toggle, threshold, and `settings.json` property is documented in **[docs/CUSTOMIZATION_GUIDE.md](docs/CUSTOMIZATION_GUIDE.md)**.

### Global Keyboard Shortcuts

| Shortcut | Action |
| :--- | :--- |
| `Ctrl + Shift + G` | Toggle **Normal Mode / Gaming Mode** (HUD & Boosters) |
| `Ctrl + Alt + V` | Open **Clipboard History & Pinned Snippets** |
| `Ctrl + Alt + O` | Instant **Screen Text Extractor (Offline Windows OCR)** |
| `Ctrl + Alt + C` | Instant **Screen Color Picker (Magnifier Loupe)** |
| `Ctrl + Win + T` | **Pin / Unpin Active Window Always-On-Top** |
| `Ctrl + Alt + ↑ / ↓` | **Step Brightness ±10% Across All Connected Monitors** |

---

## Installation Guide

### Option 1: Official Windows 11 Installer *(Recommended)*
1. Download **`DruToSmartAssistant_Setup_v3.0.0.exe`** from the **[Releases Page](https://github.com/AniketSpecter/DruTo-Smart-Assistant/releases/latest)**.
2. Run the installer (requires Windows 11 x64 and [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) if not already installed).
3. Keep **"Run silently at Windows boot with Full Gaming/RGB Sensors (Zero UAC Prompt)"** checked to boot silently into your taskbar with full CPU Temp, Live FPS & RGB sensors automatically.

### Option 2: Portable ZIP (No Install)
1. Download **`DruToSmartAssistant_Portable_v3.0.0.zip`** from Releases.
2. Extract anywhere and run `DruToSmartAssistant.exe`.
3. Configure startup anytime inside **⚙ Settings → Windows Boot & Backup**.

### Option 3: Enable Live Hardware RGB & n8n AI Agent *(Optional)*
Install the open-source OpenRGB driver engine once — DruTo will manage it invisibly in the background:
```powershell
winget install --id OpenRGB.OpenRGB -e
```
See **[docs/RGB_AND_N8N_GUIDE.md](docs/RGB_AND_N8N_GUIDE.md)** for full hardware troubleshooting (Logitech Dynamic Lighting, ASRock ARGB zone resizing), REST API examples, and importing [`n8n/rgb_agent_workflow.json`](n8n/rgb_agent_workflow.json).

### Option 4: Build From Source (Developers)
**Prerequisites:** Windows 11 (x64), [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), and optionally [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install --id JRSoftware.InnoSetup -e --scope user`) for `Setup.exe`.

```powershell
# Clone the repository
git clone https://github.com/AniketSpecter/DruTo-Smart-Assistant.git
cd DruTo-Smart-Assistant

# Build & run locally in Release mode
dotnet run -c Release

# Build ReadyToRun Release + Portable ZIP + Inno Setup Setup.exe
powershell -ExecutionPolicy Bypass -File .\scripts\build_release.ps1 -Version 3.0.0
```

---

## Documentation Index

| Document | What You'll Find |
| :--- | :--- |
| **[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)** | Full system architecture diagram, Win32/WinRT/NVML/ETW internals, why RAM stays ~82 MB, privacy guarantees, and directory map |
| **[docs/CUSTOMIZATION_GUIDE.md](docs/CUSTOMIZATION_GUIDE.md)** | Complete catalog of every UI toggle, slider, dropdown, theme, hotkey, boot option, Zen Mode, backup format, and `settings.json` key |
| **[docs/RGB_AND_N8N_GUIDE.md](docs/RGB_AND_N8N_GUIDE.md)** | Hardware compatibility, Windows 11 RGB conflict fixes, motherboard safety guards, Local REST API reference, and n8n AI Agent setup |
| **[CHANGELOG.md](CHANGELOG.md)** | Full release history and v3.0.0 patch notes (also viewable in-app under **What's New**) |
| **[CONTRIBUTING.md](CONTRIBUTING.md)** | Developer setup, coding standards, hardware safety rules, and Pull Request workflow |
| **[SECURITY.md](SECURITY.md)** | Security policy, local API security model, and responsible vulnerability reporting |
| **[CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)** | Community standards for open-source contributors |

---

## Contributing

**DruTo Smart Assistant is open source under the [MIT License](LICENSE) — contributions of all sizes are welcome!**

Whether you want to add a new Fluent theme, support a new sensor/utility, localize the UI, improve documentation, or report a bug:
1. Read **[CONTRIBUTING.md](CONTRIBUTING.md)** (especially our non-negotiable **Hardware & Anti-Cheat Safety Rules**).
2. Fork the repo and create a feature branch (`git checkout -b feat/my-feature`).
3. Ensure a warning-free Release build (`dotnet build DruToSmartAssistant.csproj -c Release /p:TreatWarningsAsErrors=true`) — the same check enforced automatically by **[GitHub Actions CI](.github/workflows/ci.yml)**.
4. Open a Pull Request using our PR template or file an issue with our structured bug/feature forms!

---

<div align="center">
  Crafted with care by <strong>Aniket</strong> • Open Source under the <a href="LICENSE">MIT License</a>
</div>
