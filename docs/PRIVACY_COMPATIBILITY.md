# CueDesk — Screen-Sharing Privacy & Compatibility Guide

## How Private Screen Mode Works

CueDesk implements **Private Screen Mode** using the documented Windows Desktop Window Manager (DWM) API:

```csharp
SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE); // 0x00000011
```

- **Introduced in:** Windows 10 Version 2004 (OS Build 19041) and supported in Windows 11.
- **Physical Display Behavior:** Your CueDesk floating teleprompter remains **100% visible to you** on your monitor.
- **Capture Behavior:** Windows desktop composition excludes the window surface from supported screen-capture APIs (rather than rendering a black box like legacy `WDA_MONITOR`).
- **Graceful Fallback:** On Windows versions older than Build 19041, CueDesk detects the unsupported OS build, keeps normal window visibility (`WDA_NONE`), displays an explicit **UNSUPPORTED OS** indicator, and never falsely claims your notes are hidden.

---

## Sharing Mode Distinctions (Critical)

1. **Sharing an Entire Display (Monitor)**
   - Recommended when you need to switch between multiple apps (IDE, slides, terminal, browser).
   - `WDA_EXCLUDEFROMCAPTURE` excludes the floating teleprompter from standard Windows screen capture.

2. **Sharing a Specific Application Window**
   - Always select your **target application** (PowerPoint, VS Code, Chrome, Figma, etc.) — **never select CueDesk** as the shared window.
   - If a user explicitly selects the CueDesk window itself in a window picker, capture APIs will either fail to capture frames or render a blank/black frame depending on the meeting client.

3. **Sharing a Browser Tab**
   - Browser tab sharing (e.g., Google Meet / Teams Web tab share) captures only the browser tab DOM/compositor surface, so desktop windows like CueDesk are inherently excluded.

---

## Application Compatibility Matrix

| Application / Capture Tool | Sharing Mode | Status | Technical Notes & Caveats |
| :--- | :--- | :--- | :--- |
| **Windows Screen Capture (DXGI / WGC / GDI)** | Entire Display | **Excluded** | Verified via CueDesk's built-in `Run Capture Test` (`Graphics.CopyFromScreen`) on Windows 11 Build 26300. |
| **Windows Snipping Tool** | Region / Fullscreen Snip | **Excluded** | Modern Windows 10/11 Snipping Tool uses DWM/WGC capture, which honors `WDA_EXCLUDEFROMCAPTURE`. |
| **Microsoft Teams (Desktop)** | Entire Display | **Excluded (Win10 2004+ / Win11)** | Desktop Teams uses Windows Graphics Capture / DXGI. Avoid sharing via VDI/Remote Desktop unless verified inside that session. |
| **Microsoft Teams (Desktop)** | Specific Window / Tab | **Safe when sharing target app** | Do not pick CueDesk in the window picker. |
| **Zoom (Desktop)** | Entire Display | **Excluded (Default Mode)** | Zoom's default Windows capture honors `WDA_EXCLUDEFROMCAPTURE`. If Zoom's *Settings → Share Screen → Advanced → Screen capture mode* is manually forced to legacy GDI/BitBlt on older systems, run a test call first. |
| **Google Meet (Chrome / Edge)** | Entire Display | **Excluded (Win10 2004+ / Win11)** | Chromium on Windows 10 2004+ uses WGC/DXGI for screen sharing. |
| **Google Meet (Chrome / Edge)** | Browser Tab | **Isolated** | Tab capture never sees external desktop windows. |
| **OBS Studio** | Display Capture (DXGI / WGC) | **Excluded** | Display Capture excludes CueDesk. If using OBS Window Capture specifically targeting CueDesk with BitBlt, it may render black/blank. |
| **Hardware Capture Cards / External Cameras** | Physical HDMI / Phone Camera | **Not Excludable** | Software display affinity cannot hide pixels already sent over an HDMI cable to an external capture box or photographed by a camera. |

---

## Built-In Live Verification

Before an important call:
1. Open **CueDesk → Private Screen Mode**.
2. Click **Run Capture Test** (or toggle *Also exclude Main Configuration Window from capture* to watch the electric-blue test swatch vanish from the captured screenshot while remaining visible to your eyes).
3. For external meeting software (Teams/Zoom/Meet/OBS), start a quick solo test meeting or OBS preview to verify your exact capture driver and client version.
