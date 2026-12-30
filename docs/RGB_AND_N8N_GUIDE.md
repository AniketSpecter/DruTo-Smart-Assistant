# DruTo Smart Assistant — Dynamic RGB Studio & n8n AI Agent Guide

DruTo Smart Assistant includes a built-in **Dynamic RGB Studio** and a **Local REST API Bridge (`http://127.0.0.1:8765`)** that lets you unify motherboard ARGB headers, mechanical keyboards, gaming mice, GPUs, and RAM — and control them from the DruTo UI, Gaming Mode, Themes, or an **n8n AI Agent**.

---

## 1. How DruTo Controls Your RGB Hardware (No Separate UI Needed)

Instead of making you keep 4 bloated vendor apps running (ASRock Polychrome, Armoury Crate, Logitech G HUB, Cooler Master MasterPlus) — or forcing you to manually open OpenRGB every boot — DruTo integrates the **OpenRGB SDK engine invisibly**:

1. **One-Time Hardware Driver Install:** Install [OpenRGB](https://openrgb.org/) once (which includes the signed `PawnIO` kernel driver for motherboard/RAM controllers):
   ```powershell
   winget install --id OpenRGB.OpenRGB -e
   ```
2. **Automatic Invisible Lifecycle:** Whenever DruTo starts with Mock Mode off, `RgbService` auto-discovers `OpenRGB.exe` (in `Program Files`, `LocalAppData`, or `WinGet`), launches it silently headless (`--server --server-port 6742 --startminimized`), connects via `OpenRGB.NET` over `127.0.0.1:6742`, and shuts down its managed server process cleanly when DruTo exits.
3. **Dynamic Glowing Device Avatars:** Every discovered device automatically gets a matching custom vector hardware avatar (`Motherboard`, `Keyboard`, `Mouse`, `GPU`, `DRAM`, `Cooler`, `LED Strip`, `Headset`, `Mousemat`) that glows live with the device's real active hex color, plus dynamically populated **Modes** and **Zones** directly from hardware capabilities.

### Verified Real-World Hardware Example
Tested live on Windows 11 with:
- **ASRock B550 Pro4** (`26CE:01A2` — `ASRockPolychromeUSB`, 5 zones including 2× 80-LED Addressable ARGB headers driving Cooler Master CPU cooler/fans + 2× 12V RGB headers + PCB LEDs)
- **ASUS TUF Gaming K3 Mechanical Keyboard** (`0B05:194B`, 104 per-key LEDs, supports `Direct` mode)
- **Logitech G502 HERO Gaming Mouse** (`046D:C08B`, 2 independent zones: Primary G Logo + DPI Indicator LEDs)
- **Generic USB RGB Peripherals** (automatically detected and classified)

---

## 2. Built-In Hardware Safety Architecture

Motherboard SMBus/USB RGB controllers (especially ASRock Polychrome headers) can hang or corrupt if flooded with rapid writes or sent unsupported `Direct` mode packets. DruTo enforces **4 strict non-negotiable safety guards**:

1. **Zero Raw Register Access:** DruTo contains **zero** SMBus, I2C, or WinRing0 raw register code. Every hardware write passes through OpenRGB's validated controller layer.
2. **Per-Device Motherboard Cooldown (`1.5s` default):** Rapid writes to any `Motherboard` controller within `RgbMotherboardCooldownSec` (default `1.5s`) are rejected safely with **`HTTP 429 Too Many Requests`** and a `retry_after` duration.
3. **Strict Validation Before Hardware Touch:**
   - All hex strings must match `^#[0-9A-Fa-f]{6}$` (otherwise **`HTTP 422`**).
   - All mode names are validated against that specific device's hardware-reported `Modes` list before sending (otherwise **`HTTP 400`** listing supported modes — e.g. rejecting `Direct` on an ASRock B550 Pro4).
4. **USB Direct-Only Reactive RGB:** **Screen Ambilight** and **Audio Music Pulse** run at a gentle ~6 FPS (`160ms`) and strictly target **non-motherboard USB devices supporting `Direct` mode** (such as ASUS TUF K3 & Logitech G502 HERO). Motherboard headers are **never** spammed in background loops.

---

## 3. Troubleshooting Common Windows 11 RGB Conflicts

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| **Logitech G502 / G-series mouse doesn't change color or resets immediately** | Windows 11 **Dynamic Lighting** (`logi_lamparray_service.AMD64`) or Logitech G HUB is overriding OpenRGB. | Go to **Windows Settings → Personalization → Dynamic Lighting** and toggle **Use Dynamic Lighting on my devices** **OFF**, and close Logitech G HUB's lighting control. |
| **ASRock Motherboard ARGB fans/cooler stay dark or only light 1 LED** | OpenRGB needs the ARGB header zone's LED count set once (default can be `0`). | In DruTo **💡 RGB Studio**, click the **ASRock B550 Pro4** card and use the **Resize ARGB Zone** control to set the real LED count (e.g., `16` for Cooler Master CPU cooler, `24` for case fans). |
| **ASRock / ASUS motherboard missing from OpenRGB** | Proprietary vendor RGB suite (`ASRock Polychrome Sync`, `ASUS Armoury Crate`) is holding the controller lock, or OpenRGB wasn't installed with `PawnIO`. | Close vendor RGB apps (disable their auto-start) and run DruTo with **Full Admin Boot** (UAC-free Task Scheduler) so OpenRGB's driver initializes cleanly. |
| **Testing without physical RGB hardware** | No RGB devices plugged in or testing an n8n workflow on a laptop. | Toggle **Simulated Preview (Mock Mode)** ON in **💡 RGB Studio** — simulates an ASRock B550 Pro4, ASUS TUF K3, and Logitech G502 HERO so all UI controls and REST endpoints work identically. |

---

## 4. Built-In Local REST API Reference (`http://127.0.0.1:8765`)

DruTo embeds a zero-dependency local HTTP REST bridge (`RgbHttpBridgeService`) on `http://127.0.0.1:8765` (configurable in **💡 RGB Studio** or `settings.json`).

### Authentication
- `GET /health` is **public** (no header required).
- All other endpoints require the header:
  ```http
  X-API-Key: aniket-rgb-local-key
  ```
  *(Missing or invalid keys receive **`HTTP 401 Unauthorized`**.)*

### Endpoints Summary

| Method | Path | Auth | Description |
| :---: | :--- | :---: | :--- |
| `GET` | `/health` | Public | Engine status (`mock_mode`, `openrgb_connected`, `device_count`) |
| `GET` | `/devices` | `X-API-Key` | List all detected devices, vendors, types, active modes, supported modes, and zones |
| `POST` | `/color` | `X-API-Key` | Apply `#RRGGBB` color to all devices, a specific `device_id`, or a specific `zone_id` |
| `POST` | `/mode` | `X-API-Key` | Apply a validated hardware mode with optional `hex` color and `speed` |
| `GET` | `/profiles` | `X-API-Key` | List all saved RGB lighting profiles |
| `POST` | `/profiles` | `X-API-Key` | Create or update a custom RGB profile in `rgb_profiles.json` |
| `POST` | `/profile/{name}` | `X-API-Key` | Apply a built-in or custom profile (`gaming`, `coding`, `focus`, `anime_sakura`, `car_racing`, `alert_red`, `stealth`) |
| `POST` | `/off` | `X-API-Key` | Turn all connected RGB LEDs completely off (`#000000`) |

### Quick Test Examples (PowerShell & cURL)

#### 1. Check Health
```powershell
Invoke-RestMethod -Uri "http://127.0.0.1:8765/health"
```
```json
{
  "status": "ok",
  "mock_mode": false,
  "openrgb_connected": true,
  "device_count": 4
}
```

#### 2. List Connected Devices, Zones & Supported Modes
```powershell
$headers = @{ "X-API-Key" = "aniket-rgb-local-key" }
Invoke-RestMethod -Uri "http://127.0.0.1:8765/devices" -Headers $headers
```

#### 3. Set Color on All Devices or a Specific Device/Zone
```powershell
# All devices to Neon Cyan
$body = @{ device_id = $null; zone_id = $null; hex = "#00F0FF" } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8765/color" -Headers $headers -ContentType "application/json" -Body $body

# Specific device (e.g., device_id = 2) and zone (zone_id = 0)
$body = @{ device_id = 2; zone_id = 0; hex = "#FF2A85" } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8765/color" -Headers $headers -ContentType "application/json" -Body $body
```

#### 4. Set Hardware Mode (Validated Against Device Capabilities)
```powershell
$body = @{ device_id = 2; mode = "Breathing"; hex = "#A855F7"; speed = 50 } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8765/mode" -Headers $headers -ContentType "application/json" -Body $body
```

#### 5. Apply a Preset Profile or Turn All LEDs Off
```powershell
# Built-in profiles: gaming | coding | focus | anime_sakura | car_racing | alert_red | stealth
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8765/profile/gaming" -Headers $headers

# Turn all LEDs off
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8765/off" -Headers $headers
```

### HTTP Status & Safety Error Codes

| HTTP Code | Meaning | Example Response |
| :---: | :--- | :--- |
| `200` | Success | `{"ok": true, "message": "Applied #00F0FF to 4 device(s)."}` |
| `400` | Unsupported mode for target device | `{"ok": false, "message": "Mode 'Direct' is not supported by 'ASRock B550 Pro4'. Supported modes: Static, Breathing, ..."}` |
| `401` | Missing or invalid `X-API-Key` | `{"detail": "Missing or invalid X-API-Key header."}` |
| `404` | Unknown `device_id`, `zone_id`, or `profile` | `{"ok": false, "message": "Profile 'unknown' not found."}` |
| `422` | Invalid hex string (must match `^#[0-9A-Fa-f]{6}$`) | `{"ok": false, "message": "Invalid hex color 'cyan'. Expected format #RRGGBB."}` |
| `429` | ASRock / Motherboard safety cooldown active | `{"detail": "ASRock/Motherboard safety cooldown active on 'ASRock B550 Pro4'. Retry in 1.1s.", "retry_after": 1.1}` |
| `502` / `503` | OpenRGB server unreachable or disconnected | `{"ok": false, "message": "No RGB devices connected..."}` |

---

## 5. Connecting an n8n AI Agent (`n8n/rgb_agent_workflow.json`)

DruTo ships with a ready-to-import n8n workflow at **[`n8n/rgb_agent_workflow.json`](../n8n/rgb_agent_workflow.json)** containing:
- A **Chat Trigger** node
- An **AI Agent** node with built-in system instructions respecting motherboard safety rules
- Pre-wired **HTTP Request Tool** nodes mapped to `/health`, `/devices`, `/color`, `/mode`, `/profiles`, `/profile/{name}`, and `/off`

### Step-by-Step Setup
1. Open **DruTo Smart Assistant → 💡 RGB Studio** and confirm:
   - **Enable Local n8n REST API Server** is **ON** (`http://127.0.0.1:8765`)
   - Note your **API Key** (default: `aniket-rgb-local-key`)
2. In your n8n dashboard, click **Import from File** and select [`n8n/rgb_agent_workflow.json`](../n8n/rgb_agent_workflow.json).
3. **Networking Note:**
   - If n8n runs inside **Docker Desktop on Windows**, the workflow already points to `http://host.docker.internal:8765`.
   - If n8n runs natively on Windows (non-Docker), replace `host.docker.internal` with `127.0.0.1`.
   - If calling across Docker bridge on strict firewall rules, set `RgbApiHost` to `0.0.0.0` (with a strong custom `RgbApiKey`) or keep `127.0.0.1` via Docker Desktop's built-in host loopback proxy.
4. Connect your preferred LLM credential (Gemini, OpenAI, Claude, or local Ollama) to the AI Agent node and chat naturally:
   - *"List my connected RGB devices and their supported modes."*
   - *"Switch my whole setup to Cyberpunk gaming mode."*
   - *"Set just my ASUS keyboard to Breathing violet `#A855F7`."*
   - *"Turn all my PC lights off for movie time."*
