using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Interop;
using AniketTools.Interop;
using AniketTools.Models;

namespace AniketTools.Services;

public class ClipboardService : IDisposable
{
    private readonly SettingsService _settingsService;
    private HwndSource? _hwndSource;
    private bool _suppressNextCapture;

    public ObservableCollection<ClipboardEntry> History { get; } = new();

    public event Action? HistoryChanged;

    public ClipboardService(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public void StartListening()
    {
        if (_hwndSource != null) return;

        var parameters = new HwndSourceParameters("AniketToolsClipboardHost")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0
        };

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
        Win32Helper.AddClipboardFormatListener(_hwndSource.Handle);

        // Capture initial clipboard text if present
        CaptureCurrentClipboard();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Helper.WM_CLIPBOARDUPDATE)
        {
            if (_suppressNextCapture)
            {
                _suppressNextCapture = false;
            }
            else if (_settingsService.Current.ClipboardCaptureEnabled)
            {
                CaptureCurrentClipboard();
            }
        }
        return IntPtr.Zero;
    }

    private void CaptureCurrentClipboard()
    {
        try
        {
            if (!Clipboard.ContainsText()) return;
            string text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text)) return;

            AddEntry(text);
        }
        catch
        {
            // Clipboard temporarily locked by another app
        }
    }

    public void AddEntry(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            var existing = History.FirstOrDefault(e => e.Text == text);
            if (existing != null)
            {
                History.Remove(existing);
            }

            History.Insert(0, new ClipboardEntry
            {
                Text = text,
                CapturedAt = DateTime.Now
            });

            int max = Math.Clamp(_settingsService.Current.MaxClipboardItems, 10, 200);
            while (History.Count > max)
                History.RemoveAt(History.Count - 1);

            HistoryChanged?.Invoke();
        });
    }

    public void CopyText(string text)
    {
        try
        {
            _suppressNextCapture = true;
            Clipboard.SetText(text, TextDataFormat.UnicodeText);
        }
        catch
        {
            _suppressNextCapture = false;
        }
    }

    public void StripFormattingOnCurrentClipboard()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                string plain = Clipboard.GetText(TextDataFormat.UnicodeText);
                CopyText(plain);
            }
        }
        catch { }
    }

    public void DeleteEntry(string id)
    {
        var item = History.FirstOrDefault(x => x.Id == id);
        if (item != null)
        {
            History.Remove(item);
            HistoryChanged?.Invoke();
        }
    }

    public void ClearHistory()
    {
        History.Clear();
        HistoryChanged?.Invoke();
    }

    public void AddSnippet(string title, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return;
        _settingsService.Current.PinnedSnippets.Insert(0, new SnippetItem
        {
            Title = string.IsNullOrWhiteSpace(title) ? content.Split('\n')[0].Trim() : title.Trim(),
            Content = content
        });
        _settingsService.Save();
    }

    public void RemoveSnippet(string id)
    {
        _settingsService.Current.PinnedSnippets.RemoveAll(s => s.Id == id);
        _settingsService.Save();
    }

    public void Dispose()
    {
        if (_hwndSource != null)
        {
            Win32Helper.RemoveClipboardFormatListener(_hwndSource.Handle);
            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
            _hwndSource = null;
        }
    }
}
