using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using AniketTools.Controls;
using AniketTools.Models;
using AniketTools.Services;

namespace AniketTools.Views;

public partial class AudioView : UserControl
{
    private readonly AudioService _audio;
    private readonly MediaControlService _media;
    private readonly SoundAndMusicService _music;
    private readonly SettingsService _settings;
    private bool _isUpdating = true;

    public AudioView(AudioService audio, MediaControlService media, SoundAndMusicService music, SettingsService settings)
    {
        _audio = audio;
        _media = media;
        _music = music;
        _settings = settings;
        InitializeComponent();
        Loaded += (_, _) => RefreshAudio();
    }

    public async void RefreshAudio()
    {
        _isUpdating = true;
        try
        {
            // Ambient music UI sync
            var set = _settings.Current;
            foreach (ComboBoxItem item in AmbTrackCombo.Items)
            {
                if (item.Tag?.ToString() == set.MusicTrack.ToString())
                {
                    AmbTrackCombo.SelectedItem = item;
                    break;
                }
            }
            AmbVolumeSlider.Value = Math.Round(set.MusicVolume * 100);
            AmbVolumeText.Text = $"{Math.Round(set.MusicVolume * 100)}%";
            UiSfxCheck.IsChecked = set.EnableUiSounds;
            bool playingAmb = set.EnableAmbientMusic && set.MusicTrack != MusicTrackPreset.Off;
            AmbPlayBtn.Content = playingAmb ? "⏸ Mute" : "▶ Play";
            AmbPlayBtn.Style = (Style)FindResource(playingAmb ? "SoftButton" : "AccentButton");

            // Windows Master Audio
            var (vol, muted, name) = _audio.GetDefaultDeviceVolume();
            DefaultDeviceText.Text = name;
            MasterVolumeSlider.Value = Math.Round(vol * 100);
            MasterPercentText.Text = $"{Math.Round(vol * 100)}%";
            MasterMuteBtn.Content = muted ? FluentGlyphs.Mute : FluentGlyphs.Audio;

            // Devices
            DevicesPanel.Children.Clear();
            var devices = _audio.GetPlaybackDevices();
            foreach (var dev in devices)
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var title = new TextBlock
                {
                    Text = (dev.IsDefault ? "● " : "○ ") + dev.Name,
                    FontSize = 12,
                    FontWeight = dev.IsDefault ? FontWeights.Bold : FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Foreground = dev.IsDefault ? (Brush)FindResource("AccentBrush") : (Brush)FindResource("TextPrimaryBrush")
                };

                var btn = new Button
                {
                    Content = dev.IsDefault ? "Active" : "Switch",
                    Style = (Style)FindResource(dev.IsDefault ? "AccentButton" : "SoftButton"),
                    Padding = new Thickness(10, 4, 10, 4),
                    FontSize = 11,
                    IsEnabled = !dev.IsDefault
                };
                string devId = dev.Id;
                btn.Click += (_, _) =>
                {
                    _music.PlaySfx(UiSfxKind.Toggle);
                    _audio.SetDefaultPlaybackDevice(devId);
                    RefreshAudio();
                };

                Grid.SetColumn(title, 0);
                Grid.SetColumn(btn, 1);
                row.Children.Add(title);
                row.Children.Add(btn);

                DevicesPanel.Children.Add(new Border
                {
                    Style = (Style)FindResource("BentoCard"),
                    Padding = new Thickness(11, 7, 11, 7),
                    Margin = new Thickness(0, 0, 0, 5),
                    Child = row
                });
            }

            // Per-App Sessions
            AppsPanel.Children.Clear();
            var sessions = _audio.GetAppAudioSessions();
            if (sessions.Count == 0)
            {
                AppsPanel.Children.Add(new Border
                {
                    Style = (Style)FindResource("BentoCard"),
                    Child = new TextBlock { Text = "No apps are currently outputting audio.", Foreground = (Brush)FindResource("TextSecondaryBrush"), FontSize = 11.5 }
                });
            }
            else
            {
                foreach (var s in sessions)
                {
                    var stack = new StackPanel();
                    var header = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                    header.Children.Add(new TextBlock { Text = s.DisplayName, FontSize = 12, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                    var pctText = new TextBlock { Text = $"{Math.Round(s.Volume * 100)}%", FontSize = 11.5, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Consolas"), HorizontalAlignment = HorizontalAlignment.Right };
                    header.Children.Add(pctText);

                    var ctrlRow = new Grid();
                    ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    ctrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var muteBtn = new Button
                    {
                        Content = s.IsMuted ? FluentGlyphs.Mute : FluentGlyphs.Audio,
                        Style = (Style)FindResource("HeaderIconButton"),
                        Width = 28, Height = 26,
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    string sid = s.SessionId;
                    muteBtn.Click += (_, _) =>
                    {
                        _audio.ToggleAppMute(sid);
                        RefreshAudio();
                    };

                    var slider = new Slider { Minimum = 0, Maximum = 100, Value = Math.Round(s.Volume * 100), VerticalAlignment = VerticalAlignment.Center };
                    slider.ValueChanged += (_, args) =>
                    {
                        if (_isUpdating) return;
                        pctText.Text = $"{Math.Round(args.NewValue)}%";
                        _audio.SetAppVolume(sid, (float)(args.NewValue / 100.0));
                    };

                    Grid.SetColumn(muteBtn, 0);
                    Grid.SetColumn(slider, 1);
                    ctrlRow.Children.Add(muteBtn);
                    ctrlRow.Children.Add(slider);

                    stack.Children.Add(header);
                    stack.Children.Add(ctrlRow);

                    AppsPanel.Children.Add(new Border
                    {
                        Style = (Style)FindResource("BentoCard"),
                        Padding = new Thickness(11, 8, 11, 8),
                        Margin = new Thickness(0, 0, 0, 6),
                        Child = stack
                    });
                }
            }
        }
        finally
        {
            _isUpdating = false;
        }

        await RefreshNowPlayingAsync();
    }

    private async Task RefreshNowPlayingAsync()
    {
        var np = await _media.GetNowPlayingAsync();
        MediaTitleText.Text = np.Title;
        MediaArtistText.Text = np.Artist;
        MediaPlayPauseBtn.Content = np.IsPlaying ? FluentGlyphs.Pause : FluentGlyphs.Play;
    }

    private async void MediaPrev_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); await _media.PreviousTrackAsync(); await Task.Delay(200); await RefreshNowPlayingAsync(); }
    private async void MediaPlayPause_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); await _media.TogglePlayPauseAsync(); await Task.Delay(200); await RefreshNowPlayingAsync(); }
    private async void MediaNext_Click(object sender, RoutedEventArgs e) { _music.PlaySfx(UiSfxKind.Click); await _media.NextTrackAsync(); await Task.Delay(200); await RefreshNowPlayingAsync(); }

    private void AmbToggle_Click(object sender, RoutedEventArgs e)
    {
        _music.PlaySfx(UiSfxKind.Toggle);
        if (_settings.Current.MusicTrack == MusicTrackPreset.Off)
            _settings.Current.MusicTrack = MusicTrackPreset.AnimeLoFi;
        _settings.Current.EnableAmbientMusic = !_settings.Current.EnableAmbientMusic;
        _settings.Save();
        _music.ApplySettings();
        RefreshAudio();
    }

    private void AmbTrack_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdating) return;
        string tag = (AmbTrackCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Off";
        if (Enum.TryParse<MusicTrackPreset>(tag, out var preset))
        {
            _settings.Current.MusicTrack = preset;
            _settings.Current.EnableAmbientMusic = preset != MusicTrackPreset.Off;
            _settings.Save();
            _music.ApplySettings();
            RefreshAudio();
        }
    }

    private void BrowseCustomAudio_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Audio Files|*.mp3;*.wav;*.m4a;*.wma|All Files|*.*", Title = "Select Background Music Track" };
        if (dlg.ShowDialog() == true)
        {
            _settings.Current.CustomMusicPath = dlg.FileName;
            _settings.Current.MusicTrack = MusicTrackPreset.CustomFile;
            _settings.Current.EnableAmbientMusic = true;
            _settings.Save();
            _music.ApplySettings();
            RefreshAudio();
        }
    }

    private void AmbVolume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isUpdating) return;
        AmbVolumeText.Text = $"{Math.Round(e.NewValue)}%";
        _settings.Current.MusicVolume = Math.Round(e.NewValue / 100.0, 2);
        _music.UpdateVolume(_settings.Current.MusicVolume);
        _settings.Save();
    }

    private void UiSfx_Changed(object sender, RoutedEventArgs e)
    {
        if (_isUpdating) return;
        _settings.Current.EnableUiSounds = UiSfxCheck.IsChecked == true;
        _settings.Save();
        _music.PlaySfx(UiSfxKind.Toggle);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshAudio();
    private void MasterMute_Click(object sender, RoutedEventArgs e) { _audio.ToggleDefaultMute(); RefreshAudio(); }

    private void MasterVolume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isUpdating) return;
        MasterPercentText.Text = $"{Math.Round(e.NewValue)}%";
        _audio.SetDefaultDeviceVolume((float)(e.NewValue / 100.0));
    }
}
