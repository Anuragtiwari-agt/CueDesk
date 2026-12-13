using System.Text.Json.Serialization;

namespace CueDesk.Core.Models;

public enum TeleprompterTextWeight
{
    Thin,
    Light,
    Normal,
    Medium,
    SemiBold,
    Bold,
    ExtraBold
}

public enum TeleprompterAlignment
{
    Left,
    Center,
    Right,
    Justify
}

public enum TeleprompterBackgroundMode
{
    Solid,
    Gradient,
    Transparent,
    Image
}

public enum TeleprompterScrollMode
{
    Automatic,
    Manual
}

public enum TeleprompterScrollEasing
{
    Linear,
    EaseInOut,
    SmoothDamp
}

public enum TeleprompterPositionPreset
{
    Top,
    Bottom,
    Left,
    Right,
    Center,
    Custom
}

public enum TeleprompterSizePreset
{
    Compact,
    Standard,
    Wide,
    FullWidth,
    Custom
}

public enum ReadingFocusAreaMode
{
    FullViewport,
    Balanced,
    CompactFocus
}

public enum TeleprompterStudioVersion
{
    V1Original,
    V2MidnightBlue
}

/// <summary>
/// Complete persisted configuration for CueDesk.
/// </summary>
public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 2;
    public TeleprompterStudioVersion StudioVersion { get; set; } = TeleprompterStudioVersion.V2MidnightBlue;
    public string? LastSelectedScriptId { get; set; }
    public string ActiveAppThemeId { get; set; } = "theme-v2-midnight-blue";
    public string? ActiveTeleprompterPresetId { get; set; } = "tp-midnight-glass";
    public bool IsStudioAdvancedMode { get; set; } = false;
    public DateTimeOffset LastUpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public AppearanceSettings Appearance { get; set; } = new();
    public ScrollSettings Scrolling { get; set; } = new();
    public WindowLayoutSettings WindowLayout { get; set; } = new();
    public PrivacySettings Privacy { get; set; } = new();
    public GeneralSettings General { get; set; } = new();
    public ShortcutSettings Shortcuts { get; set; } = new();

    public void ValidateAndClamp()
    {
        if (string.IsNullOrWhiteSpace(ActiveAppThemeId))
            ActiveAppThemeId = "theme-midnight-dark";

        Appearance ??= new AppearanceSettings();
        Scrolling ??= new ScrollSettings();
        WindowLayout ??= new WindowLayoutSettings();
        Privacy ??= new PrivacySettings();
        General ??= new GeneralSettings();
        Shortcuts ??= new ShortcutSettings();

        Appearance.ValidateAndClamp();
        Scrolling.ValidateAndClamp();
        WindowLayout.ValidateAndClamp();
        General.ValidateAndClamp();
        Shortcuts.ValidateAndDefaults();
    }

    public AppSettings DeepClone()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(this);
        return System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }
}

public sealed class AppearanceSettings
{
    // A. Typography
    public string FontFamily { get; set; } = "Segoe UI";
    public double FontSize { get; set; } = 28;
    public TeleprompterTextWeight FontWeight { get; set; } = TeleprompterTextWeight.Normal;
    public bool IsBold { get; set; } = false;
    public bool IsItalic { get; set; } = false;
    public double LetterSpacing { get; set; } = 0.0;
    public double LineSpacing { get; set; } = 1.45;
    public double ParagraphSpacing { get; set; } = 18;
    public TeleprompterAlignment TextAlignment { get; set; } = TeleprompterAlignment.Left;
    public string TextColorHex { get; set; } = "#F8FAFC";
    public string HighlightColorHex { get; set; } = "#38BDF8";
    public string CurrentParagraphColorHex { get; set; } = "#FFFFFF";
    public string SecondaryTextColorHex { get; set; } = "#94A3B8";
    public string SentenceFocusColorHex { get; set; } = "#2563EB";

    // B. Background
    public TeleprompterBackgroundMode BackgroundMode { get; set; } = TeleprompterBackgroundMode.Solid;
    public string BackgroundColorHex { get; set; } = "#11141B";
    public string BackgroundGradientEndHex { get; set; } = "#1A2233";
    public double BackgroundGradientAngle { get; set; } = 145;
    public string? BackgroundImagePath { get; set; }
    public bool EnableBackgroundBlur { get; set; } = false;
    public double BackgroundOpacity { get; set; } = 0.92;
    public double TextOpacity { get; set; } = 1.0;

    /// <summary>
    /// Backward-compatible alias for BackgroundOpacity.
    /// </summary>
    [JsonIgnore]
    public double Opacity
    {
        get => BackgroundOpacity;
        set => BackgroundOpacity = value;
    }

    public bool ShowBorder { get; set; } = true;
    public string BorderColorHex { get; set; } = "#2A3344";
    public double BorderThickness { get; set; } = 1.0;
    public double CornerRadius { get; set; } = 16;

    // D. Reading Layout & F. Reading Assistance
    public double MaxTextWidth { get; set; } = 740;
    public double PaddingHorizontal { get; set; } = 28;
    public double PaddingVertical { get; set; } = 24;
    public bool ShowReadingGuide { get; set; } = true;
    public double ReadingGuidePosition { get; set; } = 0.30;
    public bool HighlightCurrentLine { get; set; } = false;
    public bool HighlightCurrentSegment { get; set; } = true;
    public bool HighlightCurrentSentence { get; set; } = true;
    public bool DimSurroundingText { get; set; } = false;
    public bool SectionSeparators { get; set; } = true;
    public bool SectionHeadingEmphasis { get; set; } = true;
    public bool ShowProgressIndicator { get; set; } = true;
    public bool ShowRemainingTime { get; set; } = true;
    public bool ShowCurrentSectionName { get; set; } = true;
    public bool ShowSectionCounter { get; set; } = true;
    public ReadingFocusAreaMode ReadingFocusArea { get; set; } = ReadingFocusAreaMode.FullViewport;

    public void ValidateAndClamp()
    {
        if (string.IsNullOrWhiteSpace(FontFamily)) FontFamily = "Segoe UI";
        FontSize = Math.Clamp(double.IsNaN(FontSize) ? 28 : FontSize, 12, 84);
        LetterSpacing = Math.Clamp(double.IsNaN(LetterSpacing) ? 0 : LetterSpacing, -1.0, 10.0);
        LineSpacing = Math.Clamp(double.IsNaN(LineSpacing) ? 1.45 : LineSpacing, 1.0, 2.6);
        ParagraphSpacing = Math.Clamp(double.IsNaN(ParagraphSpacing) ? 18 : ParagraphSpacing, 0, 64);
        MaxTextWidth = Math.Clamp(double.IsNaN(MaxTextWidth) ? 740 : MaxTextWidth, 280, 1600);
        PaddingHorizontal = Math.Clamp(double.IsNaN(PaddingHorizontal) ? 28 : PaddingHorizontal, 4, 140);
        PaddingVertical = Math.Clamp(double.IsNaN(PaddingVertical) ? 24 : PaddingVertical, 4, 160);
        ReadingGuidePosition = Math.Clamp(double.IsNaN(ReadingGuidePosition) ? 0.30 : ReadingGuidePosition, 0.15, 0.65);

        BackgroundOpacity = Math.Clamp(double.IsNaN(BackgroundOpacity) ? 0.92 : BackgroundOpacity, 0.05, 1.0);
        TextOpacity = Math.Clamp(double.IsNaN(TextOpacity) ? 1.0 : TextOpacity, 0.35, 1.0);
        BackgroundGradientAngle = Math.Clamp(double.IsNaN(BackgroundGradientAngle) ? 145 : BackgroundGradientAngle, 0, 360);
        BorderThickness = Math.Clamp(double.IsNaN(BorderThickness) ? 1.0 : BorderThickness, 0, 8);
        CornerRadius = Math.Clamp(double.IsNaN(CornerRadius) ? 16 : CornerRadius, 0, 36);

        TextColorHex = ColorHexHelper.NormalizeHex(TextColorHex, "#F8FAFC");
        HighlightColorHex = ColorHexHelper.NormalizeHex(HighlightColorHex, "#38BDF8");
        CurrentParagraphColorHex = ColorHexHelper.NormalizeHex(CurrentParagraphColorHex, "#FFFFFF");
        SecondaryTextColorHex = ColorHexHelper.NormalizeHex(SecondaryTextColorHex, "#94A3B8");
        SentenceFocusColorHex = ColorHexHelper.NormalizeHex(SentenceFocusColorHex, "#2563EB");
        BackgroundColorHex = ColorHexHelper.NormalizeHex(BackgroundColorHex, "#11141B");
        BackgroundGradientEndHex = ColorHexHelper.NormalizeHex(BackgroundGradientEndHex, "#1A2233");
        BorderColorHex = ColorHexHelper.NormalizeHex(BorderColorHex, "#2A3344");
    }

    public AppearanceSettings DeepClone() => (AppearanceSettings)MemberwiseClone();
}

public sealed class ScrollSettings
{
    public TeleprompterScrollMode ScrollMode { get; set; } = TeleprompterScrollMode.Automatic;
    public double ScrollSpeed { get; set; } = 42; // Base pixels per second
    public int ReadingSpeedWpm { get; set; } = 135;
    public int LineDelayMs { get; set; } = 0; // 0-1500 ms
    public int ParagraphPauseMs { get; set; } = 650; // 0-5000 ms
    public int SectionPauseMs { get; set; } = 1000; // 0-6000 ms
    public bool PauseAtSectionBoundaries { get; set; } = false;
    public bool SmoothScrolling { get; set; } = true;
    public int CountdownSeconds { get; set; } = 3; // Start delay (0-10s)
    public bool ReverseScrolling { get; set; } = false;
    public double ScrollAcceleration { get; set; } = 0.0; // 0 = constant speed, >0 = gentle ramp up
    public TeleprompterScrollEasing ScrollEasing { get; set; } = TeleprompterScrollEasing.SmoothDamp;

    public void ValidateAndClamp()
    {
        ScrollSpeed = Math.Clamp(double.IsNaN(ScrollSpeed) ? 42 : ScrollSpeed, 8, 260);
        ReadingSpeedWpm = Math.Clamp(ReadingSpeedWpm, 60, 320);
        LineDelayMs = Math.Clamp(LineDelayMs, 0, 1500);
        ParagraphPauseMs = Math.Clamp(ParagraphPauseMs, 0, 5000);
        SectionPauseMs = Math.Clamp(SectionPauseMs, 0, 6000);
        CountdownSeconds = Math.Clamp(CountdownSeconds, 0, 10);
        ScrollAcceleration = Math.Clamp(double.IsNaN(ScrollAcceleration) ? 0 : ScrollAcceleration, 0, 2.0);
    }

    public ScrollSettings DeepClone() => (ScrollSettings)MemberwiseClone();
}

public sealed class WindowLayoutSettings
{
    public TeleprompterPositionPreset PositionPreset { get; set; } = TeleprompterPositionPreset.Top;
    public TeleprompterSizePreset SizePreset { get; set; } = TeleprompterSizePreset.Standard;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double WindowWidth { get; set; } = 780;
    public double WindowHeight { get; set; } = 360;
    public string? MonitorDeviceName { get; set; }
    public bool AlwaysOnTop { get; set; } = true;
    public bool BorderlessMode { get; set; } = false;
    public bool RoundedCornersEnabled { get; set; } = true;
    public bool WindowShadowEnabled { get; set; } = true;
    public double WindowOpacity { get; set; } = 1.0;
    public bool CompactMode { get; set; } = false;
    public bool MinimalMode { get; set; } = false;
    public bool FullscreenMode { get; set; } = false;
    public bool ResizableMode { get; set; } = true;
    public bool ClickThroughEnabled { get; set; } = false;

    public void ValidateAndClamp()
    {
        if (WindowLeft is double wl && (double.IsNaN(wl) || double.IsInfinity(wl))) WindowLeft = null;
        if (WindowTop is double wt && (double.IsNaN(wt) || double.IsInfinity(wt))) WindowTop = null;
        WindowWidth = Math.Clamp(double.IsNaN(WindowWidth) ? 780 : WindowWidth, 320, 3840);
        WindowHeight = Math.Clamp(double.IsNaN(WindowHeight) ? 360 : WindowHeight, 160, 2160);
        WindowOpacity = Math.Clamp(double.IsNaN(WindowOpacity) ? 1.0 : WindowOpacity, 0.25, 1.0);
    }

    public WindowLayoutSettings DeepClone() => (WindowLayoutSettings)MemberwiseClone();
}

public sealed class PrivacySettings
{
    public bool PrivateScreenModeEnabled { get; set; } = true;
    public bool AutoEnableOnTeleprompterOpen { get; set; } = true;
    public bool ExcludeMainWindowFromCapture { get; set; } = false;
    public bool ShowPrivacyIndicator { get; set; } = true;
    public bool WarnBeforeSharingUnsupported { get; set; } = true;
}

public sealed class GeneralSettings
{
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool LaunchWithWindows { get; set; } = false;
    public bool StartMinimizedToTray { get; set; } = false;
    public bool AutoSaveEnabled { get; set; } = true;
    public int AutoSaveIntervalSeconds { get; set; } = 2;
    public bool ShowSplashScreen { get; set; } = true;

    public void ValidateAndClamp()
    {
        AutoSaveIntervalSeconds = Math.Clamp(AutoSaveIntervalSeconds, 1, 60);
    }
}

public sealed class ShortcutSettings
{
    public string StartScrolling { get; set; } = "F5";
    public string PauseResume { get; set; } = "F6";
    public string Restart { get; set; } = "F7";
    public string TogglePrivateMode { get; set; } = "F8";
    public string ScrollUp { get; set; } = "Up";
    public string ScrollDown { get; set; } = "Down";
    public string IncreaseFontSize { get; set; } = "Ctrl+OemPlus";
    public string DecreaseFontSize { get; set; } = "Ctrl+OemMinus";
    public string ExitFullscreen { get; set; } = "Escape";

    public void ValidateAndDefaults()
    {
        if (string.IsNullOrWhiteSpace(StartScrolling)) StartScrolling = "F5";
        if (string.IsNullOrWhiteSpace(PauseResume)) PauseResume = "F6";
        if (string.IsNullOrWhiteSpace(Restart)) Restart = "F7";
        if (string.IsNullOrWhiteSpace(TogglePrivateMode)) TogglePrivateMode = "F8";
        if (string.IsNullOrWhiteSpace(ScrollUp)) ScrollUp = "Up";
        if (string.IsNullOrWhiteSpace(ScrollDown)) ScrollDown = "Down";
        if (string.IsNullOrWhiteSpace(IncreaseFontSize)) IncreaseFontSize = "Ctrl+OemPlus";
        if (string.IsNullOrWhiteSpace(DecreaseFontSize)) DecreaseFontSize = "Ctrl+OemMinus";
        if (string.IsNullOrWhiteSpace(ExitFullscreen)) ExitFullscreen = "Escape";
    }
}
