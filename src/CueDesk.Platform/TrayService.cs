using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace CueDesk.Platform;

/// <summary>
/// Manages the Windows notification area (system tray) icon and context menu cleanly and transparently.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _showHideTeleprompterItem;
    private readonly ToolStripMenuItem _pauseResumeItem;
    private readonly ToolStripMenuItem _privateModeItem;

    public event Action? OpenMainWindowRequested;
    public event Action? ToggleTeleprompterRequested;
    public event Action? PauseResumeRequested;
    public event Action? TogglePrivateModeRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        _notifyIcon = new NotifyIcon
        {
            Text = "CueDesk — Your desktop speaking assistant.",
            Visible = true,
            Icon = LoadTrayIcon()
        };

        var menu = new ContextMenuStrip();

        var openItem = new ToolStripMenuItem("Open CueDesk")
        {
            Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold)
        };
        openItem.Click += (_, _) => OpenMainWindowRequested?.Invoke();

        _showHideTeleprompterItem = new ToolStripMenuItem("Show Teleprompter");
        _showHideTeleprompterItem.Click += (_, _) => ToggleTeleprompterRequested?.Invoke();

        _pauseResumeItem = new ToolStripMenuItem("Start / Pause Scrolling");
        _pauseResumeItem.Click += (_, _) => PauseResumeRequested?.Invoke();

        _privateModeItem = new ToolStripMenuItem("Private Screen Mode: ON")
        {
            Checked = true
        };
        _privateModeItem.Click += (_, _) => TogglePrivateModeRequested?.Invoke();

        var exitItem = new ToolStripMenuItem("Exit CueDesk");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_showHideTeleprompterItem);
        menu.Items.Add(_pauseResumeItem);
        menu.Items.Add(_privateModeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => OpenMainWindowRequested?.Invoke();
    }

    public void UpdateState(bool teleprompterVisible, bool isScrolling, bool privateModeEnabled)
    {
        _showHideTeleprompterItem.Text = teleprompterVisible ? "Hide Teleprompter" : "Show Teleprompter";
        _pauseResumeItem.Text = isScrolling ? "Pause Scrolling" : "Resume / Start Scrolling";
        _privateModeItem.Checked = privateModeEnabled;
        _privateModeItem.Text = privateModeEnabled ? "Private Screen Mode: ON" : "Private Screen Mode: OFF";
    }

    public void ShowBalloon(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
    {
        _notifyIcon.ShowBalloonTip(3000, title, message, icon);
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/CueDesk;component/Assets/cuedesk-tray.ico", UriKind.Absolute);
            var streamInfo = System.Windows.Application.GetResourceStream(uri);
            if (streamInfo?.Stream is not null)
                return new Icon(streamInfo.Stream);
        }
        catch
        {
            // Fallback to executable icon if resource pack URI is unavailable in tests
        }

        var exePath = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(exePath))
        {
            var extracted = Icon.ExtractAssociatedIcon(exePath);
            if (extracted is not null) return extracted;
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
