using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class PatchNotesView : UserControl
{
    private readonly UpdateAndPatchNotesService _updateService;
    private readonly SettingsService _settings;
    private string _latestUrl;

    public PatchNotesView(UpdateAndPatchNotesService updateService, SettingsService settings)
    {
        _updateService = updateService;
        _settings = settings;
        _latestUrl = $"https://github.com/{settings.Current.GitHubRepoSlug}/releases";
        InitializeComponent();

        CurrentVerText.Text = $"v{UpdateAndPatchNotesService.CurrentVersion}";
        BrandLogoImg.Source = ThemeService.LoadBrandLogo(128, settings.Current.BrandLogoStyle, settings.Current);
        RenderPatchNotes();
    }

    private void RenderPatchNotes()
    {
        ChangelogStack.Children.Clear();
        foreach (var entry in UpdateAndPatchNotesService.GetBuiltInPatchNotes())
        {
            var stack = new StackPanel();
            var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(new Border
            {
                Background = (Brush)FindResource("AccentSoftBrush"),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 0, 8, 0),
                Child = new TextBlock { Text = entry.Version, FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("AccentBrush") }
            });
            titleRow.Children.Add(new TextBlock { Text = entry.Title, FontSize = 12.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });

            header.Children.Add(titleRow);
            header.Children.Add(new TextBlock
            {
                Text = entry.Date,
                FontSize = 10.5,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(header);

            foreach (var item in entry.Highlights)
            {
                var row = new Grid { Margin = new Thickness(2, 2.5, 0, 2.5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var bullet = new TextBlock { Text = "•", Foreground = (Brush)FindResource("AccentBrush"), FontWeight = FontWeights.Bold };
                var txt = new TextBlock { Text = item, FontSize = 11.5, Foreground = (Brush)FindResource("TextSecondaryBrush"), TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(txt, 1);
                row.Children.Add(bullet);
                row.Children.Add(txt);
                stack.Children.Add(row);
            }

            ChangelogStack.Children.Add(new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Margin = new Thickness(0, 0, 0, 8),
                Child = stack
            });
        }
    }

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdateBtn.IsEnabled = false;
        CheckUpdateBtn.Content = "Checking…";
        UpdateStatusText.Text = "Checking GitHub Releases…";

        var res = await _updateService.CheckGitHubUpdatesAsync();
        _latestUrl = string.IsNullOrWhiteSpace(res.ReleaseUrl)
            ? $"https://github.com/{_settings.Current.GitHubRepoSlug}/releases"
            : res.ReleaseUrl;

        UpdateStatusText.Text = res.StatusMessage;
        if (res.UpdateAvailable)
        {
            NewVersionBanner.Visibility = Visibility.Visible;
            NewVersionTitle.Text = $"DruTo Smart Assistant v{res.LatestVersion} Available!";
            NewVersionNotes.Text = string.IsNullOrWhiteSpace(res.ReleaseNotes) ? "New features, fixes, and installer available on GitHub." : res.ReleaseNotes;
        }
        else
        {
            NewVersionBanner.Visibility = Visibility.Collapsed;
        }

        CheckUpdateBtn.Content = "Check Updates";
        CheckUpdateBtn.IsEnabled = true;
    }

    private void OpenRelease_Click(object sender, RoutedEventArgs e) => UpdateAndPatchNotesService.OpenUrl(_latestUrl);
}
