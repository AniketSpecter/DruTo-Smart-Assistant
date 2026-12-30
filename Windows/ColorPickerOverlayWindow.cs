using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using AniketTools.Models;
using AniketTools.Services;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;

namespace AniketTools.Windows;

public class ColorPickerOverlayWindow : Window
{
    private readonly Drawing.Bitmap _screenBitmap;
    private readonly Canvas _canvas;
    private readonly Border _loupeCard;
    private readonly Image _zoomImage;
    private readonly Border _swatchPreview;
    private readonly TextBlock _hexText;
    private readonly TextBlock _rgbText;

    private Drawing.Color _currentColor = Drawing.Color.White;

    public PickedColorInfo? PickedColor { get; private set; }

    public ColorPickerOverlayWindow()
    {
        (_screenBitmap, _) = OcrAndCaptureService.CaptureVirtualScreen();

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        var root = new Grid();
        root.Children.Add(new Image
        {
            Source = OcrAndCaptureService.ToBitmapImage(_screenBitmap),
            Stretch = Stretch.Fill
        });

        _canvas = new Canvas { Background = Brushes.Transparent };

        _zoomImage = new Image
        {
            Width = 110,
            Height = 110,
            Stretch = Stretch.Fill
        };
        RenderOptions.SetBitmapScalingMode(_zoomImage, BitmapScalingMode.NearestNeighbor);

        var zoomContainer = new Grid
        {
            Width = 110,
            Height = 110,
            ClipToBounds = true
        };
        zoomContainer.Children.Add(_zoomImage);
        // Center pixel crosshair
        zoomContainer.Children.Add(new Rectangle
        {
            Width = 12,
            Height = 12,
            Stroke = Brushes.White,
            StrokeThickness = 1.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        zoomContainer.Children.Add(new Rectangle
        {
            Width = 14,
            Height = 14,
            Stroke = Brushes.Black,
            StrokeThickness = 1,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        _swatchPreview = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(5),
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 8, 0)
        };

        _hexText = new TextBlock
        {
            Foreground = Brushes.White,
            FontWeight = FontWeights.Bold,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13
        };
        _rgbText = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.FromRgb(180, 195, 215)),
            FontFamily = new FontFamily("Consolas"),
            FontSize = 10
        };

        var infoRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        infoRow.Children.Add(_swatchPreview);
        var textCol = new StackPanel();
        textCol.Children.Add(_hexText);
        textCol.Children.Add(_rgbText);
        infoRow.Children.Add(textCol);

        var loupeStack = new StackPanel();
        loupeStack.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105)),
            BorderThickness = new Thickness(1),
            Child = zoomContainer
        });
        loupeStack.Children.Add(infoRow);

        _loupeCard = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(238, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(8),
            Child = loupeStack,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(_loupeCard);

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
            IsHitTestVisible = false,
            Child = new TextBlock
            {
                Text = "🎨 Click anywhere to pick & copy HEX color  •  Right-click or ESC to cancel",
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            }
        };

        root.Children.Add(_canvas);
        root.Children.Add(hintBanner);
        Content = root;

        MouseMove += OnMouseMove;
        MouseLeftButtonDown += OnPick;
        MouseRightButtonDown += (_, _) => CancelAndClose();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) CancelAndClose(); };
        Closed += (_, _) => _screenBitmap.Dispose();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;

        var pos = e.GetPosition(_canvas);
        double scaleX = _screenBitmap.Width / ActualWidth;
        double scaleY = _screenBitmap.Height / ActualHeight;

        int px = Math.Clamp((int)Math.Round(pos.X * scaleX), 0, _screenBitmap.Width - 1);
        int py = Math.Clamp((int)Math.Round(pos.Y * scaleY), 0, _screenBitmap.Height - 1);

        _currentColor = _screenBitmap.GetPixel(px, py);
        var info = OcrAndCaptureService.FormatColorInfo(_currentColor);

        _swatchPreview.Background = new SolidColorBrush(Color.FromRgb(_currentColor.R, _currentColor.G, _currentColor.B));
        _hexText.Text = info.Hex;
        _rgbText.Text = info.Rgb;

        // Render 11x11 pixel zoom crop
        const int radius = 5;
        const int size = radius * 2 + 1;
        using var zoomBmp = new Drawing.Bitmap(size, size);
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int sx = Math.Clamp(px + dx, 0, _screenBitmap.Width - 1);
                int sy = Math.Clamp(py + dy, 0, _screenBitmap.Height - 1);
                zoomBmp.SetPixel(dx + radius, dy + radius, _screenBitmap.GetPixel(sx, sy));
            }
        }
        _zoomImage.Source = OcrAndCaptureService.ToBitmapImage(zoomBmp);

        // Keep loupe on-screen
        double lx = pos.X + 22;
        double ly = pos.Y + 22;
        if (lx + 155 > ActualWidth) lx = pos.X - 165;
        if (ly + 185 > ActualHeight) ly = pos.Y - 190;

        Canvas.SetLeft(_loupeCard, lx);
        Canvas.SetTop(_loupeCard, ly);
    }

    private void OnPick(object sender, MouseButtonEventArgs e)
    {
        PickedColor = OcrAndCaptureService.FormatColorInfo(_currentColor);
        DialogResult = true;
        Close();
    }

    private void CancelAndClose()
    {
        DialogResult = false;
        Close();
    }
}
