using System.Windows;
using System.Windows.Media;
using CueDesk.Core.Models;
using CueDesk.Platform;
using Xunit;

namespace CueDesk.Tests;

public sealed class PlatformIntegrationTests
{
    [Fact]
    public void ShortcutService_ParsesDefaultsAndFlagsMeetingConflicts()
    {
        Assert.True(ShortcutService.TryParseShortcut("Ctrl+OemPlus", out var mods, out var key));
        Assert.Equal(System.Windows.Input.ModifierKeys.Control, mods);
        Assert.Equal(System.Windows.Input.Key.OemPlus, key);

        Assert.Null(ShortcutService.CheckMeetingConflict("F5"));
        Assert.Null(ShortcutService.CheckMeetingConflict("F8"));
        Assert.NotNull(ShortcutService.CheckMeetingConflict("Alt+A"));
        Assert.NotNull(ShortcutService.CheckMeetingConflict("Ctrl+Shift+M"));
        Assert.NotNull(ShortcutService.CheckMeetingConflict("Ctrl+D"));
    }

    [Fact]
    public void MultiMonitorService_ClampsOffscreenWindowBackOntoDisplay()
    {
        var svc = new MultiMonitorService();
        var monitors = svc.GetMonitors();
        Assert.NotEmpty(monitors);

        var offscreen = new Rect(-99999, -99999, 600, 320);
        var clamped = svc.ClampToVisibleScreen(offscreen);
        Assert.Contains(monitors, m => m.WorkingAreaDip.IntersectsWith(clamped));
    }

    [Fact]
    public void PrivacyService_LiveCaptureVerification_ExcludesAllowsTransparencyWpfWindow()
    {
        if (!PrivacyService.IsExcludeFromCaptureSupported())
            return; // Test validates live Windows 10 2004+ / Windows 11 capture exclusion

        Exception? threadEx = null;
        PrivacyCaptureTestResult? excludedResult = null;
        PrivacyCaptureTestResult? visibleResult = null;
        PrivacyApplyResult? applyOnResult = null;
        PrivacyApplyResult? applyOffResult = null;

        var thread = new Thread(() =>
        {
            try
            {
                var swatch = new System.Windows.Controls.Border
                {
                    Width = 220,
                    Height = 140,
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB))
                };

                var win = new Window
                {
                    Width = 300,
                    Height = 200,
                    Left = 140,
                    Top = 140,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = System.Windows.Media.Brushes.Transparent,
                    Topmost = true,
                    ShowInTaskbar = false,
                    Content = swatch
                };

                var privacy = new PrivacyService();
                win.Show();
                win.UpdateLayout();

                // Pump dispatcher briefly so DWM presents the frame
                WaitDispatcher(150);

                // 1) Enable WDA_EXCLUDEFROMCAPTURE and verify exclusion via GDI CopyFromScreen
                applyOnResult = privacy.ApplyDisplayAffinity(win, excludeFromCapture: true);
                WaitDispatcher(150);
                excludedResult = privacy.RunLiveCaptureVerification(
                    win,
                    System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB),
                    swatch);

                // 2) Disable WDA_EXCLUDEFROMCAPTURE and verify window is captured again
                applyOffResult = privacy.ApplyDisplayAffinity(win, excludeFromCapture: false);
                WaitDispatcher(150);
                visibleResult = privacy.RunLiveCaptureVerification(
                    win,
                    System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB),
                    swatch);

                win.Close();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(threadEx);
        Assert.NotNull(applyOnResult);
        Assert.True(applyOnResult!.Success, applyOnResult.DetailMessage);
        Assert.True(applyOnResult.IsExcludedFromCapture);

        Assert.NotNull(excludedResult);
        Assert.True(excludedResult!.CaptureSucceeded, excludedResult.Details);
        Assert.True(excludedResult.WindowExcludedFromCapture, excludedResult.Details);

        Assert.NotNull(applyOffResult);
        Assert.True(applyOffResult!.Success);
        Assert.False(applyOffResult.IsExcludedFromCapture);

        Assert.NotNull(visibleResult);
        Assert.True(visibleResult!.CaptureSucceeded);
        Assert.False(visibleResult.WindowExcludedFromCapture, visibleResult.Details);
    }

    [Fact]
    public void PrivacyService_RemainsExcludedAfterBlurShadowAndOpacityStylingChanges()
    {
        if (!PrivacyService.IsExcludeFromCaptureSupported())
            return;

        Exception? threadEx = null;
        PrivacyCaptureTestResult? resultAfterStyling = null;

        var thread = new Thread(() =>
        {
            try
            {
                var swatch = new System.Windows.Controls.Border
                {
                    Width = 220,
                    Height = 140,
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB)),
                    CornerRadius = new CornerRadius(18),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, Opacity = 0.5 }
                };

                var win = new Window
                {
                    Width = 300,
                    Height = 200,
                    Left = 180,
                    Top = 180,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = System.Windows.Media.Brushes.Transparent,
                    Opacity = 0.85,
                    Topmost = true,
                    ShowInTaskbar = false,
                    Content = swatch
                };

                var privacy = new PrivacyService();
                win.Show();
                WaitDispatcher(150);

                var hwnd = new System.Windows.Interop.WindowInteropHelper(win).Handle;
                CueDesk.Platform.Interop.NativeMethods.SetWindowBlurBehind(hwnd, true);
                var apply = privacy.ApplyDisplayAffinity(win, excludeFromCapture: true);
                Assert.True(apply.IsExcludedFromCapture, apply.DetailMessage);

                // Mutate opacity & blur again, then re-apply affinity as TeleprompterWindow does
                win.Opacity = 0.75;
                CueDesk.Platform.Interop.NativeMethods.SetWindowBlurBehind(hwnd, false);
                CueDesk.Platform.Interop.NativeMethods.SetWindowBlurBehind(hwnd, true);
                privacy.ApplyDisplayAffinity(win, excludeFromCapture: true);
                WaitDispatcher(150);

                resultAfterStyling = privacy.RunLiveCaptureVerification(
                    win,
                    System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB),
                    swatch);

                win.Close();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(threadEx);
        Assert.NotNull(resultAfterStyling);
        Assert.True(resultAfterStyling!.CaptureSucceeded);
        Assert.True(resultAfterStyling.WindowExcludedFromCapture, resultAfterStyling.Details);
    }

    private static void WaitDispatcher(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer(
            TimeSpan.FromMilliseconds(ms),
            System.Windows.Threading.DispatcherPriority.Background,
            (_, _) => frame.Continue = false,
            System.Windows.Threading.Dispatcher.CurrentDispatcher);
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
}
