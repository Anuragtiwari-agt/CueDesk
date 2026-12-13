# CueDesk

**Your desktop speaking assistant.**

CueDesk is a production-quality, local-first Windows desktop teleprompter built with **C# / .NET 10** and **WPF**. Designed for daily stand-ups, sprint reviews, client calls, presentations, and technical interviews, CueDesk keeps your speaking notes visible to you while excluding the floating teleprompter from supported screen-sharing captures.

---

## Key Features

- **Workspace & Navigation:** Dashboard, My Scripts, Teleprompter, Theme Studio, Teleprompter Studio, Appearance, General Settings, Private Screen Mode, and About sections.
- **Theme Studio:** 10 built-in application themes (`Midnight Dark`, `Pure Black`, `Graphite`, `Ocean Blue`, `Cyber Neon`, `Arctic White`, `Minimal Light`, `Professional Gray`, `Sunset`, `Emerald`) plus a 13-token custom theme editor, interactive HSV/Hex color picker, import/export, and independent app vs. teleprompter theming.
- **3-Panel Teleprompter Studio:** Basic and Advanced modes covering Typography (installed Windows fonts, letter spacing, sentence/paragraph/secondary colors), Backgrounds (Solid, Gradient, Transparent, Image, Blur, independent text/background opacity), Window geometry & presets, Reading Layout, Scrolling (reverse scroll, easing, acceleration, section pauses), Reading Assistance HUD, and 8 built-in + custom teleprompter presets.
- **Complete Script Editor:** Multi-script library, categories, search, duplicate, delete, autosave, formatting toolbar (`H1`, `H2`, `**Bold**`, `==Highlight==`, bullets, numbered lists), and optional stand-up structure (*Yesterday*, *Today*, *Blockers*, *Additional updates*, *Questions and discussion points*).
- **Real-Time Live Teleprompter Preview:** Side-by-side preview beside the editor and a full Preview Studio that reflect every text, background, scroll, and layout change immediately.
- **Intelligent Scrolling Engine:** Smooth vertical scroll, configurable speed, WPM reading-time estimate, line transition delay, paragraph pauses, pre-scroll countdown (`0–10s`), section jumping, and active paragraph focus highlighting.
- **Floating Teleprompter Window:** Always-on-top, movable, resizable, multi-monitor aware, borderless/minimal/fullscreen modes, solid or transparent background with adjustable opacity, mouse-wheel & keyboard controls, and optional click-through mode.
- **Private Screen Mode (`WDA_EXCLUDEFROMCAPTURE`):** Uses Windows `SetWindowDisplayAffinity` to keep your notes visible to you while excluding them from supported Windows screen captures, plus a built-in **Live Capture Self-Test** and honest compatibility guide.
- **System Tray & Global Shortcuts:** Minimize to notification area, launch with Windows (optional, zero stealth), configurable shortcuts (`F5`–`F8`, `Up`/`Down`, `Ctrl++`/`Ctrl+-`, `Esc`), and meeting-conflict warnings.
- **100% Local & Reliable:** Atomic JSON persistence in `%LocalAppData%\CueDesk\`, export/import, full backup/restore, and single-instance activation.

---

## Documentation

- [Architecture & Technical Evaluation](docs/ARCHITECTURE.md)
- [V1 vs. V2 Version Comparison](docs/VERSION_COMPARISON.md)
- [Development Plan](docs/DEVELOPMENT_PLAN.md)
- [Screen-Sharing Privacy & Compatibility](docs/PRIVACY_COMPATIBILITY.md)
- [Manual Testing Checklist](docs/MANUAL_TESTING.md)
- [Installation & Build Guide](docs/INSTALL_GUIDE.md)

---

## Quick Build & Test

```powershell
# Build & run automated tests
dotnet build CueDesk.slnx
dotnet test CueDesk.slnx

# Publish & build Windows installer (Inno Setup 6)
dotnet publish src/CueDesk.App/CueDesk.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish/win-x64
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/CueDesk.iss
```
