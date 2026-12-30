using AniketTools.Models;
using Windows.Media.Control;

namespace AniketTools.Services;

public class MediaControlService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;

    private async Task<GlobalSystemMediaTransportControlsSession?> GetSessionAsync()
    {
        try
        {
            _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            return _manager?.GetCurrentSession();
        }
        catch
        {
            return null;
        }
    }

    public async Task<MediaNowPlayingInfo> GetNowPlayingAsync()
    {
        var session = await GetSessionAsync();
        if (session == null)
            return new MediaNowPlayingInfo { HasSession = false };

        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var playback = session.GetPlaybackInfo();
            string app = session.SourceAppUserModelId ?? "";
            if (app.Contains('!')) app = app.Split('!')[0];
            if (app.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) app = app[..^4];

            return new MediaNowPlayingInfo
            {
                HasSession = true,
                Title = string.IsNullOrWhiteSpace(props?.Title) ? "Active Media" : props.Title,
                Artist = string.IsNullOrWhiteSpace(props?.Artist) ? app : props.Artist,
                SourceApp = app,
                IsPlaying = playback?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
            };
        }
        catch
        {
            return new MediaNowPlayingInfo { HasSession = false };
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        var s = await GetSessionAsync();
        if (s != null) { try { await s.TryTogglePlayPauseAsync(); } catch { } }
    }

    public async Task NextTrackAsync()
    {
        var s = await GetSessionAsync();
        if (s != null) { try { await s.TrySkipNextAsync(); } catch { } }
    }

    public async Task PreviousTrackAsync()
    {
        var s = await GetSessionAsync();
        if (s != null) { try { await s.TrySkipPreviousAsync(); } catch { } }
    }
}
