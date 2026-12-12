using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CueDesk.Platform.Interop;

namespace CueDesk.Platform;

public sealed record PrivacyApplyResult(
    bool Supported,
    bool Success,
    bool IsExcludedFromCapture,
    string StatusText,
    string DetailMessage,
    int LastWin32Error = 0);

public sealed record PrivacyCaptureTestResult(
    bool CaptureSucceeded,
    bool WindowExcludedFromCapture,
    string Summary,
    string Details,
    BitmapSource? CapturedImage);

public sealed record CompatibilityEntry(
    string Application,
    string SharingMode,
    string SupportLevel,
    string Notes);

/// <summary>
/// Controls Windows screen-capture exclusion (Private Screen Mode) via SetWindowDisplayAffinity
/// and provides a real GDI screen-capture verification test.
/// </summary>
public sealed class PrivacyService
{
    /// <summary>
    /// WDA_EXCLUDEFROMCAPTURE was introduced in Windows 10 Version 2004 (OS Build 19041).
    /// </summary>
    public static bool IsExcludeFromCaptureSupported() =>
        OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

    public static string GetWindowsBuildDescription()
    {
        var v = Environment.OSVersion.Version;
        string edition = v.Build >= 22000 ? "Windows 11" : "Windows 10";
        return $"{edition} (Build {v.Build})";
    }

    public PrivacyApplyResult ApplyDisplayAffinity(Window window, bool excludeFromCapture)
    {
        ArgumentNullException.ThrowIfNull(window);

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return new PrivacyApplyResult(
                IsExcludeFromCaptureSupported(),
                false,
                false,
                "Pending Window Handle",
                "Privacy mode will be applied as soon as the window handle is initialized.");
        }

        return ApplyDisplayAffinity(hwnd, excludeFromCapture);
    }

    public PrivacyApplyResult ApplyDisplayAffinity(IntPtr hwnd, bool excludeFromCapture)
    {
        if (!IsExcludeFromCaptureSupported())
        {
            // Restore normal affinity if needed and inform caller honestly
            _ = NativeMethods.SetWindowDisplayAffinity(hwnd, NativeMethods.WDA_NONE);
            return new PrivacyApplyResult(
                Supported: false,
                Success: !excludeFromCapture,
                IsExcludedFromCapture: false,
                StatusText: "Unsupported Windows Build",
                DetailMessage: $"WDA_EXCLUDEFROMCAPTURE requires Windows 10 Build 19041+ (detected Build {Environment.OSVersion.Version.Build}). Notes cannot be hidden from screen capture on this OS version.");
        }

        uint desired = excludeFromCapture ? NativeMethods.WDA_EXCLUDEFROMCAPTURE : NativeMethods.WDA_NONE;
        bool ok = NativeMethods.SetWindowDisplayAffinity(hwnd, desired);
        int err = ok ? 0 : Marshal.GetLastWin32Error();

        if (!ok)
        {
            return new PrivacyApplyResult(
                Supported: true,
                Success: false,
                IsExcludedFromCapture: false,
                StatusText: "Privacy Apply Failed",
                DetailMessage: $"SetWindowDisplayAffinity failed (Win32 error {err}). Ensure the window is visible and owned by this process.",
                LastWin32Error: err);
        }

        bool gotAffinity = NativeMethods.GetWindowDisplayAffinity(hwnd, out uint actualAffinity);
        bool actuallyExcluded = gotAffinity && actualAffinity == NativeMethods.WDA_EXCLUDEFROMCAPTURE;

        if (excludeFromCapture && !actuallyExcluded)
        {
            return new PrivacyApplyResult(
                Supported: true,
                Success: false,
                IsExcludedFromCapture: false,
                StatusText: "Verification Mismatch",
                DetailMessage: $"Expected WDA_EXCLUDEFROMCAPTURE (0x11) but Windows reported 0x{actualAffinity:X}.");
        }

        return new PrivacyApplyResult(
            Supported: true,
            Success: true,
            IsExcludedFromCapture: actuallyExcluded,
            StatusText: actuallyExcluded ? "Private Screen Mode ON" : "Private Screen Mode OFF",
            DetailMessage: actuallyExcluded
                ? "Window affinity is set to WDA_EXCLUDEFROMCAPTURE. Supported Windows screen captures will exclude this window while keeping it visible to you."
                : "Normal window visibility restored. This window will appear in screen captures.");
    }

    /// <summary>
    /// Performs an actual GDI screen capture of the target window's screen rectangle and inspects
    /// whether a known signature color from the window appears in the captured desktop image.
    /// </summary>
    public PrivacyCaptureTestResult RunLiveCaptureVerification(
        Window testWindow,
        System.Windows.Media.Color markerColor,
        FrameworkElement? markerElement = null)
    {
        ArgumentNullException.ThrowIfNull(testWindow);

        var hwnd = new WindowInteropHelper(testWindow).Handle;
        if (hwnd == IntPtr.Zero || !NativeMethods.GetWindowRect(hwnd, out var winRect))
        {
            return new PrivacyCaptureTestResult(
                false,
                false,
                "Window Not Ready",
                "Could not read window screen bounds for capture verification.",
                null);
        }

        int capLeft = winRect.Left;
        int capTop = winRect.Top;
        int capWidth = Math.Max(1, winRect.Right - winRect.Left);
        int capHeight = Math.Max(1, winRect.Bottom - winRect.Top);

        // Compute marker region in physical screen pixels
        Rectangle markerRect;
        if (markerElement is not null && markerElement.IsVisible && markerElement.ActualWidth > 4 && markerElement.ActualHeight > 4)
        {
            var tl = markerElement.PointToScreen(new System.Windows.Point(0, 0));
            var br = markerElement.PointToScreen(new System.Windows.Point(markerElement.ActualWidth, markerElement.ActualHeight));
            markerRect = new Rectangle(
                (int)Math.Round(tl.X) - capLeft,
                (int)Math.Round(tl.Y) - capTop,
                Math.Max(4, (int)Math.Round(br.X - tl.X)),
                Math.Max(4, (int)Math.Round(br.Y - tl.Y)));
        }
        else
        {
            markerRect = new Rectangle(capWidth / 4, capHeight / 4, Math.Max(4, capWidth / 2), Math.Max(4, capHeight / 2));
        }

        try
        {
            using var bitmap = new Bitmap(capWidth, capHeight, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(capLeft, capTop, 0, 0, new System.Drawing.Size(capWidth, capHeight), CopyPixelOperation.SourceCopy);
            }

            // Inspect center of markerRect for exact/near markerColor pixels
            int sampleHits = 0;
            int totalSamples = 0;
            int xStart = Math.Clamp(markerRect.Left + 4, 0, capWidth - 1);
            int xEnd = Math.Clamp(markerRect.Right - 4, xStart + 1, capWidth);
            int yStart = Math.Clamp(markerRect.Top + 4, 0, capHeight - 1);
            int yEnd = Math.Clamp(markerRect.Bottom - 4, yStart + 1, capHeight);

            for (int y = yStart; y < yEnd; y += Math.Max(1, (yEnd - yStart) / 6))
            {
                for (int x = xStart; x < xEnd; x += Math.Max(1, (xEnd - xStart) / 6))
                {
                    var px = bitmap.GetPixel(x, y);
                    totalSamples++;
                    if (Math.Abs(px.R - markerColor.R) <= 18 &&
                        Math.Abs(px.G - markerColor.G) <= 18 &&
                        Math.Abs(px.B - markerColor.B) <= 18)
                    {
                        sampleHits++;
                    }
                }
            }

            bool markerWasCaptured = totalSamples > 0 && sampleHits > totalSamples / 2;
            bool excluded = !markerWasCaptured;
            var preview = ConvertToBitmapSource(bitmap);

            return new PrivacyCaptureTestResult(
                CaptureSucceeded: true,
                WindowExcludedFromCapture: excluded,
                Summary: excluded
                    ? "Verified: Window Excluded from Capture"
                    : "Captured: Window Is Visible in Screen Capture",
                Details: excluded
                    ? $"GDI CopyFromScreen sampled {totalSamples} points across the test swatch; {sampleHits}/{totalSamples} matched the swatch color. The window was excluded from the captured image."
                    : $"GDI CopyFromScreen detected the test swatch ({sampleHits}/{totalSamples} sample matches). The window is currently visible to screen capture.",
                CapturedImage: preview);
        }
        catch (Exception ex)
        {
            return new PrivacyCaptureTestResult(
                false,
                false,
                "Capture Test Error",
                $"Screen capture test failed: {ex.Message}",
                null);
        }
    }

    public static IReadOnlyList<CompatibilityEntry> GetCompatibilityMatrix() =>
    [
        new("Windows Display Capture (DXGI / WGC / GDI)", "Entire Display", "Supported (Win10 2004+ / Win11)",
            "Excluded from capture via WDA_EXCLUDEFROMCAPTURE while remaining visible on your physical display."),
        new("Windows Snipping Tool", "Region / Fullscreen Snip", "Supported (Win10 2004+ / Win11)",
            "Windows Graphics Capture / DWM excludes windows marked with WDA_EXCLUDEFROMCAPTURE."),
        new("Microsoft Teams", "Entire Screen Share", "Supported (Desktop Client)",
            "Excluded in standard Windows 10/11 screen sharing. Always verify with a quick self-check if using VDI/remote desktop."),
        new("Microsoft Teams", "Specific Window / Browser Tab", "Conditional — Share Your Target App",
            "Share your presentation/IDE/browser tab, never the CueDesk window itself. Browser tab sharing never captures desktop windows."),
        new("Zoom", "Entire Screen Share", "Supported (Standard Capture Mode)",
            "Excluded under default Windows capture modes. If Zoom 'Advanced -> Screen Capture Mode' is forced to legacy BitBlt on older setups, test beforehand."),
        new("Google Meet", "Entire Screen Share", "Supported (Chromium WGC on Win10 2004+)",
            "Chrome/Edge on Windows 10 2004+ and Windows 11 use WGC/DXGI for entire-screen sharing, which honors WDA_EXCLUDEFROMCAPTURE."),
        new("Google Meet", "Browser Tab Share", "Safe by Isolation",
            "Tab sharing captures only the browser tab surface, never desktop overlay windows like CueDesk."),
        new("OBS Studio", "Display Capture (DXGI / WGC)", "Supported",
            "Display Capture excludes WDA_EXCLUDEFROMCAPTURE windows. Legacy BitBlt Window Capture targeting CueDesk directly may render black/blank."),
        new("Hardware Capture Cards / Phone Camera", "Physical HDMI / External Camera", "Not Excludable by Software",
            "Anything captured physically from your monitor output (HDMI splitter, external camera) will still record what is on your screen.")
    ];

    private static BitmapSource ConvertToBitmapSource(Bitmap bitmap)
    {
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.StreamSource = ms;
        bi.EndInit();
        bi.Freeze();
        return bi;
    }
}
