using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Controls;

/// <summary>
/// Dynamically draws a modern hardware avatar (Motherboard+Cooler, Keyboard, Mouse, GPU, DRAM, etc.)
/// with live RGB neon illumination reflecting the device's actual current hex color.
/// </summary>
public class DeviceAvatarIcon : Viewbox
{
    public static readonly DependencyProperty CategoryProperty =
        DependencyProperty.Register(nameof(Category), typeof(RgbDeviceCategory), typeof(DeviceAvatarIcon),
            new PropertyMetadata(RgbDeviceCategory.Unknown, OnRedraw));

    public static readonly DependencyProperty GlowHexProperty =
        DependencyProperty.Register(nameof(GlowHex), typeof(string), typeof(DeviceAvatarIcon),
            new PropertyMetadata("#00F0FF", OnRedraw));

    public RgbDeviceCategory Category
    {
        get => (RgbDeviceCategory)GetValue(CategoryProperty);
        set => SetValue(CategoryProperty, value);
    }

    public string GlowHex
    {
        get => (string)GetValue(GlowHexProperty);
        set => SetValue(GlowHexProperty, value);
    }

    private readonly Canvas _canvas;

    public DeviceAvatarIcon()
    {
        Stretch = Stretch.Uniform;
        _canvas = new Canvas { Width = 64, Height = 64 };
        Child = _canvas;
        Redraw();
    }

    private static void OnRedraw(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DeviceAvatarIcon icon) icon.Redraw();
    }

    private void Redraw()
    {
        _canvas.Children.Clear();

        Color rgb = ThemeService.ParseColor(GlowHex, Color.FromRgb(0, 240, 255));
        bool isOff = rgb.R < 8 && rgb.G < 8 && rgb.B < 8;

        Color effectiveGlow = isOff ? Color.FromRgb(71, 85, 105) : rgb;
        var ledBrush = new SolidColorBrush(effectiveGlow);
        var bodyFill = new SolidColorBrush(Color.FromRgb(22, 27, 42));
        var bodyStroke = new SolidColorBrush(Color.FromArgb(150, 148, 163, 184));

        // Ambient radial backdrop halo matching live LED color
        var halo = new Ellipse
        {
            Width = 58,
            Height = 58,
            Fill = new RadialGradientBrush(
                Color.FromArgb(isOff ? (byte)20 : (byte)95, effectiveGlow.R, effectiveGlow.G, effectiveGlow.B),
                Color.FromArgb(0, effectiveGlow.R, effectiveGlow.G, effectiveGlow.B))
        };
        Canvas.SetLeft(halo, 3);
        Canvas.SetTop(halo, 3);
        _canvas.Children.Add(halo);

        Effect? neonGlow = isOff
            ? null
            : new DropShadowEffect { Color = effectiveGlow, BlurRadius = 9, ShadowDepth = 0, Opacity = 0.85 };

        switch (Category)
        {
            case RgbDeviceCategory.Motherboard:
                DrawMotherboard(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            case RgbDeviceCategory.Keyboard:
                DrawKeyboard(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            case RgbDeviceCategory.Mouse:
                DrawMouse(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            case RgbDeviceCategory.Gpu:
                DrawGpu(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            case RgbDeviceCategory.Cooler:
                DrawCooler(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            case RgbDeviceCategory.Dram:
                DrawDram(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
            default:
                DrawGenericStrip(bodyFill, bodyStroke, ledBrush, neonGlow);
                break;
        }
    }

    private void DrawMotherboard(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        AddRect(10, 8, 44, 48, 6, body, stroke, 1.5);
        // VRM heatsink glow strip
        AddRect(14, 12, 5, 22, 2, led, null, 0, glow);
        // ARGB CPU Cooler Ring
        var ring = new Ellipse { Width = 18, Height = 18, Stroke = led, StrokeThickness = 2.6, Fill = new SolidColorBrush(Color.FromRgb(14, 18, 30)), Effect = glow };
        Canvas.SetLeft(ring, 23);
        Canvas.SetTop(ring, 15);
        _canvas.Children.Add(ring);
        // RAM slots
        AddRect(45, 13, 2.5, 19, 1, stroke, null, 0);
        AddRect(49, 13, 2.5, 19, 1, stroke, null, 0);
        // PCIe + bottom ARGB header strip
        AddRect(15, 40, 26, 3.5, 1.5, stroke, null, 0);
        AddRect(15, 47, 34, 3.5, 1.5, led, null, 0, glow);
    }

    private void DrawKeyboard(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        // Keyboard deck
        AddRect(5, 18, 54, 28, 6, body, stroke, 1.5);
        // Illuminated keycap rows
        double[] rowYs = { 23, 29, 35 };
        foreach (double y in rowYs)
        {
            for (int col = 0; col < 7; col++)
                AddRect(10 + col * 6.4, y, 4.8, 4, 1, led, null, 0, glow);
        }
        // Glowing spacebar
        AddRect(20, 40.5, 24, 3, 1.2, led, null, 0, glow);
    }

    private void DrawMouse(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        // Sculpted gaming mouse body
        AddRect(18, 9, 28, 46, 14, body, stroke, 1.6);
        // Split click divider
        _canvas.Children.Add(new Line { X1 = 32, Y1 = 9, X2 = 32, Y2 = 26, Stroke = stroke, StrokeThickness = 1.2 });
        // Scroll wheel
        AddRect(29.5, 14, 5, 9, 2.5, led, null, 0, glow);
        // G502-style DPI side indicator bars
        AddRect(20.5, 27, 4, 2, 1, led, null, 0, glow);
        AddRect(20.5, 31, 4, 2, 1, led, null, 0, glow);
        AddRect(20.5, 35, 4, 2, 1, led, null, 0, glow);
        // Primary palm Logo LED orb
        var logo = new Ellipse { Width = 10, Height = 10, Fill = led, Effect = glow };
        Canvas.SetLeft(logo, 27);
        Canvas.SetTop(logo, 38);
        _canvas.Children.Add(logo);
    }

    private void DrawGpu(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        AddRect(6, 17, 52, 30, 5, body, stroke, 1.5);
        AddRect(10, 19.5, 44, 3, 1.5, led, null, 0, glow);
        for (int i = 0; i < 2; i++)
        {
            var fan = new Ellipse { Width = 16, Height = 16, Stroke = led, StrokeThickness = 2, Fill = new SolidColorBrush(Color.FromRgb(14, 18, 30)), Effect = glow };
            Canvas.SetLeft(fan, 13 + i * 22);
            Canvas.SetTop(fan, 26);
            _canvas.Children.Add(fan);
        }
    }

    private void DrawCooler(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        AddRect(10, 10, 44, 44, 10, body, stroke, 1.5);
        var ring = new Ellipse { Width = 32, Height = 32, Stroke = led, StrokeThickness = 3.5, Effect = glow };
        Canvas.SetLeft(ring, 16);
        Canvas.SetTop(ring, 16);
        _canvas.Children.Add(ring);
        var hub = new Ellipse { Width = 10, Height = 10, Fill = led, Effect = glow };
        Canvas.SetLeft(hub, 27);
        Canvas.SetTop(hub, 27);
        _canvas.Children.Add(hub);
    }

    private void DrawDram(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        for (int i = 0; i < 2; i++)
        {
            double x = 18 + i * 16;
            AddRect(x, 10, 12, 44, 3, body, stroke, 1.4);
            AddRect(x + 2, 12, 8, 5, 1.5, led, null, 0, glow);
            AddRect(x + 4, 20, 4, 28, 1.5, led, null, 0, glow);
        }
    }

    private void DrawGenericStrip(Brush body, Brush stroke, Brush led, Effect? glow)
    {
        AddRect(8, 22, 48, 20, 10, body, stroke, 1.5);
        for (int i = 0; i < 5; i++)
        {
            var dot = new Ellipse { Width = 6, Height = 6, Fill = led, Effect = glow };
            Canvas.SetLeft(dot, 13 + i * 8);
            Canvas.SetTop(dot, 29);
            _canvas.Children.Add(dot);
        }
    }

    private void AddRect(double x, double y, double w, double h, double radius, Brush fill, Brush? stroke, double strokeThick, Effect? effect = null)
    {
        var r = new Rectangle
        {
            Width = w,
            Height = h,
            RadiusX = radius,
            RadiusY = radius,
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThick,
            Effect = effect
        };
        Canvas.SetLeft(r, x);
        Canvas.SetTop(r, y);
        _canvas.Children.Add(r);
    }
}
