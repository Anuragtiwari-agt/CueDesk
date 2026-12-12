using CueDesk.Core.Models;
using CueDesk.Core.Storage;

namespace CueDesk.Core.Configuration;

/// <summary>
/// Manages in-memory configuration state, validation, and safe persistence.
/// </summary>
public sealed class ConfigurationService
{
    private readonly JsonStorageService _storage;

    public AppSettings Current { get; private set; }

    public event Action<AppSettings>? SettingsChanged;

    public ConfigurationService(JsonStorageService storage)
    {
        _storage = storage;
        Current = _storage.LoadSettings();
    }

    public void Save()
    {
        Current.ValidateAndClamp();
        _storage.SaveSettings(Current);
        SettingsChanged?.Invoke(Current);
    }

    public void ApplyAndSave(Action<AppSettings> mutate)
    {
        ArgumentNullException.ThrowIfNull(mutate);
        mutate(Current);
        Save();
    }

    public void ReplaceAndSave(AppSettings next)
    {
        ArgumentNullException.ThrowIfNull(next);
        next.ValidateAndClamp();
        Current = next;
        _storage.SaveSettings(Current);
        SettingsChanged?.Invoke(Current);
    }

    public AppSettings Reset()
    {
        Current = _storage.ResetSettingsToDefault();
        SettingsChanged?.Invoke(Current);
        return Current;
    }
}
