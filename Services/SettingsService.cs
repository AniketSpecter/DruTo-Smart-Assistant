using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using AniketTools.Models;

namespace AniketTools.Services;

public class SettingsService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string LegacyRunValueName = "AniketTools";
    private const string AppRunValueName = "DruToSmartAssistant";
    private const string BootTaskName = "DruToSmartAssistant_AutoStart";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public string DataDirectory { get; }
    public string SettingsPath { get; }
    public AppSettings Current { get; private set; }

    public event Action<AppSettings>? SettingsChanged;

    public SettingsService()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        DataDirectory = Path.Combine(appData, "DruToSmartAssistant");
        Directory.CreateDirectory(DataDirectory);
        SettingsPath = Path.Combine(DataDirectory, "settings.json");

        // Seamlessly migrate existing AniketTools user data & network usage history on first v3.0 run
        MigrateLegacyDataIfNeeded(Path.Combine(appData, "AniketTools"));

        Current = Load();
    }

    private void MigrateLegacyDataIfNeeded(string legacyDir)
    {
        try
        {
            if (!Directory.Exists(legacyDir) || File.Exists(SettingsPath)) return;
            foreach (var file in new[] { "settings.json", "network_usage.json", "rgb_profiles.json" })
            {
                string src = Path.Combine(legacyDir, file);
                string dst = Path.Combine(DataDirectory, file);
                if (File.Exists(src) && !File.Exists(dst))
                    File.Copy(src, dst, overwrite: false);
            }
        }
        catch { }
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath).TrimStart('\uFEFF');
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded != null)
                {
                    // Auto-upgrade legacy hardcoded v3.0 default greeting so every user sees their own account/PC name!
                    if (string.Equals(loaded.CompanionGreeting?.Trim(), "Welcome back, Aniket!", StringComparison.OrdinalIgnoreCase))
                        loaded.CompanionGreeting = "Welcome back, {name}!";
                    loaded.BootMode = DetectActiveBootMode();
                    loaded.StartWithWindows = loaded.BootMode != BootStartupMode.Off;
                    return loaded;
                }
            }
        }
        catch { }

        var fresh = new AppSettings();
        fresh.BootMode = DetectActiveBootMode();
        fresh.StartWithWindows = fresh.BootMode != BootStartupMode.Off;
        return fresh;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            File.WriteAllText(SettingsPath, json);
            SettingsChanged?.Invoke(Current);
        }
        catch { }
    }

    public (bool Success, string Message) ApplyBootMode(BootStartupMode mode)
    {
        Current.BootMode = mode;
        Current.StartWithWindows = mode != BootStartupMode.Off;

        // Clean up any legacy AniketTools registry key
        RemoveRegistryRunValue(LegacyRunValueName);

        string exePath = Environment.ProcessPath ?? "";
        string args = Current.StartMinimizedOnBoot ? "--minimized" : "";

        if (mode == BootStartupMode.Off)
        {
            RemoveRegistryRunValue(AppRunValueName);
            DeleteScheduledTask();
            Save();
            return (true, "Windows boot startup disabled.");
        }

        if (mode == BootStartupMode.StandardUser)
        {
            DeleteScheduledTask();
            SetRegistryRunValue(AppRunValueName, string.IsNullOrEmpty(args) ? $"\"{exePath}\"" : $"\"{exePath}\" {args}");
            Save();
            return (true, "Standard Windows boot startup enabled (launches silently to tray & pill).");
        }

        // BootStartupMode.AdminNoUacTask -> Windows Task Scheduler with Highest privileges (Zero UAC prompt!)
        RemoveRegistryRunValue(AppRunValueName);
        if (CreateElevatedBootTask(exePath, args, out string err))
        {
            Save();
            return (true, "UAC-Free Full Admin Boot Task registered! Ryzen CPU °C, Live FPS & RGB will start silently at Windows boot.");
        }

        // Fallback to standard user if user isn't admin right now
        Current.BootMode = BootStartupMode.StandardUser;
        SetRegistryRunValue(AppRunValueName, string.IsNullOrEmpty(args) ? $"\"{exePath}\"" : $"\"{exePath}\" {args}");
        Save();
        return (false, $"Run DruTo Smart Assistant as Administrator once (or use the Setup Installer) to register the zero-UAC boot task. Fallback set to Standard Boot. ({err})");
    }

    public BootStartupMode DetectActiveBootMode()
    {
        if (IsScheduledTaskInstalled()) return BootStartupMode.AdminNoUacTask;
        if (IsRegistryRunEnabled(AppRunValueName) || IsRegistryRunEnabled(LegacyRunValueName)) return BootStartupMode.StandardUser;
        return BootStartupMode.Off;
    }

    public void ExportFullBackup(string targetPath)
    {
        var bundle = new Dictionary<string, JsonElement>();
        void TryAdd(string key, string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
                    bundle[key] = doc.RootElement.Clone();
                }
            }
            catch { }
        }

        Save();
        TryAdd("settings", SettingsPath);
        TryAdd("rgb_profiles", Path.Combine(DataDirectory, "rgb_profiles.json"));
        TryAdd("display_config", Path.Combine(DataDirectory, "display_config.json"));
        TryAdd("network_usage", Path.Combine(DataDirectory, "network_usage.json"));

        var wrapper = new
        {
            app = "DruTo Smart Assistant",
            version = "3.1.0",
            exported_at = DateTime.Now.ToString("O"),
            data = bundle
        };
        File.WriteAllText(targetPath, JsonSerializer.Serialize(wrapper, JsonOptions));
    }

    public (bool Success, string Message) ImportFullBackup(string sourcePath)
    {
        try
        {
            var json = File.ReadAllText(sourcePath);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data))
                return (false, "Invalid backup file format.");

            if (data.TryGetProperty("settings", out var sEl))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(sEl.GetRawText(), JsonOptions);
                if (loaded != null)
                {
                    Current = loaded;
                    File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Current, JsonOptions));
                }
            }
            if (data.TryGetProperty("rgb_profiles", out var pEl))
                File.WriteAllText(Path.Combine(DataDirectory, "rgb_profiles.json"), pEl.GetRawText());
            if (data.TryGetProperty("display_config", out var dEl))
                File.WriteAllText(Path.Combine(DataDirectory, "display_config.json"), dEl.GetRawText());
            if (data.TryGetProperty("network_usage", out var nEl))
                File.WriteAllText(Path.Combine(DataDirectory, "network_usage.json"), nEl.GetRawText());

            SettingsChanged?.Invoke(Current);
            return (true, "Backup restored! Themes, settings, profiles, and snippets applied.");
        }
        catch (Exception ex)
        {
            return (false, $"Import failed: {ex.Message}");
        }
    }

    private static bool IsRegistryRunEnabled(string valueName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
            return key?.GetValue(valueName) != null;
        }
        catch { return false; }
    }

    private static void SetRegistryRunValue(string valueName, string command)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true);
            key?.SetValue(valueName, command);
        }
        catch { }
    }

    private static void RemoveRegistryRunValue(string valueName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true);
            if (key?.GetValue(valueName) != null) key.DeleteValue(valueName, false);
        }
        catch { }
    }

    private static bool IsScheduledTaskInstalled()
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks", $"/Query /TN \"{BootTaskName}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(1500);
            return p?.ExitCode == 0;
        }
        catch { return false; }
    }

    private static bool CreateElevatedBootTask(string exePath, string args, out string error)
    {
        error = "";
        try
        {
            string tr = string.IsNullOrWhiteSpace(args) ? $"\\\"{exePath}\\\"" : $"\\\"{exePath}\\\" {args}";
            var psi = new ProcessStartInfo("schtasks", $"/Create /F /RL HIGHEST /SC ONLOGON /TN \"{BootTaskName}\" /TR \"{tr}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            if (p == null) { error = "Could not start schtasks."; return false; }
            string stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(3000);
            if (p.ExitCode == 0) return true;
            error = string.IsNullOrWhiteSpace(stderr) ? $"Exit code {p.ExitCode}" : stderr.Trim();
            return false;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void DeleteScheduledTask()
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks", $"/Delete /F /TN \"{BootTaskName}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(2000);
        }
        catch { }
    }
}
