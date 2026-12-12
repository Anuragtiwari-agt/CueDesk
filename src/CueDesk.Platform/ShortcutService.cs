using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using CueDesk.Core.Models;
using CueDesk.Platform.Interop;

namespace CueDesk.Platform;

public enum ShortcutAction
{
    StartScrolling = 1,
    PauseResume = 2,
    Restart = 3,
    TogglePrivateMode = 4
}

public sealed record ShortcutBindingInfo(
    string ActionName,
    string BindingText,
    bool IsGlobal,
    string? ConflictWarning);

/// <summary>
/// Parses, validates, and registers configurable global hotkeys for teleprompter control.
/// </summary>
public sealed class ShortcutService : IDisposable
{
    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private readonly List<int> _registeredIds = [];

    public event Action<ShortcutAction>? GlobalShortcutTriggered;

    public void AttachAndRegister(Window hostWindow, ShortcutSettings shortcuts)
    {
        ArgumentNullException.ThrowIfNull(hostWindow);
        ArgumentNullException.ThrowIfNull(shortcuts);

        Detach();

        _hwnd = new WindowInteropHelper(hostWindow).Handle;
        if (_hwnd == IntPtr.Zero) return;

        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        TryRegister(ShortcutAction.StartScrolling, shortcuts.StartScrolling);
        TryRegister(ShortcutAction.PauseResume, shortcuts.PauseResume);
        TryRegister(ShortcutAction.Restart, shortcuts.Restart);
        TryRegister(ShortcutAction.TogglePrivateMode, shortcuts.TogglePrivateMode);
    }

    public void Detach()
    {
        if (_hwnd != IntPtr.Zero)
        {
            foreach (int id in _registeredIds)
                _ = NativeMethods.UnregisterHotKey(_hwnd, id);
        }
        _registeredIds.Clear();

        if (_hwndSource is not null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }
    }

    private void TryRegister(ShortcutAction action, string binding)
    {
        if (!TryParseShortcut(binding, out var modifiers, out var key))
            return;

        uint fsMods = NativeMethods.MOD_NOREPEAT;
        if (modifiers.HasFlag(ModifierKeys.Alt)) fsMods |= NativeMethods.MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Control)) fsMods |= NativeMethods.MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Shift)) fsMods |= NativeMethods.MOD_SHIFT;
        if (modifiers.HasFlag(ModifierKeys.Windows)) fsMods |= NativeMethods.MOD_WIN;

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        int id = (int)action;
        if (NativeMethods.RegisterHotKey(_hwnd, id, fsMods, vk))
            _registeredIds.Add(id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (Enum.IsDefined(typeof(ShortcutAction), id))
            {
                GlobalShortcutTriggered?.Invoke((ShortcutAction)id);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public static bool TryParseShortcut(string? text, out ModifierKeys modifiers, out Key key)
    {
        modifiers = ModifierKeys.None;
        key = Key.None;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ModifierKeys.Control;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ModifierKeys.Alt;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ModifierKeys.Shift;
            }
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ModifierKeys.Windows;
            }
            else
            {
                if (part.Equals("Plus", StringComparison.OrdinalIgnoreCase) || part == "+")
                {
                    key = Key.OemPlus;
                }
                else if (part.Equals("Minus", StringComparison.OrdinalIgnoreCase) || part == "-")
                {
                    key = Key.OemMinus;
                }
                else if (Enum.TryParse<Key>(part, ignoreCase: true, out var parsed))
                {
                    key = parsed;
                }
                else
                {
                    return false;
                }
            }
        }

        return key != Key.None;
    }

    public static bool MatchesKeyEvent(string? binding, System.Windows.Input.KeyEventArgs e)
    {
        if (!TryParseShortcut(binding, out var mods, out var expectedKey))
            return false;

        var actualKey = e.Key == Key.System ? e.SystemKey : e.Key;

        // Accept both OemPlus/Add and OemMinus/Subtract for convenience on laptops/numpads
        bool keyMatches = actualKey == expectedKey ||
                          (expectedKey == Key.OemPlus && actualKey == Key.Add) ||
                          (expectedKey == Key.OemMinus && actualKey == Key.Subtract);

        return keyMatches && Keyboard.Modifiers == mods;
    }

    public static string FormatKeyGesture(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(key.ToString());
        return string.Join("+", parts);
    }

    public static string? CheckMeetingConflict(string? binding)
    {
        if (string.IsNullOrWhiteSpace(binding)) return null;
        return binding.Trim().ToUpperInvariant() switch
        {
            "ALT+A" => "Conflicts with Zoom Mute/Unmute (Alt+A).",
            "ALT+V" => "Conflicts with Zoom Video toggle (Alt+V).",
            "ALT+S" => "Conflicts with Zoom Screen Share (Alt+S).",
            "CTRL+SHIFT+M" => "Conflicts with Microsoft Teams Mute (Ctrl+Shift+M).",
            "CTRL+SHIFT+O" => "Conflicts with Microsoft Teams Camera (Ctrl+Shift+O).",
            "CTRL+D" => "Conflicts with Google Meet Microphone toggle (Ctrl+D).",
            "CTRL+E" => "Conflicts with Google Meet Camera toggle (Ctrl+E).",
            "ALT+F4" => "Reserved Windows close shortcut.",
            _ => null
        };
    }

    public static IReadOnlyList<ShortcutBindingInfo> DescribeBindings(ShortcutSettings s) =>
    [
        new("Start Scrolling", s.StartScrolling, true, CheckMeetingConflict(s.StartScrolling)),
        new("Pause / Resume", s.PauseResume, true, CheckMeetingConflict(s.PauseResume)),
        new("Restart Script", s.Restart, true, CheckMeetingConflict(s.Restart)),
        new("Toggle Private Screen Mode", s.TogglePrivateMode, true, CheckMeetingConflict(s.TogglePrivateMode)),
        new("Scroll Upward", s.ScrollUp, false, CheckMeetingConflict(s.ScrollUp)),
        new("Scroll Downward", s.ScrollDown, false, CheckMeetingConflict(s.ScrollDown)),
        new("Increase Font Size", s.IncreaseFontSize, false, CheckMeetingConflict(s.IncreaseFontSize)),
        new("Decrease Font Size", s.DecreaseFontSize, false, CheckMeetingConflict(s.DecreaseFontSize)),
        new("Exit Fullscreen", s.ExitFullscreen, false, CheckMeetingConflict(s.ExitFullscreen)),
    ];

    public void Dispose() => Detach();
}
