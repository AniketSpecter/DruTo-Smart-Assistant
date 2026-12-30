<div align="center">
  <img src="Assets/Brand/druto_logo.png" alt="DruTo Smart Assistant Logo" width="128" height="128" />
  <h1>DruTo Smart Assistant</h1>
  <p><strong>A fast, modern, all-in-one Windows 11 Fluent Glass Taskbar Weather, Internet Telemetry, Gaming Mode HUD, External Monitor Brightness &amp; Dynamic RGB Control Suite — crafted by Aniket.</strong></p>

  <p>
    <img src="https://img.shields.io/badge/Version-3.0.0-00F0FF?style=for-the-badge" alt="Version 3.0.0" />
    <img src="https://img.shields.io/badge/Windows%2011-x64-0078D4?style=for-the-badge&logo=windows11" alt="Windows 11" />
    <img src="https://img.shields.io/badge/.NET%208-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet" alt=".NET 8 WPF" />
    <img src="https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge" alt="MIT License" />
  </p>
</div>

---

## Why DruTo Smart Assistant?

*"DruTo"* means **fast / swift**. DruTo Smart Assistant replaces bloated vendor suites and Windows 11's ad-filled weather widget with a single lightweight, privacy-first **Floating Taskbar Pill + System Tray + Fluent Bento Flyout Hub** — zero ads, zero telemetry, zero mandatory cloud accounts, and **100% customizable** (every module, theme, sound, and overlay can be turned on or off).

---

## Complete Feature Suite

### 1. Floating Taskbar Pill & System Tray
- **Crisp anti-aliased rounded pill** docked on your Windows 11 taskbar (`Bottom-Left`, `Bottom-Right`, or `Free Drag + Lock`).
- Shows live **Vector Weather + AQI**, **Wi-Fi/Ethernet badge**, **↓/↑ Net Speed**, optional **Today's Data Used**, **CPU/RAM %**, and **Caffeine / Music / File Shelf** indicators.
- **Scroll Mouse Wheel** over the pill to adjust Windows Master Volume.
- **Drag & Drop files** straight onto the pill to park them in the File Drop Shelf.
- **Auto-Hides automatically** when watching fullscreen videos or playing fullscreen games.
- **Live color-coded Temperature System Tray Icon**.

### 2. Weather & Air Quality Pro (Open-Meteo — Free, No API Key)
- Multi-color custom vector weather artwork, **Auto GPS/IP** or **Manual City Search + Saved Favorites**.
- Full **US AQI Radial Gauge** + `PM2.5`, `PM10`, `Ozone (O₃)`, and `NO₂` pollutant breakdown.
- 24-hour forecast cards, 7-day temperature range bars, humidity, wind, UV, pressure, visibility, sunrise/sunset.
- Configurable Windows **Rain, High Heat, and Unhealthy AQI alerts** + instant boot cache (`weather_cache.json`).

### 3. Network Intelligence, Internet Data Usage & PC Telemetry
- **Active Connection Detection:** Native Windows WLAN API shows exact **Wi-Fi SSID + Signal % + Mbps** or **Ethernet Link Speed**, Local IP, and live **Ping (`1.1.1.1`)** health.
- **Live Bandwidth & Persistent Data Tracker:** Real-time `↓`/`↑` speeds, peak speeds, dual-line gradient area graph, and persistent **Session / Today (split by Wi-Fi vs. Ethernet) / This Month** usage with a customizable **Monthly Data Cap** bar and **7-Day bar chart**.
- **System Telemetry:** Circular radial gauges for **CPU %**, **RAM %**, and **Disk %**, all drive usage bars, **Top 5 Resource-Hungry Apps** (sortable by RAM/CPU with 1-click **End Task**), and **1-Click Trim Unused RAM**.

### 4. `[Normal Mode | Gaming Mode]` + Click-Through In-Game HUD
- Switch anytime via the header pill, **🎮 Gaming** tab, Tray menu, **`Ctrl + Shift + G`**, or **Automatic Game Detection**.
- **Hardware Telemetry:** Native zero-overhead **NVIDIA NVML (`nvml.dll`)** GPU Temp, Load %, VRAM Used/Total, Core Clock, Watts & Fan %; **LibreHardwareMonitor** CPU Package Temp & Clocks; and **anti-cheat-safe Windows ETW DXGI Live FPS, 1% Low FPS & Frametime (ms) Graph** (zero DLL injection).
- **Click-Through Floating HUD (`Pro HUD`, `Compact Stack`, `Micro Bar`)** + optional **Center-Screen FPS Crosshair** (`Cross`, `Precision Dot`, `Circle + Dot`).
- **6 Toggleable Game Boosters:** Auto High-Performance power plan, Auto-Hide Taskbar Pill, Auto-Mute Ambient Music, Silence Notifications (DND), Pre-Game RAM Trim, and Thermal Overheat Alerts.

### 5. Dynamic RGB Studio & Built-in n8n AI Agent REST API
- **Invisible Auto-Managed OpenRGB Engine:** Automatically starts OpenRGB silently in the background (`127.0.0.1:6742`) and shuts it down on exit — no separate app window needed!
- **Dynamic Glowing Hardware Avatars:** Automatically discovers every connected RGB device (Motherboard + ARGB Cooler, Mechanical Keyboard, Gaming Mouse, GPU, DRAM, LED Strips) and draws a matching hardware avatar glowing with its real live color.
- **Hardware Safety Guards:** Built-in `1.5s` motherboard write cooldown (`HTTP 429`), `#RRGGBB` regex validation (`422`), and strict supported-mode validation (`400`).
- **USB Direct-Mode Reactive RGB:** Optional **Screen Ambilight** and **Audio Music Pulse** strictly targeting USB `Direct`-mode peripherals (never spamming motherboard SMBus/ARGB headers).
- **Built-in Local REST API (`http://127.0.0.1:8765`)** with `X-API-Key` auth + ready-to-import **[n8n/rgb_agent_workflow.json](n8n/rgb_agent_workflow.json)** for AI Agent voice/chat RGB control.

### 6. External Monitor Brightness (DDC/CI), Audio & Productivity Suite
- **External Monitor Brightness (`dxva2.dll`):** Native hardware backlight brightness slider right on the Home Dashboard + optional 9:00 PM Night Auto-Dim.
- **Audio, Now Playing & Built-in Ambient Music:** Windows SMTC Now Playing controls, 1-click Output Device Switcher, Per-App Volume Mixer, plus built-in offline synthesized **Ambient Soundtracks** (*Anime Lo-Fi Chill*, *Cyberpunk Synthwave*, *Car Racing Turbo*, *Focus Rain*, or custom `.mp3`/`.wav`) & toggleable UI SFX.
- **File Drop Shelf ("Parking Lot"):** Drag-and-drop holding shelf + Pop-Out Floating Shelf + 1-click **Zip All to Desktop**.
- **Enhanced Clipboard & Snippets (`Ctrl+Alt+V`):** Searchable history, 1-click Plain-Text formatter, and persistent pinned snippets.
- **Caffeine, Pomodoro Focus & Smart Power Timer:** Keep-Awake presets, 25m/5m Focus timer, Windows Power Plan switcher, and scheduled Shutdown/Restart/Sleep/Lock.
- **All-in-One Toolbox:** Offline **Windows 11 Screen Text OCR (`Ctrl+Alt+O`)**, **Live Magnifier Color Picker (`Ctrl+Alt+C`)**, **Auto-Saved Scratchpad**, **Offline Unit & Currency Converters**, **World Clocks**, **Image Compressor/Converter**, and **Offline QR Code Generator**.

### 7. Total Customization (10 Themes + Avatars + Backup + Patch Notes)
- **10 Built-in Themes:** `Windows Auto (Light/Dark Sync)`, `Cyberpunk`, `Anime Sakura`, `Car Racing`, `Sunset Synthwave`, `Emerald Matrix`, `Fluent Dark`, `Fluent Light`, `Midnight Glass`, and `AMOLED Pure` — plus custom Accent Swatches, Frosted Acrylic Blur, Opacity sliders, Companion Avatars, **Searchable Settings**, **Zen Mode**, **1-Click Full Backup/Restore**, and **Built-in Patch Notes & GitHub Update Checker**.

---

## Global Keyboard Shortcuts

| Shortcut | Action |
| :--- | :--- |
| `Ctrl + Shift + G` | Toggle **Normal Mode / Gaming Mode** (HUD & Boosters) |
| `Ctrl + Alt + V` | Open **Clipboard History & Pinned Snippets** |
| `Ctrl + Alt + O` | Instant **Screen Text Extractor (Offline Windows OCR)** |
| `Ctrl + Alt + C` | Instant **Screen Color Picker (Magnifier Loupe)** |
| `Ctrl + Win + T` | **Pin / Unpin Active Window Always-On-Top** |

---

## Installation Guide (For Users)

### Option 1: Official Windows 11 Installer *(Recommended)*
1. Go to the **[Releases Page](https://github.com/AniketSpecter/DruTo-Smart-Assistant/releases/latest)** and download **`DruToSmartAssistant_Setup_v3.0.0.exe`**.
2. Run the installer (requires Windows 11 x64 and [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) if not already installed).
3. Keep **"Run silently at Windows boot with Full Gaming/RGB Sensors (Zero UAC Prompt)"** checked so DruTo boots silently into your taskbar with full CPU Temp, Live FPS & RGB sensors automatically!

### Option 2: Portable ZIP (No Install)
1. Download **`DruToSmartAssistant_Portable_v3.0.0.zip`** from Releases.
2. Extract anywhere and run `DruToSmartAssistant.exe`.
3. Enable Windows boot inside **Settings → Windows Boot & Backup**.

### Optional: Enabling Live Hardware RGB Control
DruTo automatically manages OpenRGB silently in the background once OpenRGB is installed:
```powershell
winget install --id OpenRGB.OpenRGB -e
```
*(Tip: Close proprietary RGB apps like ASRock Polychrome Sync, and toggle off **Windows Settings → Personalization → Dynamic Lighting** if using a Logitech G-series mouse so OpenRGB has clean control.)*

---

## Connecting an n8n AI Agent to RGB Studio
1. Ensure **Enable Local n8n REST API Server** is toggled ON in the **💡 RGB Studio** tab (default: `http://127.0.0.1:8765`).
2. Import [`n8n/rgb_agent_workflow.json`](n8n/rgb_agent_workflow.json) into your n8n instance.
3. Update the `X-API-Key` header if you customized your key in settings.

| Endpoint | Method | Auth | Purpose |
| :--- | :--- | :--- | :--- |
| `/health` | `GET` | Public | Connection status, mock mode & device count |
| `/devices` | `GET` | `X-API-Key` | List all detected RGB devices, zones & supported modes |
| `/color` | `POST` | `X-API-Key` | Set hex color (`#RRGGBB`) on all or specific device/zone |
| `/mode` | `POST` | `X-API-Key` | Set validated hardware mode + optional hex & speed |
| `/profiles` | `GET`/`POST` | `X-API-Key` | List or save custom RGB profiles |
| `/profile/{name}` | `POST` | `X-API-Key` | Apply preset (`gaming`, `coding`, `focus`, `anime_sakura`, `car_racing`, `stealth`) |
| `/off` | `POST` | `X-API-Key` | Turn all PC RGB LEDs off (`#000000`) |

---

## Building From Source (Developers)

### Prerequisites
- Windows 11 (x64)
- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Optional: [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install --id JRSoftware.InnoSetup -e --scope user`) to compile `Setup.exe`

```powershell
# Clone the repository
git clone https://github.com/AniketSpecter/DruTo-Smart-Assistant.git
cd DruTo-Smart-Assistant

# Run directly in Release mode
dotnet run -c Release

# Build ReadyToRun Release + Portable ZIP + Inno Setup Setup.exe
powershell -ExecutionPolicy Bypass -File .\scripts\build_release.ps1 -Version 3.0.0
```

See **[CHANGELOG.md](CHANGELOG.md)** for full release history and patch notes.

---

<div align="center">
  Made with care by <strong>Aniket</strong> • Licensed under the <a href="LICENSE">MIT License</a>
</div>
