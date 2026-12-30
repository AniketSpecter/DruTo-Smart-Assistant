# Security Policy

## Privacy & Security Guarantees

**DruTo Smart Assistant** is built to be local-first, transparent, and hardware-safe:

- **Zero Telemetry / Zero Tracking:** The app never collects usage analytics, personal files, clipboard history, or keystrokes. All data stays locally in `%AppData%\DruToSmartAssistant\`.
- **Localhost-Only API Binding:** The optional RGB REST API (`127.0.0.1:8765`) binds strictly to loopback (`127.0.0.1`) and enforces `X-API-Key` header authentication on all device/profile endpoints.
- **Hardware & Anti-Cheat Safety:**
  - RGB hardware access goes strictly through the official OpenRGB SDK (`127.0.0.1:6742`) backed by Microsoft-signed **PawnIO** (zero raw SMBus or WinRing0 driver access).
  - Motherboard controllers enforce a mandatory per-device write cooldown (`1.5s` default) and strict supported-mode validation.
  - Gaming Mode FPS telemetry uses official read-only Windows ETW DXGI events (zero DLL injection).
- **External Network Calls (Strictly Functional):**
  - `api.open-meteo.com` & `air-quality-api.open-meteo.com` & `geocoding-api.open-meteo.com` (Weather & AQI)
  - `ipwho.is` / `ip-api.com` (only when Auto Location mode is enabled)
  - `open.er-api.com` (optional live currency rate sync)
  - `api.github.com` (optional update check)
  - `1.1.1.1` ICMP ping (optional latency monitor, toggleable off)

## Supported Versions

| Version | Supported |
| :--- | :--- |
| `3.0.x` | ✅ Actively Supported |
| `< 3.0.0` | ❌ Please upgrade to v3.0.0+ |

## Reporting a Vulnerability

If you discover a security vulnerability (such as an authentication bypass in the local REST API, unsafe privilege handling, or a hardware safety bug):

1. **Do NOT open a public issue** containing exploit details.
2. Report it privately using **GitHub Security Advisories** (`Security → Advisories → Report a vulnerability`) in this repository.
3. Include clear reproduction steps, affected version, and Windows build number. We aim to acknowledge reports within 48 hours.
