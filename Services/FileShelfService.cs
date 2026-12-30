using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using AniketTools.Models;

namespace AniketTools.Services;

public class FileShelfService
{
    public ObservableCollection<ShelfFileItem> Items { get; } = new();

    public event Action? ShelfChanged;

    public int AddPaths(IEnumerable<string> paths)
    {
        int added = 0;
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            if (!File.Exists(path) && !Directory.Exists(path)) continue;
            if (Items.Any(i => i.FullPath.Equals(path, StringComparison.OrdinalIgnoreCase))) continue;

            bool isDir = Directory.Exists(path);
            long size = 0;
            if (!isDir)
            {
                try { size = new FileInfo(path).Length; } catch { }
            }

            Items.Insert(0, new ShelfFileItem
            {
                FullPath = path,
                FileName = Path.GetFileName(path.TrimEnd('\\', '/')),
                DirectoryName = Path.GetDirectoryName(path) ?? "",
                IsDirectory = isDir,
                SizeBytes = size
            });
            added++;
        }

        if (added > 0) ShelfChanged?.Invoke();
        return added;
    }

    public void Remove(string fullPath)
    {
        var item = Items.FirstOrDefault(i => i.FullPath.Equals(fullPath, StringComparison.OrdinalIgnoreCase));
        if (item != null)
        {
            Items.Remove(item);
            ShelfChanged?.Invoke();
        }
    }

    public void Clear()
    {
        Items.Clear();
        ShelfChanged?.Invoke();
    }

    public void OpenInExplorer(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
                Process.Start("explorer.exe", $"/select,\"{fullPath}\"");
            else if (Directory.Exists(fullPath))
                Process.Start("explorer.exe", $"\"{fullPath}\"");
        }
        catch { }
    }

    public void OpenFile(string fullPath)
    {
        try
        {
            Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
        }
        catch { }
    }

    public string? ZipAllToDesktop()
    {
        if (Items.Count == 0) return null;
        try
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string zipPath = Path.Combine(desktop, $"AniketShelf_{DateTime.Now:yyyyMMdd_HHmmss}.zip");
            using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
            foreach (var item in Items)
            {
                if (File.Exists(item.FullPath))
                {
                    archive.CreateEntryFromFile(item.FullPath, item.FileName, CompressionLevel.Optimal);
                }
                else if (Directory.Exists(item.FullPath))
                {
                    foreach (var file in Directory.GetFiles(item.FullPath, "*", SearchOption.AllDirectories))
                    {
                        string rel = Path.Combine(item.FileName, Path.GetRelativePath(item.FullPath, file));
                        archive.CreateEntryFromFile(file, rel, CompressionLevel.Optimal);
                    }
                }
            }
            return zipPath;
        }
        catch
        {
            return null;
        }
    }
}
