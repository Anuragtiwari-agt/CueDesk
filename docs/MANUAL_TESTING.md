# CueDesk — Manual QA & Verification Checklist

## 1. Functional Testing
- [ ] **Create Script:** Click `+ New` in Dashboard or Script Editor; verify a new script appears and opens in Editor.
- [ ] **Edit & Formatting:** Test `H1`, `H2`, `Bold`, `Highlight`, `• Bullet`, `1. List`, and `+ Stand-up Sections` (`Yesterday`, `Today`, `Blockers`, `Additional updates`, `Questions and discussion points`), plus freeform custom scripts.
- [ ] **Save & Autosave:** Edit text, wait 2 seconds, observe `Saved at HH:mm:ss`; restart CueDesk and confirm changes persisted.
- [ ] **Duplicate & Delete:** Duplicate a script, verify independent copy; delete copy with confirmation dialog.
- [ ] **Live Teleprompter Preview:** Verify side-by-side preview updates immediately on keystrokes and on Font Family, Font Size, Weight, Text/Highlight Color, Line/Paragraph Spacing, Alignment, Max Width, Background Mode (Solid/Transparent), Opacity, Border, and Corner Radius changes.
- [ ] **Scrolling Engine:** Test Start (countdown `3..2..1`), Pause/Resume, Restart, Previous/Next Section, Paragraph Pause, Line Delay, Reading Speed (WPM) estimate, and Manual Scroll mode.
- [ ] **Floating Window:** Verify Top/Bottom/Left/Right/Center/Custom presets, Always-on-Top, Borderless mode, Minimal mode, Fullscreen (`Esc` exits), Resize, Drag-move, Position/Size persistence across restart, and Click-Through passthrough toggle.
- [ ] **Keyboard Shortcuts:** Test `F5` (Start), `F6` (Pause/Resume), `F7` (Restart), `F8` (Toggle Private Mode), `Up`/`Down` (Manual scroll), `Ctrl++`/`Ctrl+-` (Font size), `Esc` (Exit fullscreen), plus customizing shortcuts and conflict warnings.

## 2. Privacy Testing (Private Screen Mode)
- [ ] Open **Private Screen Mode** section and run **Run Capture Test** with main-window exclusion OFF (confirm test swatch is captured).
- [ ] Enable **Exclude Main Configuration Window** and re-run **Run Capture Test** (confirm test swatch is excluded from the captured image while still visible on screen).
- [ ] Open the Floating Teleprompter with **PRIVATE ON** badge; take a Windows Snipping Tool capture (`Win+Shift+S`) or OBS Display Capture preview and confirm the teleprompter window is absent from the capture while visible to your eyes.
- [ ] Toggle **PRIVATE ON → VISIBLE** (`F8`) and confirm normal capture behavior is restored.

## 3. System Tray & Single Instance Testing
- [ ] Close Main Window with *Minimize to system tray* enabled; verify CueDesk remains accessible from the Windows notification area icon (with CueDesk icon) and remains listed transparently in Windows Task Manager.
- [ ] Right-click tray icon: test `Open CueDesk`, `Show/Hide Teleprompter`, `Pause/Resume Scrolling`, `Private Screen Mode`, and `Exit CueDesk`.
- [ ] Launch `CueDesk.exe` a second time while already running in tray; verify the existing window activates instead of spawning a duplicate process.
- [ ] Toggle *Launch CueDesk automatically when Windows starts* and confirm `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\CueDesk` is created/removed cleanly.

## 4. Performance & Multi-Monitor Testing
- [ ] Paste or generate a 5,000+ word script and verify smooth scrolling without UI stutter or high CPU spikes.
- [ ] Test switching **Target Display** on multi-monitor setups and disconnecting/reconnecting displays (window clamps safely onto visible screen).

## 5. Installer Testing
- [ ] Run `CueDesk-Setup.exe` and verify branded wizard graphics, CueDesk icon, Start Menu shortcut, and optional Desktop shortcut.
- [ ] Launch installed app from Start Menu shortcut; customize a setting and verify persistence across an in-place upgrade install.
- [ ] Uninstall via Windows *Installed Apps* / `unins000.exe` and verify clean removal.

## 6. Theme Studio Testing
- [ ] Verify all 10 built-in themes (`Midnight Dark`, `Pure Black`, `Graphite`, `Ocean Blue`, `Cyber Neon`, `Arctic White`, `Minimal Light`, `Professional Gray`, `Sunset`, `Emerald`) apply cleanly across the entire app UI.
- [ ] Verify built-in themes cannot be deleted (`Delete Custom` disabled).
- [ ] Create a custom theme, edit colors via the interactive HSV color picker and hex input, duplicate, rename, save, export, import, and delete custom theme.
- [ ] Confirm switching the main application theme (e.g., to `Arctic White`) does NOT change the floating teleprompter's colors or theme.

## 7. Teleprompter Studio & Presets Testing
- [ ] Switch between **Basic** and **Advanced** modes and verify controls & tooltips update cleanly.
- [ ] Test all 8 built-in teleprompter theme presets (`Classic Black`, `Midnight Glass`, `Professional Blue`, `Minimal White`, `Focus Mode`, `Cyber Neon`, `Soft Gray`, `Presentation Mode`) and duplicate one into a custom preset.
- [ ] Test Typography (Windows fonts, bold, italic, letter spacing, line height, paragraph spacing, alignment, text/sentence/paragraph/secondary colors).
- [ ] Test Background (Solid, Gradient, Transparent, Image, Blur, independent Background Opacity vs Text Opacity, border thickness, corner radius).
- [ ] Test Window presets (`Compact`, `Standard`, `Wide`, `FullWidth`, `Custom`), shadow, rounded corners, borderless, compact, fullscreen, and resizable toggles.
- [ ] Test Reading Assistance toggles (current sentence highlight, current paragraph highlight, current line indicator, dim surrounding text, reading guide, section heading emphasis, progress bar, remaining time, current section name).
- [ ] Test Scrolling options (reverse scrolling, acceleration, easing, section boundary pause) and `APPLY TO TELEPROMPTER` + Unsaved Draft indicator + `Discard`.
- [ ] Run `Private Screen Mode -> Run Capture Test` after customizing opacity, blur, shadow, and corner radius to confirm `WDA_EXCLUDEFROMCAPTURE` remains active.

## 8. Teleprompter Studio V2 (Midnight Blue) & Responsive Testing
- [ ] Switch between `V2 — Midnight Blue` and `V1 — Original` via the Studio header dropdown and `General Settings`; verify both versions load cleanly and preserve scripts, presets, and settings.
- [ ] Verify top tabs (`Editor & Preview`, `Themes`, `Presets`) switch without losing unsaved draft changes.
- [ ] Test V2 Script Editor toolbar (`Bold`, `Italic`, `Underline`, `Bullets`, `Numbered`, `Align`, `Link`, `Undo`, `Redo`, `+ Yesterday`/`Today`/`Blockers`/`Next Steps`) and confirm rich formatting renders live in Preview and Floating Teleprompter.
- [ ] Test right-column 4 tabs (`Typography`, `Background`, `Window`, `Layout`) and bottom full-width control bar (`Quick Presets`, `Speed`/`WPM`/`Cadence`, `Start`/`Pause`/`Restart`, `Private Screen Mode` pill).
- [ ] Test Presets tab (`Presentation Mode`, `Daily Stand-up`, `Client Meeting`, `Focus Mode`, `Minimal Glass`, `Create Preset`, `Rename`, `Duplicate`, `Delete Custom`, `Restore Built-in Presets`).
- [ ] Resize main window across `1280×720`, `1366×768`, `1600×900`, `1920×1080`, and `2560×1440` and verify zero overlapping or clipped controls.
