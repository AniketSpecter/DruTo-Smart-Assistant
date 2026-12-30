using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AniketTools.Interop;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Windows;

public partial class MiniShelfWindow : Window
{
    private readonly FileShelfService _shelf;
    private Point _dragStart;

    public MiniShelfWindow(FileShelfService shelf)
    {
        InitializeComponent();
        _shelf = shelf;
        FilesList.ItemsSource = _shelf.Items;

        var wa = SystemParameters.WorkArea;
        Left = wa.Right - Width - 20;
        Top = wa.Bottom - Height - 60;

        Loaded += (_, _) => Win32Helper.HideFromAltTab(this);
        DragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        Drop += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                _shelf.AddPaths(files);
        };

        _shelf.ShelfChanged += RefreshUi;
        RefreshUi();
    }

    private void RefreshUi()
    {
        Dispatcher.Invoke(() =>
        {
            CountText.Text = $" ({_shelf.Items.Count})";
            EmptyHint.Visibility = _shelf.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        });
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void List_MouseDown(object sender, MouseButtonEventArgs e) => _dragStart = e.GetPosition(null);

    private void List_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        var diff = _dragStart - e.GetPosition(null);
        if (Math.Abs(diff.X) < 6 && Math.Abs(diff.Y) < 6) return;

        if (FilesList.SelectedItem is ShelfFileItem item)
        {
            var data = new DataObject(DataFormats.FileDrop, new[] { item.FullPath });
            DragDrop.DoDragDrop(FilesList, data, DragDropEffects.Copy | DragDropEffects.Move);
        }
    }

    private void DragAll_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_shelf.Items.Count == 0) return;
        var allPaths = _shelf.Items.Select(i => i.FullPath).ToArray();
        var data = new DataObject(DataFormats.FileDrop, allPaths);
        DragDrop.DoDragDrop((DependencyObject)sender, data, DragDropEffects.Copy | DragDropEffects.Move);
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string path) _shelf.Remove(path);
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => _shelf.Clear();
    private void Close_Click(object sender, RoutedEventArgs e) => Hide();
}
