using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AniketTools.Controls;

/// <summary>
/// Sleek circular radial progress ring gauge for CPU, RAM, Disk, and AQI telemetry.
/// </summary>
public class RadialGauge : Grid
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(0.0, OnRedraw));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(100.0, OnRedraw));

    public static readonly DependencyProperty RingBrushProperty =
        DependencyProperty.Register(nameof(RingBrush), typeof(Brush), typeof(RadialGauge),
            new PropertyMetadata(new SolidColorBrush(Color.FromRgb(56, 189, 248)), OnRedraw));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(RadialGauge),
            new PropertyMetadata("", OnRedraw));

    public static readonly DependencyProperty CenterValueTextProperty =
        DependencyProperty.Register(nameof(CenterValueText), typeof(string), typeof(RadialGauge),
            new PropertyMetadata("0%", OnRedraw));

    public static readonly DependencyProperty SubLabelProperty =
        DependencyProperty.Register(nameof(SubLabel), typeof(string), typeof(RadialGauge),
            new PropertyMetadata("", OnRedraw));

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(7.0, OnRedraw));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public Brush RingBrush { get => (Brush)GetValue(RingBrushProperty); set => SetValue(RingBrushProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string CenterValueText { get => (string)GetValue(CenterValueTextProperty); set => SetValue(CenterValueTextProperty, value); }
    public string SubLabel { get => (string)GetValue(SubLabelProperty); set => SetValue(SubLabelProperty, value); }
    public double StrokeThickness { get => (double)GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

    private readonly Ellipse _track;
    private readonly Path _arcPath;
    private readonly TextBlock _valText;
    private readonly TextBlock _titleText;
    private readonly TextBlock _subText;

    public RadialGauge()
    {
        Width = 92;
        Height = 92;

        _track = new Ellipse
        {
            Stroke = new SolidColorBrush(Color.FromArgb(40, 148, 163, 184)),
            StrokeThickness = StrokeThickness
        };
        Children.Add(_track);

        _arcPath = new Path
        {
            StrokeThickness = StrokeThickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        Children.Add(_arcPath);

        var center = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _valText = new TextBlock
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _titleText = new TextBlock
        {
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            Opacity = 0.72
        };
        _subText = new TextBlock
        {
            FontSize = 9,
            HorizontalAlignment = HorizontalAlignment.Center,
            Opacity = 0.62
        };

        center.Children.Add(_valText);
        center.Children.Add(_titleText);
        center.Children.Add(_subText);
        Children.Add(center);

        SizeChanged += (_, _) => Redraw();
        Loaded += (_, _) => Redraw();
    }

    private static void OnRedraw(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadialGauge g) g.Redraw();
    }

    private void Redraw()
    {
        double size = Math.Min(ActualWidth > 10 ? ActualWidth : Width, ActualHeight > 10 ? ActualHeight : Height);
        double thick = StrokeThickness;
        _track.StrokeThickness = thick;
        _arcPath.StrokeThickness = thick;
        _arcPath.Stroke = RingBrush;

        _valText.Text = CenterValueText;
        _titleText.Text = Title;
        _subText.Text = SubLabel;
        _subText.Visibility = string.IsNullOrEmpty(SubLabel) ? Visibility.Collapsed : Visibility.Visible;

        double ratio = Maximum > 0 ? Math.Clamp(Value / Maximum, 0, 0.999) : 0;
        if (ratio <= 0.005)
        {
            _arcPath.Data = null;
            return;
        }

        double cx = size / 2.0;
        double cy = size / 2.0;
        double r = Math.Max(4, (size - thick) / 2.0);
        double angleDeg = ratio * 360.0;
        double startRad = -Math.PI / 2.0;
        double endRad = startRad + angleDeg * Math.PI / 180.0;

        var startPt = new Point(cx + r * Math.Cos(startRad), cy + r * Math.Sin(startRad));
        var endPt = new Point(cx + r * Math.Cos(endRad), cy + r * Math.Sin(endRad));

        var fig = new PathFigure { StartPoint = startPt, IsClosed = false };
        fig.Segments.Add(new ArcSegment
        {
            Point = endPt,
            Size = new Size(r, r),
            IsLargeArc = angleDeg > 180.0,
            SweepDirection = SweepDirection.Clockwise
        });

        var geom = new PathGeometry();
        geom.Figures.Add(fig);
        _arcPath.Data = geom;
    }
}
