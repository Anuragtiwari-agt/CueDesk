<!-- Animated Header with CueDesk Logo -->
<p align="center">
  <a href="https://github.com/Anuragtiwari-agt/CueDesk">
    <img src="assets/readme/cuedesk-header.svg" alt="CueDesk — Your desktop speaking assistant." width="100%" />
  </a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/CueDesk-v2.0.0%20Midnight%20Blue-3987FF?style=for-the-badge" alt="V2.0.0" />
  <img src="https://img.shields.io/badge/CueDesk%20V1-v1.0.0%20Original%20Preserved-171C25?style=for-the-badge" alt="V1.0.0" />
  <img src="https://img.shields.io/badge/Windows-10%20(2004%2B)%20%7C%2011%20x64-0078D6?style=for-the-badge&logo=windows" alt="Windows" />
  <img src="https://img.shields.io/badge/.NET%2010-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Private%20Screen%20Mode-WDA__EXCLUDEFROMCAPTURE-35C98A?style=for-the-badge" alt="Privacy" />
</p>

<p align="center">
  <strong>CueDesk</strong> is a local-first, native Windows desktop teleprompter built with <strong>C# / .NET 10 &amp; WPF</strong>.<br/>
  Designed for daily stand-ups, sprint reviews, client calls, presentations, and technical interviews — keeping your speaking notes visible to you while excluding the floating teleprompter from supported screen-sharing captures.
</p>

---

## Live Call Demo: Microsoft Teams & Google Meet

Watch how **CueDesk** works when you are on a live **Microsoft Teams** or **Google Meet** call while sharing your screen:

<p align="center">
  <img src="assets/demo/cuedesk-teams-meet-demo.gif" alt="CueDesk Demo on Microsoft Teams and Google Meet" width="92%" />
</p>

> **Full 720p MP4 Demo Video:** [assets/demo/cuedesk-teams-meet-demo.mp4](assets/demo/cuedesk-teams-meet-demo.mp4)

### How Screen-Sharing Privacy Works on Calls
1. **Prepare & Customize:** Write or select your stand-up/meeting script in CueDesk (`Yesterday`, `Today`, `Blockers`, `Next Steps`, or freeform notes) and click **Apply to Teleprompter**.
2. **Launch Floating Teleprompter (`PRIVATE ON`):** CueDesk applies `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)` on Windows 10 (Build 19041+) and Windows 11.
3. **Share Your Screen Safely:**
   - **Your Physical Monitor:** The floating teleprompter remains crisp, always-on-top, and smoothly scrolling for your eyes.
   - **Teams / Google Meet / Zoom Participants:** When sharing your **Entire Display** (or sharing a separate target application window / browser tab), supported Windows capture APIs exclude the CueDesk window so participants only see your slides, IDE, or browser.
   - **Built-In Verification:** Use **Private Screen Mode → Run Capture Test** inside CueDesk to run a live `Graphics.CopyFromScreen` verification before joining any sensitive call. *(Never select the CueDesk window itself in an app-window picker.)*

---

## Releases & Downloads

Official Windows x64 self-contained installers are published on [**GitHub Releases**](https://github.com/Anuragtiwari-agt/CueDesk/releases) — no separate `.NET` runtime installation is required.

| Release | Status | Installer Asset | Highlights |
| :--- | :--- | :--- | :--- |
| **[`v2.0.0` — CueDesk V2 (Midnight Blue)](https://github.com/Anuragtiwari-agt/CueDesk/releases/tag/v2.0.0)** | **Latest** | [`CueDesk-v2.0.0-Setup.exe`](https://github.com/Anuragtiwari-agt/CueDesk/releases/download/v2.0.0/CueDesk-v2.0.0-Setup.exe) | **Teleprompter Studio V2 — Midnight Blue** (`#3987FF`, `#101827`, `#171C25`), 3-column Editor / Live Preview / 4-Tab Appearance Studio (`Typography`, `Background`, `Window`, `Layout`), Quick Preset Cards, Full-Width Bottom Control Bar, and a **built-in V1/V2 runtime switcher** preserving V1. |
| **[`v1.0.0` — CueDesk V1 (Original)](https://github.com/Anuragtiwari-agt/CueDesk/releases/tag/v1.0.0)** | Baseline | [`CueDesk-v1.0.0-Setup.exe`](https://github.com/Anuragtiwari-agt/CueDesk/releases/download/v1.0.0/CueDesk-v1.0.0-Setup.exe) | Original Midnight Dark CueDesk release featuring Theme Studio (10 built-in + custom themes), 7-category Teleprompter Studio V1, floating multi-monitor teleprompter, and Private Screen Mode (`WDA_EXCLUDEFROMCAPTURE`). |

### Release Notes & Upgrade Safety
- **System Requirements:** Windows 10 Version 2004 (Build `19041+`) or Windows 11 (`x64`).
- **Safe V1 → V2 Upgrade:** On first V2 launch, CueDesk automatically saves a backup snapshot of your existing `settings.json`, `scripts.json`, `themes.json`, and `presets.json` in `%LocalAppData%\CueDesk\backups\pre-v2-checkpoint\`, and lets you switch back to **Teleprompter Studio V1** at any time in-app.
- **All Releases:** Browse release notes, SHA-256 checksums, and source archives on the [CueDesk Releases page](https://github.com/Anuragtiwari-agt/CueDesk/releases) (or jump straight to the [Latest Release](https://github.com/Anuragtiwari-agt/CueDesk/releases/latest)).

---

## Core Features

| Area | Highlights |
| :--- | :--- |
| **Workspace Navigation** | `Dashboard`, `My Scripts`, `Teleprompter`, `Theme Studio`, `Teleprompter Studio` (V1 & V2), `Appearance`, `General Settings`, `Private Screen Mode`, `About` |
| **Rich Script Editor** | Multi-script organizer, categories, search, duplicate/rename/delete, autosave, `Bold`, `Italic`, `Underline`, `Bullets`, `Numbered Lists`, `Alignment`, `Link Insertion`, `Undo/Redo`, and optional Stand-up sections |
| **Theme Studio** | 10 built-in V1 themes (`Midnight Dark`, `Pure Black`, `Graphite`, `Ocean Blue`, `Cyber Neon`, `Arctic White`, `Minimal Light`, `Professional Gray`, `Sunset`, `Emerald`) + **Midnight Blue V2** + 13-token custom HSV/Hex theme creator, import/export, and independent teleprompter styling |
| **Teleprompter Studio V2** | Top header with Saved/Unsaved indicator, `Editor & Preview` / `Themes` / `Presets` tabs, 3-column responsive layout, 4-tab Appearance panel (`Typography`, `Background`, `Window`, `Layout`), Quick Preset Cards, and full-width bottom control bar |
| **Intelligent Engine** | Deterministic O(log N) state machine: smooth scroll, WPM pacing, countdown (`0–10s`), line delay, paragraph & section pauses, reverse scroll, acceleration, easing (`Linear`, `EaseInOut`, `SmoothDamp`), active sentence/paragraph highlight, and section counter |
| **Floating Teleprompter** | Always-on-top, movable, resizable, multi-monitor aware, Borderless / Minimal / Compact / Fullscreen modes, independent background & text opacity, blur support, click-through passthrough (`WS_EX_TRANSPARENT`) |
| **System Tray & Hotkeys** | Transparent Windows notification area icon (`CueDesk` visible in Task Manager), close-to-tray, optional Windows startup, configurable shortcuts (`F5`–`F8`, `Up`/`Down`, `Ctrl++`/`Ctrl+-`, `Esc`) with meeting conflict warnings |
| **100% Local Persistence** | Atomic JSON storage in `%LocalAppData%\CueDesk\` (`scripts.json`, `settings.json`, `themes.json`, `presets.json`), zero telemetry, zero internet required |

---

## Project Structure

```text
CueDesk/
├── assets/
│   ├── branding/                 # Master SVGs, 256px/48px PNGs, multi-res ICOs, Inno Setup BMPs
│   ├── demo/                     # Teams & Google Meet call demo video (MP4 + GIF)
│   └── readme/                   # Animated SVG header & footer with CueDesk logo
├── docs/
│   ├── ARCHITECTURE.md           # Technical evaluation & module design
│   ├── VERSION_COMPARISON.md     # V1 Original vs V2 Midnight Blue comparison
│   ├── PRIVACY_COMPATIBILITY.md  # Windows/Teams/Zoom/Meet/OBS capture compatibility
│   ├── MANUAL_TESTING.md         # Complete QA checklist
│   └── INSTALL_GUIDE.md          # End-user & developer build guide
├── installer/
│   └── CueDesk.iss               # Inno Setup 6 branded Windows installer script
├── scripts/
│   ├── generate_branding.py      # Brand logo & icon suite generator
│   └── generate_readme_media.py  # Animated SVG & Teams/Meet demo video generator
├── src/
│   ├── CueDesk.Core/             # Models, ScriptParser, TeleprompterEngine, JsonStorageService
│   ├── CueDesk.Platform/         # Win32 P/Invoke, PrivacyService, MultiMonitor, Tray, Hotkeys
│   └── CueDesk.App/              # WPF UI (V1 + V2 Studios, Theme Studio, Floating Teleprompter)
├── tests/
│   └── CueDesk.Tests/            # 29 xUnit tests (Engine, Parser, Storage, Themes, V2, Live Privacy)
└── CueDesk.slnx                  # .NET 10 Solution
```

---

## Quick Build, Test & Package

```powershell
# 1. Build & run all 29 automated tests (Debug/Release)
dotnet build CueDesk.slnx -c Release
dotnet test CueDesk.slnx -c Release

# 2. Publish self-contained Windows x64 binary
dotnet publish src/CueDesk.App/CueDesk.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish/win-x64

# 3. Compile branded Windows installer (Inno Setup 6)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/CueDesk.iss
```

---

## Documentation

- [Architecture & Technical Evaluation](docs/ARCHITECTURE.md)
- [V1 vs. V2 Version Comparison](docs/VERSION_COMPARISON.md)
- [Screen-Sharing Privacy & Compatibility](docs/PRIVACY_COMPATIBILITY.md)
- [Manual Testing & QA Checklist](docs/MANUAL_TESTING.md)
- [Installation & Build Guide](docs/INSTALL_GUIDE.md)

<!-- Animated Footer -->
<p align="center">
  <img src="assets/readme/cuedesk-footer.svg" alt="CueDesk — Your desktop speaking assistant." width="100%" />
</p>
