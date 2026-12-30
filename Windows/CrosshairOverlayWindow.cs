using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Windows;

/// <summary>
/// Click-through center-screen customizable crosshair overlay for FPS games.
/// </summary>
public class CrosshairOverlayWindow : Window
{
    private readonly SettingsService _settings;
    private readonly Canvas _canvas;

    public CrosshairOverlayWindow(SettingsService settings)
    {
        _settings = settings;
        Width = 64;
        Height = 64;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        IsHitTestVisible = false;

        _canvas = new Canvas { Width = 64, Height = 64, Background = Brushes.Transparent };
        Content = _canvas;

        Loaded += (_, _) =>
        {
            Win32Helper.SetClickThrough(this, true);
            CenterOnScreen();
            Redraw();
        };
    }

    public void CenterOnScreen()
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = (SystemParameters.PrimaryScreenHeight - Height) / 2.0;
    }

    public void Redraw()
    {
        _canvas.Children.Clear();
        var s = _settings.Current;
        var color = ThemeService.ParseColor(s.CrosshairColorHex, Color.FromRgb(0, 255, 136));
        var brush = new SolidColorBrush(color);
        var outline = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0));

        double cx = 32;
        double cy = 32;
        double half = Math.Clamp(s.CrosshairSize, 6, 26) / 2.0;

        if (s.CrosshairStyle is CrosshairStyle.Dot or CrosshairStyle.CircleDot)
        {
            var dot = new Ellipse { Width = 4, Height = 4, Fill = brush, Stroke = outline, StrokeThickness = 0.7 };
            Canvas.SetLeft(dot, cx - 2);
            Canvas.SetTop(dot, cy - 2);
            _canvas.Children.Add(dot);
        }

        if (s.CrosshairStyle == CrosshairStyle.CircleDot)
        {
            var ring = new Ellipse { Width = half * 2, Height = half * 2, Stroke = brush, StrokeThickness = 1.6 };
            Canvas.SetLeft(ring, cx - half);
            Canvas.SetTop(ring, cy - half);
            _canvas.Children.Add(ring);
        }

        if (s.CrosshairStyle == CrosshairStyle.Cross)
        {
            double gap = 3;
            void AddArm(double x1, double y1, double x2, double y2)
            {
                _canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = outline, StrokeThickness = 3.2 });
                _canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = 1.8 });
            }
            AddArm(cx - half, cy, cx - gap, cy);
            AddArm(cx + gap, cy, cx + half, cy);
            AddArm(cx, cy - half, cx, cy - gap);
            AddArm(cx, cy + gap, cx, cy + half);
        }
    }
}
