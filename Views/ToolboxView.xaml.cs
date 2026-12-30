using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class ToolboxView : UserControl
{
    private readonly UtilityService _utility;
    private readonly SettingsService _settings;
    private readonly ClipboardService _clipboard;
    private readonly Action _launchOcr;
    private readonly Action _launchColor;
    private readonly DispatcherTimer _clockTimer;
    private bool _initialized;
    private byte[]? _latestQrBytes;
    private BitmapImage? _latestQrImage;

    public ToolboxView(UtilityService utility, SettingsService settings, ClipboardService clipboard, Action launchOcr, Action launchColor)
    {
        _utility = utility;
        _settings = settings;
        _clipboard = clipboard;
        _launchOcr = launchOcr;
        _launchColor = launchColor;
        InitializeComponent();

        ScratchpadBox.Text = _settings.Current.ScratchpadText;
        InitUnitConverter();
        InitCurrencyConverter();
        if (_settings.Current.RecentColors.Count > 0)
            ShowPickedColor(_settings.Current.RecentColors[0], save: false);
        RebuildSwatches();

        _initialized = true;
        RecalcUnit();
        RecalcCurrency();
        UpdateQr();

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => { if (PanelClock.Visibility == Visibility.Visible) RefreshClocks(); };
        _clockTimer.Start();
        RefreshClocks();
    }

    public void SelectSubTool(string tag)
    {
        var map = new (Button Btn, FrameworkElement Panel, string Tag)[]
        {
            (BtnCapture, PanelCapture, "Capture"),
            (BtnNotes, PanelNotes, "Notes"),
            (BtnUnits, PanelUnits, "Units"),
            (BtnCurrency, PanelCurrency, "Currency"),
            (BtnClock, PanelClock, "Clock"),
            (BtnImage, PanelImage, "Image"),
            (BtnQr, PanelQr, "QR")
        };

        foreach (var item in map)
        {
            bool active = item.Tag == tag;
            item.Btn.Style = (Style)FindResource(active ? "AccentButton" : "SoftButton");
            item.Panel.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        }
        if (tag == "Clock") RefreshClocks();
    }

    private void SwitchTool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string tag) SelectSubTool(tag);
    }

    // OCR & Color
    public void ShowOcrText(string text)
    {
        Dispatcher.Invoke(() =>
        {
            OcrOutputBox.Text = string.IsNullOrWhiteSpace(text) ? "(No readable text detected in the selected region.)" : text;
            SelectSubTool("Capture");
        });
    }

    public void ShowPickedColor(PickedColorInfo info, bool save = true)
    {
        Dispatcher.Invoke(() =>
        {
            ColorSwatchBox.Background = new SolidColorBrush(ThemeService.ParseColor(info.Hex, Colors.Cyan));
            CopyHexBtn.Content = info.Hex;
            CopyRgbBtn.Content = info.Rgb;
            CopyHslBtn.Content = info.Hsl;

            if (save)
            {
                _settings.Current.RecentColors.RemoveAll(c => c.Hex.Equals(info.Hex, StringComparison.OrdinalIgnoreCase));
                _settings.Current.RecentColors.Insert(0, info);
                if (_settings.Current.RecentColors.Count > 14) _settings.Current.RecentColors.RemoveAt(14);
                _settings.Save();
                RebuildSwatches();
                SelectSubTool("Capture");
            }
        });
    }

    private void RebuildSwatches()
    {
        RecentSwatchesPanel.Children.Clear();
        foreach (var c in _settings.Current.RecentColors)
        {
            var btn = new Button
            {
                Width = 26, Height = 26,
                Margin = new Thickness(0, 0, 6, 6),
                ToolTip = $"{c.Hex} • {c.Rgb}",
                Background = new SolidColorBrush(ThemeService.ParseColor(c.Hex, Colors.Gray)),
                BorderBrush = (Brush)FindResource("BorderBrush"),
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            var copy = c;
            btn.Click += (_, _) => { _clipboard.CopyText(copy.Hex); ShowPickedColor(copy, save: false); };
            RecentSwatchesPanel.Children.Add(btn);
        }
    }

    private void LaunchOcr_Click(object sender, RoutedEventArgs e) => _launchOcr();
    private void LaunchColorPicker_Click(object sender, RoutedEventArgs e) => _launchColor();
    private void CopyOcr_Click(object sender, RoutedEventArgs e) { if (!string.IsNullOrWhiteSpace(OcrOutputBox.Text)) _clipboard.CopyText(OcrOutputBox.Text); }
    private void PinOcr_Click(object sender, RoutedEventArgs e) { if (!string.IsNullOrWhiteSpace(OcrOutputBox.Text)) _clipboard.AddSnippet("OCR Capture", OcrOutputBox.Text); }
    private void CopyColorTag_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Content is string v) _clipboard.CopyText(v); }

    // Scratchpad
    private void Scratchpad_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_initialized) return;
        _settings.Current.ScratchpadText = ScratchpadBox.Text;
        _settings.Save();
    }
    private void CopyNotes_Click(object sender, RoutedEventArgs e) => _clipboard.CopyText(ScratchpadBox.Text);
    private void ClearNotes_Click(object sender, RoutedEventArgs e) => ScratchpadBox.Text = "";

    // Units
    private void InitUnitConverter()
    {
        UnitCategoryCombo.ItemsSource = UtilityService.UnitCategories.Keys.ToList();
        UnitCategoryCombo.SelectedIndex = 0;
    }

    private void UnitCategory_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (UnitCategoryCombo.SelectedItem is not string cat) return;
        var units = UtilityService.UnitCategories[cat].Keys.ToList();
        UnitFromCombo.ItemsSource = units;
        UnitToCombo.ItemsSource = units;
        UnitFromCombo.SelectedIndex = 0;
        UnitToCombo.SelectedIndex = units.Count > 1 ? 1 : 0;
        RecalcUnit();
    }

    private void UnitValue_Changed(object sender, SelectionChangedEventArgs e) => RecalcUnit();
    private void UnitInput_Changed(object sender, TextChangedEventArgs e) => RecalcUnit();

    private void RecalcUnit()
    {
        if (!_initialized || UnitCategoryCombo.SelectedItem is not string cat || UnitFromCombo.SelectedItem is not string from || UnitToCombo.SelectedItem is not string to) return;
        UnitResultText.Text = double.TryParse(UnitInputBox.Text, out double val)
            ? $"{UtilityService.ConvertUnit(cat, val, from, to):0.######} {to}"
            : "--";
    }

    // Currency
    private void InitCurrencyConverter()
    {
        var list = _utility.Currencies;
        CurrFromCombo.ItemsSource = list;
        CurrToCombo.ItemsSource = list;
        CurrFromCombo.SelectedItem = "USD";
        CurrToCombo.SelectedItem = "INR";
    }

    private async void SyncRates_Click(object sender, RoutedEventArgs e)
    {
        CurrencyStatusText.Text = "Syncing…";
        bool ok = await _utility.RefreshExchangeRatesAsync();
        CurrencyStatusText.Text = ok ? "Live rates ✓" : "Offline rates";
        RecalcCurrency();
    }

    private void Currency_Changed(object sender, SelectionChangedEventArgs e) => RecalcCurrency();
    private void CurrencyText_Changed(object sender, TextChangedEventArgs e) => RecalcCurrency();

    private void RecalcCurrency()
    {
        if (!_initialized || CurrFromCombo.SelectedItem is not string from || CurrToCombo.SelectedItem is not string to) return;
        CurrResultText.Text = double.TryParse(CurrAmountBox.Text, out double amt)
            ? $"{_utility.ConvertCurrency(amt, from, to):N2} {to}"
            : "--";
    }

    // Clocks
    private void RefreshClocks()
    {
        WorldClocksStack.Children.Clear();
        var utcNow = DateTime.UtcNow;
        foreach (var tzId in _settings.Current.WorldClockZones)
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
                var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);
                var row = new Grid();
                row.Children.Add(new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = tz.StandardName, FontSize = 12, FontWeight = FontWeights.SemiBold },
                        new TextBlock { Text = local.ToString("ddd, MMM dd"), FontSize = 10.5, Foreground = (Brush)FindResource("TextSecondaryBrush") }
                    }
                });
                row.Children.Add(new TextBlock { Text = local.ToString("HH:mm:ss"), FontSize = 16, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Consolas"), Foreground = (Brush)FindResource("AccentBrush"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center });
                WorldClocksStack.Children.Add(new Border { Background = (Brush)FindResource("SurfaceBrush"), CornerRadius = new CornerRadius(9), Padding = new Thickness(11, 7, 11, 7), Margin = new Thickness(0, 0, 0, 5), Child = row });
            }
            catch { }
        }
    }

    // Image Tool
    private void BrowseImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All Files|*.*" };
        if (dlg.ShowDialog() == true) { ImagePathBox.Text = dlg.FileName; ImageStatusText.Text = ""; }
    }

    private void QualitySlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (QualityValText != null) QualityValText.Text = $"{Math.Round(e.NewValue)}%";
    }

    private void ConvertImage_Click(object sender, RoutedEventArgs e)
    {
        string path = ImagePathBox.Text;
        if (!File.Exists(path)) { ImageStatusText.Text = "Select a valid image file first."; return; }
        string fmt = (ImageFormatCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "JPG";
        int q = (int)Math.Round(ImageQualitySlider.Value);
        int? maxDim = int.TryParse(ImageMaxDimBox.Text, out int d) && d > 0 ? d : null;
        try
        {
            var (outPath, orig, outB) = UtilityService.ConvertAndCompressImage(path, fmt, q, maxDim);
            double pct = orig > 0 ? (1.0 - (double)outB / orig) * 100.0 : 0;
            ImageStatusText.Text = $"Saved: {Path.GetFileName(outPath)} • {SystemStatsSnapshot.FormatBytes(orig)} → {SystemStatsSnapshot.FormatBytes(outB)} ({pct:0.0}% saved)";
        }
        catch (Exception ex) { ImageStatusText.Text = $"Error: {ex.Message}"; }
    }

    // QR
    private void QrInput_Changed(object sender, TextChangedEventArgs e) { if (_initialized) UpdateQr(); }

    private void UpdateQr()
    {
        if (QrPreviewImage == null || QrInputBox == null) return;
        try { (_latestQrImage, _latestQrBytes) = UtilityService.GenerateQrCode(QrInputBox.Text); QrPreviewImage.Source = _latestQrImage; } catch { }
    }

    private void SaveQr_Click(object sender, RoutedEventArgs e)
    {
        if (_latestQrBytes == null) return;
        var dlg = new SaveFileDialog { FileName = "AniketTools_QR.png", Filter = "PNG Image|*.png" };
        if (dlg.ShowDialog() == true) File.WriteAllBytes(dlg.FileName, _latestQrBytes);
    }

    private void CopyQr_Click(object sender, RoutedEventArgs e) { if (_latestQrImage != null) { try { Clipboard.SetImage(_latestQrImage); } catch { } } }
}
