using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using AniketTools.Models;

namespace AniketTools.Services;

public static class ThemeService
{
    public static Color CurrentAccent { get; private set; } = Color.FromRgb(0, 240, 255);
    public static Color CurrentAccent2 { get; private set; } = Color.FromRgb(255, 42, 133);

    public static ThemePreset ResolveEffectiveTheme(ThemePreset preset)
    {
        if (preset != ThemePreset.WindowsAuto) return preset;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int light && light == 1)
                return ThemePreset.FluentLight;
        }
        catch { }
        return ThemePreset.FluentDark;
    }

    public static bool IsLightTheme(ThemePreset preset, AppSettings? settings = null)
    {
        var eff = ResolveEffectiveTheme(preset);
        if (eff == ThemePreset.FluentLight) return true;
        if (eff == ThemePreset.Custom && settings != null)
        {
            var bg = ParseColor(settings.CustomThemeBgHex, Color.FromRgb(16, 19, 28));
            double lum = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) / 255.0;
            return lum > 0.58;
        }
        return false;
    }

    public static string GetThemeDefaultAccent(ThemePreset preset, AppSettings? settings = null) => ResolveEffectiveTheme(preset) switch
    {
        ThemePreset.Cyberpunk => "#00F0FF",
        ThemePreset.AnimeSakura => "#FF6BB5",
        ThemePreset.CarRacing => "#FF2E3B",
        ThemePreset.SunsetSynthwave => "#FF7A59",
        ThemePreset.EmeraldMatrix => "#10B981",
        ThemePreset.FluentLight => "#0078D4",
        ThemePreset.FluentDark => "#60CDFF",
        ThemePreset.Amoled => "#A855F7",
        ThemePreset.NordFrost => "#88C0D0",
        ThemePreset.Dracula => "#BD93F9",
        ThemePreset.OceanAqua => "#06B6D4",
        ThemePreset.RoseGold => "#F4A29E",
        ThemePreset.MonoSlate => "#E2E8F0",
        ThemePreset.Custom => string.IsNullOrWhiteSpace(settings?.CustomThemeAccentHex) ? "#4F8CFF" : settings!.CustomThemeAccentHex,
        _ => "#38BDF8"
    };

    public static string GetThemeSecondaryAccent(ThemePreset preset, AppSettings? settings = null) => ResolveEffectiveTheme(preset) switch
    {
        ThemePreset.Cyberpunk => "#FF2A85",
        ThemePreset.AnimeSakura => "#A78BFA",
        ThemePreset.CarRacing => "#FFB800",
        ThemePreset.SunsetSynthwave => "#D946EF",
        ThemePreset.EmeraldMatrix => "#00F5D4",
        ThemePreset.FluentLight => "#0EA5E9",
        ThemePreset.FluentDark => "#818CF8",
        ThemePreset.Amoled => "#22D3EE",
        ThemePreset.NordFrost => "#81A1C1",
        ThemePreset.Dracula => "#FF79C6",
        ThemePreset.OceanAqua => "#3B82F6",
        ThemePreset.RoseGold => "#E879F9",
        ThemePreset.MonoSlate => "#94A3B8",
        ThemePreset.Custom => string.IsNullOrWhiteSpace(settings?.CustomThemeAccent2Hex) ? "#C084FC" : settings!.CustomThemeAccent2Hex,
        _ => "#6366F1"
    };

    public static string GetThemeDisplayTag(ThemePreset preset) => preset switch
    {
        ThemePreset.WindowsAuto => "WINDOWS 11 // AUTO SYNC",
        ThemePreset.Cyberpunk => "CYBERPUNK 2077 // NEON OS",
        ThemePreset.AnimeSakura => "SAKURA ANIME // KAWAII HUD",
        ThemePreset.CarRacing => "APEX RACING // TELEMETRY GT",
        ThemePreset.SunsetSynthwave => "SUNSET SYNTHWAVE // OUTRUN",
        ThemePreset.EmeraldMatrix => "EMERALD MATRIX // ZERO-DAY",
        ThemePreset.FluentLight => "WINDOWS 11 // FLUENT LIGHT",
        ThemePreset.FluentDark => "WINDOWS 11 // FLUENT DARK",
        ThemePreset.Amoled => "AMOLED PURE // STEALTH HUD",
        ThemePreset.NordFrost => "NORD FROST // ARCTIC STUDIO",
        ThemePreset.Dracula => "DRACULA // VAMPIRE DEV",
        ThemePreset.OceanAqua => "OCEAN AQUA // DEEP GLASS",
        ThemePreset.RoseGold => "ROSE GOLD // LUXE EDITION",
        ThemePreset.MonoSlate => "MONO SLATE // MINIMAL PRO",
        ThemePreset.Custom => "CUSTOM STUDIO // YOUR PALETTE",
        _ => "MIDNIGHT GLASS // DRUTO v3"
    };

    public static Color GetAcrylicTintColor(ThemePreset preset, AppSettings? settings = null) => ResolveEffectiveTheme(preset) switch
    {
        ThemePreset.FluentLight => Color.FromRgb(245, 248, 252),
        ThemePreset.FluentDark => Color.FromRgb(24, 24, 28),
        ThemePreset.Cyberpunk => Color.FromRgb(10, 10, 22),
        ThemePreset.AnimeSakura => Color.FromRgb(26, 16, 40),
        ThemePreset.CarRacing => Color.FromRgb(18, 13, 15),
        ThemePreset.SunsetSynthwave => Color.FromRgb(26, 14, 34),
        ThemePreset.EmeraldMatrix => Color.FromRgb(8, 22, 18),
        ThemePreset.Amoled => Color.FromRgb(4, 4, 6),
        ThemePreset.NordFrost => Color.FromRgb(36, 42, 54),
        ThemePreset.Dracula => Color.FromRgb(30, 31, 44),
        ThemePreset.OceanAqua => Color.FromRgb(7, 24, 38),
        ThemePreset.RoseGold => Color.FromRgb(31, 20, 28),
        ThemePreset.MonoSlate => Color.FromRgb(22, 24, 29),
        ThemePreset.Custom => ParseColor(settings?.CustomThemeBgHex ?? "#10131C", Color.FromRgb(16, 19, 28)),
        _ => Color.FromRgb(14, 20, 36)
    };

    public static AvatarStyle ResolveEffectiveAvatar(AppSettings settings)
    {
        if (!settings.ShowAvatar || settings.Avatar == AvatarStyle.None)
            return AvatarStyle.None;

        if (settings.Avatar != AvatarStyle.AutoByTheme)
            return settings.Avatar;

        return ResolveEffectiveTheme(settings.Theme) switch
        {
            ThemePreset.AnimeSakura => AvatarStyle.AnimeGirl,
            ThemePreset.CarRacing => AvatarStyle.CarRacing,
            _ => AvatarStyle.Cyberpunk
        };
    }

    /// <summary>
    /// Loads the DruTo brand emblem with theme-adaptive styling so it looks sharp on every dark, light, or custom theme.
    /// </summary>
    public static ImageSource? LoadBrandLogo(int decodeWidth = 128, LogoStyle style = LogoStyle.Original, AppSettings? settings = null)
    {
        if (style == LogoStyle.Hidden) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = decodeWidth;
            bmp.UriSource = new Uri("pack://application:,,,/Assets/Brand/druto_logo.png", UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();

            if (style == LogoStyle.Original)
                return bmp;

            // Recolor / tint logo pixels cleanly preserving alpha & luminance contrast
            var converted = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
            int w = converted.PixelWidth;
            int h = converted.PixelHeight;
            int stride = w * 4;
            byte[] pixels = new byte[h * stride];
            converted.CopyPixels(pixels, stride, 0);

            bool lightBg = settings != null && IsLightTheme(settings.Theme, settings);
            Color tint = style == LogoStyle.AccentTinted
                ? CurrentAccent
                : (lightBg ? Color.FromRgb(18, 24, 38) : Color.FromRgb(245, 250, 255));

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte a = pixels[i + 3];
                if (a == 0) continue;
                double lum = (0.299 * pixels[i + 2] + 0.587 * pixels[i + 1] + 0.114 * pixels[i]) / 255.0;
                // Lift luminance so dark portions of the emblem glow cleanly on dark themes
                double boost = 0.52 + lum * 0.48;
                pixels[i] = (byte)Math.Clamp(tint.B * boost, 0, 255);
                pixels[i + 1] = (byte)Math.Clamp(tint.G * boost, 0, 255);
                pixels[i + 2] = (byte)Math.Clamp(tint.R * boost, 0, 255);
            }

            var wb = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
            wb.WritePixels(new Int32Rect(0, 0, w, h), pixels, stride, 0);
            wb.Freeze();
            return wb;
        }
        catch { return null; }
    }

    public static ImageSource? LoadAvatarImage(AppSettings settings)
    {
        var effective = ResolveEffectiveAvatar(settings);
        if (effective == AvatarStyle.None) return null;

        try
        {
            if (effective == AvatarStyle.CustomImage && File.Exists(settings.CustomAvatarPath))
            {
                var custom = new BitmapImage();
                custom.BeginInit();
                custom.CacheOption = BitmapCacheOption.OnLoad;
                custom.DecodePixelWidth = 128;
                custom.UriSource = new Uri(settings.CustomAvatarPath, UriKind.Absolute);
                custom.EndInit();
                custom.Freeze();
                return custom;
            }

            string fileName = effective switch
            {
                AvatarStyle.Cyberpunk => "cyberpunk_avatar.png",
                AvatarStyle.CarRacing => "racing_avatar.png",
                _ => "anime_avatar.png"
            };

            var uri = new Uri($"pack://application:,,,/Assets/Avatars/{fileName}", UriKind.Absolute);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 128;
            bmp.UriSource = uri;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public static void ApplyTheme(AppSettings settings)
    {
        var res = Application.Current?.Resources;
        if (res == null) return;

        var eff = ResolveEffectiveTheme(settings.Theme);
        string accentHex = settings.UseThemeDefaultAccent || eff == ThemePreset.Custom
            ? GetThemeDefaultAccent(eff, settings)
            : settings.AccentHex;

        Color accent = ParseColor(accentHex, Color.FromRgb(56, 189, 248));
        Color accent2 = ParseColor(GetThemeSecondaryAccent(eff, settings), Color.FromRgb(168, 85, 247));
        CurrentAccent = accent;
        CurrentAccent2 = accent2;

        (Color bg, Color rail, Color surface, Color card, Color cardHover, Color border, Color specular, Color textPrimary, Color textSecondary, Color pillBg) = eff switch
        {
            ThemePreset.FluentLight => (
                Color.FromRgb(243, 246, 251), Color.FromRgb(233, 239, 247), Color.FromRgb(255, 255, 255),
                Color.FromRgb(250, 252, 255), Color.FromRgb(236, 243, 252), Color.FromArgb(45, 15, 23, 42),
                Color.FromArgb(140, 255, 255, 255), Color.FromRgb(15, 23, 42), Color.FromRgb(71, 85, 105),
                Color.FromRgb(248, 250, 253)
            ),
            ThemePreset.FluentDark => (
                Color.FromRgb(26, 26, 30), Color.FromRgb(20, 20, 24), Color.FromRgb(34, 34, 40),
                Color.FromRgb(42, 42, 49), Color.FromRgb(54, 54, 64), Color.FromArgb(38, 255, 255, 255),
                Color.FromArgb(26, 255, 255, 255), Color.FromRgb(248, 250, 252), Color.FromRgb(161, 161, 175),
                Color.FromRgb(24, 24, 28)
            ),
            ThemePreset.Cyberpunk => (
                Color.FromRgb(11, 11, 24), Color.FromRgb(7, 7, 17), Color.FromRgb(18, 17, 36),
                Color.FromRgb(24, 22, 48), Color.FromRgb(34, 31, 66), Color.FromArgb(85, 0, 240, 255),
                Color.FromArgb(55, 255, 42, 133), Color.FromRgb(240, 252, 255), Color.FromRgb(148, 168, 204),
                Color.FromRgb(10, 10, 22)
            ),
            ThemePreset.AnimeSakura => (
                Color.FromRgb(28, 18, 44), Color.FromRgb(21, 13, 35), Color.FromRgb(38, 25, 58),
                Color.FromRgb(48, 32, 72), Color.FromRgb(64, 43, 94), Color.FromArgb(80, 255, 107, 181),
                Color.FromArgb(45, 255, 182, 219), Color.FromRgb(255, 245, 251), Color.FromRgb(206, 178, 218),
                Color.FromRgb(26, 16, 40)
            ),
            ThemePreset.CarRacing => (
                Color.FromRgb(18, 14, 16), Color.FromRgb(12, 10, 11), Color.FromRgb(28, 22, 24),
                Color.FromRgb(36, 28, 30), Color.FromRgb(50, 38, 40), Color.FromArgb(85, 255, 46, 59),
                Color.FromArgb(45, 255, 184, 0), Color.FromRgb(252, 246, 246), Color.FromRgb(184, 160, 164),
                Color.FromRgb(16, 12, 14)
            ),
            ThemePreset.SunsetSynthwave => (
                Color.FromRgb(26, 14, 34), Color.FromRgb(18, 9, 24), Color.FromRgb(38, 20, 48),
                Color.FromRgb(48, 25, 60), Color.FromRgb(64, 33, 78), Color.FromArgb(85, 255, 122, 89),
                Color.FromArgb(48, 217, 70, 239), Color.FromRgb(255, 245, 240), Color.FromRgb(210, 175, 198),
                Color.FromRgb(22, 12, 30)
            ),
            ThemePreset.EmeraldMatrix => (
                Color.FromRgb(8, 20, 16), Color.FromRgb(5, 14, 11), Color.FromRgb(13, 30, 24),
                Color.FromRgb(18, 40, 32), Color.FromRgb(24, 54, 43), Color.FromArgb(85, 16, 185, 129),
                Color.FromArgb(42, 0, 245, 212), Color.FromRgb(236, 253, 245), Color.FromRgb(142, 198, 176),
                Color.FromRgb(8, 18, 14)
            ),
            ThemePreset.Amoled => (
                Color.FromRgb(2, 2, 4), Color.FromRgb(0, 0, 0), Color.FromRgb(12, 12, 16),
                Color.FromRgb(18, 18, 24), Color.FromRgb(28, 28, 36), Color.FromArgb(40, 255, 255, 255),
                Color.FromArgb(24, 255, 255, 255), Color.FromRgb(255, 255, 255), Color.FromRgb(156, 163, 175),
                Color.FromRgb(4, 4, 6)
            ),
            ThemePreset.NordFrost => (
                Color.FromRgb(36, 42, 54), Color.FromRgb(29, 34, 44), Color.FromRgb(46, 52, 64),
                Color.FromRgb(59, 66, 82), Color.FromRgb(67, 76, 94), Color.FromArgb(75, 136, 192, 208),
                Color.FromArgb(35, 216, 222, 233), Color.FromRgb(236, 239, 244), Color.FromRgb(180, 192, 212),
                Color.FromRgb(32, 37, 48)
            ),
            ThemePreset.Dracula => (
                Color.FromRgb(30, 31, 44), Color.FromRgb(24, 25, 36), Color.FromRgb(40, 42, 54),
                Color.FromRgb(49, 51, 68), Color.FromRgb(68, 71, 90), Color.FromArgb(80, 189, 147, 249),
                Color.FromArgb(45, 255, 121, 198), Color.FromRgb(248, 248, 242), Color.FromRgb(169, 177, 214),
                Color.FromRgb(28, 29, 41)
            ),
            ThemePreset.OceanAqua => (
                Color.FromRgb(7, 24, 38), Color.FromRgb(5, 17, 28), Color.FromRgb(12, 36, 54),
                Color.FromRgb(16, 46, 68), Color.FromRgb(23, 62, 90), Color.FromArgb(82, 6, 182, 212),
                Color.FromArgb(45, 59, 130, 246), Color.FromRgb(236, 254, 255), Color.FromRgb(148, 198, 216),
                Color.FromRgb(7, 22, 34)
            ),
            ThemePreset.RoseGold => (
                Color.FromRgb(31, 20, 28), Color.FromRgb(23, 14, 21), Color.FromRgb(44, 28, 39),
                Color.FromRgb(56, 36, 49), Color.FromRgb(72, 47, 63), Color.FromArgb(82, 244, 162, 158),
                Color.FromArgb(42, 232, 121, 249), Color.FromRgb(255, 246, 247), Color.FromRgb(212, 176, 184),
                Color.FromRgb(28, 18, 25)
            ),
            ThemePreset.MonoSlate => (
                Color.FromRgb(22, 24, 29), Color.FromRgb(16, 18, 22), Color.FromRgb(31, 34, 41),
                Color.FromRgb(40, 44, 52), Color.FromRgb(52, 57, 68), Color.FromArgb(55, 226, 232, 240),
                Color.FromArgb(26, 255, 255, 255), Color.FromRgb(248, 250, 252), Color.FromRgb(148, 163, 184),
                Color.FromRgb(20, 22, 27)
            ),
            ThemePreset.Custom => BuildCustomPalette(settings, accent),
            _ => ( // MidnightGlass
                Color.FromRgb(14, 20, 36), Color.FromRgb(10, 15, 28), Color.FromRgb(21, 30, 52),
                Color.FromRgb(28, 40, 68), Color.FromRgb(38, 53, 88), Color.FromArgb(50, 148, 184, 255),
                Color.FromArgb(30, 255, 255, 255), Color.FromRgb(248, 250, 252), Color.FromRgb(148, 163, 184),
                Color.FromRgb(14, 20, 36)
            )
        };

        double flyoutFactor = settings.EnableAcrylicBlur ? Math.Min(settings.FlyoutOpacity, 0.80) : settings.FlyoutOpacity;
        byte flyoutAlpha = (byte)Math.Clamp(flyoutFactor * 255, 130, 255);
        byte pillAlpha = (byte)Math.Clamp(settings.PillOpacity * 255, 120, 255);

        SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        res["BgBrush"] = Frozen(Color.FromArgb(flyoutAlpha, bg.R, bg.G, bg.B));
        res["RailBrush"] = Frozen(Color.FromArgb((byte)Math.Min(255, flyoutAlpha + 22), rail.R, rail.G, rail.B));
        res["SurfaceBrush"] = Frozen(Color.FromArgb(232, surface.R, surface.G, surface.B));
        res["CardBrush"] = Frozen(Color.FromArgb(222, card.R, card.G, card.B));
        res["CardHoverBrush"] = Frozen(Color.FromArgb(242, cardHover.R, cardHover.G, cardHover.B));
        res["BorderBrush"] = Frozen(border);
        res["SpecularBrush"] = Frozen(specular);
        res["TextPrimaryBrush"] = Frozen(textPrimary);
        res["TextSecondaryBrush"] = Frozen(textSecondary);
        res["AccentBrush"] = Frozen(accent);
        res["Accent2Brush"] = Frozen(accent2);
        res["AccentSoftBrush"] = Frozen(Color.FromArgb(42, accent.R, accent.G, accent.B));
        res["AccentBorderBrush"] = Frozen(Color.FromArgb(135, accent.R, accent.G, accent.B));
        res["PillBgBrush"] = Frozen(Color.FromArgb(pillAlpha, pillBg.R, pillBg.G, pillBg.B));
        res["AccentTextOnFillBrush"] = Frozen(GetContrastText(accent));

        var grad = new LinearGradientBrush(accent, accent2, new Point(0, 0), new Point(1, 1));
        grad.Freeze();
        res["AccentGradientBrush"] = grad;

        var hero = new LinearGradientBrush(
            Color.FromArgb(75, accent.R, accent.G, accent.B),
            Color.FromArgb(45, accent2.R, accent2.G, accent2.B),
            new Point(0, 0), new Point(1, 1));
        hero.Freeze();
        res["HeroCardBrush"] = hero;

        res["SuccessBrush"] = Frozen(Color.FromRgb(34, 197, 94));
        res["WarningBrush"] = Frozen(Color.FromRgb(245, 158, 11));
        res["DangerBrush"] = Frozen(Color.FromRgb(239, 68, 68));
    }

    private static (Color bg, Color rail, Color surface, Color card, Color cardHover, Color border, Color specular, Color textPrimary, Color textSecondary, Color pillBg)
        BuildCustomPalette(AppSettings settings, Color accent)
    {
        Color bg = ParseColor(settings.CustomThemeBgHex, Color.FromRgb(16, 19, 28));
        bool light = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) / 255.0 > 0.58;
        Color Shift(Color c, int d) => Color.FromRgb(
            (byte)Math.Clamp(c.R + d, 0, 255),
            (byte)Math.Clamp(c.G + d, 0, 255),
            (byte)Math.Clamp(c.B + d, 0, 255));

        if (light)
        {
            return (
                bg, Shift(bg, -10), Shift(bg, 12), Shift(bg, 6), Shift(bg, -8),
                Color.FromArgb(75, accent.R, accent.G, accent.B), Color.FromArgb(140, 255, 255, 255),
                Color.FromRgb(15, 23, 42), Color.FromRgb(71, 85, 105), Shift(bg, 4)
            );
        }

        return (
            bg, Shift(bg, -6), Shift(bg, 10), Shift(bg, 18), Shift(bg, 28),
            Color.FromArgb(80, accent.R, accent.G, accent.B), Color.FromArgb(36, 255, 255, 255),
            Color.FromRgb(248, 250, 252), Color.FromRgb(156, 168, 190), Shift(bg, -2)
        );
    }

    private static Color GetContrastText(Color c)
    {
        double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        return lum > 0.56 ? Color.FromRgb(10, 14, 24) : Colors.White;
    }

    public static Color ParseColor(string hex, Color fallback)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            var obj = ColorConverter.ConvertFromString(hex);
            return obj is Color c ? c : fallback;
        }
        catch { return fallback; }
    }
}
