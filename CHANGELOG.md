# Changelog

## 2.2.1 — 2026-12-16

- Show the pending release alongside battery levels in the tray tooltip.
- Explain the lack of background notifications in manual-only mode.
- Log notification requests separately and retry failed requests at the next scheduled check.

## 2.2.0 — 2026-12-16

- Add a Settings screen with offline release notes and a preview of the latest GitHub release.
- Default to notifications and manual installation. Preserve disabled background checks.
- Allow automatic installation as an option. Verify the chosen version again before installing.

## 2.1.1 — 2026-12-16

- Show the time of the latest successful version check in the tray menu.
- Distinguish manual and automatic checks in update.log.
- Read the displayed version from the running assembly and test the tray status.

## 2.1.0 — 2026-12-16

- Check GitHub Releases at startup and every six hours, with manual checks and opt-out in the tray menu.
- Verify SHA-256 digests, a detached RSA signature, and the executable version before installing.
- Replace the main app in place. Restore the previous version on startup failure.
- Add isolated upgrade, rollback, and package tampering tests.

## 2.0.1 — 2026-12-16

- Send one mode change and check the reported state up to four times when the earbuds still return the previous value.
- Record the requested and reported listening and game modes for each check.
- Test immediate, delayed, mismatched and missing replies.
- Verified ANC, transparency, normal mode, both game-mode transitions and battery readings on Air5 Pro. The owner confirmed audible playback.

## 2.0 — 2026-12-16 · Design preview

- Introduce a two-column layout, a white Air5 Pro cover, light and dark themes and low-battery indicators.
- Add an offline demo and keep the audio-first connection sequence introduced in 1.6.
- Archive this preview as source only. See the [full history](docs/RELEASE-HISTORY.md).

## 1.6 — 2026-10-17

- Wait for an active Air5 Pro Windows audio endpoint before opening BLE.
- Require at least eight seconds of endpoint stability; reset on disconnect.
- Release BLE resources when audio disappears.
- Show Windows audio and control connection states separately.
- Add query-verified game mode controls in the window and tray.
- Preserve ANC/transparency/normal, battery, startup, reconnection and local logs.
- User validated power-cycle audio reconnection, audible video playback and game mode.

## Earlier development

- 1.5.1: connection lifecycle diagnostics.
- 1.5: automatic retry while the earbuds are off or disconnected.
- 1.4: per-user Windows startup and hidden launch.
- 1.3: system tray controls and battery status.
- 1.2: normal mode restored after comparing earbud touch controls.
- 1.0–1.1: initial portable WPF application and mode/battery controls.

EQ experiments are excluded from the shipped application.
