using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using AniketTools.Models;

namespace AniketTools.Services;

public class WeatherService
{
    private readonly HttpClient _http;
    private readonly SettingsService _settingsService;
    private readonly string _cachePath;
    private readonly Dictionary<string, DateTime> _lastAlertSent = new();

    public WeatherBundle? Latest { get; private set; }
    public string? LastError { get; private set; }

    public event Action<WeatherBundle>? WeatherUpdated;
    public event Action<string, string>? AlertTriggered; // title, message

    public WeatherService(SettingsService settingsService)
    {
        _settingsService = settingsService;
        _cachePath = System.IO.Path.Combine(settingsService.DataDirectory, "weather_cache.json");
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("DruToSmartAssistant/3.0 (+https://open-meteo.com)");
        LoadCache();
    }

    private void LoadCache()
    {
        try
        {
            if (System.IO.File.Exists(_cachePath))
                Latest = JsonSerializer.Deserialize<WeatherBundle>(System.IO.File.ReadAllText(_cachePath));
        }
        catch { }
    }

    private void SaveCache(WeatherBundle bundle)
    {
        try { System.IO.File.WriteAllText(_cachePath, JsonSerializer.Serialize(bundle)); } catch { }
    }

    public async Task<SavedLocation?> DetectAutoLocationAsync()
    {
        // Primary: ipwho.is (HTTPS, free, no key)
        try
        {
            using var resp = await _http.GetAsync("https://ipwho.is/");
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("success", out var succ) && succ.GetBoolean())
                {
                    return new SavedLocation
                    {
                        Name = root.TryGetProperty("city", out var c) ? c.GetString() ?? "Unknown" : "Unknown",
                        Admin1 = root.TryGetProperty("region", out var r) ? r.GetString() ?? "" : "",
                        Country = root.TryGetProperty("country", out var co) ? co.GetString() ?? "" : "",
                        Latitude = root.GetProperty("latitude").GetDouble(),
                        Longitude = root.GetProperty("longitude").GetDouble()
                    };
                }
            }
        }
        catch { /* fallback below */ }

        // Fallback: ip-api.com
        try
        {
            using var resp = await _http.GetAsync("http://ip-api.com/json/?fields=status,city,regionName,country,lat,lon");
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("status", out var st) && st.GetString() == "success")
                {
                    return new SavedLocation
                    {
                        Name = root.GetProperty("city").GetString() ?? "Unknown",
                        Admin1 = root.GetProperty("regionName").GetString() ?? "",
                        Country = root.GetProperty("country").GetString() ?? "",
                        Latitude = root.GetProperty("lat").GetDouble(),
                        Longitude = root.GetProperty("lon").GetDouble()
                    };
                }
            }
        }
        catch { /* fallback to saved manual location */ }

        return null;
    }

    public async Task<List<SavedLocation>> SearchCitiesAsync(string query)
    {
        var results = new List<SavedLocation>();
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
            return results;

        try
        {
            var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(query.Trim())}&count=8&language=en&format=json";
            var json = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("results", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return results;

            foreach (var item in arr.EnumerateArray())
            {
                results.Add(new SavedLocation
                {
                    Name = item.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                    Admin1 = item.TryGetProperty("admin1", out var a) ? a.GetString() ?? "" : "",
                    Country = item.TryGetProperty("country", out var c) ? c.GetString() ?? "" : "",
                    Latitude = item.TryGetProperty("latitude", out var lat) ? lat.GetDouble() : 0,
                    Longitude = item.TryGetProperty("longitude", out var lon) ? lon.GetDouble() : 0
                });
            }
        }
        catch (Exception ex)
        {
            LastError = $"City search failed: {ex.Message}";
        }

        return results;
    }

    public async Task<WeatherBundle?> RefreshAsync()
    {
        var settings = _settingsService.Current;
        SavedLocation location;
        bool isAuto = settings.LocationMode == LocationMode.Auto;

        if (isAuto)
        {
            var detected = await DetectAutoLocationAsync();
            location = detected ?? settings.ManualLocation;
            if (detected == null) isAuto = false;
        }
        else
        {
            location = settings.ManualLocation;
        }

        try
        {
            string latStr = location.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
            string lonStr = location.Longitude.ToString("0.####", CultureInfo.InvariantCulture);

            string forecastUrl =
                $"https://api.open-meteo.com/v1/forecast?latitude={latStr}&longitude={lonStr}" +
                "&current=temperature_2m,relative_humidity_2m,apparent_temperature,is_day,precipitation,weather_code,pressure_msl,wind_speed_10m,wind_direction_10m" +
                "&hourly=temperature_2m,precipitation_probability,weather_code,is_day,visibility,uv_index" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,uv_index_max,precipitation_probability_max" +
                "&timezone=auto&forecast_days=7";

            string aqiUrl =
                $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={latStr}&longitude={lonStr}" +
                "&current=us_aqi,european_aqi,pm10,pm2_5,nitrogen_dioxide,ozone&timezone=auto";

            var forecastTask = _http.GetStringAsync(forecastUrl);
            var aqiTask = TryGetStringAsync(aqiUrl);

            await Task.WhenAll((Task)forecastTask, aqiTask);

            var bundle = ParseWeather(forecastTask.Result, aqiTask.Result, location, isAuto);
            EvaluateAlerts(bundle, settings);

            Latest = bundle;
            LastError = null;
            SaveCache(bundle);
            WeatherUpdated?.Invoke(bundle);
            return bundle;
        }
        catch (Exception ex)
        {
            LastError = $"Weather fetch failed: {ex.Message}";
            return Latest;
        }
    }

    private async Task<string?> TryGetStringAsync(string url)
    {
        try
        {
            return await _http.GetStringAsync(url);
        }
        catch
        {
            return null;
        }
    }

    private static WeatherBundle ParseWeather(string forecastJson, string? aqiJson, SavedLocation location, bool isAuto)
    {
        var bundle = new WeatherBundle
        {
            Location = location,
            IsAutoLocation = isAuto,
            FetchedAt = DateTime.Now
        };

        using (var doc = JsonDocument.Parse(forecastJson))
        {
            var root = doc.RootElement;

            if (root.TryGetProperty("current", out var cur))
            {
                bundle.Current = new CurrentWeather
                {
                    TemperatureC = GetDouble(cur, "temperature_2m"),
                    FeelsLikeC = GetDouble(cur, "apparent_temperature"),
                    HumidityPercent = (int)Math.Round(GetDouble(cur, "relative_humidity_2m")),
                    WindSpeedKmh = GetDouble(cur, "wind_speed_10m"),
                    WindDirectionDeg = (int)Math.Round(GetDouble(cur, "wind_direction_10m")),
                    PrecipitationMm = GetDouble(cur, "precipitation"),
                    WeatherCode = (int)Math.Round(GetDouble(cur, "weather_code")),
                    IsDay = GetDouble(cur, "is_day", 1) >= 0.5,
                    PressureHpa = GetDouble(cur, "pressure_msl")
                };
            }

            if (root.TryGetProperty("hourly", out var hourly) && hourly.TryGetProperty("time", out var hTimes))
            {
                var temps = hourly.GetProperty("temperature_2m");
                var probs = hourly.GetProperty("precipitation_probability");
                var codes = hourly.GetProperty("weather_code");
                var isDays = hourly.GetProperty("is_day");
                bool hasVis = hourly.TryGetProperty("visibility", out var visArr);
                bool hasUv = hourly.TryGetProperty("uv_index", out var uvArr);

                var now = DateTime.Now;
                bool matchedCurrentHour = false;

                int count = hTimes.GetArrayLength();
                for (int i = 0; i < count; i++)
                {
                    if (!DateTime.TryParse(hTimes[i].GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
                        continue;

                    if (!matchedCurrentHour && t >= now.AddMinutes(-59))
                    {
                        matchedCurrentHour = true;
                        if (hasVis && visArr[i].ValueKind == JsonValueKind.Number)
                            bundle.Current.VisibilityKm = Math.Round(visArr[i].GetDouble() / 1000.0, 1);
                        if (hasUv && uvArr[i].ValueKind == JsonValueKind.Number)
                            bundle.Current.UvIndex = Math.Round(uvArr[i].GetDouble(), 1);
                    }

                    if (t >= now.AddMinutes(-30) && bundle.Hourly.Count < 24)
                    {
                        bundle.Hourly.Add(new HourlyForecastItem
                        {
                            Time = t,
                            TemperatureC = GetArrayDouble(temps, i),
                            PrecipitationProbability = (int)Math.Round(GetArrayDouble(probs, i)),
                            WeatherCode = (int)Math.Round(GetArrayDouble(codes, i)),
                            IsDay = GetArrayDouble(isDays, i, 1) >= 0.5
                        });
                    }
                }
            }

            if (root.TryGetProperty("daily", out var daily) && daily.TryGetProperty("time", out var dTimes))
            {
                var maxT = daily.GetProperty("temperature_2m_max");
                var minT = daily.GetProperty("temperature_2m_min");
                var codes = daily.GetProperty("weather_code");
                var probs = daily.GetProperty("precipitation_probability_max");
                var uvs = daily.GetProperty("uv_index_max");
                bool hasSunrise = daily.TryGetProperty("sunrise", out var sunrises);
                bool hasSunset = daily.TryGetProperty("sunset", out var sunsets);
                bool hasSun = hasSunrise && hasSunset;

                int count = dTimes.GetArrayLength();
                for (int i = 0; i < count; i++)
                {
                    if (!DateTime.TryParse(dTimes[i].GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                        continue;

                    if (i == 0 && hasSun)
                    {
                        if (DateTime.TryParse(sunrises[0].GetString(), out var sr))
                            bundle.Current.Sunrise = sr.ToString("HH:mm");
                        if (DateTime.TryParse(sunsets[0].GetString(), out var ss))
                            bundle.Current.Sunset = ss.ToString("HH:mm");
                    }

                    bundle.Daily.Add(new DailyForecastItem
                    {
                        Date = d,
                        TempMaxC = GetArrayDouble(maxT, i),
                        TempMinC = GetArrayDouble(minT, i),
                        WeatherCode = (int)Math.Round(GetArrayDouble(codes, i)),
                        PrecipitationProbabilityMax = (int)Math.Round(GetArrayDouble(probs, i)),
                        UvIndexMax = GetArrayDouble(uvs, i)
                    });
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(aqiJson))
        {
            try
            {
                using var aqiDoc = JsonDocument.Parse(aqiJson);
                if (aqiDoc.RootElement.TryGetProperty("current", out var ac))
                {
                    bundle.AirQuality = new AirQualityData
                    {
                        UsAqi = (int)Math.Round(GetDouble(ac, "us_aqi")),
                        EuropeanAqi = (int)Math.Round(GetDouble(ac, "european_aqi")),
                        Pm25 = Math.Round(GetDouble(ac, "pm2_5"), 1),
                        Pm10 = Math.Round(GetDouble(ac, "pm10"), 1),
                        Ozone = Math.Round(GetDouble(ac, "ozone"), 1),
                        No2 = Math.Round(GetDouble(ac, "nitrogen_dioxide"), 1)
                    };
                }
            }
            catch { /* keep default AQI */ }
        }

        return bundle;
    }

    private void EvaluateAlerts(WeatherBundle bundle, AppSettings settings)
    {
        bundle.ActiveAlerts.Clear();

        // Heat alert
        if (bundle.Current.TemperatureC >= settings.HeatAlertCelsiusThreshold)
        {
            var msg = $"High heat alert: {WmoWeatherHelper.FormatTemp(bundle.Current.TemperatureC, settings.TempUnit)} (Feels like {WmoWeatherHelper.FormatTemp(bundle.Current.FeelsLikeC, settings.TempUnit)}) in {bundle.Location.Name}.";
            bundle.ActiveAlerts.Add("🔥 " + msg);
            TryNotify("heat", "Heat Advisory", msg, settings.EnableWeatherAlerts);
        }

        // Rain / Storm alert (current or next 3 hours)
        int maxNext3hRain = bundle.Hourly.Take(3).Select(h => h.PrecipitationProbability).DefaultIfEmpty(0).Max();
        if (WmoWeatherHelper.IsRainOrStorm(bundle.Current.WeatherCode) || maxNext3hRain >= settings.RainAlertProbabilityThreshold)
        {
            var msg = WmoWeatherHelper.IsRainOrStorm(bundle.Current.WeatherCode)
                ? $"Currently {bundle.Current.ConditionText} in {bundle.Location.Name}. Carry an umbrella!"
                : $"Rain likely soon ({maxNext3hRain}% chance in the next 3 hours) in {bundle.Location.Name}.";
            bundle.ActiveAlerts.Add("🌧️ " + msg);
            TryNotify("rain", "Rain Alert", msg, settings.EnableWeatherAlerts);
        }

        // AQI alert
        if (bundle.AirQuality.UsAqi >= settings.AqiAlertThreshold)
        {
            var msg = $"Air quality is {bundle.AirQuality.Category} (US AQI {bundle.AirQuality.UsAqi}, PM2.5: {bundle.AirQuality.Pm25} µg/m³).";
            bundle.ActiveAlerts.Add("😷 " + msg);
            TryNotify("aqi", "Air Quality Alert", msg, settings.EnableWeatherAlerts);
        }
    }

    private void TryNotify(string key, string title, string message, bool enabled)
    {
        if (!enabled) return;
        if (_lastAlertSent.TryGetValue(key, out var last) && (DateTime.Now - last).TotalMinutes < 60)
            return;

        _lastAlertSent[key] = DateTime.Now;
        AlertTriggered?.Invoke(title, message);
    }

    private static double GetDouble(JsonElement obj, string prop, double fallback = 0)
    {
        if (obj.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.Number)
            return el.GetDouble();
        return fallback;
    }

    private static double GetArrayDouble(JsonElement arr, int index, double fallback = 0)
    {
        if (index >= 0 && index < arr.GetArrayLength() && arr[index].ValueKind == JsonValueKind.Number)
            return arr[index].GetDouble();
        return fallback;
    }
}
