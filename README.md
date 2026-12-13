<!-- Animated Hero Banner (SMIL SVG) -->
<p align="center">
  <a href="https://github.com/Anuragtiwari-agt/CueDesk">
    <img src="assets/readme/cuedesk-header.svg" alt="CueDesk — Your desktop speaking assistant." width="100%" />
  </a>
</p>

<!-- Status & Tech Badges -->
<p align="center">
  <a href="https://github.com/Anuragtiwari-agt/CueDesk/releases/tag/v2.0.0">
    <img src="https://img.shields.io/badge/Release-v2.0.0%20Midnight%20Blue-3987FF?style=for-the-badge" alt="CueDesk v2.0.0" />
  </a>
  <a href="https://github.com/Anuragtiwari-agt/CueDesk/releases/tag/v1.0.0">
    <img src="https://img.shields.io/badge/Baseline-v1.0.0%20Original-1E293B?style=for-the-badge" alt="CueDesk v1.0.0" />
  </a>
  <img src="https://img.shields.io/badge/Windows-10%20(2004%2B)%20%7C%2011%20x64-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/.NET%2010-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10 WPF" />
  <img src="https://img.shields.io/badge/Private%20Screen%20Mode-WDA__EXCLUDEFROMCAPTURE-35C98A?style=for-the-badge" alt="Private Screen Mode" />
  <img src="https://img.shields.io/badge/Tests-29%20Passing-10B981?style=for-the-badge" alt="29 xUnit Tests Passing" />
</p>

<p align="center">
  <strong>CueDesk</strong> is a local-first, native Windows desktop teleprompter engineered with <strong>C# / .NET 10 &amp; WPF</strong>.<br/>
  Built for daily stand-ups, sprint reviews, client calls, presentations, and technical interviews — keeping your speaking notes crystal clear to you while excluding the floating teleprompter from supported screen-sharing captures.
</p>

<p align="center">
  <a href="#releases--downloads"><strong>Releases &amp; Downloads</strong></a> ·
  <a href="#live-call-demo-microsoft-teams--google-meet"><strong>Live Call Demo</strong></a> ·
  <a href="#how-private-screen-mode-works"><strong>Private Screen Mode</strong></a> ·
  <a href="#core-features"><strong>Features</strong></a> ·
  <a href="#quick-build-test--package"><strong>Build &amp; Package</strong></a>
</p>

---

## Live Call Demo: Microsoft Teams & Google Meet

See the end-to-end workflow — preparing a stand-up script in **Teleprompter Studio V2**, clicking **Apply to Teleprompter**, presenting during a live **Teams / Google Meet** screen share, and verifying capture exclusion side-by-side:

<p align="center">
  <img src="assets/demo/cuedesk-teams-meet-demo.gif" alt="CueDesk Live Demo — Teleprompter Studio V2, Teams & Google Meet Screen Sharing, and Private Screen Mode" width="94%" />
</p>

<p align="center">
  <a href="assets/demo/cuedesk-teams-meet-demo.mp4"><strong>Watch / Download Full 720p H.264 MP4 Demo</strong></a>
</p>

1. **Draft & Style (`Teleprompter Studio V2`):** Write or pick a script (`# Yesterday`, `# Today`, `# Blockers`, `# Next Steps`), tune typography, glass opacity, and WPM cadence, then click **Apply to Teleprompter**.
2. **Go Live (`PRIVATE ON`):** Open the always-on-top floating teleprompter. On Windows 10 (Build `19041+`) and Windows 11, CueDesk applies `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)`.
3. **Share with Confidence:** Share your **Entire Display** or target **Application Window / Browser Tab** in Teams, Google Meet, or Zoom — your notes stay readable to your eyes while participants see only your clean workspace.

---

## How Private Screen Mode Works

<p align="center">
  <img src="assets/readme/cuedesk-privacy-flow.svg" alt="CueDesk Private Screen Mode Flow Diagram" width="100%" />
</p>

CueDesk uses the documented Windows Desktop Window Manager API (`WDA_EXCLUDEFROMCAPTURE` / `0x00000011`) rather than stealth or process hiding. Before any important call, open **Private Screen Mode → Run Capture Test** to run a live GDI `Graphics.CopyFromScreen` check and visually confirm exclusion.

| Sharing Mode | CueDesk Visibility to Call Participants | Notes |
| :--- | :--- | :--- |
| **Entire Display (Monitor)** | **Excluded** on Win10 `2004+` / Win11 | Recommended for switching across slides, IDE, and browser (Teams, Meet, Zoom, OBS Display Capture). |
| **Specific App Window** | **Excluded** (isolated to target app) | Select your target app (PowerPoint, VS Code, Chrome) — **never pick CueDesk** in a window picker. |
| **Browser Tab** | **Excluded** (isolated to browser DOM) | Browser tab capture never sees external desktop windows. |
| **External Camera / HDMI Capture** | **Visible** | Software display affinity cannot hide pixels photographed externally or sent over physical HDMI capture cards. |

> See [docs/PRIVACY_COMPATIBILITY.md](docs/PRIVACY_COMPATIBILITY.md) for the full compatibility matrix and OS fallback behavior.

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

| Area | Capabilities |
| :--- | :--- |
| **Workspace & Navigation** | `Dashboard`, `My Scripts`, `Teleprompter`, `Theme Studio`, `Teleprompter Studio` (`V2 Midnight Blue` & `V1 Original`), `Appearance`, `General Settings`, `Private Screen Mode`, `About` |
| **Rich Script Library & Editor** | Multi-script manager with pinning, search, categories, duplicate/rename/delete, autosave (`1–60s`), `H1`/`H2` sections, bullets, numbered lists, `**bold**`, `==highlight==`, Undo/Redo, and one-click Stand-up sections |
| **Teleprompter Studio V2 & V1** | Live side-by-side preview, 4-tab Appearance panel (`Typography`, `Background`, `Window`, `Layout`), Solid/Gradient/Transparent/Image backgrounds, blur, independent text/background opacity, 8 built-in teleprompter presets + 3 workflow presets + custom presets |
| **Theme Studio (App-Wide)** | 10 built-in app themes (`Midnight Dark`, `Pure Black`, `Graphite`, `Ocean Blue`, `Cyber Neon`, `Arctic White`, `Minimal Light`, `Professional Gray`, `Sunset`, `Emerald`) + Midnight Blue V2 + 13-token HSV/Hex editor & JSON import/export |
| **Deterministic Scroll Engine** | Smooth 60 FPS state machine with WPM duration estimator (`60–320 WPM`), countdown (`0–10s`), line delay, paragraph & section pauses, reverse scrolling, acceleration, easing (`Linear`, `EaseInOut`, `SmoothDamp`), active sentence focus, and section jumping |
| **Floating Multi-Monitor Window** | Always-on-top, Borderless / Minimal Pill / Compact / Fullscreen modes, per-monitor placement presets, DPI scaling, off-screen recovery, mouse-wheel control, and click-through passthrough (`WS_EX_TRANSPARENT`) |
| **System Tray & Hotkeys** | Notification area icon & context menu, close-to-tray, optional Windows startup (`HKCU\...\Run`), single-instance Mutex activation, and configurable shortcuts (`F5`–`F8`, `Up`/`Down`, `Ctrl++`/`Ctrl+-`, `Esc`) |
| **100% Local & Private** | Zero accounts, zero telemetry, zero network calls — atomic JSON persistence (`File.Replace`) under `%LocalAppData%\CueDesk\` with corrupt-file preservation and full backup bundles |

---

## Quick Build, Test & Package

```powershell
# 1. Build & run all 29 automated tests
dotnet build CueDesk.slnx -c Release
dotnet test CueDesk.slnx -c Release

# 2. Publish self-contained Windows x64 binary
dotnet publish src/CueDesk.App/CueDesk.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish/win-x64

# 3. Compile branded Windows installer (Inno Setup 6)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/CueDesk.iss

# 4. (Optional) Regenerate animated README SVGs, MP4, and GIF
python scripts/generate_readme_media.py
```

---

## Project Structure

```text
CueDesk/
├── assets/
│   ├── branding/                 # Master SVGs, 256px/48px PNGs, multi-res ICOs, Inno Setup BMPs
│   ├── demo/                     # Teams & Google Meet demo video (H.264 MP4 + palette GIF)
│   └── readme/                   # Animated SMIL SVGs (header banner, privacy flow, footer)
├── docs/
│   ├── ARCHITECTURE.md           # Technical architecture & module design
│   ├── VERSION_COMPARISON.md     # V1 Original vs V2 Midnight Blue comparison
│   ├── PRIVACY_COMPATIBILITY.md  # Windows/Teams/Zoom/Meet/OBS capture compatibility
│   ├── MANUAL_TESTING.md         # QA verification checklist
│   └── INSTALL_GUIDE.md          # End-user & developer build guide
├── installer/
│   └── CueDesk.iss               # Inno Setup 6 Windows x64 installer script
├── scripts/
│   ├── generate_branding.py      # Brand logo & icon suite generator
│   └── generate_readme_media.py  # Animated SVG & 2x-SSAA demo video/GIF generator
├── src/
│   ├── CueDesk.Core/             # Models, ScriptParser, TeleprompterEngine, JsonStorageService
│   ├── CueDesk.Platform/         # Win32 P/Invoke, PrivacyService, MultiMonitor, Tray, Hotkeys
│   └── CueDesk.App/              # WPF UI (V1 + V2 Studios, Theme Studio, Floating Teleprompter)
├── tests/
│   └── CueDesk.Tests/            # 29 xUnit tests (Engine, Parser, Storage, Themes, V2, Privacy)
└── CueDesk.slnx                  # .NET 10 Solution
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
