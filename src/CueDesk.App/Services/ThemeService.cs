using System.Windows;
using System.Windows.Media;
using CueDesk.Core.Models;

namespace CueDesk.App.Services;

/// <summary>
/// Dynamically applies an AppTheme across Application.Current.Resources without altering teleprompter styling.
/// </summary>
public sealed class ThemeService
{
    public AppTheme? ActiveTheme { get; private set; }

    public void ApplyTheme(AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        theme.ValidateAndNormalize();
        ActiveTheme = theme;

        var app = System.Windows.Application.Current;
        if (app is null) return;

        var res = app.Resources;
        var bg = ParseColor(theme.BackgroundColor, Colors.Black);
        var surface = ParseColor(theme.SurfaceColor, bg);
        var card = ParseColor(theme.CardBackgroundColor, surface);
        var sidebar = ParseColor(theme.SidebarBackgroundColor, bg);
        var secondary = ParseColor(theme.SecondaryColor, card);
        var primary = ParseColor(theme.PrimaryColor, System.Windows.Media.Color.FromRgb(37, 99, 235));
        var accent = ParseColor(theme.AccentColor, System.Windows.Media.Color.FromRgb(56, 189, 248));
        var text = ParseColor(theme.TextColor, Colors.White);
        var textSec = ParseColor(theme.SecondaryTextColor, System.Windows.Media.Color.FromRgb(148, 163, 184));
        var border = ParseColor(theme.BorderColor, System.Windows.Media.Color.FromRgb(41, 49, 66));
        var button = ParseColor(theme.ButtonColor, primary);
        var hover = ParseColor(theme.HoverColor, primary);
        var active = ParseColor(theme.ActiveStateColor, secondary);

        SetBrush(res, "BgCanvasBrush", bg);
        SetBrush(res, "BgSidebarBrush", sidebar);
        SetBrush(res, "BgSurfaceBrush", surface);
        SetBrush(res, "BgCardBrush", card);
        SetBrush(res, "BgElevatedBrush", secondary);
        SetBrush(res, "SecondaryBrush", secondary);
        SetBrush(res, "BorderSubtleBrush", border);
        SetBrush(res, "BorderStrongBrush", AdjustLuminance(border, IsLight(bg) ? -0.12 : 0.14));
        SetBrush(res, "AccentPrimaryBrush", primary);
        SetBrush(res, "AccentHoverBrush", hover);
        SetBrush(res, "AccentGlowBrush", accent);
        SetBrush(res, "ButtonBgBrush", button);
        SetBrush(res, "ButtonFgBrush", GetContrastTextColor(button));
        SetBrush(res, "HoverBgBrush", Blend(card, hover, 0.22));
        SetBrush(res, "ActiveBgBrush", active);
        SetBrush(res, "TextPrimaryBrush", text);
        SetBrush(res, "TextSecondaryBrush", textSec);
        SetBrush(res, "TextMutedBrush", Blend(textSec, bg, 0.32));
    }

    public static System.Windows.Media.Color ParseColor(string? hex, System.Windows.Media.Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return fallback;
        }
    }

    private static void SetBrush(ResourceDictionary res, string key, System.Windows.Media.Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[key] = brush;
    }

    private static bool IsLight(System.Windows.Media.Color c) =>
        (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 140;

    private static System.Windows.Media.Color GetContrastTextColor(System.Windows.Media.Color bg) =>
        IsLight(bg)
            ? System.Windows.Media.Color.FromRgb(15, 23, 42)
            : System.Windows.Media.Color.FromRgb(248, 250, 252);

    private static System.Windows.Media.Color Blend(System.Windows.Media.Color a, System.Windows.Media.Color b, double t)
    {
        byte lerp(byte x, byte y) => (byte)Math.Clamp(Math.Round(x + (y - x) * t), 0, 255);
        return System.Windows.Media.Color.FromRgb(lerp(a.R, b.R), lerp(a.G, b.G), lerp(a.B, b.B));
    }

    private static System.Windows.Media.Color AdjustLuminance(System.Windows.Media.Color c, double delta)
    {
        byte shift(byte v) => (byte)Math.Clamp(Math.Round(v + 255 * delta), 0, 255);
        return System.Windows.Media.Color.FromRgb(shift(c.R), shift(c.G), shift(c.B));
    }
}
