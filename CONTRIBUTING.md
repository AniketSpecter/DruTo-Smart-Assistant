# Contributing to DruTo Smart Assistant

Thank you for helping make **DruTo Smart Assistant** even better! Whether you're fixing a bug, designing a new theme, adding a hardware sensor, or improving docs, every contribution is welcome.

---

## Quick Start for Contributors

### Prerequisites
- **Windows 11 (x64)**
- **[.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)** (`dotnet --version` should report `8.0.x`)
- **Git**
- *(Optional)* **[Inno Setup 6](https://jrsoftware.org/isinfo.php)** (`winget install --id JRSoftware.InnoSetup -e --scope user`) if testing `Setup.exe` packaging
- *(Optional)* **OpenRGB 1.1+** (`winget install --id OpenRGB.OpenRGB -e`) for live RGB testing (Mock Preview Mode is built in so hardware isn't required!)

### Local Dev Workflow
```powershell
# 1. Fork the repo on GitHub, then clone your fork
git clone https://github.com/<your-username>/DruTo-Smart-Assistant.git
cd DruTo-Smart-Assistant

# 2. Create a feature or fix branch
git checkout -b feat/my-awesome-feature

# 3. Build and run locally
dotnet build -c Release
dotnet run -c Release
```

---

## Project Structure

```text
DruTo-Smart-Assistant/
├── Assets/
│   ├── Avatars/          # Companion avatars (Cyberpunk, Racing, Anime)
│   └── Brand/            # DruTo logo PNG + multi-resolution Windows .ico
├── Controls/             # Custom WPF controls (VectorWeatherIcon, RadialGauge, DeviceAvatarIcon, FluentGlyphs)
├── Interop/              # Native Win32/DWM/WLAN/Power P/Invoke helpers
├── Models/               # Strongly typed settings, weather, telemetry, gaming & RGB models
├── Services/             # Modular background engines (Weather, Monitor, NVML, ETW FPS, DDC/CI, RGB, Audio, Music)
├── Views/                # Lazy-loaded Fluent Bento module views
├── Windows/              # Floating Pill, Flyout Hub, Click-Through Gaming HUD, Crosshair, OCR & Color Picker overlays
├── installer/            # Inno Setup script (DruToSmartAssistant.iss)
├── n8n/                  # Importable n8n AI Agent RGB workflow JSON
├── scripts/              # Build, release, OpenRGB launcher & GitHub publish helpers
└── docs/                 # Deep architecture, customization & RGB/n8n guides
```

---

## Great First Contributions

1. **Add a New Theme:**
   - Add your enum entry in `Models/AppSettings.cs` (`ThemePreset`).
   - Add accent, acrylic tint, display tag, and palette colors in `Services/ThemeService.cs` (make sure all brushes call `.Freeze()`).
   - Register the button swatch in `Views/SettingsView.xaml.cs` (`ThemeItems`).
   - Test readability across **all ComboBoxes, Buttons, Cards, and the Floating Pill**!
2. **Add a New RGB Preset:**
   - Add a preset to `CreateDefaultProfiles()` in `Services/RgbProfileService.cs`.
3. **Add a New Utility to Toolbox:**
   - Keep pure logic in `Services/UtilityService.cs` and add a sub-tool pill in `Views/ToolboxView.xaml`.
4. **Localization / Accessibility / Bug Fixes:**
   - Improve keyboard navigation, high-DPI scaling, or sensor compatibility on new hardware.

---

## Strict Engineering & Hardware Safety Rules

Before opening a Pull Request, please make sure your changes follow these non-negotiable rules:

1. **Zero Warnings / Zero Errors:** `dotnet build -c Release` must compile with **0 warnings and 0 errors**.
2. **No Raw SMBus / I2C / WinRing0 RGB Code:** All RGB/ARGB hardware writes **must** go through `OpenRGB.NET` (`Services/RgbService.cs`). Never bypass the motherboard write cooldown (`RgbMotherboardCooldownSec`) or allow reactive/software loops to target `RgbDeviceCategory.Motherboard`.
3. **Anti-Cheat Safe Only:** Never inject DLLs or hook game graphics APIs (`d3d11.dll`, `dxgi.dll`, etc.). FPS monitoring must stay strictly read-only via Windows ETW.
4. **Privacy First:** Zero analytics, zero telemetry, zero hardcoded personal paths or API keys. Network features must be opt-in or clearly documented (Open-Meteo, currency rates, GitHub Releases check).
5. **Respect Dark & Light Themes:** Never hardcode white/black text on themed controls; always use `{DynamicResource TextPrimaryBrush}`, `{DynamicResource SurfaceBrush}`, `{DynamicResource AccentTextOnFillBrush}`, etc.
6. **Lazy & Low-Overhead:** Avoid spawning timers or background loops when a tab is closed or disabled.

---

## Pull Request Process

1. Rebase or merge the latest `main` branch.
2. Verify `dotnet build -c Release` passes cleanly with 0 warnings.
3. Add a brief bullet under `[Unreleased]` in `CHANGELOG.md` for user-visible changes.
4. Open a PR using the Pull Request template and attach a screenshot/GIF for any UI changes.
