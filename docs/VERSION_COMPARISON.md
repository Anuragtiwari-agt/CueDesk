# CueDesk — Teleprompter Studio V1 vs. V2 Version Comparison

## Version Control & Preservation Strategy

- **Git Baseline Branch (`main`):** Contains the intact V1 baseline commit (`fb93c02`).
- **Git Feature Branch (`feature/teleprompter-studio-v2`):** Houses **Teleprompter Studio V2 — Midnight Blue** alongside the preserved **V1 Original** implementation.
- **Runtime Version Switcher:** Developers and users can switch seamlessly between **Teleprompter Studio V1 — Original** and **Teleprompter Studio V2 — Midnight Blue** directly inside the Teleprompter Studio header or in **General Settings**, without losing scripts, presets, themes, or settings.
- **Pre-V2 Data Checkpoint:** On first V2 launch, `JsonStorageService.CreatePreV2BackupSnapshotIfNeeded()` automatically saves a backup copy of existing `settings.json`, `scripts.json`, `themes.json`, and `presets.json` in `%LocalAppData%\CueDesk\backups\pre-v2-checkpoint\`.

---

## Side-by-Side Feature Comparison

| Aspect | Teleprompter Studio V1 (Original) | Teleprompter Studio V2 (Midnight Blue) |
| :--- | :--- | :--- |
| **UI Component** | `Views/TeleprompterStudioView.xaml` | `Views/TeleprompterStudioV2View.xaml` |
| **Color Identity** | Midnight Dark (`#0D0F14` / `#2563EB` / `#38BDF8`) | Midnight Navy (`#101827`), Deep Charcoal (`#171C25`), Electric Blue (`#3987FF`), Success Green (`#35C98A`), Secondary Gray (`#A6B0BF`) |
| **Header & Actions** | Studio title, Basic/Advanced mode switch, Unsaved badge, Discard, Reset, Save Preset/Theme, `APPLY TO TELEPROMPTER` | Branded header with logo, subtitle (*"Create, customize and deliver with confidence."*), V1/V2 version switcher, Saved/Unsaved indicator, Discard, Reset, Save as Preset/Theme, `Apply to Teleprompter` |
| **Top Tab Navigation** | Category navigation rail on left | Top workspace tabs: **Editor & Preview**, **Themes**, **Presets** (tab switching preserves unsaved edits) |
| **Main Workspace Layout** | Categories (Left) \| Live Preview (Center) \| Controls (Right) | **Script Editor** (Left) \| **Live Teleprompter Preview** (Center) \| **4-Tab Appearance Settings** (Right) + responsive `GridSplitter`s |
| **Inline Script Editing** | Dedicated `My Scripts` tab | Integrated directly in Left Column with Script dropdown, `+ New`, `⋯` options, Bold/Italic/Underline/Bullets/Numbered/Alignment/Links/Undo/Redo, `Yesterday`/`Today`/`Blockers`/`Next Steps` quick-inserts, live word count & duration |
| **Right Appearance Tabs** | 7 left-nav categories | 4 dedicated pill tabs: **Typography**, **Background**, **Window**, **Layout** |
| **Bottom Control Bar** | Transport controls under preview | Full-width bottom bar: Quick Presets dropdown (Left), Scroll Speed slider + WPM badge + Cadence popover + Start/Pause/Restart (Center), clickable **Private Screen Mode** indicator (Right) |
| **Quick Preset Cards** | Preset list in category view | Dedicated `Presets` tab featuring `Presentation Mode`, `Daily Stand-up`, `Client Meeting`, `Focus Mode`, `Minimal Glass`, `+ Create Preset`, Rename/Duplicate/Delete Custom, and `Restore Built-in Presets` |
| **Shared Core & Privacy** | `CueDesk.Core`, `TeleprompterCanvasControl`, `PrivacyService` (`WDA_EXCLUDEFROMCAPTURE`) | Reuses the exact same `CueDesk.Core` engine, `TeleprompterCanvasControl`, `TeleprompterWindow`, and `PrivacyService` (`WDA_EXCLUDEFROMCAPTURE`) |
