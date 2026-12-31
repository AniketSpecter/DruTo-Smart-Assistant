# Changelog — DruTo Smart Assistant

All notable changes to **DruTo Smart Assistant** (created by Aniket) are documented in this file.

---

## [3.1.2] — 2026-12-31
### Hotfix: Native Windows 11 22H2–26H2 XAML Taskbar Transparency Engine (`DruToTaskbarTap.dll`)
- **Fixed Translucent Taskbar on Windows 11 22H2–26H2 (Verified on Build 26300):**
  - Added our clean, MIT-licensed native C++20/WinRT XAML TAP (`native/DruToTaskbarTap/DruToTaskbarTap.cpp` → `DruToTaskbarTap.dll`), loaded via Microsoft's official `Windows.UI.Xaml.dll` `InitializeXamlDiagnosticsEx` + `IVisualTreeService3` API (the exact architecture used by TranslucentTB).
  - Cleanly hides Windows 11's XAML `BackgroundFill` and `BackgroundStroke` elements across primary and secondary taskbars with a property-change guard so **Clear (100% Transparent)**, **Blur**, **Acrylic**, and **Opaque** styles work natively with zero separate TranslucentTB app required.
  - Crash-proof restoration: watches DruTo's process handle inside the TAP and immediately restores stock Windows 11 taskbar opacity (`1.0`) whenever Taskbar Studio is turned off or DruTo exits.
  - Fixed toggling the master switch ON when Desktop mode was `Normal` so it immediately activates `Clear`.

---

## [3.1.1] — 2026-12-31
### Patch Update: Built-In Translucent Taskbar Studio, 7 Widget Styles, 16 Themes & Personalized User Greeting
- **Fixed Floating Pill Hiding Behind the Windows 11 Taskbar:**
  - Replaced slow 1.8s polling with an instant **Win32 `EVENT_SYSTEM_FOREGROUND` hook** + 400ms keep-alive so clicking Start, Search, or the taskbar never buries the pill.
  - Added real `SHAppBarMessage` / `Shell_TrayWnd` taskbar rectangle, edge (`Bottom/Top/Left/Right`), and auto-hide detection plus a dedicated **Above Taskbar (Never Covered)** placement mode.
- **New Taskbar Studio Tab (Built-In Translucent Taskbar — TranslucentTB-Style):**
  - Style the Windows 11 taskbar with **Clear (100% Transparent)**, **Blur**, **Acrylic**, **Opaque**, or **Normal** across all connected monitors (`Shell_TrayWnd` + `Shell_SecondaryTrayWnd`).
  - Full **Dynamic Per-State Styles** for **Desktop**, **Window Maximized**, **Start / Search Open**, and **Battery Saver** — plus **6 one-click presets** (*Crystal Clear*, *Frosted Acrylic*, *Soft Blur*, *Theme Neon Tint*, *Stealth Matte*, *Windows Default*), **Auto-Match DruTo Theme Accent**, safe **Windows default restore on exit**, and automatic **conflict detection** if TranslucentTB or similar tools are already running.
- **7 Modern Floating Taskbar Widget Styles:**
  - Choose from **Fluent Glass**, **Dynamic Island**, **Borderless Clear** (blends cleanly onto a Clear/Translucent taskbar), **Cyber Neon HUD**, **Accent Gradient**, **Frosted Light**, and **Minimal Chip** — switchable from Taskbar Studio, Settings, or right-clicking the pill directly.
- **16 Themes + Custom Hex Theme Builder + Adaptive Brand Logo Styles:**
  - Added **6 new themes**: *Nord Frost*, *Dracula*, *Ocean Aqua*, *Rose Gold*, *Mono Slate*, and **Custom Theme** (set any Background, Accent, and Accent 2 hex colors with automatic light/dark text contrast).
  - Added **Brand Logo Style** selector (*Original*, *Accent-Tinted*, *Crisp Monochrome*, *Hidden*) so the emblem always looks sharp on every dark, light, or custom theme.
- **Automatic Personalized User Greeting (For Every User & PC):**
  - New `UserIdentityService` automatically greets each user by their **Microsoft Account first name (WinRT)** → **Windows account display name** → **Microsoft e-mail prefix** (e.g., `ac@outlook.com` → `"Ac"`) → **Windows username** → **PC name**.
  - Customizable in **Settings → Companion Avatar & User Greeting** (`Auto`, `Full Account Name`, `PC Computer Name`, `Custom Name`) with template tokens `{name}`, `{pc}`, `{user}`, `{timeofday}`. Existing installations with the old hardcoded `"Welcome back, Aniket!"` default automatically migrate to `"Welcome back, {name}!"`.

---

## [3.1.0] — 2026-12-30
### Universal Display Studio (All Monitor Brands) & Universal Laptop Control Center
- **Universal Display Studio (New Dedicated Tab):**
  - **EDID Brand & Model Auto-Detection:** Identifies **LG / LG UltraGear**, **Sony INZONE / Bravia**, **Creo / Kreo**, **ASUS ROG / TUF**, **Dell / Alienware**, **Samsung Odyssey**, **BenQ ZOWIE / MOBIUZ**, **MSI**, **Gigabyte AORUS**, **AOC**, **Acer**, **HP OMEN**, **Lenovo Legion**, **ViewSonic**, **Philips**, **Apple**, **EIZO**, and **Internal Laptop Panels (WMI)** with brand-styled glowing **Monitor Avatars**.
  - **2-Stage DDC/CI Hardware Control Engine:** Reads full MCCS 2.2 capability strings *and* directly probes standard & vendor-specific VCP controls even on monitors that omit MCCS manifests (Brightness, Contrast, Sharpness, Color Temp Presets, Hardware Red/Green/Blue Gains, Input Source Switcher `DP/HDMI/USB-C`, Built-in Monitor Speaker Volume, DPMS Screen Standby, LG `0xF4` Game/Picture Mode, `0xF5` Overdrive, `0xF6` Black Stabilizer, `0xF7` FreeSync, Sony `0xDC`/`0xE0`/`0xE2`/`0xE4`, ASUS/Dell/BenQ gaming controls).
  - **Universal Software Eye-Care (100% of Displays):** Independent per-monitor Kelvin Warmth (`2700K–6500K`), Ultra-Dim (`25%–100%`), and Gamma (`0.75–1.35`) via `gdi32.dll`, cleanly restored on reset or app exit + Smart Night Eye-Care Schedule.
  - **Live Refresh Rate (Hz) Switcher**, **Linked Multi-Monitor Brightness Sync** with per-monitor offset calibration, **5 Built-In + Unlimited Custom Display Profiles** (`Gaming`, `Coding`, `Cinema`, `Night Reader`, `Daylight Max`) auto-synced with Gaming Mode, and **Global Brightness Hotkeys (`Ctrl+Alt+Up` / `Ctrl+Alt+Down`)**.
  - **Per-Monitor Customization & VCP Hardware Lab:** Custom monitor nicknames, toggle visibility of any feature, **VCP Hardware Bus Scanner (`0x10–0xFE`)**, and **Custom VCP Control Builder** (add any hex VCP slider, dropdown, or action button on any monitor).
- **Universal Laptop & Power Center (Upgraded Power Tab):**
  - **Works Across All Windows 11 Laptops & Desktops:** Inspired by *Lenovo Legion Toolkit*, *ASUS G-Helper*, and *HP OmenMon* — zero unsafe kernel drivers, 100% native Windows/WMI/ACPI.
  - **Exact Battery Health & Live Telemetry (`root\wmi`):** Design vs. Full Charged Capacity (mWh), Battery Health % & Wear %, live Charge/Discharge Watts, Voltage, Cycle Count, 80% Charge Guard Alert, and **1-Click Windows Battery Report (`powercfg /batteryreport`)**.
  - **Windows 11 Native Power Mode Slider (`powrprof.dll`):** Instant 1-click switch between *Power Efficiency*, *Balanced*, and *Best Performance*.
  - **Smart AC ↔ Battery Auto-Pilot:** Automatically drops to `60 Hz`, switches to *Power Efficiency*, and dims screen brightness on battery — restoring max refresh rate and performance on AC.
  - **Quiet Fan CPU Thermal Cap** (`80%` / `95%` / `100%`), **Clamshell / External Monitor Lid-Close Dock Mode** (`Do Nothing` / `Sleep` / `Hibernate` on AC), and **Safe OEM WMI Controls** (auto-activated Lenovo GameZone `Quiet/Balanced/Performance`, Win-Key Lock, Touchpad Lock, Panel Overdrive + HP/ASUS/Dell WMI detection).

---

## [3.0.0] — 2026-12-30
### Major Release: DruTo Smart Assistant Rebrand, Setup.exe Installer & Performance Overhaul
- **New Brand Identity & Logo:** Rebranded to **DruTo Smart Assistant** with a custom glassmorphic DruTo speedometer-bolt emblem and multi-resolution Windows icon (`16px–256px`).
- **Proper Windows 11 Installer & UAC-Free Boot:**
  - Added official **Inno Setup** installer (`DruToSmartAssistant_Setup_v3.0.0.exe`) installing cleanly into `C:\Program Files\DruTo Smart Assistant` with Start Menu, Desktop shortcut, and clean Uninstaller.
  - Added **3 Windows Boot Modes** inside Settings (`Off`, `Standard Boot`, and **Full Admin Boot — Zero UAC Prompt** via Windows Task Scheduler) using `--minimized` silent launch.
  - Added **Named-Pipe Single-Instance IPC** — clicking the app shortcut while running instantly wakes and opens the Flyout Hub.
  - Automatic one-time migration of saved settings, RGB profiles, and network usage data from legacy `AniketTools`.
- **Performance & Memory Optimizations:**
  - **Lazy-Loaded Tabs:** Only the Home Dashboard is instantiated at startup; other modules load on first visit.
  - **Idle CPU Throttling:** Pauses heavy OS process enumeration whenever the Flyout Hub is hidden.
  - **Frozen WPF Brushes & Downscaled Avatars (128px):** Faster rendering and lower GPU/RAM overhead.
  - **Instant Boot Weather Cache (`weather_cache.json`):** Taskbar Pill displays temperature immediately on boot before network sync finishes.
  - **ReadyToRun (R2R) Native Compilation** for faster startup.
- **New Features:**
  - **10 Total Themes:** Added **Windows Auto (OS Light/Dark Sync)**, **Sunset Synthwave**, and **Emerald Matrix**.
  - **External Monitor Brightness (DDC/CI):** Control real hardware backlight brightness via native Windows `dxva2.dll` right from the Home Dashboard + optional 9:00 PM night auto-dim schedule.
  - **USB Direct-Mode Reactive RGB:** Added **Screen Ambilight** and **Audio Music Pulse** targeting *only* USB `Direct`-mode peripherals (e.g., ASUS TUF K3 & Logitech G502 HERO) while strictly protecting motherboard SMBus/USB headers.
  - **5 Global Hotkeys:** Added `Ctrl+Win+T` (Pin/Unpin active window Always-on-Top), `Ctrl+Alt+O` (Screen OCR), `Ctrl+Alt+C` (Color Picker) alongside `Ctrl+Shift+G` (Gaming Mode) and `Ctrl+Alt+V` (Clipboard).
  - **Floating Pill Enhancements:** Scroll mouse wheel over the Taskbar Pill to adjust Windows master volume + auto-hide pill during fullscreen videos & games.
  - **Searchable Settings v3 + 1-Click Full Backup/Restore** (`DruTo_Backup.json`).
  - **Built-in Patch Notes & GitHub Releases Update Checker** tab.

---

## [2.2.0] — 2026-12-26
### Dynamic RGB Studio, Glowing Hardware Avatars & n8n Local REST API
- Integrated invisible, auto-managed **OpenRGB SDK (`127.0.0.1:6742`)** hardware control engine with automatic background startup and clean shutdown on exit.
- Added dynamic glowing hardware avatars (`Motherboard + ARGB Cooler`, `Mechanical Keyboard`, `Gaming Mouse`, `GPU`, `DRAM`, `Cooler`, `LED Strip`) with live hex-matched illumination.
- Enforced **ASRock 1.5s Motherboard write cooldown guard** (`HTTP 429`), strict `#RRGGBB` hex validation (`422`), and supported-mode validation (`400`).
- Added built-in **Local REST API (`http://127.0.0.1:8765`)** with `X-API-Key` authentication + importable `n8n/rgb_agent_workflow.json`.
- Replaced default classic WPF `ComboBox`, `ContextMenu`, and `ToolTip` popups globally with custom theme-aware Fluent dark/light templates.

---

## [2.1.0] — 2026-12-26
### Normal Mode / Gaming Mode, RTX NVML Telemetry & Click-Through HUD
- Added instant **[Normal Mode | Gaming Mode]** switcher (`Ctrl+Shift+G`) with Game Auto-Detect and 6 toggleable boosters (High Performance power plan, Auto-Hide Pill, Auto-Mute Ambient Music, DND Notifications, Pre-Game RAM Trim, Thermal Alert).
- Added direct zero-overhead native **NVIDIA NVML (`nvml.dll`)** GPU telemetry (Temp, Load %, VRAM, Clock, Watts, Fan %), **LibreHardwareMonitor** CPU sensors, and anti-cheat-safe Windows **ETW DXGI FPS / 1% Low / Frametime Graph**.
- Built click-through **Floating In-Game HUD** (`Pro HUD`, `Compact Stack`, `Micro Bar`) + optional **Center-Screen FPS Crosshair** (`Cross`, `Dot`, `Circle+Dot`).
- Fixed Taskbar Pill and Flyout Hub rounded corners to eliminate dark square Win32 Acrylic corner artifacts.

---

## [2.0.0] — 2026-12-25
### Fluent Glass Bento Redesign, Themes, Avatars, Ambient Music & Internet Usage Tracker
- Complete Fluent Glass Bento UI redesign with Left Vertical Icon Rail, custom multi-color vector weather illustrations, `Segoe Fluent Icons`, circular radial gauges, and dual-line bandwidth area charts.
- Added **Cyberpunk**, **Anime Sakura**, **Car Racing**, **Fluent Dark/Light**, **Midnight Glass**, and **AMOLED Pure** themes + custom Companion Avatars.
- Added offline synthesized **Ambient Soundtracks** (Anime Lo-Fi, Cyberpunk Synthwave, Racing Turbo, Focus Rain, or custom `.mp3`/`.wav`) + UI SFX.
- Added native Windows WLAN **Wi-Fi SSID & Signal %** + **Ethernet Link Speed** detection, live **Ping (`1.1.1.1`)**, persistent **Session / Today (Wi-Fi vs. Ethernet) / Monthly** data usage tracker with 7-day bar chart, Windows **Now Playing (SMTC)**, **Pomodoro Timer**, **1-Click Shelf Zip**, and **Quick Scratchpad**.

---

## [1.0.0] — 2026-12-21
### Initial Release
- Taskbar Weather & AQI widget powered by Open-Meteo (Auto/Manual location, 24h & 7-day forecast, Rain/Heat/AQI notifications).
- Live Network Speed & System Monitor, File Drop Shelf, Caffeine & Power Timer, Audio Output Switcher & Per-App Volume Mixer, Clipboard & Snippets, Windows 11 Offline OCR & Magnifier Color Picker, and Quick Utility Drawer.
