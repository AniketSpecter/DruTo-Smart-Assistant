using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using AniketTools.Services;
using Drawing = System.Drawing;

namespace AniketTools.Windows;

public class ScreenOcrOverlayWindow : Window
{
    private readonly Drawing.Bitmap _screenBitmap;
    private readonly Drawing.Rectangle _screenBounds;
    private readonly Canvas _canvas;
    private readonly Rectangle _selectionRect;
    private readonly TextBlock _sizeBadge;
    private Point _startPt;
    private bool _isDragging;

    public Drawing.Bitmap? CroppedResult { get; private set; }

    public ScreenOcrOverlayWindow()
    {
        (_screenBitmap, _screenBounds) = OcrAndCaptureService.CaptureVirtualScreen();

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        AllowsTransparency = false;
        Cursor = Cursors.Cross;

        // Position across virtual screen (WPF DIPs will be updated on Loaded using DPI scale)
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        var root = new Grid();

        var bgImage = new Image
        {
            Source = OcrAndCaptureService.ToBitmapImage(_screenBitmap),
            Stretch = Stretch.Fill
        };
        root.Children.Add(bgImage);

        // Subtle dark tint overlay
        root.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(95, 10, 15, 28))
        });

        _canvas = new Canvas { Background = Brushes.Transparent };

        _selectionRect = new Rectangle
        {
            Stroke = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
            StrokeThickness = 2,
            Fill = new SolidColorBrush(Color.FromArgb(40, 56, 189, 248)),
            Visibility = Visibility.Collapsed
        };
        _canvas.Children.Add(_selectionRect);

        _sizeBadge = new TextBlock
        {
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(210, 15, 23, 42)),
            Padding = new Thickness(6, 2, 6, 2),
            FontSize = 11,
            Visibility = Visibility.Collapsed
        };
        _canvas.Children.Add(_sizeBadge);

        var hintBanner = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(225, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 8, 16, 8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 24, 0, 0),
            Child = new TextBlock
            {
                Text = "🔍 Drag to capture text (Windows OCR)  •  Press ESC to cancel",
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            }
        };

        root.Children.Add(_canvas);
        root.Children.Add(hintBanner);
        Content = root;

        MouseLeftButtonDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseUp;
        MouseRightButtonDown += (_, _) => CancelAndClose();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) CancelAndClose(); };
        Closed += (_, _) => _screenBitmap.Dispose();
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _startPt = e.GetPosition(_canvas);
        _isDragging = true;
        _selectionRect.Visibility = Visibility.Visible;
        _sizeBadge.Visibility = Visibility.Visible;
        CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        var cur = e.GetPosition(_canvas);

        double x = Math.Min(_startPt.X, cur.X);
        double y = Math.Min(_startPt.Y, cur.Y);
        double w = Math.Abs(cur.X - _startPt.X);
        double h = Math.Abs(cur.Y - _startPt.Y);

        Canvas.SetLeft(_selectionRect, x);
        Canvas.SetTop(_selectionRect, y);
        _selectionRect.Width = w;
        _selectionRect.Height = h;

        _sizeBadge.Text = $"{(int)w} × {(int)h}";
        Canvas.SetLeft(_sizeBadge, x);
        Canvas.SetTop(_sizeBadge, Math.Max(4, y - 24));
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        ReleaseMouseCapture();

        var cur = e.GetPosition(_canvas);
        double x = Math.Min(_startPt.X, cur.X);
        double y = Math.Min(_startPt.Y, cur.Y);
        double w = Math.Abs(cur.X - _startPt.X);
        double h = Math.Abs(cur.Y - _startPt.Y);

        if (w < 8 || h < 8)
        {
            CancelAndClose();
            return;
        }

        // Map DIP coordinates to physical bitmap coordinates
        double scaleX = _screenBitmap.Width / ActualWidth;
        double scaleY = _screenBitmap.Height / ActualHeight;

        int px = Math.Clamp((int)Math.Round(x * scaleX), 0, _screenBitmap.Width - 1);
        int py = Math.Clamp((int)Math.Round(y * scaleY), 0, _screenBitmap.Height - 1);
        int pw = Math.Clamp((int)Math.Round(w * scaleX), 1, _screenBitmap.Width - px);
        int ph = Math.Clamp((int)Math.Round(h * scaleY), 1, _screenBitmap.Height - py);

        var cropRect = new Drawing.Rectangle(px, py, pw, ph);
        CroppedResult = _screenBitmap.Clone(cropRect, _screenBitmap.PixelFormat);
        DialogResult = true;
        Close();
    }

    private void CancelAndClose()
    {
        DialogResult = false;
        Close();
    }
}
