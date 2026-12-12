# CueDesk — Installation & Build Instructions

## End-User Installation

1. Download or locate `installer/output/CueDesk-Setup.exe`.
2. Double-click `CueDesk-Setup.exe` and follow the installation wizard.
3. Choose whether to create a **Desktop shortcut** (a **Start Menu** shortcut is created automatically).
4. Launch **CueDesk** from the Start Menu or Desktop shortcut.
5. No internet connection or account login is required. All scripts and settings are saved locally in `%LocalAppData%\CueDesk\`.

### Upgrading & Uninstalling
- **Upgrade:** Run a newer `CueDesk-Setup.exe` directly over an existing installation. Your scripts and settings in `%LocalAppData%\CueDesk\` are preserved automatically.
- **Uninstall:** Open Windows **Settings → Apps → Installed apps → CueDesk → Uninstall** (or run the Start Menu uninstaller).

---

## Developer Build Instructions

### Prerequisites
- Windows 10 (2004 / Build 19041+) or Windows 11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.405` or later)
- Python 3.10+ with `Pillow` (optional, only to regenerate branding assets)
- [Inno Setup 6](https://jrsoftware.org/isinfo.php) (to build `CueDesk-Setup.exe`)

### Regenerate Branding Assets (Optional)
```powershell
python scripts/generate_branding.py
```

### Build & Run Tests
```powershell
dotnet build CueDesk.slnx -c Release
dotnet test CueDesk.slnx -c Release
```

### Publish Self-Contained Windows x64 Binary & Build Installer
```powershell
dotnet publish src/CueDesk.App/CueDesk.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish/win-x64
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer/CueDesk.iss
```
The compiled installer is output to `installer/output/CueDesk-Setup.exe`.
