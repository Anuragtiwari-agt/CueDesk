using System.Text.Json;
using System.Text.Json.Serialization;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;

namespace CueDesk.Core.Storage;

public sealed record CueDeskBackupBundle(
    int FormatVersion,
    DateTimeOffset ExportedAt,
    AppSettings Settings,
    List<ScriptDocument> Scripts);

/// <summary>
/// Atomic, local-only JSON storage for scripts, settings, exports, and backups.
/// </summary>
public sealed class JsonStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public string DataDirectory { get; }
    public string ScriptsFilePath => Path.Combine(DataDirectory, "scripts.json");
    public string SettingsFilePath => Path.Combine(DataDirectory, "settings.json");
    public string ThemesFilePath => Path.Combine(DataDirectory, "themes.json");
    public string PresetsFilePath => Path.Combine(DataDirectory, "presets.json");
    public string BackupsDirectory => Path.Combine(DataDirectory, "backups");

    public JsonStorageService(string? dataDirectory = null)
    {
        DataDirectory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CueDesk");

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(BackupsDirectory);
    }

    public AppSettings LoadSettings()
    {
        if (!File.Exists(SettingsFilePath))
        {
            var defaults = new AppSettings();
            defaults.ValidateAndClamp();
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(SettingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            settings.ValidateAndClamp();
            return settings;
        }
        catch
        {
            // Preserve corrupt file for diagnostics and recover cleanly to validated defaults
            PreserveCorruptFile(SettingsFilePath);
            var defaults = new AppSettings();
            defaults.ValidateAndClamp();
            return defaults;
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ValidateAndClamp();
        settings.LastUpdatedAt = DateTimeOffset.UtcNow;
        WriteAtomicJson(SettingsFilePath, settings);
    }

    public List<ScriptDocument> LoadScripts()
    {
        if (!File.Exists(ScriptsFilePath))
        {
            var starter = CreateDefaultStarterScripts();
            SaveScripts(starter);
            return starter;
        }

        try
        {
            var json = File.ReadAllText(ScriptsFilePath);
            var list = JsonSerializer.Deserialize<List<ScriptDocument>>(json, JsonOptions);
            return list ?? [];
        }
        catch
        {
            PreserveCorruptFile(ScriptsFilePath);
            return [];
        }
    }

    public void SaveScripts(IReadOnlyCollection<ScriptDocument> scripts)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        WriteAtomicJson(ScriptsFilePath, scripts);
    }

    public void ExportScripts(string destinationPath, IEnumerable<ScriptDocument> scripts)
    {
        ArgumentNullException.ThrowIfNull(destinationPath);
        ArgumentNullException.ThrowIfNull(scripts);
        WriteAtomicJson(destinationPath, scripts.ToList());
    }

    public List<ScriptDocument> ImportScripts(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Import file not found.", sourcePath);

        var json = File.ReadAllText(sourcePath);

        // Support importing either a plain script list or a full backup bundle
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<ScriptDocument>>(json, JsonOptions) ?? [];
        }

        if (doc.RootElement.ValueKind == JsonValueKind.Object &&
            doc.RootElement.TryGetProperty("scripts", out _))
        {
            var bundle = JsonSerializer.Deserialize<CueDeskBackupBundle>(json, JsonOptions);
            return bundle?.Scripts ?? [];
        }

        var single = JsonSerializer.Deserialize<ScriptDocument>(json, JsonOptions);
        return single is not null ? [single] : [];
    }

    public string CreateBackup(AppSettings settings, IReadOnlyCollection<ScriptDocument> scripts, string? customDestinationPath = null)
    {
        var bundle = new CueDeskBackupBundle(1, DateTimeOffset.UtcNow, settings, [.. scripts]);
        string path = customDestinationPath ?? Path.Combine(
            BackupsDirectory,
            $"CueDesk-Backup-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");

        WriteAtomicJson(path, bundle);
        return path;
    }

    public CueDeskBackupBundle RestoreBackup(string backupPath)
    {
        if (!File.Exists(backupPath))
            throw new FileNotFoundException("Backup file not found.", backupPath);

        var json = File.ReadAllText(backupPath);
        var bundle = JsonSerializer.Deserialize<CueDeskBackupBundle>(json, JsonOptions)
                     ?? throw new InvalidDataException("Backup file is empty or invalid.");

        bundle.Settings.ValidateAndClamp();
        return bundle;
    }

    public AppSettings ResetSettingsToDefault()
    {
        var defaults = new AppSettings();
        defaults.ValidateAndClamp();
        SaveSettings(defaults);
        return defaults;
    }

    /// <summary>
    /// Creates an automatic pre-V2 backup snapshot of existing V1 files once without overwriting V1 data.
    /// </summary>
    public void CreatePreV2BackupSnapshotIfNeeded()
    {
        try
        {
            string checkpointDir = Path.Combine(BackupsDirectory, "pre-v2-checkpoint");
            if (Directory.Exists(checkpointDir))
                return;

            Directory.CreateDirectory(checkpointDir);
            foreach (var file in new[] { SettingsFilePath, ScriptsFilePath, ThemesFilePath, PresetsFilePath })
            {
                if (File.Exists(file))
                {
                    File.Copy(file, Path.Combine(checkpointDir, Path.GetFileName(file)), overwrite: false);
                }
            }
        }
        catch
        {
            // Non-fatal backup attempt
        }
    }

    public List<TeleprompterPreset> RestoreBuiltInPresetsKeepingCustom(IEnumerable<TeleprompterPreset> existing)
    {
        var defaults = BuiltInTeleprompterPresets.CreateDefaults().ToList();
        var customOnly = existing
            .Where(p => !p.IsBuiltIn && !defaults.Any(d => d.Id == p.Id))
            .ToList();
        var combined = new List<TeleprompterPreset>();
        combined.AddRange(defaults);
        combined.AddRange(customOnly);
        SaveEditablePresets(combined);
        return combined;
    }

    // ---- App Themes Persistence ----

    public List<AppTheme> LoadThemes()
    {
        var builtIns = BuiltInAppThemes.CreateDefaults().ToList();
        if (!File.Exists(ThemesFilePath))
        {
            SaveCustomThemes([]);
            return builtIns;
        }

        try
        {
            var json = File.ReadAllText(ThemesFilePath);
            var custom = JsonSerializer.Deserialize<List<AppTheme>>(json, JsonOptions) ?? [];
            foreach (var t in custom)
            {
                t.IsBuiltIn = false;
                t.ValidateAndNormalize();
            }
            return [.. builtIns, .. custom];
        }
        catch
        {
            PreserveCorruptFile(ThemesFilePath);
            return builtIns;
        }
    }

    public void SaveCustomThemes(IEnumerable<AppTheme> allOrCustomThemes)
    {
        var customOnly = allOrCustomThemes
            .Where(t => !t.IsBuiltIn)
            .Select(t => { t.ValidateAndNormalize(); return t; })
            .ToList();
        WriteAtomicJson(ThemesFilePath, customOnly);
    }

    public void ExportTheme(string destinationPath, AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        theme.ValidateAndNormalize();
        WriteAtomicJson(destinationPath, theme);
    }

    public AppTheme ImportTheme(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Theme file not found.", sourcePath);

        var json = File.ReadAllText(sourcePath);
        var theme = JsonSerializer.Deserialize<AppTheme>(json, JsonOptions)
                    ?? throw new InvalidDataException("Invalid CueDesk theme file.");
        theme.Id = Guid.NewGuid().ToString("N");
        theme.IsBuiltIn = false;
        theme.UpdatedAt = DateTimeOffset.UtcNow;
        theme.ValidateAndNormalize();
        return theme;
    }

    public List<AppTheme> ResetThemesToDefaults()
    {
        SaveCustomThemes([]);
        return BuiltInAppThemes.CreateDefaults().ToList();
    }

    // ---- Teleprompter Presets Persistence ----

    public List<TeleprompterPreset> LoadPresets()
    {
        var defaults = BuiltInTeleprompterPresets.CreateDefaults().ToList();
        if (!File.Exists(PresetsFilePath))
        {
            // Persist starter non-builtin meeting workflow presets separately so user can edit/delete them
            var initialEditable = defaults.Where(p => !p.IsBuiltIn).ToList();
            SaveEditablePresets(initialEditable);
            return defaults;
        }

        try
        {
            var builtIns = defaults.Where(p => p.IsBuiltIn).ToList();
            var json = File.ReadAllText(PresetsFilePath);
            var userPresets = JsonSerializer.Deserialize<List<TeleprompterPreset>>(json, JsonOptions) ?? [];
            foreach (var p in userPresets)
            {
                p.IsBuiltIn = false;
                p.ValidateAndClamp();
            }
            return [.. builtIns, .. userPresets];
        }
        catch
        {
            PreserveCorruptFile(PresetsFilePath);
            return defaults;
        }
    }

    public void SaveEditablePresets(IEnumerable<TeleprompterPreset> allOrUserPresets)
    {
        var userOnly = allOrUserPresets
            .Where(p => !p.IsBuiltIn)
            .Select(p => { p.ValidateAndClamp(); return p; })
            .ToList();
        WriteAtomicJson(PresetsFilePath, userOnly);
    }

    public void ExportPreset(string destinationPath, TeleprompterPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        preset.ValidateAndClamp();
        WriteAtomicJson(destinationPath, preset);
    }

    public TeleprompterPreset ImportPreset(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Preset file not found.", sourcePath);

        var json = File.ReadAllText(sourcePath);
        var preset = JsonSerializer.Deserialize<TeleprompterPreset>(json, JsonOptions)
                     ?? throw new InvalidDataException("Invalid CueDesk teleprompter preset file.");
        preset.Id = Guid.NewGuid().ToString("N");
        preset.IsBuiltIn = false;
        preset.UpdatedAt = DateTimeOffset.UtcNow;
        preset.ValidateAndClamp();
        return preset;
    }

    private static void WriteAtomicJson<T>(string targetPath, T payload)
    {
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var tempPath = targetPath + ".tmp";
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        File.WriteAllText(tempPath, json);

        if (File.Exists(targetPath))
        {
            var backupPath = targetPath + ".bak";
            File.Replace(tempPath, targetPath, backupPath, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tempPath, targetPath, overwrite: true);
        }
    }

    private void PreserveCorruptFile(string path)
    {
        try
        {
            var corruptCopy = Path.Combine(
                BackupsDirectory,
                $"{Path.GetFileNameWithoutExtension(path)}.corrupt-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json");
            File.Copy(path, corruptCopy, overwrite: true);
        }
        catch
        {
            // Best-effort preservation
        }
    }

    public static List<ScriptDocument> CreateDefaultStarterScripts() =>
    [
        new ScriptDocument
        {
            Title = "Daily Stand-up Update",
            Category = "Daily Stand-up",
            IsPinned = true,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
            UpdatedAt = DateTimeOffset.UtcNow.AddHours(-2),
            LastUsedAt = DateTimeOffset.UtcNow.AddHours(-2),
            Content = ScriptParser.BuildStandupTemplate()
        },
        new ScriptDocument
        {
            Title = "Sprint Review & Demo Talking Points",
            Category = "Scrum & Sprint Review",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-3),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1),
            Content =
                """
                # Sprint Goal Recap
                We focused on improving ==onboarding reliability== and reducing latency across the reporting pipeline.

                # Key Highlights to Demo
                1. **Faster workspace load** — cut initial fetch time by 38%.
                2. **Role-aware notifications** — fewer noisy alerts during deploy windows.
                3. **Export pipeline** — CSV and JSON downloads now stream directly.

                # Next Steps
                - Gather stakeholder feedback on the new summary layout.
                - Finalize capacity for Sprint 24 tomorrow morning.
                """
        }
    ];
}
