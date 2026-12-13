namespace CueDesk.Core.Models;

/// <summary>
/// Named, self-contained teleprompter appearance + layout + scrolling + assistance preset.
/// Independent from the main application theme.
/// </summary>
public sealed class TeleprompterPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Custom Preset";
    public string Category { get; set; } = "User Preset"; // "Built-in Theme" | "Meeting Workflow" | "User Preset"
    public string Description { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public AppearanceSettings Appearance { get; set; } = new();
    public ScrollSettings Scrolling { get; set; } = new();
    public WindowLayoutSettings WindowLayout { get; set; } = new();

    public void ValidateAndClamp()
    {
        if (string.IsNullOrWhiteSpace(Name)) Name = "Custom Preset";
        Appearance ??= new AppearanceSettings();
        Scrolling ??= new ScrollSettings();
        WindowLayout ??= new WindowLayoutSettings();
        Appearance.ValidateAndClamp();
        Scrolling.ValidateAndClamp();
        WindowLayout.ValidateAndClamp();
    }

    public TeleprompterPreset CloneAsCustom(string? newName = null, string category = "User Preset")
    {
        var json = System.Text.Json.JsonSerializer.Serialize(this);
        var copy = System.Text.Json.JsonSerializer.Deserialize<TeleprompterPreset>(json) ?? new TeleprompterPreset();
        copy.Id = Guid.NewGuid().ToString("N");
        copy.Name = newName ?? $"{Name} (Custom)";
        copy.Category = category;
        copy.IsBuiltIn = false;
        copy.CreatedAt = DateTimeOffset.UtcNow;
        copy.UpdatedAt = DateTimeOffset.UtcNow;
        copy.ValidateAndClamp();
        return copy;
    }
}

public static class BuiltInTeleprompterPresets
{
    public static IReadOnlyList<TeleprompterPreset> CreateDefaults() =>
    [
        // 8 Built-in Teleprompter Theme Presets
        new TeleprompterPreset
        {
            Id = "tp-classic-black",
            Name = "Classic Black",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Crisp white text on pure black for maximum studio legibility.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI",
                FontSize = 30,
                TextColorHex = "#FFFFFF",
                HighlightColorHex = "#38BDF8",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#94A3B8",
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#000000",
                BackgroundOpacity = 0.96,
                TextOpacity = 1.0,
                BorderColorHex = "#262626",
                BorderThickness = 1,
                CornerRadius = 14
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-midnight-glass",
            Name = "Midnight Glass",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Translucent dark glass overlay with subtle blur and crisp blue focus.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI Variable Text",
                FontSize = 28,
                TextColorHex = "#F8FAFC",
                HighlightColorHex = "#38BDF8",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#94A3B8",
                BackgroundMode = TeleprompterBackgroundMode.Transparent,
                BackgroundColorHex = "#0E131D",
                BackgroundOpacity = 0.72,
                TextOpacity = 1.0,
                EnableBackgroundBlur = true,
                BorderColorHex = "#334155",
                BorderThickness = 1,
                CornerRadius = 18
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-professional-blue",
            Name = "Professional Blue",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Deep navy surface with electric blue accents and calm cadence.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI",
                FontSize = 28,
                TextColorHex = "#F0F9FF",
                HighlightColorHex = "#60A5FA",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#93C5FD",
                SentenceFocusColorHex = "#2563EB",
                BackgroundMode = TeleprompterBackgroundMode.Gradient,
                BackgroundColorHex = "#0A192F",
                BackgroundGradientEndHex = "#112240",
                BackgroundGradientAngle = 145,
                BackgroundOpacity = 0.94,
                TextOpacity = 1.0,
                BorderColorHex = "#1E3A5F",
                BorderThickness = 1.5,
                CornerRadius = 16
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-minimal-white",
            Name = "Minimal White",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Clean bright white card with dark ink typography for daylight rooms.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI",
                FontSize = 28,
                TextColorHex = "#0F172A",
                HighlightColorHex = "#2563EB",
                CurrentParagraphColorHex = "#020617",
                SecondaryTextColorHex = "#64748B",
                SentenceFocusColorHex = "#2563EB",
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#FFFFFF",
                BackgroundOpacity = 0.96,
                TextOpacity = 1.0,
                BorderColorHex = "#CBD5E1",
                BorderThickness = 1,
                CornerRadius = 16
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-focus-mode",
            Name = "Focus Mode",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Highlights the active sentence and dims surrounding text to prevent losing your place.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI",
                FontSize = 30,
                TextColorHex = "#E2E8F0",
                HighlightColorHex = "#38BDF8",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#64748B",
                SentenceFocusColorHex = "#2563EB",
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#11141B",
                BackgroundOpacity = 0.95,
                TextOpacity = 1.0,
                HighlightCurrentSentence = true,
                HighlightCurrentSegment = true,
                HighlightCurrentLine = true,
                DimSurroundingText = true,
                ShowReadingGuide = true
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-cyber-neon",
            Name = "Cyber Neon",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "High-contrast obsidian with glowing cyan and neon magenta cues.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Consolas",
                FontSize = 26,
                TextColorHex = "#E0F2FE",
                HighlightColorHex = "#22D3EE",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#818CF8",
                SentenceFocusColorHex = "#EC4899",
                BackgroundMode = TeleprompterBackgroundMode.Gradient,
                BackgroundColorHex = "#090814",
                BackgroundGradientEndHex = "#15112B",
                BackgroundGradientAngle = 160,
                BackgroundOpacity = 0.94,
                TextOpacity = 1.0,
                BorderColorHex = "#4C1D95",
                BorderThickness = 1.5,
                CornerRadius = 14
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-soft-gray",
            Name = "Soft Gray",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Low-glare warm slate appearance designed for extended reading comfort.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Calibri",
                FontSize = 29,
                TextColorHex = "#E5E7EB",
                HighlightColorHex = "#93C5FD",
                CurrentParagraphColorHex = "#F9FAFB",
                SecondaryTextColorHex = "#9CA3AF",
                SentenceFocusColorHex = "#60A5FA",
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#23262E",
                BackgroundOpacity = 0.95,
                TextOpacity = 1.0,
                BorderColorHex = "#374151",
                BorderThickness = 1,
                CornerRadius = 16
            }
        },
        new TeleprompterPreset
        {
            Id = "tp-presentation-mode",
            Name = "Presentation Mode",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Large typography, generous spacing, and wide studio frame for keynotes.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI",
                FontSize = 38,
                FontWeight = TeleprompterTextWeight.SemiBold,
                LineSpacing = 1.55,
                ParagraphSpacing = 24,
                MaxTextWidth = 980,
                PaddingHorizontal = 40,
                PaddingVertical = 34,
                TextColorHex = "#FFFFFF",
                HighlightColorHex = "#38BDF8",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#94A3B8",
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#0D1017",
                BackgroundOpacity = 0.95,
                TextOpacity = 1.0,
                ShowProgressIndicator = true,
                ShowRemainingTime = true,
                ShowCurrentSectionName = true
            },
            WindowLayout = new WindowLayoutSettings
            {
                SizePreset = TeleprompterSizePreset.Wide,
                WindowWidth = 1080,
                WindowHeight = 360,
                PositionPreset = TeleprompterPositionPreset.Top
            }
        },

        new TeleprompterPreset
        {
            Id = "tp-minimal-glass",
            Name = "Minimal Glass",
            Category = "Built-in Theme",
            IsBuiltIn = true,
            Description = "Ultra-clean translucent glass frame with crisp white typography and subtle border.",
            Appearance = new AppearanceSettings
            {
                FontFamily = "Segoe UI Variable Text",
                FontSize = 27,
                TextColorHex = "#FFFFFF",
                HighlightColorHex = "#3987FF",
                CurrentParagraphColorHex = "#FFFFFF",
                SecondaryTextColorHex = "#A6B0BF",
                SentenceFocusColorHex = "#3987FF",
                BackgroundMode = TeleprompterBackgroundMode.Transparent,
                BackgroundColorHex = "#101827",
                BackgroundOpacity = 0.62,
                TextOpacity = 1.0,
                EnableBackgroundBlur = true,
                BorderColorHex = "#2A3952",
                BorderThickness = 1,
                CornerRadius = 18
            }
        },

        // Meeting Workflow Presets (editable/customizable copies or starter workflows)
        new TeleprompterPreset
        {
            Id = "wf-daily-standup",
            Name = "Daily Stand-up",
            Category = "Meeting Workflow",
            IsBuiltIn = false,
            Description = "Compact top-center overlay tuned for crisp 1–2 minute stand-up updates.",
            Appearance = new AppearanceSettings
            {
                FontSize = 26,
                MaxTextWidth = 660,
                BackgroundMode = TeleprompterBackgroundMode.Transparent,
                BackgroundColorHex = "#10141C",
                BackgroundOpacity = 0.84,
                HighlightCurrentSentence = true,
                ShowCurrentSectionName = true,
                ShowRemainingTime = true
            },
            Scrolling = new ScrollSettings { ScrollSpeed = 38, ReadingSpeedWpm = 140, ParagraphPauseMs = 500, CountdownSeconds = 2 },
            WindowLayout = new WindowLayoutSettings { SizePreset = TeleprompterSizePreset.Compact, WindowWidth = 640, WindowHeight = 280, PositionPreset = TeleprompterPositionPreset.Top }
        },
        new TeleprompterPreset
        {
            Id = "wf-client-meeting",
            Name = "Client Meeting",
            Category = "Meeting Workflow",
            IsBuiltIn = false,
            Description = "Natural conversational pacing with section boundary pauses and focus cues.",
            Appearance = new AppearanceSettings
            {
                FontSize = 28,
                BackgroundMode = TeleprompterBackgroundMode.Solid,
                BackgroundColorHex = "#0F172A",
                BackgroundOpacity = 0.92,
                HighlightCurrentSentence = true,
                DimSurroundingText = true,
                ShowProgressIndicator = true,
                ShowRemainingTime = true
            },
            Scrolling = new ScrollSettings { ScrollSpeed = 34, ReadingSpeedWpm = 125, ParagraphPauseMs = 750, SectionPauseMs = 1200, PauseAtSectionBoundaries = true },
            WindowLayout = new WindowLayoutSettings { SizePreset = TeleprompterSizePreset.Standard, WindowWidth = 780, WindowHeight = 340, PositionPreset = TeleprompterPositionPreset.Top }
        },
        new TeleprompterPreset
        {
            Id = "wf-interview-mode",
            Name = "Interview Mode",
            Category = "Meeting Workflow",
            IsBuiltIn = false,
            Description = "Subtle translucent sidebar card with manual/slow scroll and gentle emphasis.",
            Appearance = new AppearanceSettings
            {
                FontSize = 24,
                BackgroundMode = TeleprompterBackgroundMode.Transparent,
                BackgroundColorHex = "#11141B",
                BackgroundOpacity = 0.78,
                TextOpacity = 0.98,
                HighlightCurrentSegment = true
            },
            Scrolling = new ScrollSettings { ScrollMode = TeleprompterScrollMode.Manual, ScrollSpeed = 30, CountdownSeconds = 0 },
            WindowLayout = new WindowLayoutSettings { SizePreset = TeleprompterSizePreset.Compact, WindowWidth = 520, WindowHeight = 360, PositionPreset = TeleprompterPositionPreset.Right }
        }
    ];
}
