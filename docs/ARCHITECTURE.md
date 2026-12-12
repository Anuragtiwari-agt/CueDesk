# CueDesk — Software Architecture & Technical Evaluation

**Product Name:** CueDesk  
**Slogan:** *Your desktop speaking assistant.*  
**Target Platform:** Windows 10 (version 2004 / build 19041+) & Windows 11 (x64)

---

## 1. Technology Stack Evaluation

| Layer | Candidate Options | Chosen Technology | Rationale |
| :--- | :--- | :--- | :--- |
| **Runtime & Language** | C# / .NET 10, Electron, Tauri, C++ WinUI 3 | **C# 14 & .NET 10 (`net10.0-windows`)** | Native Windows performance, low idle memory footprint (~40–70 MB vs ~250+ MB for Electron), direct Win32 P/Invoke without native bridge overhead, strong static typing, and fast cold start. |
| **UI Framework** | WPF, WinUI 3, Avalonia, MAUI | **WPF (Windows Presentation Foundation)** | Mature HWND interop (`WindowInteropHelper`), reliable per-window transparency (`AllowsTransparency`), borderless floating windows, rich text rendering, and direct compatibility with `SetWindowDisplayAffinity`. |
| **Native Windows APIs** | Win32 P/Invoke | **`user32.dll`, `dwmapi.dll`, `gdi32.dll`** | Direct access to `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`, `WS_EX_TRANSPARENT` (click-through), `RegisterHotKey`, dark title bars (`DWMWA_USE_IMMUTABLE_DARK_MODE`), monitor enumeration, and GDI capture testing. |
| **System Tray & Monitor Info** | Custom Shell_NotifyIcon, H.NotifyIcon, WinForms | **Built-in `System.Windows.Forms` (`NotifyIcon`, `Screen`)** | Shipped inside `Microsoft.WindowsDesktop.App` with zero third-party NuGet dependencies; reliable tray icon, context menu, and multi-monitor DPI bounds. |
| **Local Persistence** | SQLite (`Microsoft.Data.Sqlite`), JSON (`System.Text.Json`) | **Atomic JSON Storage (`System.Text.Json`)** | Zero native SQLite DLL overhead, human-readable export/backup files, atomic write-and-replace (`File.Replace`) preventing corruption on unexpected shutdown, fast load even for 5,000+ word scripts. |
| **Testing** | xUnit, NUnit, MSTest | **xUnit + `Microsoft.NET.Test.Sdk`** | Clean, fast, idiomatic .NET test runner supporting unit, engine-simulation, and performance tests. |
| **Installer** | WiX Toolset, Inno Setup 6, MSIX | **Inno Setup 6 (`CueDesk-Setup.exe`)** | Produces a self-contained branded Windows setup executable with custom icon, wizard graphics, Start Menu & optional Desktop shortcuts, upgrade handling, and standard Add/Remove Programs uninstaller without requiring admin-only MSIX certificates. |

---

## 2. Solution & Module Structure

```text
CueDesk/
├── assets/
│   └── branding/                 # Generated SVG master, PNGs, ICOs, Inno Setup BMPs
├── docs/
│   ├── ARCHITECTURE.md           # This architecture document
│   ├── DEVELOPMENT_PLAN.md       # Phased implementation roadmap & checklist
│   ├── PRIVACY_COMPATIBILITY.md  # Tested screen-capture compatibility & limitations
│   ├── MANUAL_TESTING.md         # Step-by-step QA checklist
│   └── INSTALL_GUIDE.md          # Build & installation instructions
├── installer/
│   └── CueDesk.iss               # Inno Setup 6 installer script
├── scripts/
│   └── generate_branding.py      # Deterministic logo & icon asset generator
├── src/
│   ├── CueDesk.Core/             # Pure business logic, models, engine, storage
│   │   ├── Configuration/        # Settings validation, defaults, backup/restore
│   │   ├── Engine/               # TeleprompterEngine, ReadingTimeEstimator
│   │   ├── Models/               # ScriptDocument, AppSettings, ShortcutBinding, etc.
│   │   ├── Parsing/              # Rich script parser (bold, headings, lists, highlights, sections)
│   │   └── Storage/              # Atomic JsonStorageService & import/export
│   ├── CueDesk.Platform/         # Windows-specific integration (Win32, Privacy, Tray, Hotkeys)
│   │   ├── Interop/              # NativeMethods.cs (P/Invoke signatures & constants)
│   │   ├── MultiMonitorService.cs
│   │   ├── PrivacyService.cs     # WDA_EXCLUDEFROMCAPTURE + live capture verification
│   │   ├── ShortcutService.cs    # Global & local hotkey parsing/registration
│   │   ├── StartupService.cs     # HKCU Run registry management
│   │   └── TrayService.cs        # Notification area icon & context menu
│   └── CueDesk.App/              # WPF Desktop UI
│       ├── Controls/             # Shared TeleprompterCanvasControl (Preview + Floating)
│       ├── Services/             # Theme, Navigation, Dialog, SingleInstance, WindowManager
│       ├── Themes/               # Dark-first CueDesk design tokens & control styles
│       ├── ViewModels/           # MVVM ViewModels for all 6+ sections & floating window
│       └── Views/                # Splash, MainWindow, Dashboard, Editor, Preview, Settings, About, FloatingTeleprompter
├── tests/
│   └── CueDesk.Tests/            # Automated unit, engine, storage, and performance tests
└── CueDesk.slnx                  # .NET 10 Solution file
```

---

## 3. Core Subsystems & Data Flow

### 3.1 Teleprompter Engine (`CueDesk.Core.Engine.TeleprompterEngine`)
- **Tick-based deterministic state machine** decoupled from WPF `DispatcherTimer` (accepts elapsed `TimeSpan` deltas so unit tests can simulate hours of scrolling deterministically and WPF drives it via `CompositionTarget.Rendering` or high-precision 60 FPS frame timer).
- **Speed Model:** Supports both **Pixels/sec** (derived smoothly from reading speed `WPM` and current line height/font size, or direct slider `0.2x – 4.0x`).
- **Reading Cadence:**
  - Configurable **pre-scroll countdown** (`0–10` seconds).
  - **Pause between paragraphs** (configurable milliseconds when crossing a paragraph boundary).
  - **Line transition delay / cadence smoothing** (micro-dwell or smooth interpolation between lines).
  - **Active Segment Tracking:** Tracks the current sentence/paragraph index based on vertical scroll offset and rendered block layout bounds, enabling focus highlighting and `Previous Section` / `Next Section` jumps.
- **Reading Time Estimator:** Calculates estimated duration from word count, configured WPM, paragraph count × paragraph pause, and section breaks.

### 3.2 Shared Teleprompter Rendering (`TeleprompterCanvasControl`)
- Used by **both** the **Teleprompter Preview** panel (inside MainWindow) and the **Floating Teleprompter Window** (`TeleprompterWindow`).
- Guarantees visual parity for: font family, font size, font weight, text color, highlight color, line spacing, paragraph spacing, text alignment, max text width, solid/transparent background, adjustable opacity, border, rounded corners, and active sentence/paragraph highlight.

### 3.3 Screen-Sharing Privacy (`PrivacyService`)
- Uses `user32.dll!SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)` (`0x00000011`) introduced in Windows 10 Version 2004 (Build 19041).
- **OS Capability Check:** Inspects `Environment.OSVersion.Version.Build >= 19041`. If older, reports unsupported and never claims exclusion is active.
- **Visible Indicator:** Displays an explicit **Private Screen Mode: ON / OFF / UNSUPPORTED** pill in both the Main Window and the Floating Teleprompter toolbar (unless hidden in pure minimal text mode, where a subtle unobtrusive status dot or tooltip remains configurable).
- **Real Capture Self-Test:** Captures the screen region occupied by the teleprompter window via GDI `BitBlt`/`CopyFromScreen` (which behaves like standard Windows GDI/DXGI desktop capture) and compares against a known marker / pixel signature or displays the live captured thumbnail directly to the user so they can **visually verify** whether the teleprompter appears in a desktop capture.
- **Honest Compatibility Warnings:** Clearly warns about the difference between **Entire Display sharing**, **Specific Window sharing**, and **Browser Tab sharing**, and documents behavior across Windows Snipping Tool, OBS Studio, Microsoft Teams, Zoom, and Google Meet.

### 3.4 Persistence & Reliability (`JsonStorageService`)
- Data directory: `%LocalAppData%\CueDesk\`
  - `settings.json` — user configuration, window coordinates, shortcuts, privacy preferences, active app theme & teleprompter preset IDs.
  - `scripts.json` — all scripts, categories, timestamps, structured sections.
  - `themes.json` — user-created custom application themes (built-in 10 themes are immutable).
  - `presets.json` — editable teleprompter workflow & custom theme presets (built-in 8 teleprompter themes are immutable).
  - `backups/` — automatic rolling snapshot before destructive or upgrade operations.

### 3.5 Dynamic Theme Engine (`ThemeService` + `TeleprompterStudioView`)
- **Application Themes (`AppTheme`):** Dynamically updates all `{DynamicResource}` brush tokens across `Application.Current.Resources` (`Midnight Dark`, `Pure Black`, `Graphite`, `Ocean Blue`, `Cyber Neon`, `Arctic White`, `Minimal Light`, `Professional Gray`, `Sunset`, `Emerald`, plus custom user themes).
- **Independent Teleprompter Themes (`TeleprompterPreset`):** Teleprompter typography, background (Solid/Gradient/Transparent/Image/Blur), window geometry, scrolling cadence, and reading assistance are stored and applied independently of the main application theme.
- **Atomic Writes:** Writes to `<file>.tmp`, flushes to disk, then replaces target via `File.Replace` (or `File.Move(..., overwrite: true)` on first write).
- **Single Instance Guard:** Named OS `Mutex` (`CueDesk_SingleInstance_Mutex`) + `EventWaitHandle` (`CueDesk_Activate_Event`) so launching a second instance brings the existing window (even if minimized to tray) back to focus instead of duplicating processes or corrupting JSON files.
- **Zero Stealth:** Runs as a normal user-mode Windows application visible in Task Manager; "Minimize to Tray" only hides the WPF `MainWindow` while keeping the `NotifyIcon` active.

---

## 4. Visual Design System

- **Palette:**
  - Deep Canvas: `#0D0F13`
  - Primary Surface (Charcoal): `#151820`
  - Elevated Card: `#1C202A`
  - Subtle Border: `#2A303D`
  - Primary Text: `#F8FAFC`
  - Secondary Text: `#94A3B8`
  - Muted Text: `#64748B`
  - Electric Blue Accent: `#2563EB` (Hover: `#3B82F6`, Glow/Highlight: `#38BDF8`)
  - Semantic Status: Emerald `#10B981` (Privacy Active), Amber `#F59E0B` (Warning), Coral `#EF4444` (Error/Blocked)
- **Typography:** `Segoe UI Variable` / `Segoe UI` for interface chrome; user-selectable teleprompter fonts (`Segoe UI`, `Inter` fallback, `Consolas`, `Georgia`, `Calibri`, `Arial`).
