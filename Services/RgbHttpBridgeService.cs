using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using AniketTools.Models;

namespace AniketTools.Services;

/// <summary>
/// Built-in lightweight Local REST API bridge on http://127.0.0.1:8765 for n8n AI Agents.
/// Uses X-API-Key auth, strict hex/mode validation, and HTTP 429 motherboard cooldown protection.
/// </summary>
public class RgbHttpBridgeService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly SettingsService _settings;
    private readonly RgbService _rgb;
    private readonly RgbProfileService _profiles;

    private HttpListener? _listener;
    private CancellationTokenSource? _cts;

    public bool IsRunning => _listener?.IsListening == true;
    public string BaseUrl => $"http://{_settings.Current.RgbApiHost}:{_settings.Current.RgbApiPort}";

    public RgbHttpBridgeService(SettingsService settings, RgbService rgb, RgbProfileService profiles)
    {
        _settings = settings;
        _rgb = rgb;
        _profiles = profiles;
    }

    public void ApplySettings()
    {
        if (_settings.Current.RgbEnableRestApi)
        {
            if (!IsRunning) Start();
        }
        else
        {
            Stop();
        }
    }

    public void Start()
    {
        Stop();
        try
        {
            _listener = new HttpListener();
            string host = string.IsNullOrWhiteSpace(_settings.Current.RgbApiHost) ? "127.0.0.1" : _settings.Current.RgbApiHost;
            int port = Math.Clamp(_settings.Current.RgbApiPort, 1024, 65535);
            _listener.Prefixes.Add($"http://{host}:{port}/");
            _listener.Start();

            _cts = new CancellationTokenSource();
            _ = Task.Run(() => ListenLoopAsync(_cts.Token));
        }
        catch
        {
            Stop();
        }
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        try { _listener?.Close(); } catch { }
        _listener = null;
        _cts = null;
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener?.IsListening == true)
        {
            try
            {
                var ctx = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleRequestAsync(ctx), ct);
            }
            catch
            {
                if (ct.IsCancellationRequested) break;
            }
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        var resp = ctx.Response;
        resp.AddHeader("Access-Control-Allow-Origin", "*");
        resp.AddHeader("Access-Control-Allow-Headers", "Content-Type, X-API-Key");
        resp.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");

        if (req.HttpMethod == "OPTIONS")
        {
            resp.StatusCode = 204;
            resp.Close();
            return;
        }

        string path = (req.Url?.AbsolutePath ?? "/").TrimEnd('/');
        if (string.IsNullOrEmpty(path)) path = "/";

        try
        {
            // Public Health endpoint (no API key required)
            if (req.HttpMethod == "GET" && path == "/health")
            {
                var devs = _rgb.GetDevices();
                await WriteJsonAsync(resp, 200, new
                {
                    status = "ok",
                    mock_mode = _rgb.IsMockMode,
                    openrgb_connected = _rgb.IsConnected,
                    device_count = devs.Count
                });
                return;
            }

            // Enforce X-API-Key on all device/profile/control endpoints
            string expectedKey = _settings.Current.RgbApiKey;
            string? providedKey = req.Headers["X-API-Key"];
            if (!string.IsNullOrWhiteSpace(expectedKey) && providedKey != expectedKey)
            {
                await WriteJsonAsync(resp, 401, new { detail = "Missing or invalid X-API-Key header." });
                return;
            }

            if (req.HttpMethod == "GET" && path == "/devices")
            {
                var devs = _rgb.GetDevices(refresh: true).Select(d => new
                {
                    id = d.Id,
                    name = d.Name,
                    vendor = d.Vendor,
                    type = d.Type,
                    active_mode = d.ActiveMode,
                    modes = d.Modes.Select(m => m.Name).ToArray(),
                    zones = d.Zones.Select(z => new { id = z.Id, name = z.Name, led_count = z.LedCount, current_hex = z.CurrentHex }).ToArray(),
                    current_hex = d.CurrentHex
                });
                await WriteJsonAsync(resp, 200, devs);
                return;
            }

            if (req.HttpMethod == "POST" && path == "/color")
            {
                var body = await ReadBodyJsonAsync(req);
                int? devId = TryGetInt(body, "device_id");
                int? zoneId = TryGetInt(body, "zone_id");
                string hex = TryGetString(body, "hex") ?? "";

                var res = _rgb.SetColor(devId, zoneId, hex);
                await WriteOperationResultAsync(resp, res);
                return;
            }

            if (req.HttpMethod == "POST" && path == "/mode")
            {
                var body = await ReadBodyJsonAsync(req);
                int? devId = TryGetInt(body, "device_id");
                string mode = TryGetString(body, "mode") ?? "";
                string? hex = TryGetString(body, "hex");
                int? speed = TryGetInt(body, "speed");

                var res = _rgb.SetMode(devId, mode, hex, speed);
                await WriteOperationResultAsync(resp, res);
                return;
            }

            if (req.HttpMethod == "GET" && path == "/profiles")
            {
                await WriteJsonAsync(resp, 200, _profiles.Profiles);
                return;
            }

            if (req.HttpMethod == "POST" && path == "/profiles")
            {
                var body = await ReadBodyJsonAsync(req);
                string name = TryGetString(body, "name") ?? "";
                string hex = TryGetString(body, "default_hex") ?? TryGetString(body, "hex") ?? "#00F0FF";
                string mode = TryGetString(body, "default_mode") ?? TryGetString(body, "mode") ?? "Static";
                string desc = TryGetString(body, "description") ?? "Custom profile";

                if (string.IsNullOrWhiteSpace(name))
                {
                    await WriteJsonAsync(resp, 422, new { detail = "Profile name is required." });
                    return;
                }
                if (!RgbService.IsValidHex(hex, out _))
                {
                    await WriteJsonAsync(resp, 422, new { detail = "Invalid hex color format. Use #RRGGBB." });
                    return;
                }

                _profiles.Upsert(new RgbProfilePreset { Name = name, Description = desc, DefaultHex = hex.ToUpperInvariant(), DefaultMode = mode });
                await WriteJsonAsync(resp, 200, new { status = "saved", name = name.Trim().ToLowerInvariant() });
                return;
            }

            if (req.HttpMethod == "POST" && path.StartsWith("/profile/", StringComparison.OrdinalIgnoreCase))
            {
                string name = Uri.UnescapeDataString(path["/profile/".Length..]);
                var res = _rgb.ApplyProfile(name);
                await WriteOperationResultAsync(resp, res);
                return;
            }

            if (req.HttpMethod == "POST" && path == "/off")
            {
                var res = _rgb.TurnAllOff();
                await WriteOperationResultAsync(resp, res);
                return;
            }

            await WriteJsonAsync(resp, 404, new { detail = $"Endpoint '{req.HttpMethod} {path}' not found." });
        }
        catch (Exception ex)
        {
            await WriteJsonAsync(resp, 500, new { detail = ex.Message });
        }
    }

    private static async Task<JsonElement> ReadBodyJsonAsync(HttpListenerRequest req)
    {
        using var reader = new StreamReader(req.InputStream, req.ContentEncoding ?? Encoding.UTF8);
        string raw = await reader.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(raw)) return default;
        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement.Clone();
    }

    private static int? TryGetInt(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number)
            return v.GetInt32();
        return null;
    }

    private static string? TryGetString(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }

    private static async Task WriteOperationResultAsync(HttpListenerResponse resp, RgbOperationResult res)
    {
        if (res.RetryAfterSeconds.HasValue)
        {
            await WriteJsonAsync(resp, res.StatusCode, new { detail = res.Message, retry_after = res.RetryAfterSeconds.Value });
            return;
        }
        await WriteJsonAsync(resp, res.StatusCode, new { ok = res.Success, message = res.Message });
    }

    private static async Task WriteJsonAsync(HttpListenerResponse resp, int statusCode, object payload)
    {
        resp.StatusCode = statusCode;
        resp.ContentType = "application/json; charset=utf-8";
        byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOpts));
        resp.ContentLength64 = bytes.Length;
        await resp.OutputStream.WriteAsync(bytes);
        resp.Close();
    }

    public void Dispose() => Stop();
}
