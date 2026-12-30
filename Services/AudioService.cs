using System.Diagnostics;
using System.Runtime.InteropServices;
using AniketTools.Models;
using NAudio.CoreAudioApi;

namespace AniketTools.Services;

public class AudioService
{
    public List<AudioDeviceInfo> GetPlaybackDevices()
    {
        var list = new List<AudioDeviceInfo>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            string defaultId = "";
            try
            {
                using var def = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                defaultId = def.ID;
            }
            catch { }

            var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            foreach (var dev in devices)
            {
                using (dev)
                {
                    list.Add(new AudioDeviceInfo
                    {
                        Id = dev.ID,
                        Name = dev.FriendlyName,
                        IsDefault = dev.ID == defaultId,
                        Volume = dev.AudioEndpointVolume?.MasterVolumeLevelScalar ?? 0f,
                        IsMuted = dev.AudioEndpointVolume?.Mute ?? false
                    });
                }
            }
        }
        catch { }
        return list;
    }

    public (float Volume, bool Muted, string DeviceName) GetDefaultDeviceVolume()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            return (dev.AudioEndpointVolume.MasterVolumeLevelScalar, dev.AudioEndpointVolume.Mute, dev.FriendlyName);
        }
        catch
        {
            return (0f, false, "No Output Device");
        }
    }

    public void SetDefaultDeviceVolume(float scalar)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            dev.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(scalar, 0f, 1f);
        }
        catch { }
    }

    public void ToggleDefaultMute()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            dev.AudioEndpointVolume.Mute = !dev.AudioEndpointVolume.Mute;
        }
        catch { }
    }

    public bool SetDefaultPlaybackDevice(string deviceId)
    {
        try
        {
            var policyConfig = (IPolicyConfig)new CPolicyConfigClient();
            policyConfig.SetDefaultEndpoint(deviceId, ERole.eConsole);
            policyConfig.SetDefaultEndpoint(deviceId, ERole.eMultimedia);
            policyConfig.SetDefaultEndpoint(deviceId, ERole.eCommunications);
            Marshal.ReleaseComObject(policyConfig);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public List<AudioSessionInfo> GetAppAudioSessions()
    {
        var result = new List<AudioSessionInfo>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = dev.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (session.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateExpired)
                    continue;

                int pid = (int)session.GetProcessID;
                string name = session.DisplayName;

                if (session.IsSystemSoundsSession)
                {
                    name = "System Sounds";
                }
                else if (string.IsNullOrWhiteSpace(name) || name.StartsWith("@"))
                {
                    try
                    {
                        using var proc = Process.GetProcessById(pid);
                        name = !string.IsNullOrWhiteSpace(proc.MainWindowTitle)
                            ? $"{proc.ProcessName} — {Truncate(proc.MainWindowTitle, 28)}"
                            : proc.ProcessName;
                    }
                    catch
                    {
                        name = $"App (PID {pid})";
                    }
                }

                result.Add(new AudioSessionInfo
                {
                    SessionId = session.GetSessionInstanceIdentifier ?? $"{pid}_{i}",
                    ProcessId = pid,
                    DisplayName = name,
                    Volume = session.SimpleAudioVolume.Volume,
                    IsMuted = session.SimpleAudioVolume.Mute
                });
            }
        }
        catch { }
        return result;
    }

    public void SetAppVolume(string sessionId, float volume)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = dev.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (s.GetSessionInstanceIdentifier == sessionId)
                {
                    s.SimpleAudioVolume.Volume = Math.Clamp(volume, 0f, 1f);
                    break;
                }
            }
        }
        catch { }
    }

    public void ToggleAppMute(string sessionId)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var dev = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = dev.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (s.GetSessionInstanceIdentifier == sessionId)
                {
                    s.SimpleAudioVolume.Mute = !s.SimpleAudioVolume.Mute;
                    break;
                }
            }
        }
        catch { }
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    // COM Interop for Windows 10/11 Default Audio Device Switching
    private enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2
    }

    [ComImport]
    [Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class CPolicyConfigClient { }

    [Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
        int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
        int ResetDeviceFormat(string pszDeviceName);
        int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
        int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
        int GetShareMode(string pszDeviceName, IntPtr pMode);
        int SetShareMode(string pszDeviceName, IntPtr mode);
        int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ERole role);
        int SetEndpointVisibility(string pszDeviceName, bool bVisible);
    }
}
