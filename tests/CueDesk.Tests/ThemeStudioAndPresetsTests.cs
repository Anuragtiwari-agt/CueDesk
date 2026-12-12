using System.IO;
using CueDesk.Core.Configuration;
using CueDesk.Core.Models;
using CueDesk.Core.Storage;
using Xunit;

namespace CueDesk.Tests;

public sealed class ThemeStudioAndPresetsTests : IDisposable
{
    private readonly string _tempDir;

    public ThemeStudioAndPresetsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CueDeskThemeTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void BuiltInThemes_ContainsAllTenRequiredThemesWithValidTokens()
    {
        var defaults = BuiltInAppThemes.CreateDefaults();
        string[] expectedNames =
        [
            "Midnight Dark", "Pure Black", "Graphite", "Ocean Blue", "Cyber Neon",
            "Arctic White", "Minimal Light", "Professional Gray", "Sunset", "Emerald"
        ];

        Assert.Equal(10, defaults.Count);
        foreach (var name in expectedNames)
        {
            var theme = Assert.Single(defaults, t => t.Name == name);
            Assert.True(theme.IsBuiltIn);
            Assert.True(ColorHexHelper.IsValidHex(theme.PrimaryColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.SecondaryColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.AccentColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.BackgroundColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.SurfaceColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.CardBackgroundColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.SidebarBackgroundColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.TextColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.SecondaryTextColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.BorderColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.ButtonColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.HoverColor));
            Assert.True(ColorHexHelper.IsValidHex(theme.ActiveStateColor));
        }
    }

    [Fact]
    public void CustomThemes_CreateDuplicateRenameExportImportAndReset_PreservesBuiltIns()
    {
        var storage = new JsonStorageService(_tempDir);
        var loaded = storage.LoadThemes();
        Assert.Equal(10, loaded.Count);

        var custom = loaded.First().CloneAsCustom("Studio Blue Custom");
        custom.PrimaryColor = "#10B981";
        loaded.Add(custom);
        storage.SaveCustomThemes(loaded);

        var reloaded = storage.LoadThemes();
        Assert.Equal(11, reloaded.Count);
        Assert.Contains(reloaded, t => t.Name == "Studio Blue Custom" && !t.IsBuiltIn && t.PrimaryColor == "#10B981");

        var exportPath = Path.Combine(_tempDir, "my-theme.json");
        storage.ExportTheme(exportPath, custom);
        var imported = storage.ImportTheme(exportPath);
        Assert.False(imported.IsBuiltIn);
        Assert.Equal("#10B981", imported.PrimaryColor);

        var afterReset = storage.ResetThemesToDefaults();
        Assert.Equal(10, afterReset.Count);
        Assert.All(afterReset, t => Assert.True(t.IsBuiltIn));
    }

    [Fact]
    public void TeleprompterPresets_IncludesAllEightBuiltInsAndSurvivesRestart()
    {
        var storage = new JsonStorageService(_tempDir);
        var presets = storage.LoadPresets();

        string[] expectedThemes =
        [
            "Classic Black", "Midnight Glass", "Professional Blue", "Minimal White",
            "Focus Mode", "Cyber Neon", "Soft Gray", "Presentation Mode"
        ];

        foreach (var name in expectedThemes)
            Assert.Contains(presets, p => p.Name == name && p.IsBuiltIn);

        var custom = presets.First(p => p.Name == "Focus Mode").CloneAsCustom("My Stand-up Preset");
        custom.Appearance.FontSize = 36;
        custom.Appearance.BackgroundOpacity = 0.65;
        custom.Appearance.TextOpacity = 1.0;
        presets.Add(custom);
        storage.SaveEditablePresets(presets);

        var reloaded = storage.LoadPresets();
        var match = Assert.Single(reloaded, p => p.Name == "My Stand-up Preset");
        Assert.Equal(36, match.Appearance.FontSize);
        Assert.Equal(0.65, match.Appearance.BackgroundOpacity);
        Assert.Equal(1.0, match.Appearance.TextOpacity);
    }

    [Fact]
    public void AppThemeChange_DoesNotAlterTeleprompterAppearance()
    {
        var storage = new JsonStorageService(_tempDir);
        var config = new ConfigurationService(storage);
        string originalTpBg = config.Current.Appearance.BackgroundColorHex;
        string originalTpText = config.Current.Appearance.TextColorHex;

        config.ApplyAndSave(s => s.ActiveAppThemeId = "theme-arctic-white");

        var reloaded = new ConfigurationService(storage);
        Assert.Equal("theme-arctic-white", reloaded.Current.ActiveAppThemeId);
        Assert.Equal(originalTpBg, reloaded.Current.Appearance.BackgroundColorHex);
        Assert.Equal(originalTpText, reloaded.Current.Appearance.TextColorHex);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
