using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AniketTools.Controls;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class WeatherView : UserControl
{
    private readonly WeatherService _weatherService;
    private readonly SettingsService _settingsService;

    public WeatherView(WeatherService weatherService, SettingsService settingsService)
    {
        InitializeComponent();
        _weatherService = weatherService;
        _settingsService = settingsService;

        _weatherService.WeatherUpdated += bundle => Dispatcher.Invoke(() => Render(bundle));
        _settingsService.SettingsChanged += _ => Dispatcher.Invoke(() =>
        {
            UpdateModeButtons();
            if (_weatherService.Latest != null) Render(_weatherService.Latest);
        });

        UpdateModeButtons();
        RebuildFavorites();
        if (_weatherService.Latest != null) Render(_weatherService.Latest);
    }

    private void UpdateModeButtons()
    {
        bool isAuto = _settingsService.Current.LocationMode == LocationMode.Auto;
        AutoModeBtn.Style = (Style)FindResource(isAuto ? "AccentButton" : "SoftButton");
        ManualModeBtn.Style = (Style)FindResource(!isAuto ? "AccentButton" : "SoftButton");
        ManualSearchPanel.Visibility = isAuto ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RebuildFavorites()
    {
        FavoritesPanel.Children.Clear();
        foreach (var fav in _settingsService.Current.FavoriteLocations)
        {
            var btn = new Button
            {
                Content = fav.Name,
                Style = (Style)FindResource("SoftButton"),
                Padding = new Thickness(9, 4, 9, 4),
                Margin = new Thickness(0, 0, 5, 5),
                FontSize = 11,
                Tag = fav
            };
            btn.Click += async (_, _) =>
            {
                _settingsService.Current.LocationMode = LocationMode.Manual;
                _settingsService.Current.ManualLocation = fav;
                _settingsService.Save();
                UpdatedText.Text = "Updating…";
                await _weatherService.RefreshAsync();
            };
            FavoritesPanel.Children.Add(btn);
        }
    }

    public void Render(WeatherBundle b)
    {
        var s = _settingsService.Current;

        HeroWeatherArt.WeatherCode = b.Current.WeatherCode;
        HeroWeatherArt.IsDay = b.Current.IsDay;
        HeroTemp.Text = WmoWeatherHelper.FormatTemp(b.Current.TemperatureC, s.TempUnit);
        HeroCondition.Text = b.Current.ConditionText;
        HeroLocation.Text = b.Location.DisplayName;
        HeroFeels.Text = $"Feels like {WmoWeatherHelper.FormatTemp(b.Current.FeelsLikeC, s.TempUnit)}";
        ModeBadgeText.Text = b.IsAutoLocation ? "AUTO GPS/IP" : "MANUAL";
        UpdatedText.Text = $"Updated {b.FetchedAt:HH:mm}";

        // AQI Radial Gauge
        var aqiColor = ThemeService.ParseColor(b.AirQuality.ColorHex, Colors.LimeGreen);
        AqiGauge.Value = Math.Min(300, b.AirQuality.UsAqi);
        AqiGauge.CenterValueText = b.AirQuality.UsAqi > 0 ? b.AirQuality.UsAqi.ToString() : "--";
        AqiGauge.RingBrush = new SolidColorBrush(aqiColor);
        AqiCategoryText.Text = b.AirQuality.UsAqi > 0 ? b.AirQuality.Category : "N/A";
        AqiCategoryPill.Background = new SolidColorBrush(aqiColor);
        PmDetailText.Text = $"PM2.5 {b.AirQuality.Pm25} • PM10 {b.AirQuality.Pm10}";

        Pm25Text.Text = $"{b.AirQuality.Pm25} µg";
        Pm10Text.Text = $"{b.AirQuality.Pm10} µg";
        OzoneText.Text = $"{b.AirQuality.Ozone} µg";
        No2Text.Text = $"{b.AirQuality.No2} µg";

        // Metrics
        HumidityText.Text = $"{b.Current.HumidityPercent}%";
        WindText.Text = WmoWeatherHelper.FormatSpeed(b.Current.WindSpeedKmh, s.WindSpeedUnit);
        UvText.Text = $"{b.Current.UvIndex:0.0}";
        PressureText.Text = $"{b.Current.PressureHpa:0} hPa";
        VisibilityText.Text = b.Current.VisibilityKm > 0 ? $"{b.Current.VisibilityKm:0.0} km" : "--";
        SunText.Text = $"{b.Current.Sunrise} / {b.Current.Sunset}";

        // Alerts
        AlertsStack.Children.Clear();
        if (b.ActiveAlerts.Count > 0)
        {
            AlertsBanner.Visibility = Visibility.Visible;
            foreach (var alert in b.ActiveAlerts)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
                row.Children.Add(new TextBlock
                {
                    Text = "\uE7BA",
                    FontFamily = (FontFamily)FindResource("FluentIconFont"),
                    Foreground = (Brush)FindResource("WarningBrush"),
                    FontSize = 13,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                row.Children.Add(new TextBlock
                {
                    Text = alert.Replace("🔥 ", "").Replace("🌧️ ", "").Replace("😷 ", "").Trim(),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                });
                AlertsStack.Children.Add(row);
            }
        }
        else
        {
            AlertsBanner.Visibility = Visibility.Collapsed;
        }

        // Hourly vector cards
        HourlyPanel.Children.Clear();
        foreach (var h in b.Hourly.Take(16))
        {
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = h.TimeLabel,
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = (Brush)FindResource("TextSecondaryBrush")
            });
            stack.Children.Add(new VectorWeatherIcon
            {
                WeatherCode = h.WeatherCode,
                IsDay = h.IsDay,
                Width = 34,
                Height = 34,
                Margin = new Thickness(0, 4, 0, 4)
            });
            stack.Children.Add(new TextBlock
            {
                Text = WmoWeatherHelper.FormatTemp(h.TemperatureC, s.TempUnit),
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            stack.Children.Add(new TextBlock
            {
                Text = $"{h.PrecipitationProbability}% rain",
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = (Brush)FindResource("AccentBrush"),
                Margin = new Thickness(0, 2, 0, 0)
            });

            HourlyPanel.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Padding = new Thickness(8, 8, 8, 8),
                Margin = new Thickness(0, 0, 6, 0),
                Width = 72,
                Child = stack
            });
        }

        // 7-day forecast with vector weather icons & temp bar
        DailyPanel.Children.Clear();
        double weekMin = b.Daily.Select(d => d.TempMinC).DefaultIfEmpty(0).Min();
        double weekMax = b.Daily.Select(d => d.TempMaxC).DefaultIfEmpty(40).Max();
        double weekSpan = Math.Max(1, weekMax - weekMin);

        for (int i = 0; i < b.Daily.Count; i++)
        {
            var d = b.Daily[i];
            var row = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });

            var dayTxt = new TextBlock { Text = d.DayLabel, FontSize = 12, FontWeight = i == 0 ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
            var iconArt = new VectorWeatherIcon { WeatherCode = d.WeatherCode, IsDay = true, Width = 26, Height = 26, HorizontalAlignment = HorizontalAlignment.Left };
            var condTxt = new TextBlock { Text = d.ConditionText, FontSize = 11.5, Foreground = (Brush)FindResource("TextSecondaryBrush"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var rainTxt = new TextBlock { Text = $"{d.PrecipitationProbabilityMax}%", FontSize = 10.5, Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center };

            // Temperature Range Bar
            var rangeTrack = new Grid { Height = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 8, 0) };
            rangeTrack.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = (Brush)FindResource("SurfaceBrush") });
            double leftPct = (d.TempMinC - weekMin) / weekSpan;
            double widthPct = Math.Max(0.12, (d.TempMaxC - d.TempMinC) / weekSpan);
            var rangeFill = new Border
            {
                CornerRadius = new CornerRadius(3),
                Background = (Brush)FindResource("AccentGradientBrush"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = Math.Max(10, 76 * widthPct),
                Margin = new Thickness(76 * leftPct, 0, 0, 0)
            };
            rangeTrack.Children.Add(rangeFill);

            var tempTxt = new TextBlock
            {
                Text = $"{WmoWeatherHelper.FormatTempShort(d.TempMaxC, s.TempUnit)}° / {WmoWeatherHelper.FormatTempShort(d.TempMinC, s.TempUnit)}°",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(dayTxt, 0);
            Grid.SetColumn(iconArt, 1);
            Grid.SetColumn(condTxt, 2);
            Grid.SetColumn(rainTxt, 3);
            Grid.SetColumn(rangeTrack, 4);
            Grid.SetColumn(tempTxt, 5);

            row.Children.Add(dayTxt);
            row.Children.Add(iconArt);
            row.Children.Add(condTxt);
            row.Children.Add(rainTxt);
            row.Children.Add(rangeTrack);
            row.Children.Add(tempTxt);
            DailyPanel.Children.Add(row);

            if (i < b.Daily.Count - 1)
                DailyPanel.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("BorderBrush"), Opacity = 0.35 });
        }
    }

    private async void AutoMode_Click(object sender, RoutedEventArgs e)
    {
        _settingsService.Current.LocationMode = LocationMode.Auto;
        _settingsService.Save();
        UpdateModeButtons();
        UpdatedText.Text = "Detecting…";
        await _weatherService.RefreshAsync();
    }

    private void ManualMode_Click(object sender, RoutedEventArgs e)
    {
        _settingsService.Current.LocationMode = LocationMode.Manual;
        _settingsService.Save();
        UpdateModeButtons();
        CitySearchBox.Focus();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        UpdatedText.Text = "Refreshing…";
        await _weatherService.RefreshAsync();
    }

    private async void SearchCity_Click(object sender, RoutedEventArgs e) => await RunCitySearchAsync();
    private async void CitySearchBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) await RunCitySearchAsync(); }

    private async Task RunCitySearchAsync()
    {
        var results = await _weatherService.SearchCitiesAsync(CitySearchBox.Text);
        SearchResultsList.ItemsSource = results;
    }

    private async void SelectSearchResult_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SavedLocation loc)
        {
            _settingsService.Current.LocationMode = LocationMode.Manual;
            _settingsService.Current.ManualLocation = loc;

            if (!_settingsService.Current.FavoriteLocations.Any(f =>
                f.Name.Equals(loc.Name, StringComparison.OrdinalIgnoreCase) &&
                f.Country.Equals(loc.Country, StringComparison.OrdinalIgnoreCase)))
            {
                _settingsService.Current.FavoriteLocations.Insert(0, loc);
                if (_settingsService.Current.FavoriteLocations.Count > 6)
                    _settingsService.Current.FavoriteLocations.RemoveAt(6);
            }

            _settingsService.Save();
            SearchResultsList.ItemsSource = null;
            CitySearchBox.Text = "";
            RebuildFavorites();
            UpdatedText.Text = "Updating…";
            await _weatherService.RefreshAsync();
        }
    }
}
