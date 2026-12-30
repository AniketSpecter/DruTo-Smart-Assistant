using System.Windows;
using System.Windows.Media;
using AniketTools.Models;

namespace AniketTools.Controls;

/// <summary>
/// Custom crisp WPF vector Monitor Avatar tailored to detected brand & panel type
/// (LG UltraGear, Sony INZONE, Creo/Kreo, ASUS ROG, Dell Alienware, Samsung Odyssey, Laptop Panel)
/// glowing dynamically with the monitor's brand accent & live brightness/warmth state.
/// </summary>
public class MonitorAvatarIcon : FrameworkElement
{
    public static readonly DependencyProperty BrandProperty =
        DependencyProperty.Register(nameof(Brand), typeof(MonitorBrand), typeof(MonitorAvatarIcon),
            new FrameworkPropertyMetadata(MonitorBrand.Unknown, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GlowHexProperty =
        DependencyProperty.Register(nameof(GlowHex), typeof(string), typeof(MonitorAvatarIcon),
            new FrameworkPropertyMetadata("#00F0FF", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BrightnessPercentProperty =
        DependencyProperty.Register(nameof(BrightnessPercent), typeof(int), typeof(MonitorAvatarIcon),
            new FrameworkPropertyMetadata(80, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsInternalLaptopProperty =
        DependencyProperty.Register(nameof(IsInternalLaptop), typeof(bool), typeof(MonitorAvatarIcon),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public MonitorBrand Brand
    {
        get => (MonitorBrand)GetValue(BrandProperty);
        set => SetValue(BrandProperty, value);
    }

    public string GlowHex
    {
        get => (string)GetValue(GlowHexProperty);
        set => SetValue(GlowHexProperty, value);
    }

    public int BrightnessPercent
    {
        get => (int)GetValue(BrightnessPercentProperty);
        set => SetValue(BrightnessPercentProperty, value);
    }

    public bool IsInternalLaptop
    {
        get => (bool)GetValue(IsInternalLaptopProperty);
        set => SetValue(IsInternalLaptopProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double w = ActualWidth > 0 ? ActualWidth : 54;
        double h = ActualHeight > 0 ? ActualHeight : 44;

        Color accent = Services.ThemeService.ParseColor(GlowHex, Color.FromRgb(0, 240, 255));
        double lum = Math.Clamp(BrightnessPercent / 100.0, 0.15, 1.0);

        // Soft ambient panel back-glow
        var halo = new RadialGradientBrush(
            Color.FromArgb((byte)(95 * lum), accent.R, accent.G, accent.B),
            Color.FromArgb(0, accent.R, accent.G, accent.B));
        dc.DrawEllipse(halo, null, new Point(w * 0.5, h * 0.44), w * 0.50, h * 0.46);

        var bezelFill = new SolidColorBrush(Color.FromRgb(16, 20, 32));
        var bezelPen = new Pen(new SolidColorBrush(Color.FromArgb(220, accent.R, accent.G, accent.B)), 1.5);
        var screenGrad = new LinearGradientBrush(
            Color.FromArgb((byte)(170 * lum), accent.R, accent.G, accent.B),
            Color.FromArgb((byte)(55 * lum), 20, 28, 48),
            new Point(0, 0), new Point(1, 1));

        if (IsInternalLaptop || Brand == MonitorBrand.InternalLaptop)
        {
            // Sleek Laptop Display + Base
            var screenRect = new Rect(w * 0.16, h * 0.14, w * 0.68, h * 0.52);
            dc.DrawRoundedRectangle(bezelFill, bezelPen, screenRect, 3.5, 3.5);
            dc.DrawRoundedRectangle(screenGrad, null, new Rect(screenRect.X + 2.5, screenRect.Y + 2.5, screenRect.Width - 5, screenRect.Height - 5), 2, 2);

            // Laptop deck base
            var deck = new Rect(w * 0.08, h * 0.69, w * 0.84, h * 0.11);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(56, 66, 86)), bezelPen, deck, 3, 3);
            return;
        }

        // External Desktop / Gaming Monitor Panel
        var panelRect = new Rect(w * 0.10, h * 0.12, w * 0.80, h * 0.56);
        dc.DrawRoundedRectangle(bezelFill, bezelPen, panelRect, 4, 4);

        var innerRect = new Rect(panelRect.X + 2.6, panelRect.Y + 2.6, panelRect.Width - 5.2, panelRect.Height - 5.2);
        dc.DrawRoundedRectangle(screenGrad, null, innerRect, 2.2, 2.2);

        // Brand-specific subtle signature detail on panel
        var sigPen = new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), 1.2);
        if (Brand == MonitorBrand.LG)
        {
            // LG UltraGear signature wing chevrons
            dc.DrawLine(sigPen, new Point(w * 0.25, h * 0.30), new Point(w * 0.33, h * 0.40));
            dc.DrawLine(sigPen, new Point(w * 0.33, h * 0.40), new Point(w * 0.25, h * 0.50));
            dc.DrawLine(sigPen, new Point(w * 0.75, h * 0.30), new Point(w * 0.67, h * 0.40));
            dc.DrawLine(sigPen, new Point(w * 0.67, h * 0.40), new Point(w * 0.75, h * 0.50));
        }
        else if (Brand == MonitorBrand.Sony)
        {
            // Sony INZONE clean precision ring
            dc.DrawEllipse(null, sigPen, new Point(w * 0.5, h * 0.40), w * 0.12, w * 0.12);
        }
        else if (Brand == MonitorBrand.Creo)
        {
            // Creo / Studio minimal horizon bars
            dc.DrawLine(sigPen, new Point(w * 0.28, h * 0.37), new Point(w * 0.72, h * 0.37));
            dc.DrawLine(sigPen, new Point(w * 0.36, h * 0.46), new Point(w * 0.64, h * 0.46));
        }

        // Stand neck + V-shaped gaming/studio foot
        var standBrush = new SolidColorBrush(Color.FromArgb(215, accent.R, accent.G, accent.B));
        dc.DrawRectangle(standBrush, null, new Rect(w * 0.455, h * 0.68, w * 0.09, h * 0.14));

        var footPen = new Pen(standBrush, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (Brand is MonitorBrand.LG or MonitorBrand.Asus or MonitorBrand.MSI or MonitorBrand.Gigabyte or MonitorBrand.Samsung)
        {
            // Gaming V-stand
            dc.DrawLine(footPen, new Point(w * 0.50, h * 0.80), new Point(w * 0.26, h * 0.89));
            dc.DrawLine(footPen, new Point(w * 0.50, h * 0.80), new Point(w * 0.74, h * 0.89));
        }
        else
        {
            // Studio flat stand
            dc.DrawLine(footPen, new Point(w * 0.28, h * 0.84), new Point(w * 0.72, h * 0.84));
        }
    }
}
