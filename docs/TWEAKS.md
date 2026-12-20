# Registry changes and command inventory

FrameForge 0.1.0 makes only the following per-user registry changes. It does not execute shell commands, PowerShell, `sc.exe`, `netsh`, or `powercfg`.

| UI setting | Registry path (HKCU) | Value | Effect |
|---|---|---|---|
| Reduce Windows visual effects | `Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects` | `VisualFXSetting` = DWORD `2` | Selects the Windows visual-effects preference for best performance. |
| Disable transparency effects | `Software\Microsoft\Windows\CurrentVersion\Themes\Personalize` | `EnableTransparency` = DWORD `0` | Disables transparency in the Windows shell. |
| Disable background Game DVR capture | `Software\Microsoft\Windows\CurrentVersion\GameDVR` | `AppCaptureEnabled` = DWORD `0` | Disables per-user background capture behavior. |

## Backups and rollback

Before applying a selected batch, FrameForge records the previous existence, value and registry type of each affected value in:

`%LocalAppData%\FrameForge\backups\backup-<UTC timestamp>.json`

The Restore page restores the latest batch and then removes that backup file. Keep this folder if you want to retain recovery data.

## Deliberately not implemented

These settings are not applied by this release because their effect is hardware-, driver-, or workload-dependent, or they can break expected Windows behavior:

- HAGS, HPET, timer resolution and BCD edits.
- Disabling SysMain or other Windows services.
- TCP autotuning, Nagle and network throttling registry edits.
- Forcing High/Realtime process priority or changing CPU affinity.
- Global V-Sync changes and fullscreen compatibility flags.
- Deleting Prefetch, shader caches or driver caches.
- Disabling Defender, Windows Update, telemetry infrastructure or security features.
- Automatic driver, runtime or third-party application installation.
- BIOS, voltage, frequency or overclock settings.

There are no universal settings in these groups that guarantee a higher gaming frame rate. A future implementation should be opt-in, explain trade-offs, check Windows build compatibility, back up every original value and provide a tested rollback path.
