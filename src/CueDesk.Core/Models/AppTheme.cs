namespace CueDesk.Core.Models;

/// <summary>
/// Complete color token set for the CueDesk desktop application theme.
/// </summary>
public sealed class AppTheme
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Custom Theme";
    public bool IsBuiltIn { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public string PrimaryColor { get; set; } = "#2563EB";
    public string SecondaryColor { get; set; } = "#1E293B";
    public string AccentColor { get; set; } = "#38BDF8";
    public string BackgroundColor { get; set; } = "#0D0F14";
    public string SurfaceColor { get; set; } = "#161A23";
    public string CardBackgroundColor { get; set; } = "#1B202B";
    public string SidebarBackgroundColor { get; set; } = "#12151C";
    public string TextColor { get; set; } = "#F8FAFC";
    public string SecondaryTextColor { get; set; } = "#94A3B8";
    public string BorderColor { get; set; } = "#293142";
    public string ButtonColor { get; set; } = "#2563EB";
    public string HoverColor { get; set; } = "#3B82F6";
    public string ActiveStateColor { get; set; } = "#1E2738";

    public void ValidateAndNormalize()
    {
        if (string.IsNullOrWhiteSpace(Name)) Name = "Custom Theme";
        PrimaryColor = ColorHexHelper.NormalizeHex(PrimaryColor, "#2563EB");
        SecondaryColor = ColorHexHelper.NormalizeHex(SecondaryColor, "#1E293B");
        AccentColor = ColorHexHelper.NormalizeHex(AccentColor, "#38BDF8");
        BackgroundColor = ColorHexHelper.NormalizeHex(BackgroundColor, "#0D0F14");
        SurfaceColor = ColorHexHelper.NormalizeHex(SurfaceColor, "#161A23");
        CardBackgroundColor = ColorHexHelper.NormalizeHex(CardBackgroundColor, "#1B202B");
        SidebarBackgroundColor = ColorHexHelper.NormalizeHex(SidebarBackgroundColor, "#12151C");
        TextColor = ColorHexHelper.NormalizeHex(TextColor, "#F8FAFC");
        SecondaryTextColor = ColorHexHelper.NormalizeHex(SecondaryTextColor, "#94A3B8");
        BorderColor = ColorHexHelper.NormalizeHex(BorderColor, "#293142");
        ButtonColor = ColorHexHelper.NormalizeHex(ButtonColor, "#2563EB");
        HoverColor = ColorHexHelper.NormalizeHex(HoverColor, "#3B82F6");
        ActiveStateColor = ColorHexHelper.NormalizeHex(ActiveStateColor, "#1E2738");
    }

    public AppTheme CloneAsCustom(string? newName = null) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Name = newName ?? $"{Name} (Custom)",
        IsBuiltIn = false,
        Description = Description,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
        PrimaryColor = PrimaryColor,
        SecondaryColor = SecondaryColor,
        AccentColor = AccentColor,
        BackgroundColor = BackgroundColor,
        SurfaceColor = SurfaceColor,
        CardBackgroundColor = CardBackgroundColor,
        SidebarBackgroundColor = SidebarBackgroundColor,
        TextColor = TextColor,
        SecondaryTextColor = SecondaryTextColor,
        BorderColor = BorderColor,
        ButtonColor = ButtonColor,
        HoverColor = HoverColor,
        ActiveStateColor = ActiveStateColor
    };
}

public static class ColorHexHelper
{
    public static string NormalizeHex(string? hex, string fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        hex = hex.Trim();
        if (!hex.StartsWith('#')) hex = "#" + hex;
        if (hex.Length is 7 or 9 && hex.Skip(1).All(Uri.IsHexDigit))
            return hex.ToUpperInvariant();
        return fallback;
    }

    public static bool IsValidHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return false;
        hex = hex.Trim();
        if (hex.StartsWith('#')) hex = hex[1..];
        return (hex.Length == 6 || hex.Length == 8) && hex.All(Uri.IsHexDigit);
    }
}

public static class BuiltInAppThemes
{
    public static IReadOnlyList<AppTheme> CreateDefaults() =>
    [
        new AppTheme
        {
            Id = "theme-midnight-dark",
            Name = "Midnight Dark",
            IsBuiltIn = true,
            Description = "Signature CueDesk dark charcoal with electric blue accents.",
            PrimaryColor = "#2563EB",
            SecondaryColor = "#222836",
            AccentColor = "#38BDF8",
            BackgroundColor = "#0D0F14",
            SurfaceColor = "#161A23",
            CardBackgroundColor = "#1B202B",
            SidebarBackgroundColor = "#12151C",
            TextColor = "#F8FAFC",
            SecondaryTextColor = "#94A3B8",
            BorderColor = "#293142",
            ButtonColor = "#2563EB",
            HoverColor = "#3B82F6",
            ActiveStateColor = "#1E2738"
        },
        new AppTheme
        {
            Id = "theme-pure-black",
            Name = "Pure Black",
            IsBuiltIn = true,
            Description = "True OLED black canvas with high-contrast slate panels.",
            PrimaryColor = "#2563EB",
            SecondaryColor = "#14161C",
            AccentColor = "#60A5FA",
            BackgroundColor = "#000000",
            SurfaceColor = "#0A0C10",
            CardBackgroundColor = "#111318",
            SidebarBackgroundColor = "#050608",
            TextColor = "#FFFFFF",
            SecondaryTextColor = "#9CA3AF",
            BorderColor = "#222630",
            ButtonColor = "#2563EB",
            HoverColor = "#3B82F6",
            ActiveStateColor = "#172033"
        },
        new AppTheme
        {
            Id = "theme-graphite",
            Name = "Graphite",
            IsBuiltIn = true,
            Description = "Balanced warm graphite dark workspace for long sessions.",
            PrimaryColor = "#3B82F6",
            SecondaryColor = "#2C303A",
            AccentColor = "#60A5FA",
            BackgroundColor = "#181A20",
            SurfaceColor = "#20232B",
            CardBackgroundColor = "#252932",
            SidebarBackgroundColor = "#1D2027",
            TextColor = "#F3F4F6",
            SecondaryTextColor = "#A1A1AA",
            BorderColor = "#363B48",
            ButtonColor = "#3B82F6",
            HoverColor = "#60A5FA",
            ActiveStateColor = "#2B3548"
        },
        new AppTheme
        {
            Id = "theme-ocean-blue",
            Name = "Ocean Blue",
            IsBuiltIn = true,
            Description = "Deep maritime navy surfaces with crisp cyan highlights.",
            PrimaryColor = "#0284C7",
            SecondaryColor = "#162642",
            AccentColor = "#38BDF8",
            BackgroundColor = "#071120",
            SurfaceColor = "#0C192E",
            CardBackgroundColor = "#11223D",
            SidebarBackgroundColor = "#091426",
            TextColor = "#F0F9FF",
            SecondaryTextColor = "#93C5FD",
            BorderColor = "#1E3A5F",
            ButtonColor = "#0284C7",
            HoverColor = "#0EA5E9",
            ActiveStateColor = "#163256"
        },
        new AppTheme
        {
            Id = "theme-cyber-neon",
            Name = "Cyber Neon",
            IsBuiltIn = true,
            Description = "Obsidian backdrop energized by neon cyan and electric violet.",
            PrimaryColor = "#7C3AED",
            SecondaryColor = "#1C1836",
            AccentColor = "#22D3EE",
            BackgroundColor = "#090814",
            SurfaceColor = "#110F24",
            CardBackgroundColor = "#16132E",
            SidebarBackgroundColor = "#0D0B1C",
            TextColor = "#F5F3FF",
            SecondaryTextColor = "#A5B4FC",
            BorderColor = "#2E2759",
            ButtonColor = "#7C3AED",
            HoverColor = "#8B5CF6",
            ActiveStateColor = "#241D4A"
        },
        new AppTheme
        {
            Id = "theme-arctic-white",
            Name = "Arctic White",
            IsBuiltIn = true,
            Description = "Crisp daylight white theme with sharp charcoal typography.",
            PrimaryColor = "#2563EB",
            SecondaryColor = "#E2E8F0",
            AccentColor = "#0284C7",
            BackgroundColor = "#F8FAFC",
            SurfaceColor = "#F1F5F9",
            CardBackgroundColor = "#FFFFFF",
            SidebarBackgroundColor = "#EEF2F7",
            TextColor = "#0F172A",
            SecondaryTextColor = "#475569",
            BorderColor = "#CBD5E1",
            ButtonColor = "#2563EB",
            HoverColor = "#1D4ED8",
            ActiveStateColor = "#DBEAFE"
        },
        new AppTheme
        {
            Id = "theme-minimal-light",
            Name = "Minimal Light",
            IsBuiltIn = true,
            Description = "Soft neutral paper surfaces with refined minimalist contrast.",
            PrimaryColor = "#18181B",
            SecondaryColor = "#E4E4E7",
            AccentColor = "#2563EB",
            BackgroundColor = "#FAFAFA",
            SurfaceColor = "#F4F4F5",
            CardBackgroundColor = "#FFFFFF",
            SidebarBackgroundColor = "#F0F0F2",
            TextColor = "#18181B",
            SecondaryTextColor = "#52525B",
            BorderColor = "#D4D4D8",
            ButtonColor = "#2563EB",
            HoverColor = "#1D4ED8",
            ActiveStateColor = "#E4E4E7"
        },
        new AppTheme
        {
            Id = "theme-professional-gray",
            Name = "Professional Gray",
            IsBuiltIn = true,
            Description = "Studio-grade neutral gray environment for color-accurate work.",
            PrimaryColor = "#0EA5E9",
            SecondaryColor = "#3B404C",
            AccentColor = "#38BDF8",
            BackgroundColor = "#252830",
            SurfaceColor = "#2C303A",
            CardBackgroundColor = "#323743",
            SidebarBackgroundColor = "#20232A",
            TextColor = "#F8FAFC",
            SecondaryTextColor = "#CBD5E1",
            BorderColor = "#434957",
            ButtonColor = "#0EA5E9",
            HoverColor = "#38BDF8",
            ActiveStateColor = "#3A4559"
        },
        new AppTheme
        {
            Id = "theme-sunset",
            Name = "Sunset",
            IsBuiltIn = true,
            Description = "Deep twilight plum with warm amber and coral highlights.",
            PrimaryColor = "#EA580C",
            SecondaryColor = "#2D1F2B",
            AccentColor = "#FBBF24",
            BackgroundColor = "#150F16",
            SurfaceColor = "#1E1621",
            CardBackgroundColor = "#261B29",
            SidebarBackgroundColor = "#19111B",
            TextColor = "#FFF7ED",
            SecondaryTextColor = "#D6B4C2",
            BorderColor = "#3D2B3D",
            ButtonColor = "#EA580C",
            HoverColor = "#F97316",
            ActiveStateColor = "#3B2228"
        },
        new AppTheme
        {
            Id = "theme-emerald",
            Name = "Emerald",
            IsBuiltIn = true,
            Description = "Calm deep forest charcoal paired with crisp emerald accents.",
            PrimaryColor = "#059669",
            SecondaryColor = "#172B24",
            AccentColor = "#34D399",
            BackgroundColor = "#091411",
            SurfaceColor = "#101E19",
            CardBackgroundColor = "#152620",
            SidebarBackgroundColor = "#0C1814",
            TextColor = "#ECFDF5",
            SecondaryTextColor = "#94B8AB",
            BorderColor = "#233F35",
            ButtonColor = "#059669",
            HoverColor = "#10B981",
            ActiveStateColor = "#16382C"
        }
    ];

    public static AppTheme CreateMidnightBlueV2() => new()
    {
        Id = "theme-v2-midnight-blue",
        Name = "Midnight Blue V2",
        IsBuiltIn = true,
        Description = "CueDesk V2 signature midnight navy, deep charcoal, and #3987FF electric blue.",
        PrimaryColor = "#3987FF",
        SecondaryColor = "#1E2634",
        AccentColor = "#3987FF",
        BackgroundColor = "#101827",
        SurfaceColor = "#151D2B",
        CardBackgroundColor = "#171C25",
        SidebarBackgroundColor = "#0D1422",
        TextColor = "#FFFFFF",
        SecondaryTextColor = "#A6B0BF",
        BorderColor = "#243045",
        ButtonColor = "#3987FF",
        HoverColor = "#5599FF",
        ActiveStateColor = "#1D2B44"
    };
}
