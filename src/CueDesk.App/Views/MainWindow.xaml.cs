using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using CueDesk.App.ViewModels;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Platform;
using CueDesk.Platform.Interop;

namespace CueDesk.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly PrivacyService _privacyService;
    private readonly MultiMonitorService _monitorService;
    private readonly TrayService _trayService;
    private readonly ShortcutService _shortcutService;
    private readonly Stopwatch _previewClock = new();

    private TeleprompterWindow? _floatingWindow;
    private bool _isExitRequested;
    private bool _previewLoopActive;

    public MainWindow(
        MainViewModel vm,
        PrivacyService privacyService,
        MultiMonitorService monitorService,
        TrayService trayService,
        ShortcutService shortcutService)
    {
        InitializeComponent();
        _vm = vm;
        _privacyService = privacyService;
        _monitorService = monitorService;
        _trayService = trayService;
        _shortcutService = shortcutService;

        DataContext = _vm;

        EditorLivePreview.AttachEngine(_vm.PreviewEngine);
        StudioPreview.AttachEngine(_vm.PreviewEngine);

        _vm.ScriptOrAppearanceChanged += RefreshPreviews;
        _vm.LaunchTeleprompterRequested += OpenOrFocusFloatingTeleprompter;
        _vm.ToggleTeleprompterRequested += ToggleFloatingTeleprompter;
        _vm.TogglePrivateModeRequested += TogglePrivateScreenMode;
        _vm.SettingsApplied += OnSettingsApplied;
        _vm.PreviewEngine.StateChanged += UpdatePreviewPlayButtons;
        _vm.FloatingEngine.StateChanged += UpdateTrayState;

        _trayService.OpenMainWindowRequested += RestoreFromTray;
        _trayService.ToggleTeleprompterRequested += ToggleFloatingTeleprompter;
        _trayService.PauseResumeRequested += () => Dispatcher.BeginInvoke(() =>
        {
            if (_floatingWindow is null || !_floatingWindow.IsVisible)
                OpenOrFocusFloatingTeleprompter();
            _vm.FloatingEngine.TogglePause();
            UpdateTrayState();
        });
        _trayService.TogglePrivateModeRequested += () => Dispatcher.BeginInvoke(TogglePrivateScreenMode);
        _trayService.ExitRequested += () => Dispatcher.BeginInvoke(ExitApplication);

        _shortcutService.GlobalShortcutTriggered += OnGlobalShortcut;

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        Closing += OnMainWindowClosing;
    }

    public void RestoreFromTray()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(RestoreFromTray);
            return;
        }

        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    public void ExitApplication()
    {
        _isExitRequested = true;
        _vm.SaveScriptsNow();
        _vm.SaveSettings();
        _floatingWindow?.ForceCloseFromApp();
        _shortcutService.Dispose();
        _trayService.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyDarkTitleBar(hwnd);
        NativeMethods.ApplyRoundedCorners(hwnd);
        _shortcutService.AttachAndRegister(this, _vm.Settings.Shortcuts);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        RefreshPreviews();
        ApplyMainWindowPrivacy();
        UpdateTrayState();
        StartPreviewLoop();
    }

    private void OnMainWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExitRequested && _vm.Settings.General.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
            _vm.SaveScriptsNow();
            _vm.SaveSettings();
            return;
        }

        StopPreviewLoop();
        _vm.SaveScriptsNow();
        _vm.SaveSettings();
        _floatingWindow?.ForceCloseFromApp();
    }

    private void StartPreviewLoop()
    {
        if (_previewLoopActive) return;
        _previewClock.Restart();
        CompositionTarget.Rendering += OnPreviewRendering;
        _previewLoopActive = true;
    }

    private void StopPreviewLoop()
    {
        if (!_previewLoopActive) return;
        CompositionTarget.Rendering -= OnPreviewRendering;
        _previewClock.Stop();
        _previewLoopActive = false;
    }

    private void OnPreviewRendering(object? sender, EventArgs e)
    {
        var dt = _previewClock.Elapsed;
        _previewClock.Restart();

        if (_vm.IsScriptsActive)
            EditorLivePreview.SyncEngineLayout();
        if (_vm.IsTeleprompterActive)
            StudioPreview.SyncEngineLayout();

        _vm.PreviewEngine.Tick(dt);
    }

    private void RefreshPreviews()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(RefreshPreviews);
            return;
        }

        EditorLivePreview.RenderScript(_vm.SelectedScript?.Content, _vm.Settings.Appearance, _vm.Settings.Scrolling, isCompactPreview: true);
        StudioPreview.RenderScript(_vm.SelectedScript?.Content, _vm.Settings.Appearance, _vm.Settings.Scrolling, isCompactPreview: false);
    }

    private void UpdatePreviewPlayButtons()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(UpdatePreviewPlayButtons);
            return;
        }

        var st = _vm.PreviewEngine.State;
        bool running = st is TeleprompterState.Scrolling or TeleprompterState.Countdown or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay;
        EditorPreviewPlayBtn.Content = running ? "⏸ Pause" : "▶ Preview";
        StudioPreviewPlayBtn.Content = running ? "⏸ Pause" : "▶ Start Scroll";
    }

    private void OpenOrFocusFloatingTeleprompter()
    {
        if (_floatingWindow is null || !_floatingWindow.IsLoaded)
        {
            _floatingWindow = new TeleprompterWindow(_vm, _privacyService, _monitorService);
            _floatingWindow.Closed += (_, _) =>
            {
                _floatingWindow = null;
                _vm.IsTeleprompterOpen = false;
                UpdateTrayState();
            };
            _vm.IsTeleprompterOpen = true;
            _floatingWindow.Show();
        }
        else
        {
            _floatingWindow.RefreshFromViewModel();
            if (!_floatingWindow.IsVisible)
                _floatingWindow.Show();
            _floatingWindow.Activate();
        }

        UpdateTrayState();
    }

    private void ToggleFloatingTeleprompter()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(ToggleFloatingTeleprompter);
            return;
        }

        if (_floatingWindow is { IsVisible: true })
            _floatingWindow.Close();
        else
            OpenOrFocusFloatingTeleprompter();
    }

    private void TogglePrivateScreenMode()
    {
        bool next = !_vm.Settings.Privacy.PrivateScreenModeEnabled;
        _vm.Settings.Privacy.PrivateScreenModeEnabled = next;
        _vm.IsPrivateModeActive = next && PrivacyService.IsExcludeFromCaptureSupported();

        if (_floatingWindow is { IsLoaded: true })
            _floatingWindow.ApplyPrivacyState(next);

        _vm.SaveSettings();
        UpdateTrayState();
    }

    private void OnSettingsApplied()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnSettingsApplied);
            return;
        }

        _shortcutService.AttachAndRegister(this, _vm.Settings.Shortcuts);
        UpdateTrayState();
    }

    private void UpdateTrayState()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(UpdateTrayState);
            return;
        }

        bool isScrolling = _vm.FloatingEngine.State is TeleprompterState.Scrolling or TeleprompterState.Countdown or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay;
        _trayService.UpdateState(_floatingWindow is { IsVisible: true }, isScrolling, _vm.IsPrivateModeActive);
    }

    private void OnGlobalShortcut(ShortcutAction action)
    {
        Dispatcher.BeginInvoke(() =>
        {
            switch (action)
            {
                case ShortcutAction.StartScrolling:
                    if (_floatingWindow is null || !_floatingWindow.IsVisible)
                        OpenOrFocusFloatingTeleprompter();
                    _vm.FloatingEngine.Start();
                    break;
                case ShortcutAction.PauseResume:
                    if (_floatingWindow is null || !_floatingWindow.IsVisible)
                        OpenOrFocusFloatingTeleprompter();
                    _vm.FloatingEngine.TogglePause();
                    break;
                case ShortcutAction.Restart:
                    _vm.FloatingEngine.Restart(startAutomatically: false);
                    break;
                case ShortcutAction.TogglePrivateMode:
                    TogglePrivateScreenMode();
                    break;
            }
            UpdateTrayState();
        });
    }

    private void ApplyMainWindowPrivacy()
    {
        bool exclude = _vm.Settings.Privacy.ExcludeMainWindowFromCapture;
        var res = _privacyService.ApplyDisplayAffinity(this, exclude);
        MainWindowPrivacyStatusText.Text = res.Supported
            ? (res.IsExcludedFromCapture
                ? "Main Window Capture Affinity: WDA_EXCLUDEFROMCAPTURE (Excluded from Capture)"
                : "Main Window Capture Affinity: Normal (Visible in Capture)")
            : $"Main Window Capture Affinity: Unsupported ({res.StatusText})";
    }

    // Dashboard & Navigation Click Handlers
    private void NewStandupScript_Click(object sender, RoutedEventArgs e) => _vm.CreateNewScript(useStandupStructure: true);
    private void GoToScripts_Click(object sender, RoutedEventArgs e) => _vm.ActiveSection = AppSection.Scripts;
    private void GoToThemeStudio_Click(object sender, RoutedEventArgs e) => _vm.ActiveSection = AppSection.ThemeStudio;
    private void GoToTeleprompterStudio_Click(object sender, RoutedEventArgs e) => _vm.ActiveSection = AppSection.TeleprompterStudio;
    private void GoToPrivacy_Click(object sender, RoutedEventArgs e) => _vm.ActiveSection = AppSection.Privacy;
    private void UseStudioV1_Click(object sender, RoutedEventArgs e) => _vm.SetStudioVersion(TeleprompterStudioVersion.V1Original);
    private void UseStudioV2_Click(object sender, RoutedEventArgs e) => _vm.SetStudioVersion(TeleprompterStudioVersion.V2MidnightBlue);

    private void DashboardPresetCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _vm.SelectedPreset is null) return;
        _vm.LoadPresetIntoStudio(_vm.SelectedPreset, alsoApplyToTeleprompter: true);
    }

    private void DashboardEditScript_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is ScriptDocument doc)
            _vm.OpenScriptInEditor(doc);
    }

    private void DashboardPromptScript_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is ScriptDocument doc)
            _vm.OpenScriptInTeleprompter(doc);
    }

    private void DeleteScriptConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedScript is null) return;
        var result = System.Windows.MessageBox.Show(
            this,
            $"Delete script \"{_vm.SelectedScript.Title}\"? This cannot be undone.",
            "Delete Script",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
            _vm.DeleteSelectedScript();
    }

    // Editor Formatting Toolbar
    private void FormatH1_Click(object sender, RoutedEventArgs e) => PrefixCurrentLine("# ");
    private void FormatH2_Click(object sender, RoutedEventArgs e) => PrefixCurrentLine("## ");
    private void FormatBullet_Click(object sender, RoutedEventArgs e) => PrefixCurrentLine("- ");
    private void FormatNumbered_Click(object sender, RoutedEventArgs e) => PrefixCurrentLine("1. ");
    private void FormatBold_Click(object sender, RoutedEventArgs e) => WrapSelection("**", "**", "important point");
    private void FormatHighlight_Click(object sender, RoutedEventArgs e) => WrapSelection("==", "==", "key cue");

    private void PrefixCurrentLine(string prefix)
    {
        if (_vm.SelectedScript is null) return;
        string text = ScriptContentBox.Text;
        int caret = ScriptContentBox.CaretIndex;
        int lineStart = text.LastIndexOf('\n', Math.Max(0, caret - 1)) + 1;
        ScriptContentBox.Text = text.Insert(lineStart, prefix);
        ScriptContentBox.CaretIndex = caret + prefix.Length;
        ScriptContentBox.Focus();
    }

    private void WrapSelection(string left, string right, string placeholder)
    {
        if (_vm.SelectedScript is null) return;
        int start = ScriptContentBox.SelectionStart;
        int len = ScriptContentBox.SelectionLength;
        string selected = len > 0 ? ScriptContentBox.SelectedText : placeholder;
        string replacement = $"{left}{selected}{right}";
        ScriptContentBox.Text = ScriptContentBox.Text.Remove(start, len).Insert(start, replacement);
        ScriptContentBox.CaretIndex = start + replacement.Length;
        ScriptContentBox.Focus();
    }

    // Preview Transport Controls
    private void PreviewPlayPause_Click(object sender, RoutedEventArgs e) => _vm.PreviewEngine.TogglePause();
    private void PreviewRestart_Click(object sender, RoutedEventArgs e) => _vm.PreviewEngine.Restart(startAutomatically: false);
    private void PreviewPrev_Click(object sender, RoutedEventArgs e) => _vm.PreviewEngine.JumpToPreviousSection();
    private void PreviewNext_Click(object sender, RoutedEventArgs e) => _vm.PreviewEngine.JumpToNextSection();

    // Live Config Change Handlers
    private void LiveConfigSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        _vm.SaveSettings();
        _vm.LoadStudioDraftFromActiveSettings();
    }

    private void LiveConfigCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _vm.SaveSettings();
        _vm.LoadStudioDraftFromActiveSettings();
    }

    private void LiveConfigCheck_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _vm.SaveSettings();
        _vm.LoadStudioDraftFromActiveSettings();
    }

    private void LiveConfigColor_Changed(string _)
    {
        if (!IsLoaded) return;
        _vm.SaveSettings();
        _vm.LoadStudioDraftFromActiveSettings();
    }

    private void ShortcutText_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _vm.SaveSettings();
    }

    private void StartupCheck_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _vm.SyncWindowsStartupPreference();
    }

    private void RefreshMonitors_Click(object sender, RoutedEventArgs e) => _vm.RefreshMonitors();

    // Privacy Handlers
    private void PrivacySettingChanged_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _vm.IsPrivateModeActive = _vm.Settings.Privacy.PrivateScreenModeEnabled && PrivacyService.IsExcludeFromCaptureSupported();
        if (_floatingWindow is { IsLoaded: true })
            _floatingWindow.ApplyPrivacyState(_vm.Settings.Privacy.PrivateScreenModeEnabled);
        _vm.SaveSettings();
    }

    private void MainWindowPrivacyChanged_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        ApplyMainWindowPrivacy();
        _vm.SaveSettings();
    }

    private void RunPrivacyCaptureTest_Click(object sender, RoutedEventArgs e)
    {
        var swatchColor = System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB);
        var result = _privacyService.RunLiveCaptureVerification(this, swatchColor, PrivacyVerificationSwatch);

        PrivacyCapturePreviewImage.Source = result.CapturedImage;
        PrivacyTestSummaryText.Text = result.Summary;
        PrivacyTestSummaryText.Foreground = new SolidColorBrush(result.WindowExcludedFromCapture
            ? System.Windows.Media.Color.FromRgb(16, 185, 129)
            : System.Windows.Media.Color.FromRgb(245, 158, 11));
        PrivacyTestDetailText.Text = result.Details;
    }

    // Data Export / Import / Backup / Restore / Reset
    private void ExportScripts_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CueDesk Scripts (*.json)|*.json",
            FileName = $"CueDesk-Scripts-{DateTime.Now:yyyyMMdd}.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            _vm.Storage.ExportScripts(dlg.FileName, _vm.AllScripts);
            System.Windows.MessageBox.Show(this, "Scripts exported successfully.", "CueDesk Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ImportScripts_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "CueDesk JSON (*.json)|*.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                _vm.ImportScriptsFromFile(dlg.FileName);
                System.Windows.MessageBox.Show(this, "Scripts imported successfully.", "CueDesk Import", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(this, $"Import failed: {ex.Message}", "CueDesk Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void CreateBackup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CueDesk Backup (*.json)|*.json",
            FileName = $"CueDesk-Backup-{DateTime.Now:yyyyMMdd-HHmm}.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            _vm.Storage.CreateBackup(_vm.Settings, _vm.AllScripts, dlg.FileName);
            System.Windows.MessageBox.Show(this, "Full backup created successfully.", "CueDesk Backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "CueDesk Backup (*.json)|*.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                _vm.RestoreFullBackup(dlg.FileName);
                System.Windows.MessageBox.Show(this, "Backup restored successfully.", "CueDesk Restore", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(this, $"Restore failed: {ex.Message}", "CueDesk Restore Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ResetSettingsConfirm_Click(object sender, RoutedEventArgs e)
    {
        var res = System.Windows.MessageBox.Show(
            this,
            "Reset all CueDesk appearance, scroll, window, and shortcut settings to defaults? Your scripts will be preserved.",
            "Reset Settings",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (res == MessageBoxResult.Yes)
            _vm.ResetAllSettings();
    }
}
