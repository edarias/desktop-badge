# DesktopBadge

Always see which Windows 11 virtual desktop you are on, and jump straight to any of them.

Windows 11 has no way to keep the current desktop's name on screen, and no shortcut that goes
directly to desktop 3. DesktopBadge is a small tray app that adds both:

- **Number in the tray**, one color per desktop: ![1](docs/icon-1-32.png) ![2](docs/icon-2-32.png) ![3](docs/icon-3-32.png)
- **Name in a small corner label**, click-through and never in your way: ![label](docs/label-3.png)
- **`Ctrl+F1` to `Ctrl+F9`** jumps to that desktop. The tray menu lists the desktops by name too.

It uses the names you gave your desktops in Task View. An unnamed desktop shows as "Desktop 5",
as Windows does.

## Why another virtual desktop tool

Most tools in this space call Windows' internal virtual desktop interfaces. Those are undocumented
and Microsoft rearranges them between releases, so the tools break until someone ships a new build.

DesktopBadge avoids them completely:

| Job | How |
|---|---|
| Know the current desktop and its name | Reads `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops` and waits on the registry change notification (`RegNotifyChangeKeyValue`). No polling. |
| Jump to a desktop | Replays the built-in `Win+Ctrl+Left/Right` shortcut the right number of times (`SendInput`), then checks the registry and sends any steps Windows dropped. |
| Hotkeys | `RegisterHotKey`. No keyboard hook. |
| Label on every desktop | A plain tool window, which Windows shows on all desktops. The documented `IVirtualDesktopManager` is the fallback. |

The trade-off: a jump is not instant. You see the desktops slide past, about half a second per step.

No admin rights, no service, no scheduled task, no third-party DLL, no network access.

## Download

[Download](../../releases/latest) one of the two files. Both include .NET, so there is nothing else
to install. Windows 11, 64-bit.

- `DesktopBadge-Setup-<version>.exe` installs for your user only (no administrator rights), starts
  DesktopBadge at sign-in, and adds a Start menu shortcut and an uninstall entry.
- `DesktopBadge-<version>-portable.zip` holds a single `DesktopBadge.exe` that runs from anywhere,
  with nothing to install. It does not start at sign-in by itself.

Developed and tested on one PC only (Windows 11 build 26300). Other builds are untested; if it does
not work on yours, please [open an issue](../../issues).

### Windows says "Windows protected your PC"

The files are not code-signed (signing certificates cost a yearly fee), so SmartScreen warns about
them. Click **More info → Run anyway**. To check that your download is the published one, compare
its SHA-256 hash with the one listed on the release page:

```powershell
Get-FileHash .\DesktopBadge-* -Algorithm SHA256
```

## What the installer does

It installs for the current user only:

| Item | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Programs\DesktopBadge\` |
| Start at sign-in (optional) | value `DesktopBadge` in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| Start menu shortcut | `DesktopBadge.lnk` in your Start menu Programs folder |
| Installed apps entry | `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopBadge` |

The installer and the app are the same file: installing copies it into the program folder as
`DesktopBadge.exe`, so nothing else is unpacked or downloaded.

On first start the exe unpacks its .NET files to `%TEMP%\.net\DesktopBadge\` (about 105 MB) and runs
from there. That keeps the download small and the running app light (about 12 MB of private memory;
loading the packed files into memory instead cost about 40 MB more). If the folder is cleaned up it
is unpacked again at the next start, and a new version removes the old version's folder.

Uninstall from Settings > Apps > Installed apps, or run the installer again and press Uninstall.
It does not remove that unpack folder; delete `%TEMP%\.net\DesktopBadge` yourself if you want it gone.
The uninstaller leaves one file in `%TEMP%` (`DesktopBadge-removed-*.exe`), because a running
program cannot delete itself. It is safe to delete.

## Using it

- Windows puts new tray icons in the overflow (`^`). Drag the icon onto the taskbar once, or turn it
  on under Settings > Personalization > Taskbar > Other system tray icons.
- **Left-click** the icon: show or hide the name label.
- **Right-click:** jump to a desktop, turn the hotkeys on or off, show the label, pick its position
  (top left, top center, top right, bottom left, bottom right), Exit.
- Your choices are saved in `DesktopBadge.settings.json` beside the exe.

## Command line

| Command | What it does |
|---|---|
| `DesktopBadge.exe` | Run the tray app (one instance per session). |
| `DesktopBadge.exe --goto N` | Jump to desktop N. Works with or without the tray app running. |
| `DesktopBadge.exe --exit` | Ask the running tray app to exit. |
| `DesktopBadge.exe --trace` | Run and log every event to `DesktopBadge.trace.log` beside the exe. |
| `DesktopBadge.exe --dump FILE` | Write the desktop state as text and exit. |
| `DesktopBadge.exe --render-png DIR [NAME...]` | Draw the icons and labels as PNG files and exit. With names, draws made-up desktops (how the images in `docs\` were made). |
| `DesktopBadge.exe --setup` | Open the installer window (the portable exe can install itself this way). |
| `DesktopBadge.exe --install --quiet` | Install or update with no window. |
| `DesktopBadge.exe --uninstall --quiet` | Remove with no window. |

## Limits

- **Admin windows:** a jump does not work while an elevated window has focus. Windows does not
  deliver simulated keys there.
- **`Win+Ctrl+number`** is not used for the hotkeys because Windows owns it (taskbar apps).
- **`Ctrl+F1` to `Ctrl+F9`** belong to DesktopBadge while the hotkeys are on, so other programs do
  not get them (for example `Ctrl+F4` to close a tab). Turn the hotkeys off in the tray menu to
  give them back.
- **The label** sits on the primary screen only.
- **The registry key** this reads is not documented by Microsoft. It has kept its shape through
  Windows 11, but a future release could move it. If the number stops changing after a Windows
  update, `DesktopBadge\DesktopState.cs` is the one file to look at.
- A hotkey with a number above your desktop count does nothing.

## For developers

You don't need to build anything to use the app. To build from source, the only prerequisite is the
[.NET 11 SDK](https://dotnet.microsoft.com/download).

**Build and run** (a small exe that uses the .NET runtime already on your PC):

```powershell
cd DesktopBadge
dotnet publish -c Release -o ..\bin
..\bin\DesktopBadge.exe
```

**Build the release files** (self-contained, .NET inside):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This writes `dist\DesktopBadge-Setup-<version>.exe` and `dist\DesktopBadge-<version>-portable.zip`
and prints their SHA-256. If you downloaded the source as a ZIP, keep the `-ExecutionPolicy Bypass`
part: Windows marks scripts from the internet as blocked.

**Notes**

- .NET 11, Windows Forms, no package dependencies.
- To test the installer beside a real install, set `$env:DESKTOPBADGE_SETUP_TEST = 'Test'` first:
  every folder, registry name and shortcut then gets the suffix `Test`.

## Source layout

| File | Role |
|---|---|
| `DesktopBadge\DesktopState.cs` | Reads the desktops, their order and names from the registry. |
| `DesktopBadge\DesktopWatcher.cs` | Registry change notification. |
| `DesktopBadge\DesktopSwitcher.cs` | The jump: wait for key release, send the shortcut, verify. |
| `DesktopBadge\HotkeyWindow.cs` | `Ctrl+F1..F9`. |
| `DesktopBadge\BadgeIcon.cs`, `NameLabel.cs` | Drawing the tray icon and the label. |
| `DesktopBadge\BadgeApp.cs` | Tray menu and wiring. |
| `DesktopBadge\SetupCommands.cs`, `Installer.cs`, `SetupForm.cs` | The installer side of the same exe: install, update, uninstall. |

## License

[MIT](LICENSE). Windows is a trademark of Microsoft Corporation. This project is not affiliated
with, endorsed by, or sponsored by Microsoft.
