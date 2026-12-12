using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using CueDesk.Core.Models;

namespace CueDesk.Platform;

public sealed record MonitorDescriptor(
    string DeviceName,
    string FriendlyName,
    bool IsPrimary,
    Rect WorkingAreaDip,
    Rect BoundsDip);

/// <summary>
/// Handles multi-monitor enumeration, preset window placement, and off-screen recovery.
/// </summary>
public sealed class MultiMonitorService
{
    public IReadOnlyList<MonitorDescriptor> GetMonitors(Visual? referenceVisual = null)
    {
        var dpi = referenceVisual is not null
            ? VisualTreeHelper.GetDpi(referenceVisual)
            : new DpiScale(1.0, 1.0);

        double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        var list = new List<MonitorDescriptor>();
        int idx = 1;
        foreach (var screen in Screen.AllScreens)
        {
            var wa = screen.WorkingArea;
            var b = screen.Bounds;
            var workDip = new Rect(wa.Left / scaleX, wa.Top / scaleY, wa.Width / scaleX, wa.Height / scaleY);
            var boundsDip = new Rect(b.Left / scaleX, b.Top / scaleY, b.Width / scaleX, b.Height / scaleY);
            string label = screen.Primary
                ? $"Display {idx} (Primary) — {b.Width}×{b.Height}"
                : $"Display {idx} — {b.Width}×{b.Height}";
            list.Add(new MonitorDescriptor(screen.DeviceName, label, screen.Primary, workDip, boundsDip));
            idx++;
        }

        return list;
    }

    public MonitorDescriptor ResolveMonitor(string? deviceName, Visual? referenceVisual = null)
    {
        var monitors = GetMonitors(referenceVisual);
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            var match = monitors.FirstOrDefault(m => string.Equals(m.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }
        return monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
    }

    public Rect CalculateBounds(WindowLayoutSettings layout, Visual? referenceVisual = null)
    {
        var monitor = ResolveMonitor(layout.MonitorDeviceName, referenceVisual);
        var wa = monitor.WorkingAreaDip;

        if (layout.FullscreenMode)
            return monitor.BoundsDip;

        (double presetW, double presetH) = layout.SizePreset switch
        {
            TeleprompterSizePreset.Compact => (520.0, 240.0),
            TeleprompterSizePreset.Standard => (780.0, 360.0),
            TeleprompterSizePreset.Wide => (1080.0, 340.0),
            TeleprompterSizePreset.FullWidth => (Math.Max(640, wa.Width - 36), 300.0),
            _ => (layout.WindowWidth, layout.WindowHeight)
        };

        if (layout.CompactMode && layout.SizePreset == TeleprompterSizePreset.Custom)
        {
            presetW = Math.Min(presetW, 560);
            presetH = Math.Min(presetH, 260);
        }

        double w = Math.Clamp(presetW, 320, Math.Max(360, wa.Width));
        double h = Math.Clamp(presetH, 160, Math.Max(220, wa.Height));
        const double margin = 18;

        double left;
        double top;

        switch (layout.PositionPreset)
        {
            case TeleprompterPositionPreset.Top:
                left = wa.Left + (wa.Width - w) / 2.0;
                top = wa.Top + margin;
                break;

            case TeleprompterPositionPreset.Bottom:
                left = wa.Left + (wa.Width - w) / 2.0;
                top = wa.Bottom - h - margin;
                break;

            case TeleprompterPositionPreset.Left:
                left = wa.Left + margin;
                top = wa.Top + (wa.Height - h) / 2.0;
                break;

            case TeleprompterPositionPreset.Right:
                left = wa.Right - w - margin;
                top = wa.Top + (wa.Height - h) / 2.0;
                break;

            case TeleprompterPositionPreset.Center:
                left = wa.Left + (wa.Width - w) / 2.0;
                top = wa.Top + (wa.Height - h) / 2.0;
                break;

            case TeleprompterPositionPreset.Custom:
                if (layout.WindowLeft is double wl && layout.WindowTop is double wt)
                {
                    return ClampToVisibleScreen(new Rect(wl, wt, w, h), referenceVisual);
                }
                left = wa.Left + (wa.Width - w) / 2.0;
                top = wa.Top + margin;
                break;

            default:
                left = wa.Left + (wa.Width - w) / 2.0;
                top = wa.Top + margin;
                break;
        }

        return new Rect(Math.Round(left), Math.Round(top), Math.Round(w), Math.Round(h));
    }

    public Rect ClampToVisibleScreen(Rect candidate, Visual? referenceVisual = null)
    {
        var monitors = GetMonitors(referenceVisual);
        var intersecting = monitors.FirstOrDefault(m => m.BoundsDip.IntersectsWith(candidate));
        var target = intersecting ?? monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
        var wa = target.WorkingAreaDip;

        double w = Math.Clamp(candidate.Width, 320, Math.Max(360, wa.Width));
        double h = Math.Clamp(candidate.Height, 160, Math.Max(220, wa.Height));
        double left = Math.Clamp(candidate.Left, wa.Left, Math.Max(wa.Left, wa.Right - w));
        double top = Math.Clamp(candidate.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - h));
        return new Rect(Math.Round(left), Math.Round(top), Math.Round(w), Math.Round(h));
    }
}
