namespace AniketTools.Models;

public class WeatherBundle
{
    public SavedLocation Location { get; set; } = new();
    public bool IsAutoLocation { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.Now;
    public CurrentWeather Current { get; set; } = new();
    public AirQualityData AirQuality { get; set; } = new();
    public List<HourlyForecastItem> Hourly { get; set; } = new();
    public List<DailyForecastItem> Daily { get; set; } = new();
    public List<string> ActiveAlerts { get; set; } = new();
}

public class CurrentWeather
{
    public double TemperatureC { get; set; }
    public double FeelsLikeC { get; set; }
    public int HumidityPercent { get; set; }
    public double WindSpeedKmh { get; set; }
    public int WindDirectionDeg { get; set; }
    public double PrecipitationMm { get; set; }
    public int WeatherCode { get; set; }
    public bool IsDay { get; set; } = true;
    public double UvIndex { get; set; }
    public double PressureHpa { get; set; }
    public double VisibilityKm { get; set; }
    public string Sunrise { get; set; } = "--:--";
    public string Sunset { get; set; } = "--:--";

    public string ConditionText => WmoWeatherHelper.GetDescription(WeatherCode);
    public string IconGlyph => WmoWeatherHelper.GetEmoji(WeatherCode, IsDay);
}

public class AirQualityData
{
    public int UsAqi { get; set; }
    public int EuropeanAqi { get; set; }
    public double Pm25 { get; set; }
    public double Pm10 { get; set; }
    public double Ozone { get; set; }
    public double No2 { get; set; }

    public string Category => UsAqi switch
    {
        <= 50 => "Good",
        <= 100 => "Moderate",
        <= 150 => "Sensitive",
        <= 200 => "Unhealthy",
        <= 300 => "Very Unhealthy",
        _ => "Hazardous"
    };

    public string ColorHex => UsAqi switch
    {
        <= 50 => "#22C55E",
        <= 100 => "#EAB308",
        <= 150 => "#F97316",
        <= 200 => "#EF4444",
        <= 300 => "#A855F7",
        _ => "#991B1B"
    };
}

public class HourlyForecastItem
{
    public DateTime Time { get; set; }
    public double TemperatureC { get; set; }
    public int PrecipitationProbability { get; set; }
    public int WeatherCode { get; set; }
    public bool IsDay { get; set; } = true;

    public string TimeLabel => Time.ToString("HH:mm");
    public string IconGlyph => WmoWeatherHelper.GetEmoji(WeatherCode, IsDay);
}

public class DailyForecastItem
{
    public DateTime Date { get; set; }
    public double TempMaxC { get; set; }
    public double TempMinC { get; set; }
    public int PrecipitationProbabilityMax { get; set; }
    public int WeatherCode { get; set; }
    public double UvIndexMax { get; set; }

    public string DayLabel => Date.Date == DateTime.Today ? "Today" : Date.ToString("ddd, MMM d");
    public string IconGlyph => WmoWeatherHelper.GetEmoji(WeatherCode, true);
    public string ConditionText => WmoWeatherHelper.GetDescription(WeatherCode);
}

public static class WmoWeatherHelper
{
    public static string GetDescription(int code) => code switch
    {
        0 => "Clear Sky",
        1 => "Mainly Clear",
        2 => "Partly Cloudy",
        3 => "Overcast",
        45 => "Foggy",
        48 => "Rime Fog",
        51 => "Light Drizzle",
        53 => "Moderate Drizzle",
        55 => "Dense Drizzle",
        56 or 57 => "Freezing Drizzle",
        61 => "Light Rain",
        63 => "Moderate Rain",
        65 => "Heavy Rain",
        66 or 67 => "Freezing Rain",
        71 => "Light Snow",
        73 => "Moderate Snow",
        75 => "Heavy Snow",
        77 => "Snow Grains",
        80 => "Light Showers",
        81 => "Rain Showers",
        82 => "Violent Showers",
        85 or 86 => "Snow Showers",
        95 => "Thunderstorm",
        96 or 99 => "Thunderstorm & Hail",
        _ => "Unknown"
    };

    public static string GetEmoji(int code, bool isDay) => code switch
    {
        0 => isDay ? "☀️" : "🌙",
        1 => isDay ? "🌤️" : "🌙",
        2 => isDay ? "⛅" : "☁️",
        3 => "☁️",
        45 or 48 => "🌫️",
        51 or 53 or 55 or 56 or 57 => "🌦️",
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => "🌧️",
        71 or 73 or 75 or 77 or 85 or 86 => "❄️",
        95 or 96 or 99 => "⛈️",
        _ => "🌡️"
    };

    public static bool IsRainOrStorm(int code) =>
        code is >= 51 and <= 67 or >= 80 and <= 82 or >= 95 and <= 99;

    public static string FormatTemp(double tempC, TemperatureUnit unit)
    {
        if (unit == TemperatureUnit.Fahrenheit)
            return $"{Math.Round(tempC * 9.0 / 5.0 + 32)}°F";
        return $"{Math.Round(tempC)}°C";
    }

    public static int FormatTempShort(double tempC, TemperatureUnit unit)
    {
        if (unit == TemperatureUnit.Fahrenheit)
            return (int)Math.Round(tempC * 9.0 / 5.0 + 32);
        return (int)Math.Round(tempC);
    }

    public static string FormatSpeed(double kmh, SpeedUnit unit)
    {
        if (unit == SpeedUnit.Mph)
            return $"{kmh * 0.621371:0.0} mph";
        return $"{kmh:0.0} km/h";
    }
}
