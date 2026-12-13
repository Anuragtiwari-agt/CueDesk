using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CueDesk.App.ViewModels;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;

namespace CueDesk.App.Views;

public partial class TeleprompterStudioV2View : System.Windows.Controls.UserControl
{
    private readonly Stopwatch _clock = new();
    private bool _renderHooked;
    private bool _suppressUiEvents;
    private string _sampleTag = "active";
    private string _previewMode = "floating";

    public TeleprompterStudioV2View()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) =>
        {
            SyncVersionCombo();
            StartRenderLoop();
        };
        Unloaded += (_, _) => StopRenderLoop();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldVm)
        {
            oldVm.StudioDraftChanged -= RefreshPreview;
            oldVm.StudioPreviewEngine.StateChanged -= UpdatePlayUi;
        }

        if (e.NewValue is MainViewModel newVm)
        {
            V2LiveCanvas.AttachEngine(newVm.StudioPreviewEngine);
            newVm.StudioDraftChanged += RefreshPreview;
            newVm.StudioPreviewEngine.StateChanged += UpdatePlayUi;
            SyncVersionCombo();
            RefreshPreview();
        }
    }

    public void SyncVersionCombo()
    {
        if (Vm is null) return;
        _suppressUiEvents = true;
        try
        {
            string targetTag = Vm.Settings.StudioVersion == TeleprompterStudioVersion.V1Original
                ? "V1Original"
                : "V2MidnightBlue";
            foreach (ComboBoxItem item in VersionSwitcherCombo.Items)
            {
                if (string.Equals(item.Tag?.ToString(), targetTag, StringComparison.Ordinal))
                {
                    VersionSwitcherCombo.SelectedItem = item;
                    break;
                }
            }
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    public void RefreshPreview()
    {
        if (Vm is null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(RefreshPreview);
            return;
        }

        _suppressUiEvents = true;
        try
        {
            var app = Vm.StudioAppearance;
            var scr = Vm.StudioScrolling;
            var win = Vm.StudioWindowLayout;

            var renderApp = app.DeepClone();
            if (win.BorderlessMode) renderApp.ShowBorder = false;
            if (!win.RoundedCornersEnabled) renderApp.CornerRadius = 0;

            double maxBoxW = _previewMode == "compact" ? 420 : 620;
            double maxBoxH = _previewMode == "compact" ? 260 : 410;
            double scale = Math.Min(maxBoxW / Math.Max(320, win.WindowWidth), maxBoxH / Math.Max(160, win.WindowHeight));
            scale = Math.Clamp(scale, 0.25, 1.0);

            V2PreviewFrameWrapper.Width = _previewMode == "fullscreen" ? double.NaN : Math.Max(260, win.WindowWidth * scale);
            V2PreviewFrameWrapper.Height = _previewMode == "fullscreen" ? double.NaN : Math.Max(150, win.WindowHeight * scale);
            V2PreviewFrameWrapper.HorizontalAlignment = _previewMode == "fullscreen" ? System.Windows.HorizontalAlignment.Stretch : System.Windows.HorizontalAlignment.Center;
            V2PreviewFrameWrapper.VerticalAlignment = _previewMode == "fullscreen" ? System.Windows.VerticalAlignment.Stretch : System.Windows.VerticalAlignment.Center;
            V2PreviewFrameWrapper.Opacity = win.WindowOpacity;
            V2PreviewShadow.Opacity = win.WindowShadowEnabled ? 0.48 : 0.0;

            string content = ResolveSampleContent();
            var est = ReadingTimeEstimator.Estimate(content, scr);
            V2ReadingTimerLabel.Text = $"{est.FormattedDuration} · {win.WindowWidth:0}×{win.WindowHeight:0}";

            V2LiveCanvas.RenderScript(content, renderApp, scr, isCompactPreview: true);
            UpdateSectionBadge();
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private string ResolveSampleContent() => _sampleTag switch
    {
        "standup" => ScriptParser.BuildV2StandupTemplate(),
        "client" => """
            # Opening Remarks
            Thank you for joining today's milestone review. Our release candidate achieved ==zero regressions== across automated testing.

            # Delivery Highlights
            - Completed **CueDesk Midnight Blue V2** with live appearance & cadence controls.
            - Verified screen-capture exclusion remains active after theme and opacity updates.

            # Next Steps
            - Finalize Q1 rollout timeline with engineering leadership.
            """,
        _ => Vm?.SelectedScript?.Content ?? ScriptParser.BuildV2StandupTemplate()
    };

    private void StartRenderLoop()
    {
        if (_renderHooked) return;
        _clock.Restart();
        CompositionTarget.Rendering += OnRenderTick;
        _renderHooked = true;
    }

    private void StopRenderLoop()
    {
        if (!_renderHooked) return;
        CompositionTarget.Rendering -= OnRenderTick;
        _clock.Stop();
        _renderHooked = false;
    }

    private void OnRenderTick(object? sender, EventArgs e)
    {
        if (Vm is null || !IsVisible) return;
        var dt = _clock.Elapsed;
        _clock.Restart();
        V2LiveCanvas.SyncEngineLayout();
        Vm.StudioPreviewEngine.Tick(dt);
        UpdateSectionBadge();
    }

    private void UpdateSectionBadge()
    {
        if (Vm is null) return;
        var eng = Vm.StudioPreviewEngine;
        V2SectionCounterBadge.Text = eng.TotalSectionsCount > 0
            ? $"Section {Math.Max(1, eng.ActiveSectionNumber)} / {eng.TotalSectionsCount}"
            : "Live Preview";
    }

    private void UpdatePlayUi()
    {
        if (Vm is null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(UpdatePlayUi);
            return;
        }
        var st = Vm.StudioPreviewEngine.State;
        bool running = st is TeleprompterState.Scrolling or TeleprompterState.Countdown or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay;
        V2PreviewPlayBtn.Content = running ? "⏸ Pause" : "▶ Scroll";
    }

    private void NotifyDraft()
    {
        if (_suppressUiEvents || !IsLoaded) return;
        Vm?.NotifyStudioDraftEdited();
    }

    // Header Actions
    private void VersionSwitcherCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm is null) return;
        if (VersionSwitcherCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            var version = tag == "V1Original"
                ? TeleprompterStudioVersion.V1Original
                : TeleprompterStudioVersion.V2MidnightBlue;
            Vm.SetStudioVersion(version);
        }
    }

    private void ApplyToTeleprompter_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        Vm.ApplyStudioDraftToTeleprompter();
        V2SavedIndicatorText.Text = $"✓ Applied at {DateTime.Now:HH:mm:ss}";
    }

    private void SaveAsPreset_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        string? name = PromptInput("Save Teleprompter Preset", "Preset name:", $"Preset {Vm.TeleprompterPresets.Count(p => !p.IsBuiltIn) + 1}");
        if (!string.IsNullOrWhiteSpace(name))
            Vm.SaveStudioAsPreset(name, "User Preset");
    }

    private void SaveAsTheme_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        string? name = PromptInput("Save as Teleprompter Theme", "Theme name:", $"Custom Theme {Vm.TeleprompterPresets.Count(p => !p.IsBuiltIn) + 1}");
        if (!string.IsNullOrWhiteSpace(name))
            Vm.SaveStudioAsPreset(name, "Custom Theme");
    }

    // Top Tab Navigation (preserves unsaved changes)
    private void V2TopTab_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        EditorPreviewTabPanel.Visibility = TabEditorPreview.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ThemesTabPanel.Visibility = TabThemes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PresetsTabPanel.Visibility = TabPresets.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // Right Column Appearance Sub-Tabs
    private void AppSubTab_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        V2TypographyPanel.Visibility = AppTabTypography.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        V2BackgroundPanel.Visibility = AppTabBackground.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        V2WindowPanel.Visibility = AppTabWindow.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        V2LayoutPanel.Visibility = AppTabLayout.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // Left Script Editor Formatting & Options
    private void MoreScriptOptionsBtn_Click(object sender, RoutedEventArgs e)
    {
        if (MoreScriptOptionsBtn.ContextMenu is not null)
        {
            MoreScriptOptionsBtn.ContextMenu.PlacementTarget = MoreScriptOptionsBtn;
            MoreScriptOptionsBtn.ContextMenu.IsOpen = true;
        }
    }

    private void MenuDuplicateScript_Click(object sender, RoutedEventArgs e) => Vm?.DuplicateSelectedScript();
    private void MenuSaveScript_Click(object sender, RoutedEventArgs e) => Vm?.SaveScriptsNow();

    private void MenuRenameScript_Click(object sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedScript is null) return;
        string? name = PromptInput("Rename Script", "New script title:", Vm.SelectedTitle);
        if (!string.IsNullOrWhiteSpace(name))
            Vm.SelectedTitle = name;
    }

    private void MenuDeleteScript_Click(object sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedScript is null) return;
        var res = System.Windows.MessageBox.Show(Window.GetWindow(this), $"Delete \"{Vm.SelectedScript.Title}\"?", "Delete Script", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (res == MessageBoxResult.Yes)
            Vm.DeleteSelectedScript();
    }

    private void FmtBold_Click(object sender, RoutedEventArgs e) => WrapSelection("**", "**", "bold point");
    private void FmtItalic_Click(object sender, RoutedEventArgs e) => WrapSelection("*", "*", "emphasis");
    private void FmtUnderline_Click(object sender, RoutedEventArgs e) => WrapSelection("__", "__", "underlined note");
    private void FmtBullet_Click(object sender, RoutedEventArgs e) => PrefixLine("- ");
    private void FmtNumbered_Click(object sender, RoutedEventArgs e) => PrefixLine("1. ");
    private void FmtUndo_Click(object sender, RoutedEventArgs e) => V2ScriptEditorBox.Undo();
    private void FmtRedo_Click(object sender, RoutedEventArgs e) => V2ScriptEditorBox.Redo();

    private void FmtAlignCycle_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        Vm.StudioAppearance.TextAlignment = Vm.StudioAppearance.TextAlignment switch
        {
            TeleprompterAlignment.Left => TeleprompterAlignment.Center,
            TeleprompterAlignment.Center => TeleprompterAlignment.Right,
            TeleprompterAlignment.Right => TeleprompterAlignment.Justify,
            _ => TeleprompterAlignment.Left
        };
        Vm.NotifyStudioDraftEdited();
    }

    private void FmtLink_Click(object sender, RoutedEventArgs e)
    {
        string selected = V2ScriptEditorBox.SelectionLength > 0 ? V2ScriptEditorBox.SelectedText : "reference link";
        string? url = PromptInput("Insert Link", "Enter link URL:", "https://");
        if (string.IsNullOrWhiteSpace(url)) return;

        int start = V2ScriptEditorBox.SelectionStart;
        int len = V2ScriptEditorBox.SelectionLength;
        string replacement = $"[{selected}]({url})";
        V2ScriptEditorBox.Text = V2ScriptEditorBox.Text.Remove(start, len).Insert(start, replacement);
        V2ScriptEditorBox.CaretIndex = start + replacement.Length;
        V2ScriptEditorBox.Focus();
    }

    private void InsertNamedSection_Click(object sender, RoutedEventArgs e)
    {
        if (Vm?.SelectedScript is null || (sender as FrameworkElement)?.Tag is not string heading) return;
        string snippet = ScriptParser.BuildSectionSnippet(heading);
        Vm.SelectedContent = string.IsNullOrWhiteSpace(Vm.SelectedContent)
            ? snippet.TrimStart()
            : $"{Vm.SelectedContent.TrimEnd()}\n{snippet}";
    }

    private void PrefixLine(string prefix)
    {
        if (Vm?.SelectedScript is null) return;
        string text = V2ScriptEditorBox.Text;
        int caret = V2ScriptEditorBox.CaretIndex;
        int lineStart = text.LastIndexOf('\n', Math.Max(0, caret - 1)) + 1;
        V2ScriptEditorBox.Text = text.Insert(lineStart, prefix);
        V2ScriptEditorBox.CaretIndex = caret + prefix.Length;
        V2ScriptEditorBox.Focus();
    }

    private void WrapSelection(string left, string right, string placeholder)
    {
        if (Vm?.SelectedScript is null) return;
        int start = V2ScriptEditorBox.SelectionStart;
        int len = V2ScriptEditorBox.SelectionLength;
        string selected = len > 0 ? V2ScriptEditorBox.SelectedText : placeholder;
        string replacement = $"{left}{selected}{right}";
        V2ScriptEditorBox.Text = V2ScriptEditorBox.Text.Remove(start, len).Insert(start, replacement);
        V2ScriptEditorBox.CaretIndex = start + replacement.Length;
        V2ScriptEditorBox.Focus();
    }

    // Preview & Bottom Control Bar Handlers
    private void V2PreviewModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (V2PreviewModeCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            _previewMode = tag;
            if (tag == "fullscreen" && Vm is not null)
            {
                Vm.StudioWindowLayout.FullscreenMode = true;
                Vm.ApplyStudioDraftToTeleprompter();
                Vm.QuickStart();
            }
            RefreshPreview();
        }
    }

    private void OpenFullscreenPreview_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        Vm.StudioWindowLayout.FullscreenMode = true;
        Vm.ApplyStudioDraftToTeleprompter();
        Vm.QuickStart();
    }

    private void V2SampleScriptCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (V2SampleScriptCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            _sampleTag = tag;
            RefreshPreview();
        }
    }

    private void V2PlayPause_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.TogglePause();
    private void V2RestartPreview_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.Restart(startAutomatically: false);
    private void V2PrevSection_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.JumpToPreviousSection();
    private void V2NextSection_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.JumpToNextSection();
    private void V2SimulateSpeed_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.Restart(startAutomatically: true);

    private void V2BottomStart_Click(object sender, RoutedEventArgs e)
    {
        Vm?.StudioPreviewEngine.Start();
        if (Vm?.IsTeleprompterOpen == true)
            Vm.FloatingEngine.Start();
    }

    private void V2BottomPause_Click(object sender, RoutedEventArgs e)
    {
        Vm?.StudioPreviewEngine.TogglePause();
        if (Vm?.IsTeleprompterOpen == true)
            Vm.FloatingEngine.TogglePause();
    }

    private void V2BottomRestart_Click(object sender, RoutedEventArgs e)
    {
        Vm?.StudioPreviewEngine.Restart(startAutomatically: false);
        if (Vm?.IsTeleprompterOpen == true)
            Vm.FloatingEngine.Restart(startAutomatically: false);
    }

    private void ScrollOptionsBtn_Click(object sender, RoutedEventArgs e) => CadencePopup.IsOpen = !CadencePopup.IsOpen;

    private void V2BottomPresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm?.SelectedPreset is null) return;
        Vm.LoadPresetIntoStudio(Vm.SelectedPreset, alsoApplyToTeleprompter: false);
    }

    // Draft Binding Events
    private void V2DraftSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => NotifyDraft();
    private void V2DraftCombo_Changed(object sender, SelectionChangedEventArgs e) => NotifyDraft();
    private void V2DraftCheck_Click(object sender, RoutedEventArgs e) => NotifyDraft();
    private void V2DraftColor_Changed(string _) => NotifyDraft();

    private void V2WindowSize_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm is null) return;
        Vm.StudioWindowLayout.SizePreset = TeleprompterSizePreset.Custom;
        Vm.NotifyStudioDraftEdited();
    }

    // Themes Tab Handlers
    private void OpenFullThemeStudio_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not null) Vm.ActiveSection = AppSection.ThemeStudio;
    }

    private void V2ApplyThemeCard_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is AppTheme theme && Vm is not null)
        {
            Vm.SelectedTheme = theme;
            Vm.ApplyDraftTheme();
        }
    }

    private void V2DuplicateThemeCard_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is AppTheme theme && Vm is not null)
        {
            Vm.SelectedTheme = theme;
            Vm.DuplicateSelectedTheme();
            Vm.ActiveSection = AppSection.ThemeStudio;
        }
    }

    // Presets Tab Handlers
    private void QuickCardLoadByName_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string name && Vm is not null)
        {
            var match = Vm.TeleprompterPresets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                Vm.LoadPresetIntoStudio(match, alsoApplyToTeleprompter: false);
                TabEditorPreview.IsChecked = true;
            }
        }
    }

    private void PresetLoadRow_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && Vm is not null)
        {
            Vm.LoadPresetIntoStudio(preset, alsoApplyToTeleprompter: false);
            TabEditorPreview.IsChecked = true;
        }
    }

    private void PresetDuplicateRow_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && Vm is not null)
        {
            Vm.SelectedPreset = preset;
            Vm.DuplicateSelectedPreset();
        }
    }

    private void PresetRenameRow_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && !preset.IsBuiltIn && Vm is not null)
        {
            string? next = PromptInput("Rename Preset", "Enter new preset name:", preset.Name);
            if (!string.IsNullOrWhiteSpace(next))
                Vm.RenamePreset(preset, next);
        }
    }

    private void PresetDeleteRow_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && !preset.IsBuiltIn && Vm is not null)
        {
            var res = System.Windows.MessageBox.Show(Window.GetWindow(this), $"Delete custom preset \"{preset.Name}\"?", "Delete Preset", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                Vm.SelectedPreset = preset;
                Vm.DeleteSelectedPreset();
            }
        }
    }

    private void RestoreBuiltInPresets_Click(object sender, RoutedEventArgs e) => Vm?.RestoreBuiltInPresets();

    private string? PromptInput(string title, string prompt, string defaultValue)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 390,
            Height = 175,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            ResizeMode = ResizeMode.NoResize,
            Background = (System.Windows.Media.Brush)FindResource("BgCardBrush"),
            Foreground = (System.Windows.Media.Brush)FindResource("TextPrimaryBrush")
        };

        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 8), FontSize = 13 });
        var box = new System.Windows.Controls.TextBox { Text = defaultValue, Margin = new Thickness(0, 0, 0, 14) };
        box.SelectAll();
        panel.Children.Add(box);

        var btns = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
        var cancelBtn = new System.Windows.Controls.Button { Content = "Cancel", IsCancel = true, Style = (Style)FindResource("SecondaryButtonStyle"), Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 6, 12, 6) };
        var okBtn = new System.Windows.Controls.Button { Content = "Confirm", IsDefault = true, Style = (Style)FindResource("PrimaryButtonStyle"), Padding = new Thickness(14, 6, 14, 6) };
        okBtn.Click += (_, _) => dialog.DialogResult = true;
        btns.Children.Add(cancelBtn);
        btns.Children.Add(okBtn);
        panel.Children.Add(btns);

        dialog.Content = panel;
        box.Focus();
        return dialog.ShowDialog() == true ? box.Text.Trim() : null;
    }
}
