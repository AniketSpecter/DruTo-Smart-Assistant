using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AniketTools.Controls;

/// <summary>
/// Renders crisp, multi-color gradient vector weather illustrations (zero monochrome emojis).
/// </summary>
public class VectorWeatherIcon : Viewbox
{
    public static readonly DependencyProperty WeatherCodeProperty =
        DependencyProperty.Register(nameof(WeatherCode), typeof(int), typeof(VectorWeatherIcon),
            new PropertyMetadata(0, OnVisualChanged));

    public static readonly DependencyProperty IsDayProperty =
        DependencyProperty.Register(nameof(IsDay), typeof(bool), typeof(VectorWeatherIcon),
            new PropertyMetadata(true, OnVisualChanged));

    public int WeatherCode
    {
        get => (int)GetValue(WeatherCodeProperty);
        set => SetValue(WeatherCodeProperty, value);
    }

    public bool IsDay
    {
        get => (bool)GetValue(IsDayProperty);
        set => SetValue(IsDayProperty, value);
    }

    private readonly Canvas _canvas;

    public VectorWeatherIcon()
    {
        Stretch = Stretch.Uniform;
        _canvas = new Canvas { Width = 64, Height = 64 };
        Child = _canvas;
        Rebuild();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is VectorWeatherIcon v) v.Rebuild();
    }

    private void Rebuild()
    {
        _canvas.Children.Clear();
        int code = WeatherCode;
        bool isDay = IsDay;

        if (code == 0) // Clear
        {
            if (isDay) AddSun(32, 32, 16, withRays: true);
            else AddMoon(32, 32, 1.15);
        }
        else if (code is 1 or 2) // Mainly Clear / Partly Cloudy
        {
            if (isDay) AddSun(40, 22, 11.5, withRays: true);
            else AddMoon(42, 22, 0.85);
            AddCloud(12, 28, 1.0, dark: false);
        }
        else if (code == 3) // Overcast
        {
            AddCloud(20, 18, 0.78, dark: true);
            AddCloud(10, 27, 1.02, dark: false);
        }
        else if (code is 45 or 48) // Fog
        {
            AddCloud(12, 18, 0.92, dark: false);
            AddFogLines();
        }
        else if (code is >= 51 and <= 67 or >= 80 and <= 82) // Drizzle / Rain / Showers
        {
            if (code is 51 or 53 or 80 && isDay)
                AddSun(42, 18, 9.5, withRays: false);
            AddCloud(12, 16, 0.96, dark: code >= 63);
            AddRainDrops(heavy: code is 65 or 82);
        }
        else if (code is >= 71 and <= 77 or 85 or 86) // Snow
        {
            AddCloud(12, 16, 0.96, dark: false);
            AddSnowDots();
        }
        else if (code is 95 or 96 or 99) // Thunderstorm
        {
            AddCloud(12, 14, 0.98, dark: true);
            AddLightningBolt();
            AddRainDrops(heavy: false, shiftX: -8);
        }
        else
        {
            AddSun(38, 22, 11, withRays: true);
            AddCloud(12, 28, 0.95, dark: false);
        }
    }

    private void AddSun(double cx, double cy, double r, bool withRays)
    {
        if (withRays)
        {
            var rayBrush = new SolidColorBrush(Color.FromArgb(200, 253, 224, 71));
            for (int i = 0; i < 8; i++)
            {
                double ang = i * Math.PI / 4.0;
                double x1 = cx + Math.Cos(ang) * (r + 3.5);
                double y1 = cy + Math.Sin(ang) * (r + 3.5);
                double x2 = cx + Math.Cos(ang) * (r + 8.5);
                double y2 = cy + Math.Sin(ang) * (r + 8.5);
                _canvas.Children.Add(new Line
                {
                    X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                    Stroke = rayBrush,
                    StrokeThickness = 2.6,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
        }

        var grad = new RadialGradientBrush(
            Color.FromRgb(254, 240, 138),
            Color.FromRgb(245, 158, 11))
        {
            GradientOrigin = new Point(0.32, 0.3),
            Center = new Point(0.5, 0.5)
        };

        var sun = new Ellipse
        {
            Width = r * 2,
            Height = r * 2,
            Fill = grad,
            Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(251, 191, 36),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.7
            }
        };
        Canvas.SetLeft(sun, cx - r);
        Canvas.SetTop(sun, cy - r);
        _canvas.Children.Add(sun);
    }

    private void AddMoon(double cx, double cy, double scale)
    {
        var moonPath = new Path
        {
            Data = Geometry.Parse("M 14,2 A 14,14 0 1,0 26,20 A 11,11 0 1,1 14,2 Z"),
            Fill = new LinearGradientBrush(
                Color.FromRgb(224, 242, 254),
                Color.FromRgb(129, 140, 248),
                new Point(0, 0), new Point(1, 1)),
            RenderTransform = new ScaleTransform(scale, scale),
            Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(165, 180, 252),
                BlurRadius = 10,
                ShadowDepth = 0,
                Opacity = 0.65
            }
        };
        Canvas.SetLeft(moonPath, cx - 14 * scale);
        Canvas.SetTop(moonPath, cy - 14 * scale);
        _canvas.Children.Add(moonPath);

        // Twinkle star
        var star = new Ellipse
        {
            Width = 3.5, Height = 3.5,
            Fill = new SolidColorBrush(Color.FromRgb(253, 224, 71))
        };
        Canvas.SetLeft(star, cx + 12);
        Canvas.SetTop(star, cy - 12);
        _canvas.Children.Add(star);
    }

    private void AddCloud(double x, double y, double scale, bool dark)
    {
        var fill = dark
            ? new LinearGradientBrush(Color.FromRgb(148, 163, 184), Color.FromRgb(71, 85, 105), new Point(0, 0), new Point(0, 1))
            : new LinearGradientBrush(Color.FromRgb(248, 250, 252), Color.FromRgb(186, 214, 242), new Point(0, 0), new Point(0, 1));

        var path = new Path
        {
            Data = Geometry.Parse("M 10,24 L 34,24 A 8,8 0 0,0 35,8.5 A 11,11 0 0,0 14,6 A 9,9 0 0,0 10,24 Z"),
            Fill = fill,
            RenderTransform = new ScaleTransform(scale, scale),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 6,
                ShadowDepth = 2,
                Opacity = 0.28
            }
        };
        Canvas.SetLeft(path, x);
        Canvas.SetTop(path, y);
        _canvas.Children.Add(path);
    }

    private void AddRainDrops(bool heavy, double shiftX = 0)
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(56, 189, 248),
            Color.FromRgb(59, 130, 246),
            new Point(0, 0), new Point(0, 1));

        double[] xs = heavy ? new[] { 18.0, 26.0, 34.0, 42.0 } : new[] { 21.0, 31.0, 41.0 };
        for (int i = 0; i < xs.Length; i++)
        {
            double x = xs[i] + shiftX;
            double yOff = (i % 2) * 3.5;
            _canvas.Children.Add(new Line
            {
                X1 = x, Y1 = 44 + yOff,
                X2 = x - 3.5, Y2 = 54 + yOff,
                Stroke = brush,
                StrokeThickness = 2.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }
    }

    private void AddSnowDots()
    {
        var brush = new SolidColorBrush(Color.FromRgb(224, 242, 254));
        (double x, double y)[] pts = { (20, 46), (31, 50), (42, 46), (25, 55), (37, 55) };
        foreach (var (x, y) in pts)
        {
            var dot = new Ellipse { Width = 4.5, Height = 4.5, Fill = brush };
            Canvas.SetLeft(dot, x);
            Canvas.SetTop(dot, y);
            _canvas.Children.Add(dot);
        }
    }

    private void AddLightningBolt()
    {
        var bolt = new Path
        {
            Data = Geometry.Parse("M 34,37 L 26,48 L 32,48 L 28,59 L 41,45 L 34,45 Z"),
            Fill = new LinearGradientBrush(Color.FromRgb(254, 240, 138), Color.FromRgb(245, 158, 11), new Point(0, 0), new Point(0, 1)),
            Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(251, 191, 36),
                BlurRadius = 8,
                ShadowDepth = 0,
                Opacity = 0.85
            }
        };
        _canvas.Children.Add(bolt);
    }

    private void AddFogLines()
    {
        var b1 = new SolidColorBrush(Color.FromArgb(190, 203, 213, 225));
        var b2 = new SolidColorBrush(Color.FromArgb(140, 148, 163, 184));
        _canvas.Children.Add(new Line { X1 = 14, Y1 = 45, X2 = 50, Y2 = 45, Stroke = b1, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        _canvas.Children.Add(new Line { X1 = 18, Y1 = 52, X2 = 46, Y2 = 52, Stroke = b2, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
    }
}
