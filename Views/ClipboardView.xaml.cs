using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AniketTools.Controls;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class ClipboardView : UserControl
{
    private readonly ClipboardService _clipboard;
    private readonly SettingsService _settings;
    private bool _showingSnippets;

    public ClipboardView(ClipboardService clipboard, SettingsService settings)
    {
        _clipboard = clipboard;
        _settings = settings;
        InitializeComponent();

        _clipboard.HistoryChanged += () => Dispatcher.Invoke(RenderHistory);
        _settings.SettingsChanged += _ => Dispatcher.Invoke(RenderSnippets);

        RenderHistory();
        RenderSnippets();
    }

    private void RenderHistory()
    {
        if (HistoryStack == null) return;
        HistoryStack.Children.Clear();
        string q = SearchBox?.Text?.Trim() ?? "";

        var items = string.IsNullOrEmpty(q)
            ? _clipboard.History.ToList()
            : _clipboard.History.Where(h => h.Text.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        if (items.Count == 0)
        {
            HistoryStack.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Child = new TextBlock
                {
                    Text = string.IsNullOrEmpty(q) ? "Copy any text anywhere in Windows and it appears here automatically." : "No matching entries.",
                    Foreground = (Brush)FindResource("TextSecondaryBrush"),
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 12
                }
            });
            return;
        }

        foreach (var entry in items)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var textCol = new StackPanel();
            textCol.Children.Add(new TextBlock { Text = entry.Preview, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            textCol.Children.Add(new TextBlock { Text = entry.CapturedAt.ToString("HH:mm:ss"), FontSize = 10, Foreground = (Brush)FindResource("TextSecondaryBrush"), Margin = new Thickness(0, 3, 0, 0) });

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var copyBtn = new Button { Content = "Copy", Style = (Style)FindResource("AccentButton"), Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            copyBtn.Click += (_, _) => _clipboard.CopyText(entry.Text);

            var pinBtn = new Button { Content = FluentGlyphs.Pin, ToolTip = "Pin as Snippet", Style = (Style)FindResource("HeaderIconButton"), Width = 28, Height = 26, Margin = new Thickness(0, 0, 4, 0) };
            pinBtn.Click += (_, _) => _clipboard.AddSnippet("", entry.Text);

            var delBtn = new Button { Content = FluentGlyphs.Close, ToolTip = "Delete", Style = (Style)FindResource("HeaderIconButton"), Width = 28, Height = 26 };
            delBtn.Click += (_, _) => _clipboard.DeleteEntry(entry.Id);

            actions.Children.Add(copyBtn);
            actions.Children.Add(pinBtn);
            actions.Children.Add(delBtn);

            Grid.SetColumn(textCol, 0);
            Grid.SetColumn(actions, 1);
            grid.Children.Add(textCol);
            grid.Children.Add(actions);

            HistoryStack.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(0, 0, 0, 6),
                Child = grid
            });
        }
    }

    private void RenderSnippets()
    {
        if (SnippetsStack == null) return;
        SnippetsStack.Children.Clear();
        var snippets = _settings.Current.PinnedSnippets;

        if (snippets.Count == 0)
        {
            SnippetsStack.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Child = new TextBlock { Text = "No pinned snippets yet. Add reusable text above.", Foreground = (Brush)FindResource("TextSecondaryBrush"), FontSize = 12 }
            });
            return;
        }

        foreach (var snip in snippets)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var col = new StackPanel();
            col.Children.Add(new TextBlock { Text = snip.Title, FontSize = 12.5, FontWeight = FontWeights.Bold });
            col.Children.Add(new TextBlock { Text = snip.Content, FontSize = 11.5, Foreground = (Brush)FindResource("TextSecondaryBrush"), TextWrapping = TextWrapping.Wrap, MaxHeight = 42, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var copyBtn = new Button { Content = "Copy", Style = (Style)FindResource("AccentButton"), Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            copyBtn.Click += (_, _) => _clipboard.CopyText(snip.Content);

            var delBtn = new Button { Content = FluentGlyphs.Close, Style = (Style)FindResource("HeaderIconButton"), Width = 28, Height = 26 };
            delBtn.Click += (_, _) => _clipboard.RemoveSnippet(snip.Id);

            actions.Children.Add(copyBtn);
            actions.Children.Add(delBtn);

            Grid.SetColumn(col, 0);
            Grid.SetColumn(actions, 1);
            grid.Children.Add(col);
            grid.Children.Add(actions);

            SnippetsStack.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(0, 0, 0, 6),
                Child = grid
            });
        }
    }

    private void SwitchMode(bool snippets)
    {
        _showingSnippets = snippets;
        HistoryTabBtn.Style = (Style)FindResource(!snippets ? "AccentButton" : "SoftButton");
        SnippetsTabBtn.Style = (Style)FindResource(snippets ? "AccentButton" : "SoftButton");
        SearchBox.Visibility = snippets ? Visibility.Collapsed : Visibility.Visible;
        ClearHistoryBtn.Visibility = snippets ? Visibility.Collapsed : Visibility.Visible;
        AddSnippetPanel.Visibility = snippets ? Visibility.Visible : Visibility.Collapsed;
        HistoryScroll.Visibility = snippets ? Visibility.Collapsed : Visibility.Visible;
        SnippetsScroll.Visibility = snippets ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowHistory_Click(object sender, RoutedEventArgs e) => SwitchMode(false);
    private void ShowSnippets_Click(object sender, RoutedEventArgs e) => SwitchMode(true);
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (_clipboard != null && !_showingSnippets) RenderHistory(); }
    private void StripFormatting_Click(object sender, RoutedEventArgs e) => _clipboard.StripFormattingOnCurrentClipboard();
    private void ClearHistory_Click(object sender, RoutedEventArgs e) => _clipboard.ClearHistory();

    private void AddSnippet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SnippetContentBox.Text)) return;
        _clipboard.AddSnippet(SnippetTitleBox.Text, SnippetContentBox.Text);
        SnippetTitleBox.Text = "";
        SnippetContentBox.Text = "";
    }
}
