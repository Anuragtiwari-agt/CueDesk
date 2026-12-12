using System.IO;
using CueDesk.Core.Configuration;
using CueDesk.Core.Models;
using CueDesk.Core.Storage;
using Xunit;

namespace CueDesk.Tests;

public sealed class StorageAndConfigTests : IDisposable
{
    private readonly string _tempDir;

    public StorageAndConfigTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CueDeskTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void SettingsValidation_ClampsInvalidAndCorruptValues()
    {
        var settings = new AppSettings();
        settings.Appearance.FontSize = 999;
        settings.Appearance.Opacity = -5;
        settings.Appearance.TextColorHex = "not-a-color";
        settings.Scrolling.ScrollSpeed = 5000;
        settings.Scrolling.CountdownSeconds = 99;
        settings.WindowLayout.WindowWidth = 40;

        settings.ValidateAndClamp();

        Assert.Equal(84, settings.Appearance.FontSize);
        Assert.Equal(0.05, settings.Appearance.Opacity);
        Assert.Equal("#F8FAFC", settings.Appearance.TextColorHex);
        Assert.Equal(260, settings.Scrolling.ScrollSpeed);
        Assert.Equal(10, settings.Scrolling.CountdownSeconds);
        Assert.Equal(320, settings.WindowLayout.WindowWidth);
    }

    [Fact]
    public void Storage_SavesLoadsExportsImportsAndRestoresBackups()
    {
        var storage = new JsonStorageService(_tempDir);
        var config = new ConfigurationService(storage);

        config.ApplyAndSave(s =>
        {
            s.Appearance.FontSize = 34;
            s.Scrolling.ScrollSpeed = 68;
            s.Privacy.PrivateScreenModeEnabled = false;
        });

        var reloadedConfig = new ConfigurationService(storage);
        Assert.Equal(34, reloadedConfig.Current.Appearance.FontSize);
        Assert.Equal(68, reloadedConfig.Current.Scrolling.ScrollSpeed);
        Assert.False(reloadedConfig.Current.Privacy.PrivateScreenModeEnabled);

        var scripts = new List<ScriptDocument>
        {
            new() { Title = "Client Demo", Category = "Client Meeting", Content = "Hello client team." }
        };
        storage.SaveScripts(scripts);

        var exportPath = Path.Combine(_tempDir, "exported.json");
        storage.ExportScripts(exportPath, scripts);
        var imported = storage.ImportScripts(exportPath);
        Assert.Single(imported);
        Assert.Equal("Client Demo", imported[0].Title);

        var backupPath = storage.CreateBackup(config.Current, scripts);
        config.Reset();
        Assert.Equal(28, config.Current.Appearance.FontSize);

        var restored = storage.RestoreBackup(backupPath);
        Assert.Equal(34, restored.Settings.Appearance.FontSize);
        Assert.Single(restored.Scripts);
    }

    [Fact]
    public void Storage_RecoversGracefullyFromCorruptSettingsJson()
    {
        var storage = new JsonStorageService(_tempDir);
        File.WriteAllText(storage.SettingsFilePath, "{ broken json !!!");

        var loaded = storage.LoadSettings();
        Assert.Equal(28, loaded.Appearance.FontSize);
        Assert.NotEmpty(Directory.GetFiles(storage.BackupsDirectory, "*.corrupt-*.json"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
