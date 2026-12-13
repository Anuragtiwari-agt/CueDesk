using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CueDesk.App.ViewModels;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;

namespace CueDesk.App.Views;

public partial class TeleprompterStudioView : System.Windows.Controls.UserControl
{
    private readonly Stopwatch _clock = new();
    private bool _renderHooked;
    private bool _suppressUiEvents;
    private string _sampleTag = "active";

    public TeleprompterStudioView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => StartRenderLoop();
        Unloaded += (_, _) => StopRenderLoop();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldVm)
        {
            oldVm.StudioDraftChanged -= RefreshPreview;
            oldVm.StudioPreviewEngine.StateChanged -= UpdatePlayButton;
        }

        if (e.NewValue is MainViewModel newVm)
        {
            StudioCanvas.AttachEngine(newVm.StudioPreviewEngine);
            newVm.StudioDraftChanged += RefreshPreview;
            newVm.StudioPreviewEngine.StateChanged += UpdatePlayButton;
            RefreshPreview();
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

            // Proportionally scale preview box to represent configured WindowWidth x WindowHeight
            double maxBoxW = 620;
            double maxBoxH = 410;
            double scale = Math.Min(maxBoxW / Math.Max(320, win.WindowWidth), maxBoxH / Math.Max(160, win.WindowHeight));
            scale = Math.Clamp(scale, 0.25, 1.0);
            PreviewShadowWrapper.Width = Math.Max(260, win.WindowWidth * scale);
            PreviewShadowWrapper.Height = Math.Max(150, win.WindowHeight * scale);
            PreviewShadowWrapper.Opacity = win.WindowOpacity;
            PreviewShadowEffect.Opacity = win.WindowShadowEnabled ? 0.48 : 0.0;

            LiveDimensionBadge.Text = $"{win.WindowWidth:0} × {win.WindowHeight:0} px ({win.SizePreset})";
            SpeedReadoutText.Text = $"{scr.ScrollSpeed:0} px/s · {scr.ReadingSpeedWpm} WPM · {scr.ScrollEasing}";

            string content = ResolvePreviewContent();
            StudioCanvas.RenderScript(content, renderApp, scr, isCompactPreview: true);
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private string ResolvePreviewContent() => _sampleTag switch
    {
        "standup" => ScriptParser.BuildStandupTemplate(),
        "client" => """
            # Executive Summary
            Thank you all for joining today's review. We hit ==99.94% uptime== across Q4 and shipped the unified analytics export ahead of schedule.

            # Key Deliverables
            1. **Self-service workspace backups** with automatic atomic recovery.
            2. **Real-time privacy exclusion** verified across Windows display capture.

            # Next Milestone
            - Final stakeholder sign-off by Friday so engineering can begin rollout on Monday.
            """,
        "tech" => """
            # System Architecture Overview
            Our rendering pipeline decouples the deterministic **teleprompter state machine** from the 60 FPS compositor loop.

            # Key Performance Notes
            - Scripts exceeding 5,000 words parse and simulate in under ==50 milliseconds==.
            - Background translucency and text opacity are layered independently for crisp legibility.
            """,
        _ => Vm?.SelectedScript?.Content ?? ScriptParser.BuildStandupTemplate()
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
        StudioCanvas.SyncEngineLayout();
        Vm.StudioPreviewEngine.Tick(dt);
    }

    private void UpdatePlayButton()
    {
        if (Vm is null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(UpdatePlayButton);
            return;
        }
        var st = Vm.StudioPreviewEngine.State;
        bool running = st is TeleprompterState.Scrolling or TeleprompterState.Countdown or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay;
        StudioPlayBtn.Content = running ? "⏸ Pause" : "▶ Live Scroll";
    }

    private void NotifyDraft()
    {
        if (_suppressUiEvents || !IsLoaded) return;
        Vm?.NotifyStudioDraftEdited();
    }

    private void DraftChanged_Slider(object sender, RoutedPropertyChangedEventArgs<double> e) => NotifyDraft();
    private void DraftChanged_Combo(object sender, SelectionChangedEventArgs e) => NotifyDraft();
    private void DraftChanged_Click(object sender, RoutedEventArgs e) => NotifyDraft();
    private void DraftChanged_LostFocus(object sender, RoutedEventArgs e) => NotifyDraft();
    private void DraftChanged_Color(string _) => NotifyDraft();

    private void WindowSizeSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm is null) return;
        Vm.StudioWindowLayout.SizePreset = TeleprompterSizePreset.Custom;
        Vm.NotifyStudioDraftEdited();
    }

    private void SizePreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm is null) return;
        switch (Vm.StudioWindowLayout.SizePreset)
        {
            case TeleprompterSizePreset.Compact:
                Vm.StudioWindowLayout.WindowWidth = 520;
                Vm.StudioWindowLayout.WindowHeight = 240;
                break;
            case TeleprompterSizePreset.Standard:
                Vm.StudioWindowLayout.WindowWidth = 780;
                Vm.StudioWindowLayout.WindowHeight = 360;
                break;
            case TeleprompterSizePreset.Wide:
                Vm.StudioWindowLayout.WindowWidth = 1080;
                Vm.StudioWindowLayout.WindowHeight = 340;
                break;
            case TeleprompterSizePreset.FullWidth:
                Vm.StudioWindowLayout.WindowWidth = 1600;
                Vm.StudioWindowLayout.WindowHeight = 300;
                break;
        }
        Vm.NotifyStudioDraftEdited();
    }

    private void QuickPresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || !IsLoaded || Vm?.SelectedPreset is null) return;
        Vm.LoadPresetIntoStudio(Vm.SelectedPreset, alsoApplyToTeleprompter: false);
    }

    private void SampleScriptCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SampleScriptCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            _sampleTag = tag;
            RefreshPreview();
        }
    }

    private void PlayPause_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.TogglePause();
    private void ResetPreview_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.Restart(startAutomatically: false);
    private void PrevSection_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.JumpToPreviousSection();
    private void NextSection_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.JumpToNextSection();
    private void TestReadingSpeed_Click(object sender, RoutedEventArgs e) => Vm?.StudioPreviewEngine.Restart(startAutomatically: true);
    private void SwitchToV2_Click(object sender, RoutedEventArgs e) => Vm?.SetStudioVersion(TeleprompterStudioVersion.V2MidnightBlue);

    private void PickBackgroundImage_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Images (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true)
        {
            Vm.StudioAppearance.BackgroundImagePath = dlg.FileName;
            Vm.StudioAppearance.BackgroundMode = TeleprompterBackgroundMode.Image;
            Vm.NotifyStudioDraftEdited();
        }
    }

    private void ClearBackgroundImage_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        Vm.StudioAppearance.BackgroundImagePath = null;
        if (Vm.StudioAppearance.BackgroundMode == TeleprompterBackgroundMode.Image)
            Vm.StudioAppearance.BackgroundMode = TeleprompterBackgroundMode.Solid;
        Vm.NotifyStudioDraftEdited();
    }

    private void SaveAsPreset_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        string defaultName = $"My Setup {Vm.TeleprompterPresets.Count(p => !p.IsBuiltIn) + 1}";
        string? name = PromptForName("Save Teleprompter Preset", "Enter a name for this teleprompter preset:", defaultName);
        if (!string.IsNullOrWhiteSpace(name))
            Vm.SaveStudioAsPreset(name, "User Preset");
    }

    private void SaveAsCustomTheme_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;
        string defaultName = $"Teleprompter Theme {Vm.TeleprompterPresets.Count(p => !p.IsBuiltIn) + 1}";
        string? name = PromptForName("Save as Teleprompter Theme", "Enter a name for this custom teleprompter theme:", defaultName);
        if (!string.IsNullOrWhiteSpace(name))
            Vm.SaveStudioAsPreset(name, "Custom Theme");
    }

    private void LoadPresetItem_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && Vm is not null)
            Vm.LoadPresetIntoStudio(preset, alsoApplyToTeleprompter: false);
    }

    private void DuplicatePresetItem_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TeleprompterPreset preset && Vm is not null)
        {
            Vm.SelectedPreset = preset;
            Vm.DuplicateSelectedPreset();
        }
    }

    private string? PromptForName(string title, string prompt, string defaultValue)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 380,
            Height = 170,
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
        var okBtn = new System.Windows.Controls.Button { Content = "Save", IsDefault = true, Style = (Style)FindResource("PrimaryButtonStyle"), Padding = new Thickness(14, 6, 14, 6) };
        okBtn.Click += (_, _) => dialog.DialogResult = true;
        btns.Children.Add(cancelBtn);
        btns.Children.Add(okBtn);
        panel.Children.Add(btns);

        dialog.Content = panel;
        box.Focus();
        return dialog.ShowDialog() == true ? box.Text.Trim() : null;
    }
}
