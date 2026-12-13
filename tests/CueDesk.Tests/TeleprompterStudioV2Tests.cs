using System.IO;
using CueDesk.Core.Configuration;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;
using CueDesk.Core.Storage;
using Xunit;

namespace CueDesk.Tests;

public sealed class TeleprompterStudioV2Tests : IDisposable
{
    private readonly string _tempDir;

    public TeleprompterStudioV2Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CueDeskV2Tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void MidnightBlueV2Theme_HasExactDesignReferencePalette()
    {
        var v2 = BuiltInAppThemes.CreateMidnightBlueV2();
        Assert.True(v2.IsBuiltIn);
        Assert.Equal("#3987FF", v2.PrimaryColor);
        Assert.Equal("#101827", v2.BackgroundColor);
        Assert.Equal("#171C25", v2.CardBackgroundColor);
        Assert.Equal("#FFFFFF", v2.TextColor);
        Assert.Equal("#A6B0BF", v2.SecondaryTextColor);
    }

    [Fact]
    public void ScriptParser_V2RichFormatting_ParsesItalicUnderlineLinksAndStandupSections()
    {
        var v2Template = ScriptParser.BuildV2StandupTemplate();
        var parsedTemplate = ScriptParser.Parse(v2Template);
        Assert.Equal(4, parsedTemplate.SectionBlockIndices.Count);

        const string richLine = "Review **bold** *italic* __underline__ and [CueDesk Docs](https://cuedesk.local/docs)";
        var parsed = ScriptParser.Parse(richLine);
        var spans = Assert.Single(parsed.Blocks).Spans;

        Assert.Contains(spans, s => s.IsBold && s.Text == "bold");
        Assert.Contains(spans, s => s.IsItalic && s.Text == "italic");
        Assert.Contains(spans, s => s.IsUnderline && s.Text == "underline");
        Assert.Contains(spans, s => s.LinkUrl == "https://cuedesk.local/docs" && s.Text == "CueDesk Docs" && s.IsUnderline);
    }

    [Fact]
    public void TeleprompterEngine_TracksSectionCounterDuringNavigation()
    {
        var engine = new TeleprompterEngine();
        engine.Configure(new ScrollSettings { CountdownSeconds = 0 });
        engine.UpdateLayout(
            [
                new BlockLayoutInfo(0, 40, 90, true, "Yesterday"),
                new BlockLayoutInfo(1, 100, 180, false, "Yesterday"),
                new BlockLayoutInfo(2, 200, 260, true, "Today"),
                new BlockLayoutInfo(3, 280, 360, false, "Today"),
                new BlockLayoutInfo(4, 380, 440, true, "Blockers"),
                new BlockLayoutInfo(5, 460, 620, false, "Blockers")
            ],
            contentHeight: 800,
            viewportHeight: 300,
            estimatedLineHeight: 30);

        Assert.Equal(3, engine.TotalSectionsCount);
        Assert.True(engine.JumpToNextSection());
        Assert.Equal(2, engine.ActiveSectionNumber);
        Assert.Equal("Today", engine.ActiveSectionTitle);
    }

    [Fact]
    public void Presets_IncludesMinimalGlassAndRestoresBuiltInsPreservingCustom()
    {
        var storage = new JsonStorageService(_tempDir);
        var presets = storage.LoadPresets();
        Assert.Contains(presets, p => p.Name == "Minimal Glass" && p.IsBuiltIn);
        Assert.Contains(presets, p => p.Name == "Presentation Mode" && p.IsBuiltIn);
        Assert.Contains(presets, p => p.Name == "Daily Stand-up");
        Assert.Contains(presets, p => p.Name == "Client Meeting");
        Assert.Contains(presets, p => p.Name == "Focus Mode" && p.IsBuiltIn);

        var custom = presets.First(p => p.Name == "Minimal Glass").CloneAsCustom("Boardroom Custom");
        presets.Add(custom);

        // Simulate missing built-ins and ensure RestoreBuiltInPresetsKeepingCustom restores them safely
        var withoutBuiltIns = presets.Where(p => !p.IsBuiltIn).ToList();
        var restored = storage.RestoreBuiltInPresetsKeepingCustom(withoutBuiltIns);

        Assert.Contains(restored, p => p.Name == "Minimal Glass" && p.IsBuiltIn);
        Assert.Contains(restored, p => p.Name == "Boardroom Custom" && !p.IsBuiltIn);
    }

    [Fact]
    public void PreV2BackupCheckpoint_PreservesV1DataAndVersionSwitchingPersists()
    {
        var storage = new JsonStorageService(_tempDir);
        var v1Config = new ConfigurationService(storage);
        v1Config.ApplyAndSave(s =>
        {
            s.StudioVersion = TeleprompterStudioVersion.V1Original;
            s.Appearance.FontSize = 31;
        });

        storage.CreatePreV2BackupSnapshotIfNeeded();
        var checkpointSettings = Path.Combine(storage.BackupsDirectory, "pre-v2-checkpoint", "settings.json");
        Assert.True(File.Exists(checkpointSettings));

        v1Config.ApplyAndSave(s => s.StudioVersion = TeleprompterStudioVersion.V2MidnightBlue);
        var reloaded = new ConfigurationService(storage);
        Assert.Equal(TeleprompterStudioVersion.V2MidnightBlue, reloaded.Current.StudioVersion);
        Assert.Equal(31, reloaded.Current.Appearance.FontSize);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
