using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using AniketTools.Models;
using Windows.System.UserProfile;

namespace AniketTools.Services;

/// <summary>
/// Detects WHO is using the PC so the dashboard greets the real user (not a hardcoded name):
/// Microsoft-account first name (WinRT) -> Windows account display name -> Microsoft e-mail prefix
/// (e.g. ac@outlook.com -> "Ac") -> Windows username -> PC name.
/// Everything is read locally; nothing is sent anywhere.
/// </summary>
public static class UserIdentityService
{
    public sealed record IdentityInfo(string FirstName, string DisplayName, string MicrosoftEmail, string UserName, string PcName);

    [DllImport("secur32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern byte GetUserNameEx(int nameFormat, StringBuilder lpNameBuffer, ref uint nSize);

    private const int NameDisplay = 3;
    private const int NameUserPrincipal = 8;

    private static IdentityInfo _info = new("", "", "", Environment.UserName, Environment.MachineName);
    private static int _detecting;

    public static IdentityInfo Info => _info;
    public static bool IsDetected { get; private set; }
    public static event Action? Detected;

    /// <summary>Starts background detection (safe to call many times).</summary>
    public static void DetectAsync()
    {
        if (Interlocked.Exchange(ref _detecting, 1) == 1) return;
        Task.Run(() =>
        {
            try { _info = DetectBlocking(); }
            catch { }
            IsDetected = true;
            try { Detected?.Invoke(); } catch { }
        });
    }

    private static IdentityInfo DetectBlocking()
    {
        string first = "", display = "", email = "";

        // 1) WinRT: first name / display name / principal name of the signed-in user (works for Microsoft accounts)
        try
        {
            if (UserInformation.NameAccessAllowed)
            {
                var t1 = UserInformation.GetFirstNameAsync().AsTask();
                if (t1.Wait(2000)) first = t1.Result ?? "";

                var t2 = UserInformation.GetDisplayNameAsync().AsTask();
                if (t2.Wait(2000)) display = t2.Result ?? "";

                var t3 = UserInformation.GetPrincipalNameAsync().AsTask();
                if (t3.Wait(2000)) email = t3.Result ?? "";
            }
        }
        catch { }

        // 2) Win32 display name / UPN
        if (string.IsNullOrWhiteSpace(display)) display = ReadNameEx(NameDisplay);
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@')) email = ReadNameEx(NameUserPrincipal);

        // 3) Registry: Microsoft accounts linked to this Windows profile
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\IdentityCRL\UserExtendedProperties");
                email = key?.GetSubKeyNames().FirstOrDefault(n => n.Contains('@')) ?? "";
            }
            catch { }
        }

        return new IdentityInfo(first.Trim(), display.Trim(), email.Trim(), Environment.UserName, Environment.MachineName);
    }

    private static string ReadNameEx(int format)
    {
        try
        {
            uint size = 256;
            var sb = new StringBuilder((int)size);
            return GetUserNameEx(format, sb, ref size) != 0 ? sb.ToString() : "";
        }
        catch { return ""; }
    }

    /// <summary>Best automatic friendly first name.</summary>
    public static string GetAutoName()
    {
        var i = _info;
        if (!string.IsNullOrWhiteSpace(i.FirstName)) return Friendly(i.FirstName);
        if (!string.IsNullOrWhiteSpace(i.DisplayName)) return Friendly(i.DisplayName);
        if (!string.IsNullOrWhiteSpace(i.MicrosoftEmail)) return Friendly(i.MicrosoftEmail);
        if (!string.IsNullOrWhiteSpace(i.UserName)) return Friendly(i.UserName);
        return i.PcName;
    }

    /// <summary>Instant name before async detection finishes.</summary>
    public static string GetQuickFriendlyName() =>
        IsDetected ? GetAutoName() : Friendly(string.IsNullOrWhiteSpace(Environment.UserName) ? Environment.MachineName : Environment.UserName);

    public static string ResolveName(AppSettings s)
    {
        var i = _info;
        switch (s.GreetingName)
        {
            case GreetingNameMode.CustomName when !string.IsNullOrWhiteSpace(s.CustomDisplayName):
                return s.CustomDisplayName.Trim();
            case GreetingNameMode.PcName:
                return i.PcName;
            case GreetingNameMode.FullAccountName:
                if (!string.IsNullOrWhiteSpace(i.DisplayName)) return i.DisplayName.Trim();
                if (!string.IsNullOrWhiteSpace(i.FirstName)) return i.FirstName.Trim();
                if (!string.IsNullOrWhiteSpace(i.MicrosoftEmail)) return Friendly(i.MicrosoftEmail);
                return i.UserName;
            default:
                return GetAutoName();
        }
    }

    public static string BuildGreeting(AppSettings s, DateTime now)
    {
        string template = string.IsNullOrWhiteSpace(s.CompanionGreeting) ? "Welcome back, {name}!" : s.CompanionGreeting;
        string tod = now.Hour switch { < 5 => "night", < 12 => "morning", < 17 => "afternoon", < 22 => "evening", _ => "night" };
        var i = _info;
        return template
            .Replace("{name}", ResolveName(s), StringComparison.OrdinalIgnoreCase)
            .Replace("{pc}", i.PcName, StringComparison.OrdinalIgnoreCase)
            .Replace("{user}", i.UserName, StringComparison.OrdinalIgnoreCase)
            .Replace("{timeofday}", tod, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>"ac@outlook.com" -> "Ac", "john.doe" -> "John", "ANIKET" -> "Aniket".</summary>
    public static string Friendly(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim();
        int at = s.IndexOf('@');
        if (at > 0) s = s[..at];
        var token = s.Split(new[] { ' ', '.', '_', '-' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? s;
        if (token.Length > 1 && (token == token.ToLowerInvariant() || token == token.ToUpperInvariant()))
            token = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(token.ToLowerInvariant());
        return token;
    }
}
