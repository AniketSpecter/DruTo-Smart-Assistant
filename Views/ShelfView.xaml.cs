using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class ShelfView : UserControl
{
    private readonly FileShelfService _shelf;
    private readonly Action _popOutAction;
    private Point _dragStart;

    public ShelfView(FileShelfService shelf, Action popOutAction)
    {
        InitializeComponent();
        _shelf = shelf;
        _popOutAction = popOutAction;
        ShelfList.ItemsSource = _shelf.Items;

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

        _shelf.ShelfChanged += () => Dispatcher.Invoke(UpdateCount);
        UpdateCount();
    }

    private void UpdateCount() => HeaderCountText.Text = $"PARKED FILES ({_shelf.Items.Count}) — DRAG ANY ITEM OUT";

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Multiselect = true, Title = "Add files to AniketTools Drop Shelf" };
        if (dlg.ShowDialog() == true) _shelf.AddPaths(dlg.FileNames);
    }

    private void PopOut_Click(object sender, RoutedEventArgs e) => _popOutAction();
    private void Clear_Click(object sender, RoutedEventArgs e) => _shelf.Clear();

    private async void ZipAll_Click(object sender, RoutedEventArgs e)
    {
        if (_shelf.Items.Count == 0) return;
        ZipAllBtn.Content = "Zipping…";
        var zip = await Task.Run(() => _shelf.ZipAllToDesktop());
        if (zip != null)
        {
            _shelf.OpenInExplorer(zip);
            ZipAllBtn.Content = "Zipped ✓";
        }
        else ZipAllBtn.Content = "Zip Failed";
        await Task.Delay(2000);
        ZipAllBtn.Content = "Zip All to Desktop";
    }

    private void List_MouseDown(object sender, MouseButtonEventArgs e) => _dragStart = e.GetPosition(null);

    private void List_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        var diff = _dragStart - e.GetPosition(null);
        if (Math.Abs(diff.X) < 6 && Math.Abs(diff.Y) < 6) return;

        if (ShelfList.SelectedItem is ShelfFileItem item)
            DragDrop.DoDragDrop(ShelfList, new DataObject(DataFormats.FileDrop, new[] { item.FullPath }), DragDropEffects.Copy | DragDropEffects.Move);
    }

    private void DragAll_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_shelf.Items.Count == 0) return;
        var all = _shelf.Items.Select(i => i.FullPath).ToArray();
        DragDrop.DoDragDrop((DependencyObject)sender, new DataObject(DataFormats.FileDrop, all), DragDropEffects.Copy | DragDropEffects.Move);
    }

    private void Reveal_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string path) _shelf.OpenInExplorer(path); }
    private void CopyPath_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string path) { try { Clipboard.SetText(path); } catch { } } }
    private void Remove_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string path) _shelf.Remove(path); }
}
