# CueDesk — Development Plan

**Product:** CueDesk — *Your desktop speaking assistant.*

| Phase | Scope | Verification Gate |
| :--- | :--- | :--- |
| **Phase 1** | Product planning, toolchain setup, `ARCHITECTURE.md` & `DEVELOPMENT_PLAN.md` | Architecture & plan reviewed; `.NET 10` & `Inno Setup` verified |
| **Phase 2** | Logo & branding generation (`generate_branding.py`) — SVG, PNG, 256x256, 48x48, `.ico`, installer BMPs | Visual inspection of generated PNG/ICO assets |
| **Phase 3** | Solution creation (`CueDesk.Core`, `CueDesk.Platform`, `CueDesk.App`, `CueDesk.Tests`), dark theme, Splash & MainWindow shell | `dotnet build` & `dotnet test` pass |
| **Phase 4** | Dashboard & Script Editor (CRUD, categories, duplicate, autosave, formatting toolbar, optional stand-up sections) | Create/edit/save/duplicate/delete verified + unit tests |
| **Phase 5** | Live Teleprompter Preview & full text/background/scroll/position configuration | Real-time preview sync verified |
| **Phase 6** | Teleprompter Scrolling Engine (smooth scroll, WPM, line delay, paragraph pause, countdown, reading highlight, 5,000+ word perf) | Engine unit & performance tests pass |
| **Phase 7** | Floating Teleprompter Window (topmost, resize/move, borderless/minimal/fullscreen, click-through, multi-monitor persistence) | Multi-monitor & mode switching verified |
| **Phase 8** | Private Screen Mode (`WDA_EXCLUDEFROMCAPTURE`), live capture self-test UI, compatibility warnings & `PRIVACY_COMPATIBILITY.md` | Live GDI screen-capture test passes on Windows 11 |
| **Phase 9** | System tray (`NotifyIcon`), configurable keyboard shortcuts, Windows startup toggle | Tray menu, close-to-tray, and shortcut tests pass |
| **Phase 10** | Atomic JSON storage, export/import, backup/restore, reset settings, single-instance activation | Storage & recovery unit tests pass |
| **Phase 11** | Full automated test suite (`CueDesk.Tests`) + `MANUAL_TESTING.md` execution | All automated tests green; manual verification completed |
| **Phase 12** | Self-contained release publish, Inno Setup `CueDesk-Setup.exe`, clean install/upgrade/uninstall verification, `README.md` | Installer built, installed, launched, and verified |
