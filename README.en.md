# Air5 Control

**A Windows tray companion for SOUNDPEATS Air5 Pro.**

[Türkçe](README.md) · [Download v2.1.1 for Windows](https://github.com/ardacob/air5-control/releases/latest/download/Air5-Control-win-portable.zip) · [History](docs/RELEASE-HISTORY.md) · [Protocol](docs/PROTOCOL.md)

Control ANC, transparency, normal listening and game mode; view left/right/case battery levels; start with Windows and reconnect automatically. The application sends no EQ or gain commands. This is an independent project, not affiliated with SOUNDPEATS.

![Air5 Control dark theme with sample data](docs/images/main-window.png)

**v2.1.1** shows the running version and the time of the last successful check in the tray menu. With automatic updates enabled, v2.1.0 installs this release automatically.

[Light theme](docs/images/light.png) · [Low battery](docs/images/transparency.png) · [Disconnected](docs/images/waiting.png)

## Get started

Exit any older copy from its tray menu. Download the portable ZIP from [Releases](https://github.com/ardacob/air5-control/releases/latest), extract it to a permanent folder, pair your earbuds in Windows Bluetooth settings, and run **Air5-Control.exe**. No administrator rights are required. The executable is unsigned.

The application starts in the notification area. Double-click its icon to open the window; right-click for modes, game mode, battery, refresh, reconnect, startup and Exit. Closing or minimizing the window hides it to the tray.

On its first normal run, Windows startup is enabled by default for the current user. Disable it through **Windows ile başlat**. Your preference is retained. After moving the executable, run it once from its new location to refresh an enabled startup entry.

The sun and moon button switches themes. The main app remembers your choice. **Air5-Demo.exe** in the same ZIP uses sample data without opening Bluetooth or changing your startup preference.

## Automatic updates

Users on v2.0.1 and earlier need to install the latest release once. Keep **Air5-Control.exe** in a writable folder under its original name. It checks the latest stable release 20 seconds after launch and every six hours thereafter. When an update is available, it verifies GitHub SHA-256 digests, the RSA signature, and the embedded version before replacing the main executable and restarting. If startup fails, it attempts to restore the previous version. Settings and logs stay in place. The demo and source files ship separately inside the full ZIP.

Right-click the tray icon to toggle **Otomatik güncelleme** (enabled by default) or choose **Güncellemeleri denetle** to check and install now. See [release instructions](docs/UPDATES.md).

## Audio-first reconnection

The BLE control channel and the Windows audio connection are separate. Since version 1.6, the application waits for a matching active Windows render endpoint, observes the same endpoint for at least eight seconds, then opens BLE. If the audio endpoint disappears, BLE resources are released. Manual reconnect follows the same gate.

The application checks every three seconds, waits at least fifteen seconds after failed operations, and refreshes connected battery/mode information about every thirty seconds. It does not change pairing, the Bluetooth radio, the Windows default audio device or EQ. It does not reapply ANC or game mode on reconnect.

## Scope

- Windows, .NET Framework 4.8, and Windows Bluetooth support.
- Developed for the exact paired name **SOUNDPEATS Air5 Pro**. Other models, including Pro+, are not supported by assumption.
- Case battery is the last value reported by the earbuds, not an independent live measurement.
- Game mode is enabled only after a valid state reply and verified by querying again after a change. No latency value has been measured or promised.
- Adaptive EQ is not read, backed up or rewritten. The normal/ANC bass difference was also observed with the earbuds' touch controls.
- An active render endpoint does not prove that it is selected as default or that a listener can hear playback.

## Build and test

Use Windows PowerShell 5.1:

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Derle.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test.ps1
~~~

The build uses .NET Framework CodeDOM, WPF/Windows Forms and Windows WinMetadata. It requires no NuGet packages. It creates Air5-Control.exe and Air5-Demo.exe in the repository root with the UI, product image, icon and manifest embedded.

The automated checks exercise the audio gate, endpoint filtering, retry timing, command allowlist and response decoding. On Air5 Pro firmware S1_20250410_V2.2, version 2.0.1 verified all three listening modes, game mode in both directions and all three battery readings. The owner confirmed audible playback. Version 1.6 was user-tested on Air5 Pro firmware S1_20250410_V2.2, including power-cycle reconnection, audible video playback and game mode.

## Data and removal

Version checks and downloads contact GitHub over HTTPS. The app sends no telemetry, earbud information or logs. The local update.log records update results. Diagnostics are local: connection.log records audio/control transitions and game-mode results; air5.log contains exception details. Review logs before sharing them.

Startup uses HKCU\Software\Microsoft\Windows\CurrentVersion\Run (Air5Control), with a preference under HKCU\Software\Air5Control. Turn startup off, choose Exit and delete the folder to remove the application. The small preference key can remain.

## Repository

- src/ — C# implementation, WPF XAML, icon and manifest.
- Derle.ps1 — build entry point.
- scripts/Test.ps1 — automated checks without Bluetooth or startup registration.
- docs/ — protocol, architecture and troubleshooting.
- .github/workflows/build.yml — Windows build/test workflow.

[MIT license for code](LICENSE) · [Image credit](docs/DESIGN.md). SOUNDPEATS and product names belong to their respective owners.

## Version history

[Detailed history](docs/RELEASE-HISTORY.md) describes every application version from 1.0 through 2.1.1. [Historical source snapshots](history/README.md) retain their contents. Only the latest release has an executable download; older binaries are not distributed.
