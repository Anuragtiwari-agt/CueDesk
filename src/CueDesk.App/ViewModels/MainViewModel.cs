using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Threading;
using CueDesk.App.Services;
using CueDesk.Core.Configuration;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;
using CueDesk.Core.Storage;
using CueDesk.Platform;

namespace CueDesk.App.ViewModels;

public enum AppSection
{
    Dashboard,
    Scripts,
    Teleprompter,
    ThemeStudio,
    TeleprompterStudio,
    Appearance,
    General,
    Privacy,
    About
}

public enum StudioCategory
{
    Typography,
    Background,
    Window,
    ReadingLayout,
    Scrolling,
    ReadingAssistance,
    Presets
}

public sealed class MainViewModel : ObservableObject
{
    private readonly JsonStorageService _storage;
    private readonly ConfigurationService _configService;
    private readonly MultiMonitorService _monitorService;
    private readonly StartupService _startupService;
    private readonly ThemeService _themeService;
    private readonly DispatcherTimer _autoSaveTimer;

    private AppSection _activeSection = AppSection.Dashboard;
    private StudioCategory _activeStudioCategory = StudioCategory.Typography;
    private ScriptDocument? _selectedScript;
    private string _scriptSearchText = string.Empty;
    private string _selectedCategoryFilter = "All Categories";
    private string _saveStatusText = "All changes saved";
    private bool _hasUnsavedScriptChanges;
    private bool _isTeleprompterOpen;
    private bool _isPrivateModeActive;
    private string _privateModeBannerText = "Private Screen Mode: Initializing...";
    private bool _isPrivateModeSupported = PrivacyService.IsExcludeFromCaptureSupported();
    private string _floatingEngineStateText = "Idle";

    // Theme Studio state
    private AppTheme? _selectedTheme;
    private AppTheme _draftTheme = new();
    private bool _hasUnsavedThemeChanges;
    private string _themeStatusText = string.Empty;

    // Teleprompter Studio state
    private TeleprompterPreset? _selectedPreset;
    private AppearanceSettings _studioAppearance = new();
    private ScrollSettings _studioScrolling = new();
    private WindowLayoutSettings _studioWindowLayout = new();
    private bool _hasUnsavedStudioChanges;
    private string _studioStatusText = "Synced with Teleprompter";

    public ObservableCollection<ScriptDocument> AllScripts { get; } = [];
    public ObservableCollection<ScriptDocument> FilteredScripts { get; } = [];
    public ObservableCollection<ScriptDocument> RecentScripts { get; } = [];
    public ObservableCollection<MonitorDescriptor> AvailableMonitors { get; } = [];
    public ObservableCollection<AppTheme> AppThemes { get; } = [];
    public ObservableCollection<TeleprompterPreset> TeleprompterPresets { get; } = [];

    public TeleprompterEngine PreviewEngine { get; } = new();
    public TeleprompterEngine StudioPreviewEngine { get; } = new();
    public TeleprompterEngine FloatingEngine { get; } = new();

    public AppSettings Settings => _configService.Current;
    public JsonStorageService Storage => _storage;
    public ThemeService ThemeService => _themeService;

    public AppSection ActiveSection
    {
        get => _activeSection;
        set
        {
            if (SetProperty(ref _activeSection, value))
            {
                OnPropertyChanged(nameof(IsDashboardActive));
                OnPropertyChanged(nameof(IsScriptsActive));
                OnPropertyChanged(nameof(IsTeleprompterActive));
                OnPropertyChanged(nameof(IsThemeStudioActive));
                OnPropertyChanged(nameof(IsTeleprompterStudioActive));
                OnPropertyChanged(nameof(IsAppearanceActive));
                OnPropertyChanged(nameof(IsGeneralActive));
                OnPropertyChanged(nameof(IsPrivacyActive));
                OnPropertyChanged(nameof(IsAboutActive));
            }
        }
    }

    public bool IsDashboardActive { get => ActiveSection == AppSection.Dashboard; set { if (value) ActiveSection = AppSection.Dashboard; } }
    public bool IsScriptsActive { get => ActiveSection == AppSection.Scripts; set { if (value) ActiveSection = AppSection.Scripts; } }
    public bool IsTeleprompterActive { get => ActiveSection == AppSection.Teleprompter; set { if (value) ActiveSection = AppSection.Teleprompter; } }
    public bool IsThemeStudioActive { get => ActiveSection == AppSection.ThemeStudio; set { if (value) ActiveSection = AppSection.ThemeStudio; } }
    public bool IsTeleprompterStudioActive { get => ActiveSection == AppSection.TeleprompterStudio; set { if (value) ActiveSection = AppSection.TeleprompterStudio; } }
    public bool IsAppearanceActive { get => ActiveSection == AppSection.Appearance; set { if (value) ActiveSection = AppSection.Appearance; } }
    public bool IsGeneralActive { get => ActiveSection == AppSection.General; set { if (value) ActiveSection = AppSection.General; } }
    public bool IsPrivacyActive { get => ActiveSection == AppSection.Privacy; set { if (value) ActiveSection = AppSection.Privacy; } }
    public bool IsAboutActive { get => ActiveSection == AppSection.About; set { if (value) ActiveSection = AppSection.About; } }

    public StudioCategory ActiveStudioCategory
    {
        get => _activeStudioCategory;
        set
        {
            if (SetProperty(ref _activeStudioCategory, value))
            {
                OnPropertyChanged(nameof(IsTypographyCategory));
                OnPropertyChanged(nameof(IsBackgroundCategory));
                OnPropertyChanged(nameof(IsWindowCategory));
                OnPropertyChanged(nameof(IsLayoutCategory));
                OnPropertyChanged(nameof(IsScrollingCategory));
                OnPropertyChanged(nameof(IsAssistanceCategory));
                OnPropertyChanged(nameof(IsPresetsCategory));
            }
        }
    }

    public bool IsTypographyCategory { get => ActiveStudioCategory == StudioCategory.Typography; set { if (value) ActiveStudioCategory = StudioCategory.Typography; } }
    public bool IsBackgroundCategory { get => ActiveStudioCategory == StudioCategory.Background; set { if (value) ActiveStudioCategory = StudioCategory.Background; } }
    public bool IsWindowCategory { get => ActiveStudioCategory == StudioCategory.Window; set { if (value) ActiveStudioCategory = StudioCategory.Window; } }
    public bool IsLayoutCategory { get => ActiveStudioCategory == StudioCategory.ReadingLayout; set { if (value) ActiveStudioCategory = StudioCategory.ReadingLayout; } }
    public bool IsScrollingCategory { get => ActiveStudioCategory == StudioCategory.Scrolling; set { if (value) ActiveStudioCategory = StudioCategory.Scrolling; } }
    public bool IsAssistanceCategory { get => ActiveStudioCategory == StudioCategory.ReadingAssistance; set { if (value) ActiveStudioCategory = StudioCategory.ReadingAssistance; } }
    public bool IsPresetsCategory { get => ActiveStudioCategory == StudioCategory.Presets; set { if (value) ActiveStudioCategory = StudioCategory.Presets; } }

    public bool IsStudioAdvancedMode
    {
        get => Settings.IsStudioAdvancedMode;
        set
        {
            if (Settings.IsStudioAdvancedMode != value)
            {
                Settings.IsStudioAdvancedMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsStudioBasicMode));
                SaveSettings();
            }
        }
    }

    public bool IsStudioBasicMode
    {
        get => !Settings.IsStudioAdvancedMode;
        set => IsStudioAdvancedMode = !value;
    }

    public ScriptDocument? SelectedScript
    {
        get => _selectedScript;
        set
        {
            if (_selectedScript != value)
            {
                if (_hasUnsavedScriptChanges)
                    SaveScriptsNow();

                _selectedScript = value;
                if (value is not null)
                {
                    Settings.LastSelectedScriptId = value.Id;
                    SaveSettings();
                }

                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedTitle));
                OnPropertyChanged(nameof(SelectedCategory));
                OnPropertyChanged(nameof(SelectedContent));
                OnPropertyChanged(nameof(SelectedWordCountText));
                OnPropertyChanged(nameof(SelectedEstimateText));
                ScriptOrAppearanceChanged?.Invoke();
                StudioDraftChanged?.Invoke();
            }
        }
    }

    public string SelectedTitle
    {
        get => SelectedScript?.Title ?? string.Empty;
        set
        {
            if (SelectedScript is not null && SelectedScript.Title != value)
            {
                SelectedScript.Title = string.IsNullOrWhiteSpace(value) ? "Untitled Script" : value;
                MarkScriptDirty();
                OnPropertyChanged();
                RefreshRecentAndFiltered();
            }
        }
    }

    public string SelectedCategory
    {
        get => SelectedScript?.Category ?? ScriptCategories.Defaults[0];
        set
        {
            if (SelectedScript is not null && SelectedScript.Category != value)
            {
                SelectedScript.Category = value;
                MarkScriptDirty();
                OnPropertyChanged();
                RefreshFilteredScripts();
            }
        }
    }

    public string SelectedContent
    {
        get => SelectedScript?.Content ?? string.Empty;
        set
        {
            if (SelectedScript is not null && SelectedScript.Content != value)
            {
                SelectedScript.Content = value;
                MarkScriptDirty();
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedWordCountText));
                OnPropertyChanged(nameof(SelectedEstimateText));
                ScriptOrAppearanceChanged?.Invoke();
                StudioDraftChanged?.Invoke();
            }
        }
    }

    public string ScriptSearchText
    {
        get => _scriptSearchText;
        set
        {
            if (SetProperty(ref _scriptSearchText, value))
                RefreshFilteredScripts();
        }
    }

    public string SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        set
        {
            if (SetProperty(ref _selectedCategoryFilter, value))
                RefreshFilteredScripts();
        }
    }

    public string SaveStatusText
    {
        get => _saveStatusText;
        private set => SetProperty(ref _saveStatusText, value);
    }

    public bool IsTeleprompterOpen
    {
        get => _isTeleprompterOpen;
        set => SetProperty(ref _isTeleprompterOpen, value);
    }

    public bool IsPrivateModeActive
    {
        get => _isPrivateModeActive;
        set
        {
            if (SetProperty(ref _isPrivateModeActive, value))
                UpdatePrivacyBanner();
        }
    }

    public bool IsPrivateModeSupported
    {
        get => _isPrivateModeSupported;
        private set => SetProperty(ref _isPrivateModeSupported, value);
    }

    public string PrivateModeBannerText
    {
        get => _privateModeBannerText;
        private set => SetProperty(ref _privateModeBannerText, value);
    }

    public string FloatingEngineStateText
    {
        get => _floatingEngineStateText;
        set => SetProperty(ref _floatingEngineStateText, value);
    }

    // ---- Theme Studio Properties ----
    public AppTheme? SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (SetProperty(ref _selectedTheme, value) && value is not null)
            {
                DraftTheme = CloneThemeForDraft(value);
                HasUnsavedThemeChanges = false;
                OnPropertyChanged(nameof(IsSelectedThemeCustom));
                OnPropertyChanged(nameof(IsSelectedThemeBuiltIn));
                DeleteThemeCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public AppTheme DraftTheme
    {
        get => _draftTheme;
        set
        {
            if (SetProperty(ref _draftTheme, value))
                OnPropertyChanged(nameof(IsSelectedThemeCustom));
        }
    }

    public bool IsSelectedThemeCustom => SelectedTheme is { IsBuiltIn: false };
    public bool IsSelectedThemeBuiltIn => SelectedTheme is { IsBuiltIn: true };

    public bool HasUnsavedThemeChanges
    {
        get => _hasUnsavedThemeChanges;
        set => SetProperty(ref _hasUnsavedThemeChanges, value);
    }

    public string ThemeStatusText
    {
        get => _themeStatusText;
        set => SetProperty(ref _themeStatusText, value);
    }

    // ---- Teleprompter Studio Properties ----
    public TeleprompterPreset? SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            if (SetProperty(ref _selectedPreset, value))
            {
                OnPropertyChanged(nameof(IsSelectedPresetCustom));
                DeletePresetCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsSelectedPresetCustom => SelectedPreset is { IsBuiltIn: false };
    public bool IsStudioV1Active => Settings.StudioVersion == TeleprompterStudioVersion.V1Original;
    public bool IsStudioV2Active => Settings.StudioVersion == TeleprompterStudioVersion.V2MidnightBlue;

    public void SetStudioVersion(TeleprompterStudioVersion version)
    {
        if (Settings.StudioVersion != version)
        {
            Settings.StudioVersion = version;
            OnPropertyChanged(nameof(IsStudioV1Active));
            OnPropertyChanged(nameof(IsStudioV2Active));
            SaveSettings();
        }
    }

    public AppearanceSettings StudioAppearance
    {
        get => _studioAppearance;
        set => SetProperty(ref _studioAppearance, value);
    }

    public ScrollSettings StudioScrolling
    {
        get => _studioScrolling;
        set => SetProperty(ref _studioScrolling, value);
    }

    public WindowLayoutSettings StudioWindowLayout
    {
        get => _studioWindowLayout;
        set => SetProperty(ref _studioWindowLayout, value);
    }

    public bool HasUnsavedStudioChanges
    {
        get => _hasUnsavedStudioChanges;
        set => SetProperty(ref _hasUnsavedStudioChanges, value);
    }

    public string StudioStatusText
    {
        get => _studioStatusText;
        private set => SetProperty(ref _studioStatusText, value);
    }

    public string SelectedWordCountText
    {
        get
        {
            var est = ReadingTimeEstimator.Estimate(SelectedScript?.Content, Settings.Scrolling);
            return $"{est.WordCount} words · {est.BlockCount} blocks · {est.SectionCount} sections";
        }
    }

    public string SelectedEstimateText
    {
        get
        {
            var est = ReadingTimeEstimator.Estimate(SelectedScript?.Content, Settings.Scrolling);
            return $"Est. speaking time: {est.FormattedDuration} (@ {Settings.Scrolling.ReadingSpeedWpm} WPM)";
        }
    }

    public string LastConfigSummary =>
        $"{Settings.Appearance.FontFamily} {Settings.Appearance.FontSize:0}pt · {Settings.Scrolling.ScrollSpeed:0} px/s ({Settings.Scrolling.ReadingSpeedWpm} WPM) · Position: {Settings.WindowLayout.PositionPreset} · Privacy: {(Settings.Privacy.PrivateScreenModeEnabled ? "Auto-Exclude" : "Off")}";

    public string ActiveThemeSummary =>
        AppThemes.FirstOrDefault(t => t.Id == Settings.ActiveAppThemeId)?.Name ?? "Midnight Dark";

    public string ActivePresetSummary =>
        TeleprompterPresets.FirstOrDefault(p => p.Id == Settings.ActiveTeleprompterPresetId)?.Name ?? "Custom";

    public string WindowsVersionText => PrivacyService.GetWindowsBuildDescription();

    public IReadOnlyList<string> CategoryFilterOptions { get; } = ["All Categories", .. ScriptCategories.Defaults];
    public IReadOnlyList<string> CategoryOptions => ScriptCategories.Defaults;
    public IReadOnlyList<string> FontFamilyOptions { get; } = LoadWindowsFonts();
    public IReadOnlyList<TeleprompterTextWeight> FontWeightOptions { get; } = Enum.GetValues<TeleprompterTextWeight>();
    public IReadOnlyList<TeleprompterAlignment> AlignmentOptions { get; } = Enum.GetValues<TeleprompterAlignment>();
    public IReadOnlyList<TeleprompterBackgroundMode> BackgroundModeOptions { get; } = Enum.GetValues<TeleprompterBackgroundMode>();
    public IReadOnlyList<TeleprompterScrollMode> ScrollModeOptions { get; } = Enum.GetValues<TeleprompterScrollMode>();
    public IReadOnlyList<TeleprompterScrollEasing> ScrollEasingOptions { get; } = Enum.GetValues<TeleprompterScrollEasing>();
    public IReadOnlyList<TeleprompterPositionPreset> PositionPresetOptions { get; } = Enum.GetValues<TeleprompterPositionPreset>();
    public IReadOnlyList<TeleprompterSizePreset> SizePresetOptions { get; } = Enum.GetValues<TeleprompterSizePreset>();
    public IReadOnlyList<ReadingFocusAreaMode> FocusAreaOptions { get; } = Enum.GetValues<ReadingFocusAreaMode>();
    public IReadOnlyList<CompatibilityEntry> CompatibilityEntries { get; } = PrivacyService.GetCompatibilityMatrix();
    public IReadOnlyList<ShortcutBindingInfo> ShortcutReferences => ShortcutService.DescribeBindings(Settings.Shortcuts);

    public RelayCommand QuickStartCommand { get; }
    public RelayCommand CreateScriptCommand { get; }
    public RelayCommand DuplicateScriptCommand { get; }
    public RelayCommand DeleteScriptCommand { get; }
    public RelayCommand SaveScriptNowCommand { get; }
    public RelayCommand InsertStandupTemplateCommand { get; }
    public RelayCommand ToggleTeleprompterCommand { get; }
    public RelayCommand TogglePrivateModeCommand { get; }
    public RelayCommand ResetSettingsCommand { get; }
    public RelayCommand ResetShortcutsCommand { get; }
    public RelayCommand OpenDataFolderCommand { get; }

    // Theme Studio commands
    public RelayCommand ApplyDraftThemeCommand { get; }
    public RelayCommand SaveDraftThemeCommand { get; }
    public RelayCommand CreateThemeCommand { get; }
    public RelayCommand DuplicateThemeCommand { get; }
    public RelayCommand DeleteThemeCommand { get; }
    public RelayCommand ResetThemesCommand { get; }

    // Teleprompter Studio commands
    public RelayCommand ApplyToTeleprompterCommand { get; }
    public RelayCommand ResetStudioCommand { get; }
    public RelayCommand DiscardStudioChangesCommand { get; }
    public RelayCommand DuplicatePresetCommand { get; }
    public RelayCommand DeletePresetCommand { get; }

    public event Action? ScriptOrAppearanceChanged;
    public event Action? StudioDraftChanged;
    public event Action? LaunchTeleprompterRequested;
    public event Action? ToggleTeleprompterRequested;
    public event Action? TogglePrivateModeRequested;
    public event Action? SettingsApplied;

    public MainViewModel(
        JsonStorageService storage,
        ConfigurationService configService,
        MultiMonitorService monitorService,
        StartupService startupService,
        ThemeService themeService)
    {
        _storage = storage;
        _configService = configService;
        _monitorService = monitorService;
        _startupService = startupService;
        _themeService = themeService;

        QuickStartCommand = new RelayCommand(QuickStart);
        CreateScriptCommand = new RelayCommand(() => CreateNewScript(useStandupStructure: false));
        DuplicateScriptCommand = new RelayCommand(DuplicateSelectedScript, () => SelectedScript is not null);
        DeleteScriptCommand = new RelayCommand(DeleteSelectedScript, () => SelectedScript is not null);
        SaveScriptNowCommand = new RelayCommand(SaveScriptsNow);
        InsertStandupTemplateCommand = new RelayCommand(InsertStandupStructure, () => SelectedScript is not null);
        ToggleTeleprompterCommand = new RelayCommand(() => ToggleTeleprompterRequested?.Invoke());
        TogglePrivateModeCommand = new RelayCommand(() => TogglePrivateModeRequested?.Invoke());
        ResetSettingsCommand = new RelayCommand(ResetAllSettings);
        ResetShortcutsCommand = new RelayCommand(ResetDefaultShortcuts);
        OpenDataFolderCommand = new RelayCommand(OpenDataFolder);

        ApplyDraftThemeCommand = new RelayCommand(ApplyDraftTheme);
        SaveDraftThemeCommand = new RelayCommand(SaveDraftTheme);
        CreateThemeCommand = new RelayCommand(() => _ = CreateNewCustomTheme());
        DuplicateThemeCommand = new RelayCommand(() => _ = DuplicateSelectedTheme());
        DeleteThemeCommand = new RelayCommand(() => _ = DeleteSelectedTheme(), () => IsSelectedThemeCustom);
        ResetThemesCommand = new RelayCommand(ResetAllThemes);

        ApplyToTeleprompterCommand = new RelayCommand(ApplyStudioDraftToTeleprompter);
        ResetStudioCommand = new RelayCommand(ResetStudioToDefaults);
        DiscardStudioChangesCommand = new RelayCommand(DiscardStudioDraft);
        DuplicatePresetCommand = new RelayCommand(() => _ = DuplicateSelectedPreset());
        DeletePresetCommand = new RelayCommand(() => _ = DeleteSelectedPreset(), () => IsSelectedPresetCustom);

        _autoSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(Math.Max(1, Settings.General.AutoSaveIntervalSeconds))
        };
        _autoSaveTimer.Tick += (_, _) =>
        {
            if (Settings.General.AutoSaveEnabled && _hasUnsavedScriptChanges)
                SaveScriptsNow();
        };
        _autoSaveTimer.Start();

        LoadData();
        LoadThemesAndPresets();
        RefreshMonitors();
        UpdatePrivacyBanner();
    }

    private static IReadOnlyList<string> LoadWindowsFonts()
    {
        var preferred = new[] { "Segoe UI", "Segoe UI Variable Text", "Consolas", "Calibri", "Georgia", "Arial", "Verdana", "Tahoma", "Trebuchet MS" };
        var installed = Fonts.SystemFontFamilies
            .Select(f => f.Source)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ordered = new List<string>();
        foreach (var p in preferred)
        {
            if (installed.Contains(p, StringComparer.OrdinalIgnoreCase))
                ordered.Add(p);
        }
        foreach (var f in installed)
        {
            if (!ordered.Contains(f, StringComparer.OrdinalIgnoreCase))
                ordered.Add(f);
        }
        return ordered;
    }

    public void LoadData()
    {
        AllScripts.Clear();
        foreach (var s in _storage.LoadScripts())
            AllScripts.Add(s);

        RefreshFilteredScripts();
        RefreshRecentAndFiltered();

        var last = AllScripts.FirstOrDefault(s => s.Id == Settings.LastSelectedScriptId)
                   ?? AllScripts.FirstOrDefault();
        SelectedScript = last;

        PreviewEngine.Configure(Settings.Scrolling, Settings.Appearance.ReadingGuidePosition);
        FloatingEngine.Configure(Settings.Scrolling, Settings.Appearance.ReadingGuidePosition);
        LoadStudioDraftFromActiveSettings();
    }

    public void LoadThemesAndPresets()
    {
        _storage.CreatePreV2BackupSnapshotIfNeeded();

        AppThemes.Clear();
        AppThemes.Add(BuiltInAppThemes.CreateMidnightBlueV2());
        foreach (var t in _storage.LoadThemes())
            AppThemes.Add(t);

        var activeTheme = AppThemes.FirstOrDefault(t => t.Id == Settings.ActiveAppThemeId)
                          ?? AppThemes.FirstOrDefault();
        if (activeTheme is not null)
        {
            _themeService.ApplyTheme(activeTheme);
            SelectedTheme = activeTheme;
            ThemeStatusText = $"Active theme: {activeTheme.Name}";
        }

        TeleprompterPresets.Clear();
        foreach (var p in _storage.LoadPresets())
            TeleprompterPresets.Add(p);

        SelectedPreset = TeleprompterPresets.FirstOrDefault(p => p.Id == Settings.ActiveTeleprompterPresetId)
                         ?? TeleprompterPresets.FirstOrDefault();
        OnPropertyChanged(nameof(ActiveThemeSummary));
        OnPropertyChanged(nameof(ActivePresetSummary));
    }

    public void RefreshMonitors()
    {
        AvailableMonitors.Clear();
        foreach (var m in _monitorService.GetMonitors())
            AvailableMonitors.Add(m);
    }

    // ---- Theme Studio Operations ----

    public void MarkThemeDraftDirty()
    {
        HasUnsavedThemeChanges = true;
        _themeService.ApplyTheme(DraftTheme);
        ThemeStatusText = $"Live previewing \"{DraftTheme.Name}\" (unsaved)";
    }

    public void ApplyDraftTheme()
    {
        DraftTheme.ValidateAndNormalize();
        if (SelectedTheme is { IsBuiltIn: false } custom && custom.Id == DraftTheme.Id)
        {
            CopyThemeTokens(DraftTheme, custom);
            custom.UpdatedAt = DateTimeOffset.UtcNow;
            _storage.SaveCustomThemes(AppThemes);
            Settings.ActiveAppThemeId = custom.Id;
        }
        else if (SelectedTheme is { IsBuiltIn: true } builtIn)
        {
            Settings.ActiveAppThemeId = builtIn.Id;
        }

        _themeService.ApplyTheme(DraftTheme);
        HasUnsavedThemeChanges = false;
        ThemeStatusText = $"Applied theme: {DraftTheme.Name}";
        SaveSettings();
        OnPropertyChanged(nameof(ActiveThemeSummary));
    }

    public void SaveDraftTheme()
    {
        DraftTheme.ValidateAndNormalize();
        if (SelectedTheme is { IsBuiltIn: true })
        {
            // Never overwrite built-in themes: save edits as a new custom theme
            var custom = DraftTheme.CloneAsCustom($"{DraftTheme.Name} Custom");
            AppThemes.Add(custom);
            _storage.SaveCustomThemes(AppThemes);
            SelectedTheme = custom;
            Settings.ActiveAppThemeId = custom.Id;
            _themeService.ApplyTheme(custom);
            HasUnsavedThemeChanges = false;
            ThemeStatusText = $"Saved built-in copy as custom theme \"{custom.Name}\"";
            SaveSettings();
            return;
        }

        if (SelectedTheme is { IsBuiltIn: false } target)
        {
            CopyThemeTokens(DraftTheme, target);
            target.Name = DraftTheme.Name;
            target.UpdatedAt = DateTimeOffset.UtcNow;
            _storage.SaveCustomThemes(AppThemes);
            _themeService.ApplyTheme(target);
            HasUnsavedThemeChanges = false;
            ThemeStatusText = $"Saved custom theme \"{target.Name}\"";
            OnPropertyChanged(nameof(ActiveThemeSummary));
        }
    }

    public AppTheme CreateNewCustomTheme()
    {
        var baseTheme = SelectedTheme ?? AppThemes.First();
        var created = baseTheme.CloneAsCustom($"Custom Theme {AppThemes.Count(t => !t.IsBuiltIn) + 1}");
        AppThemes.Add(created);
        _storage.SaveCustomThemes(AppThemes);
        SelectedTheme = created;
        ThemeStatusText = $"Created \"{created.Name}\"";
        return created;
    }

    public AppTheme? DuplicateSelectedTheme()
    {
        if (SelectedTheme is null) return null;
        var copy = SelectedTheme.CloneAsCustom($"{SelectedTheme.Name} Copy");
        AppThemes.Add(copy);
        _storage.SaveCustomThemes(AppThemes);
        SelectedTheme = copy;
        ThemeStatusText = $"Duplicated as \"{copy.Name}\"";
        return copy;
    }

    public bool DeleteSelectedTheme()
    {
        if (SelectedTheme is null || SelectedTheme.IsBuiltIn)
            return false;

        var toRemove = SelectedTheme;
        AppThemes.Remove(toRemove);
        _storage.SaveCustomThemes(AppThemes);

        if (Settings.ActiveAppThemeId == toRemove.Id)
        {
            var fallback = AppThemes.First();
            Settings.ActiveAppThemeId = fallback.Id;
            _themeService.ApplyTheme(fallback);
            SaveSettings();
        }

        SelectedTheme = AppThemes.FirstOrDefault();
        ThemeStatusText = $"Deleted custom theme \"{toRemove.Name}\"";
        OnPropertyChanged(nameof(ActiveThemeSummary));
        return true;
    }

    public void ResetAllThemes()
    {
        AppThemes.Clear();
        AppThemes.Add(BuiltInAppThemes.CreateMidnightBlueV2());
        foreach (var t in _storage.ResetThemesToDefaults())
            AppThemes.Add(t);

        var def = AppThemes.First();
        Settings.ActiveAppThemeId = def.Id;
        _themeService.ApplyTheme(def);
        SelectedTheme = def;
        HasUnsavedThemeChanges = false;
        ThemeStatusText = "Reset to built-in default themes";
        SaveSettings();
        OnPropertyChanged(nameof(ActiveThemeSummary));
    }

    public void ImportThemeFromFile(string path)
    {
        var imported = _storage.ImportTheme(path);
        AppThemes.Add(imported);
        _storage.SaveCustomThemes(AppThemes);
        SelectedTheme = imported;
        _themeService.ApplyTheme(imported);
        Settings.ActiveAppThemeId = imported.Id;
        SaveSettings();
        ThemeStatusText = $"Imported theme \"{imported.Name}\"";
    }

    // ---- Teleprompter Studio & Preset Operations ----

    public void LoadStudioDraftFromActiveSettings()
    {
        StudioAppearance = Settings.Appearance.DeepClone();
        StudioScrolling = Settings.Scrolling.DeepClone();
        StudioWindowLayout = Settings.WindowLayout.DeepClone();
        StudioPreviewEngine.Configure(StudioScrolling, StudioAppearance.ReadingGuidePosition);
        HasUnsavedStudioChanges = false;
        StudioStatusText = "Synced with live teleprompter";
        StudioDraftChanged?.Invoke();
    }

    public void NotifyStudioDraftEdited()
    {
        StudioAppearance.ValidateAndClamp();
        StudioScrolling.ValidateAndClamp();
        StudioWindowLayout.ValidateAndClamp();
        StudioPreviewEngine.Configure(StudioScrolling, StudioAppearance.ReadingGuidePosition);
        HasUnsavedStudioChanges = true;
        StudioStatusText = "Unsaved changes — click APPLY TO TELEPROMPTER";
        StudioDraftChanged?.Invoke();
    }

    public void ApplyStudioDraftToTeleprompter()
    {
        StudioAppearance.ValidateAndClamp();
        StudioScrolling.ValidateAndClamp();
        StudioWindowLayout.ValidateAndClamp();

        Settings.Appearance = StudioAppearance.DeepClone();
        Settings.Scrolling = StudioScrolling.DeepClone();
        Settings.WindowLayout = StudioWindowLayout.DeepClone();

        HasUnsavedStudioChanges = false;
        StudioStatusText = $"Applied to Teleprompter at {DateTime.Now:HH:mm:ss}";
        SaveSettings();
    }

    public void DiscardStudioDraft()
    {
        LoadStudioDraftFromActiveSettings();
        StudioStatusText = "Discarded draft changes";
    }

    public void ResetStudioToDefaults()
    {
        StudioAppearance = new AppearanceSettings();
        StudioScrolling = new ScrollSettings();
        StudioWindowLayout = new WindowLayoutSettings();
        NotifyStudioDraftEdited();
        StudioStatusText = "Reset draft to defaults (click APPLY TO TELEPROMPTER to commit)";
    }

    public void LoadPresetIntoStudio(TeleprompterPreset preset, bool alsoApplyToTeleprompter = false)
    {
        SelectedPreset = preset;
        StudioAppearance = preset.Appearance.DeepClone();
        StudioScrolling = preset.Scrolling.DeepClone();
        StudioWindowLayout = preset.WindowLayout.DeepClone();
        Settings.ActiveTeleprompterPresetId = preset.Id;
        StudioPreviewEngine.Configure(StudioScrolling, StudioAppearance.ReadingGuidePosition);
        OnPropertyChanged(nameof(ActivePresetSummary));

        if (alsoApplyToTeleprompter)
        {
            ApplyStudioDraftToTeleprompter();
        }
        else
        {
            HasUnsavedStudioChanges = true;
            StudioStatusText = $"Loaded \"{preset.Name}\" into preview";
            StudioDraftChanged?.Invoke();
        }
    }

    public TeleprompterPreset SaveStudioAsPreset(string name, string category = "User Preset")
    {
        var preset = new TeleprompterPreset
        {
            Name = string.IsNullOrWhiteSpace(name) ? $"Preset {TeleprompterPresets.Count + 1}" : name.Trim(),
            Category = category,
            IsBuiltIn = false,
            Description = $"Custom teleprompter setup saved on {DateTime.Now:MMM dd, HH:mm}.",
            Appearance = StudioAppearance.DeepClone(),
            Scrolling = StudioScrolling.DeepClone(),
            WindowLayout = StudioWindowLayout.DeepClone()
        };
        preset.ValidateAndClamp();
        TeleprompterPresets.Add(preset);
        _storage.SaveEditablePresets(TeleprompterPresets);
        SelectedPreset = preset;
        Settings.ActiveTeleprompterPresetId = preset.Id;
        SaveSettings();
        OnPropertyChanged(nameof(ActivePresetSummary));
        StudioStatusText = $"Saved preset \"{preset.Name}\"";
        return preset;
    }

    public TeleprompterPreset? DuplicateSelectedPreset()
    {
        if (SelectedPreset is null) return null;
        var copy = SelectedPreset.CloneAsCustom($"{SelectedPreset.Name} Copy");
        TeleprompterPresets.Add(copy);
        _storage.SaveEditablePresets(TeleprompterPresets);
        LoadPresetIntoStudio(copy, alsoApplyToTeleprompter: false);
        StudioStatusText = $"Duplicated \"{copy.Name}\"";
        return copy;
    }

    public bool DeleteSelectedPreset()
    {
        if (SelectedPreset is null || SelectedPreset.IsBuiltIn)
            return false;

        var target = SelectedPreset;
        TeleprompterPresets.Remove(target);
        _storage.SaveEditablePresets(TeleprompterPresets);
        SelectedPreset = TeleprompterPresets.FirstOrDefault();
        if (Settings.ActiveTeleprompterPresetId == target.Id)
            Settings.ActiveTeleprompterPresetId = SelectedPreset?.Id;
        SaveSettings();
        OnPropertyChanged(nameof(ActivePresetSummary));
        return true;
    }

    public void RenamePreset(TeleprompterPreset preset, string newName)
    {
        if (preset.IsBuiltIn || string.IsNullOrWhiteSpace(newName)) return;
        preset.Name = newName.Trim();
        preset.UpdatedAt = DateTimeOffset.UtcNow;
        _storage.SaveEditablePresets(TeleprompterPresets);
        OnPropertyChanged(nameof(TeleprompterPresets));
        OnPropertyChanged(nameof(ActivePresetSummary));
        StudioStatusText = $"Renamed preset to \"{preset.Name}\"";
    }

    public void RestoreBuiltInPresets()
    {
        var restored = _storage.RestoreBuiltInPresetsKeepingCustom(TeleprompterPresets);
        TeleprompterPresets.Clear();
        foreach (var p in restored)
            TeleprompterPresets.Add(p);

        SelectedPreset = TeleprompterPresets.FirstOrDefault(p => p.Id == Settings.ActiveTeleprompterPresetId)
                         ?? TeleprompterPresets.FirstOrDefault();
        OnPropertyChanged(nameof(ActivePresetSummary));
        StudioStatusText = "Restored built-in presets (custom presets preserved)";
    }

    // ---- Script CRUD & Existing Features ----

    public ScriptDocument CreateNewScript(bool useStandupStructure)
    {
        var doc = new ScriptDocument
        {
            Title = useStandupStructure ? "New Stand-up Notes" : $"Speaking Script {AllScripts.Count + 1}",
            Category = useStandupStructure ? "Daily Stand-up" : "General",
            Content = useStandupStructure
                ? ScriptParser.BuildStandupTemplate()
                : "# Opening\nWelcome everyone — here are my key points for today.\n\n# Key Updates\n- First talking point\n- Second talking point\n",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        AllScripts.Insert(0, doc);
        RefreshRecentAndFiltered();
        SelectedScript = doc;
        SaveScriptsNow();
        ActiveSection = AppSection.Scripts;
        return doc;
    }

    public void DuplicateSelectedScript()
    {
        if (SelectedScript is null) return;
        var copy = SelectedScript.CloneAsDuplicate();
        AllScripts.Insert(0, copy);
        RefreshRecentAndFiltered();
        SelectedScript = copy;
        SaveScriptsNow();
    }

    public void DeleteSelectedScript()
    {
        if (SelectedScript is null) return;
        var toDelete = SelectedScript;
        AllScripts.Remove(toDelete);
        RefreshRecentAndFiltered();
        SelectedScript = FilteredScripts.FirstOrDefault() ?? AllScripts.FirstOrDefault();
        SaveScriptsNow();
    }

    public void InsertStandupStructure()
    {
        if (SelectedScript is null) return;
        var template = ScriptParser.BuildStandupTemplate();
        SelectedContent = string.IsNullOrWhiteSpace(SelectedContent)
            ? template
            : $"{SelectedContent.TrimEnd()}\n\n{template}";
    }

    public void QuickStart()
    {
        if (SelectedScript is null && AllScripts.Count > 0)
            SelectedScript = AllScripts[0];

        if (SelectedScript is not null)
        {
            SelectedScript.LastUsedAt = DateTimeOffset.UtcNow;
            SaveScriptsNow();
        }

        LaunchTeleprompterRequested?.Invoke();
    }

    public void OpenScriptInEditor(ScriptDocument script)
    {
        SelectedScript = script;
        ActiveSection = AppSection.Scripts;
    }

    public void OpenScriptInTeleprompter(ScriptDocument script)
    {
        SelectedScript = script;
        QuickStart();
    }

    public void SaveScriptsNow()
    {
        _storage.SaveScripts(AllScripts);
        _hasUnsavedScriptChanges = false;
        SaveStatusText = $"Saved at {DateTime.Now:HH:mm:ss}";
    }

    public void SaveSettings()
    {
        _configService.Save();
        PreviewEngine.Configure(Settings.Scrolling, Settings.Appearance.ReadingGuidePosition);
        FloatingEngine.Configure(Settings.Scrolling, Settings.Appearance.ReadingGuidePosition);
        _autoSaveTimer.Interval = TimeSpan.FromSeconds(Math.Max(1, Settings.General.AutoSaveIntervalSeconds));

        OnPropertyChanged(nameof(SelectedWordCountText));
        OnPropertyChanged(nameof(SelectedEstimateText));
        OnPropertyChanged(nameof(LastConfigSummary));
        OnPropertyChanged(nameof(ActiveThemeSummary));
        OnPropertyChanged(nameof(ActivePresetSummary));
        OnPropertyChanged(nameof(ShortcutReferences));

        ScriptOrAppearanceChanged?.Invoke();
        SettingsApplied?.Invoke();
    }

    public void SyncWindowsStartupPreference()
    {
        _startupService.SetEnabled(Settings.General.LaunchWithWindows, Settings.General.StartMinimizedToTray);
        SaveSettings();
    }

    public void ResetAllSettings()
    {
        _configService.Reset();
        _startupService.SetEnabled(Settings.General.LaunchWithWindows, Settings.General.StartMinimizedToTray);
        OnPropertyChanged(nameof(Settings));
        LoadStudioDraftFromActiveSettings();
        var defTheme = AppThemes.FirstOrDefault(t => t.Id == Settings.ActiveAppThemeId) ?? AppThemes.First();
        _themeService.ApplyTheme(defTheme);
        SelectedTheme = defTheme;
        SaveSettings();
    }

    public void ResetDefaultShortcuts()
    {
        Settings.Shortcuts = new ShortcutSettings();
        SaveSettings();
    }

    public void ImportScriptsFromFile(string filePath)
    {
        var imported = _storage.ImportScripts(filePath);
        foreach (var item in imported)
        {
            item.Id = Guid.NewGuid().ToString("N");
            item.UpdatedAt = DateTimeOffset.UtcNow;
            AllScripts.Insert(0, item);
        }
        RefreshRecentAndFiltered();
        if (imported.Count > 0)
            SelectedScript = AllScripts[0];
        SaveScriptsNow();
    }

    public void RestoreFullBackup(string filePath)
    {
        var bundle = _storage.RestoreBackup(filePath);
        _configService.ReplaceAndSave(bundle.Settings);
        AllScripts.Clear();
        foreach (var s in bundle.Scripts)
            AllScripts.Add(s);

        SaveScriptsNow();
        RefreshRecentAndFiltered();
        SelectedScript = AllScripts.FirstOrDefault();
        OnPropertyChanged(nameof(Settings));
        LoadStudioDraftFromActiveSettings();
        var activeTheme = AppThemes.FirstOrDefault(t => t.Id == Settings.ActiveAppThemeId) ?? AppThemes.First();
        _themeService.ApplyTheme(activeTheme);
        SaveSettings();
    }

    private void MarkScriptDirty()
    {
        if (SelectedScript is not null)
            SelectedScript.UpdatedAt = DateTimeOffset.UtcNow;

        _hasUnsavedScriptChanges = true;
        SaveStatusText = Settings.General.AutoSaveEnabled ? "Unsaved changes (auto-saving...)" : "Unsaved changes";
    }

    private void RefreshRecentAndFiltered()
    {
        RefreshFilteredScripts();
        RecentScripts.Clear();
        foreach (var s in AllScripts
                     .OrderByDescending(x => x.LastUsedAt ?? x.UpdatedAt)
                     .Take(5))
        {
            RecentScripts.Add(s);
        }
        DuplicateScriptCommand.RaiseCanExecuteChanged();
        DeleteScriptCommand.RaiseCanExecuteChanged();
        InsertStandupTemplateCommand.RaiseCanExecuteChanged();
    }

    private void RefreshFilteredScripts()
    {
        var q = ScriptSearchText.Trim();
        var cat = SelectedCategoryFilter;

        FilteredScripts.Clear();
        foreach (var s in AllScripts)
        {
            if (cat != "All Categories" && !string.Equals(s.Category, cat, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!string.IsNullOrEmpty(q) &&
                !s.Title.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !s.Content.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;

            FilteredScripts.Add(s);
        }
    }

    private void UpdatePrivacyBanner()
    {
        if (!IsPrivateModeSupported)
        {
            PrivateModeBannerText = $"Private Screen Mode Unavailable ({WindowsVersionText})";
            return;
        }

        PrivateModeBannerText = IsPrivateModeActive
            ? "Private Screen Mode: ON (Excluded from supported capture)"
            : "Private Screen Mode: OFF (Visible in screen capture)";
    }

    private static AppTheme CloneThemeForDraft(AppTheme src) => new()
    {
        Id = src.Id,
        Name = src.Name,
        IsBuiltIn = src.IsBuiltIn,
        Description = src.Description,
        PrimaryColor = src.PrimaryColor,
        SecondaryColor = src.SecondaryColor,
        AccentColor = src.AccentColor,
        BackgroundColor = src.BackgroundColor,
        SurfaceColor = src.SurfaceColor,
        CardBackgroundColor = src.CardBackgroundColor,
        SidebarBackgroundColor = src.SidebarBackgroundColor,
        TextColor = src.TextColor,
        SecondaryTextColor = src.SecondaryTextColor,
        BorderColor = src.BorderColor,
        ButtonColor = src.ButtonColor,
        HoverColor = src.HoverColor,
        ActiveStateColor = src.ActiveStateColor
    };

    private static void CopyThemeTokens(AppTheme src, AppTheme dst)
    {
        dst.Name = src.Name;
        dst.PrimaryColor = src.PrimaryColor;
        dst.SecondaryColor = src.SecondaryColor;
        dst.AccentColor = src.AccentColor;
        dst.BackgroundColor = src.BackgroundColor;
        dst.SurfaceColor = src.SurfaceColor;
        dst.CardBackgroundColor = src.CardBackgroundColor;
        dst.SidebarBackgroundColor = src.SidebarBackgroundColor;
        dst.TextColor = src.TextColor;
        dst.SecondaryTextColor = src.SecondaryTextColor;
        dst.BorderColor = src.BorderColor;
        dst.ButtonColor = src.ButtonColor;
        dst.HoverColor = src.HoverColor;
        dst.ActiveStateColor = src.ActiveStateColor;
    }

    private void OpenDataFolder()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = _storage.DataDirectory,
            UseShellExecute = true
        });
    }
}
