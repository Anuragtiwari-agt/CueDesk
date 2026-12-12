using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using CueDesk.App.ViewModels;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Platform;
using CueDesk.Platform.Interop;

namespace CueDesk.App.Views;

public partial class TeleprompterWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly PrivacyService _privacyService;
    private readonly MultiMonitorService _monitorService;
    private readonly Stopwatch _frameClock = new();

    private bool _suppressLayoutSave;
    private bool _isRenderingHooked;
    private bool _closingFromApp;

    public TeleprompterWindow(MainViewModel vm, PrivacyService privacyService, MultiMonitorService monitorService)
    {
        InitializeComponent();
        _vm = vm;
        _privacyService = privacyService;
        _monitorService = monitorService;

        CanvasControl.AttachEngine(_vm.FloatingEngine);
        _vm.FloatingEngine.StateChanged += OnEngineStateChanged;
        _vm.ScriptOrAppearanceChanged += OnScriptOrAppearanceChanged;

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        LocationChanged += OnBoundsChanged;
        SizeChanged += OnBoundsChanged;
        Closing += OnClosing;
    }

    public void RefreshFromViewModel()
    {
        _suppressLayoutSave = true;
        try
        {
            var settings = _vm.Settings;
            ScriptTitleText.Text = _vm.SelectedScript?.Title ?? "CueDesk";
            QuickSpeedSlider.Value = settings.Scrolling.ScrollSpeed;

            Topmost = settings.WindowLayout.AlwaysOnTop;
            Opacity = settings.WindowLayout.WindowOpacity;
            ResizeMode = settings.WindowLayout.BorderlessMode || settings.WindowLayout.FullscreenMode || !settings.WindowLayout.ResizableMode
                ? ResizeMode.NoResize
                : ResizeMode.CanResizeWithGrip;

            bool useShadow = settings.WindowLayout.WindowShadowEnabled && !settings.WindowLayout.FullscreenMode;
            RootShadowContainer.Margin = useShadow ? new Thickness(10) : new Thickness(0);
            WindowShadowEffect.Opacity = useShadow ? 0.45 : 0.0;

            bool minimal = settings.WindowLayout.MinimalMode;
            TopToolbar.Visibility = minimal ? Visibility.Collapsed : Visibility.Visible;
            MinimalPill.Visibility = minimal ? Visibility.Visible : Visibility.Collapsed;

            var appearance = settings.Appearance.DeepClone();
            if (settings.WindowLayout.BorderlessMode)
                appearance.ShowBorder = false;
            if (!settings.WindowLayout.RoundedCornersEnabled)
                appearance.CornerRadius = 0;

            CanvasControl.RenderScript(_vm.SelectedScript?.Content, appearance, settings.Scrolling, isCompactPreview: false);
            ApplyLayoutBounds();
            ApplyClickThroughState();

            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                NativeMethods.SetWindowBlurBehind(
                    hwnd,
                    appearance.EnableBackgroundBlur && appearance.BackgroundMode == TeleprompterBackgroundMode.Transparent);

                // Ensure Private Screen Mode stays intact after any styling or DWM composition change
                ApplyPrivacyState(settings.Privacy.PrivateScreenModeEnabled);
            }
        }
        finally
        {
            _suppressLayoutSave = false;
        }
    }

    public void ApplyPrivacyState(bool enable)
    {
        var result = _privacyService.ApplyDisplayAffinity(this, enable);
        _vm.IsPrivateModeActive = result.IsExcludedFromCapture;

        if (!result.Supported)
        {
            PrivacyPillText.Text = "UNSUPPORTED OS";
            PrivacyPillText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 191, 36));
            MinimalPrivacyDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
            PrivacyPillButton.ToolTip = result.DetailMessage;
        }
        else if (result.IsExcludedFromCapture)
        {
            PrivacyPillText.Text = "PRIVATE ON";
            PrivacyPillText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(52, 211, 153));
            MinimalPrivacyDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            PrivacyPillButton.ToolTip = result.DetailMessage;
        }
        else
        {
            PrivacyPillText.Text = "VISIBLE";
            PrivacyPillText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 191, 36));
            MinimalPrivacyDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
            PrivacyPillButton.ToolTip = result.DetailMessage;
        }
    }

    public void ApplyClickThroughState()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        bool clickThrough = _vm.Settings.WindowLayout.ClickThroughEnabled;
        NativeMethods.SetClickThrough(hwnd, clickThrough);
        ClickThroughBtn.Opacity = clickThrough ? 1.0 : 0.72;
        ClickThroughBtn.ToolTip = clickThrough
            ? "Click-Through ACTIVE (disable from Main Window or Tray)"
            : "Enable Click-Through (Mouse Passthrough)";
    }

    public void ApplyLayoutBounds()
    {
        var bounds = _monitorService.CalculateBounds(_vm.Settings.WindowLayout, this);
        _suppressLayoutSave = true;
        try
        {
            Left = bounds.Left;
            Top = bounds.Top;
            Width = bounds.Width;
            Height = bounds.Height;
        }
        finally
        {
            _suppressLayoutSave = false;
        }
    }

    public void ForceCloseFromApp()
    {
        _closingFromApp = true;
        Close();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyDarkTitleBar(hwnd);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        RefreshFromViewModel();

        bool shouldPrivate = _vm.Settings.Privacy.AutoEnableOnTeleprompterOpen || _vm.Settings.Privacy.PrivateScreenModeEnabled;
        _vm.Settings.Privacy.PrivateScreenModeEnabled = shouldPrivate;
        ApplyPrivacyState(shouldPrivate);

        StartRenderLoop();
        OnEngineStateChanged();
    }

    private void StartRenderLoop()
    {
        if (_isRenderingHooked) return;
        _frameClock.Restart();
        CompositionTarget.Rendering += OnCompositionRendering;
        _isRenderingHooked = true;
    }

    private void StopRenderLoop()
    {
        if (!_isRenderingHooked) return;
        CompositionTarget.Rendering -= OnCompositionRendering;
        _frameClock.Stop();
        _isRenderingHooked = false;
    }

    private void OnCompositionRendering(object? sender, EventArgs e)
    {
        var elapsed = _frameClock.Elapsed;
        _frameClock.Restart();
        CanvasControl.SyncEngineLayout();
        _vm.FloatingEngine.Tick(elapsed);
    }

    private void OnScriptOrAppearanceChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(RefreshFromViewModel);
            return;
        }
        RefreshFromViewModel();
    }

    private void OnEngineStateChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnEngineStateChanged);
            return;
        }

        var st = _vm.FloatingEngine.State;
        _vm.FloatingEngineStateText = st.ToString();
        bool running = st is TeleprompterState.Scrolling or TeleprompterState.Countdown or TeleprompterState.ParagraphPause or TeleprompterState.LineDelay;
        PlayPauseBtn.Content = running ? "⏸ Pause" : "▶ Start";
        MinimalPlayBtn.Content = running ? "⏸" : "▶";
    }

    private void OnBoundsChanged(object? sender, EventArgs e)
    {
        if (_suppressLayoutSave || !IsLoaded || _vm.Settings.WindowLayout.FullscreenMode)
            return;

        _vm.Settings.WindowLayout.PositionPreset = TeleprompterPositionPreset.Custom;
        _vm.Settings.WindowLayout.WindowLeft = Left;
        _vm.Settings.WindowLayout.WindowTop = Top;
        _vm.Settings.WindowLayout.WindowWidth = Width;
        _vm.Settings.WindowLayout.WindowHeight = Height;
        _vm.SaveSettings();
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        StopRenderLoop();
        _vm.FloatingEngine.Pause();
        _vm.FloatingEngine.StateChanged -= OnEngineStateChanged;
        _vm.ScriptOrAppearanceChanged -= OnScriptOrAppearanceChanged;
        _vm.IsTeleprompterOpen = false;
        if (!_closingFromApp)
            _vm.SaveSettings();
    }

    private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && !_vm.Settings.WindowLayout.FullscreenMode)
            DragMove();
    }

    private void PlayPause_Click(object sender, RoutedEventArgs e) => _vm.FloatingEngine.TogglePause();
    private void Restart_Click(object sender, RoutedEventArgs e) => _vm.FloatingEngine.Restart(startAutomatically: false);
    private void PrevSection_Click(object sender, RoutedEventArgs e) => _vm.FloatingEngine.JumpToPreviousSection();
    private void NextSection_Click(object sender, RoutedEventArgs e) => _vm.FloatingEngine.JumpToNextSection();

    private void PrivacyPillButton_Click(object sender, RoutedEventArgs e)
    {
        bool next = !_vm.Settings.Privacy.PrivateScreenModeEnabled;
        _vm.Settings.Privacy.PrivateScreenModeEnabled = next;
        ApplyPrivacyState(next);
        _vm.SaveSettings();
    }

    private void QuickSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressLayoutSave || !IsLoaded) return;
        _vm.Settings.Scrolling.ScrollSpeed = e.NewValue;
        _vm.SaveSettings();
    }

    private void IncreaseFont_Click(object sender, RoutedEventArgs e)
    {
        _vm.Settings.Appearance.FontSize = Math.Clamp(_vm.Settings.Appearance.FontSize + 2, 14, 72);
        _vm.SaveSettings();
    }

    private void DecreaseFont_Click(object sender, RoutedEventArgs e)
    {
        _vm.Settings.Appearance.FontSize = Math.Clamp(_vm.Settings.Appearance.FontSize - 2, 14, 72);
        _vm.SaveSettings();
    }

    private void ClickThrough_Click(object sender, RoutedEventArgs e)
    {
        _vm.Settings.WindowLayout.ClickThroughEnabled = !_vm.Settings.WindowLayout.ClickThroughEnabled;
        ApplyClickThroughState();
        _vm.SaveSettings();
    }

    private void Minimal_Click(object sender, RoutedEventArgs e)
    {
        _vm.Settings.WindowLayout.MinimalMode = !_vm.Settings.WindowLayout.MinimalMode;
        RefreshFromViewModel();
        _vm.SaveSettings();
    }

    private void Fullscreen_Click(object sender, RoutedEventArgs e)
    {
        _vm.Settings.WindowLayout.FullscreenMode = !_vm.Settings.WindowLayout.FullscreenMode;
        RefreshFromViewModel();
        _vm.SaveSettings();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var shortcuts = _vm.Settings.Shortcuts;
        if (ShortcutService.MatchesKeyEvent(shortcuts.ScrollUp, e))
        {
            _vm.FloatingEngine.ManualScroll(-42);
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.ScrollDown, e))
        {
            _vm.FloatingEngine.ManualScroll(42);
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.IncreaseFontSize, e))
        {
            IncreaseFont_Click(sender, e);
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.DecreaseFontSize, e))
        {
            DecreaseFont_Click(sender, e);
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.ExitFullscreen, e))
        {
            if (_vm.Settings.WindowLayout.FullscreenMode)
            {
                _vm.Settings.WindowLayout.FullscreenMode = false;
                RefreshFromViewModel();
                _vm.SaveSettings();
                e.Handled = true;
            }
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.StartScrolling, e))
        {
            _vm.FloatingEngine.Start();
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.PauseResume, e))
        {
            _vm.FloatingEngine.TogglePause();
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.Restart, e))
        {
            _vm.FloatingEngine.Restart(startAutomatically: false);
            e.Handled = true;
        }
        else if (ShortcutService.MatchesKeyEvent(shortcuts.TogglePrivateMode, e))
        {
            PrivacyPillButton_Click(sender, e);
            e.Handled = true;
        }
    }
}
