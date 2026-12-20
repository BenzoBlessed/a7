# FrameForge

A Windows 10/11 desktop utility built with **C# + WPF + .NET 8**. FrameForge focuses on transparent, reversible Windows configuration rather than dubious "FPS boost" promises.

## Current scope

- Dark Fluent-inspired WPF shell with dashboard and navigation.
- Hardware overview: Windows version, processor name, logical threads, installed RAM.
- Reversible, per-user Windows settings:
  - Visual effects preference
  - Transparency effects
  - Xbox Game DVR capture policy
- Every applied value is backed up to `%LocalAppData%/FrameForge/backups`.
- Restore the previous values from the app.
- No console windows; no PowerShell scripts.
- No automatic service disabling, HPET changes, timer hacks, driver changes, overclocking, or process priority escalation.

## Important performance note

There is no universal registry recipe that guarantees more FPS. Results depend on the game, driver, hardware, Windows build, and current configuration. FrameForge labels changes by their actual effect and avoids applying settings that are known to be workload-dependent or difficult to reverse.

The initial release intentionally uses **HKCU-only** settings and does not require administrator privileges. This keeps the first version safer and avoids elevating the entire UI. Features that genuinely require elevation should later use a small, signed helper with an explicit UAC prompt.

## Build

Requirements:
- Windows 10 1903+ or Windows 11
- .NET 8 SDK
- Visual Studio 2022 (optional)

From the repository root:

```powershell
dotnet restore .\src\FrameForge\FrameForge.csproj
dotnet build .\src\FrameForge\FrameForge.csproj -c Release
dotnet run --project .\src\FrameForge\FrameForge.csproj
```

Publish a self-contained single-file build:

```powershell
dotnet publish .\src\FrameForge\FrameForge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Output is written under `src/FrameForge/bin/Release/net8.0-windows/win-x64/publish`.

## Safety

- Create a Windows restore point before broad system maintenance.
- Review each setting before applying it.
- Close games before changing gaming-related settings.
- Restore settings through FrameForge if an application behaves unexpectedly.
- Backups are local JSON files. Do not delete the backup directory if you may want to roll back.

## Roadmap

- More system inventory and temperature monitoring through an optional hardware-monitoring provider.
- Restore point creation with explicit elevation.
- Per-game profiles and Windows graphics preference shortcuts.
- Startup app review and safe cleanup tools.
- Import/export of user profiles.
- Automated tests for registry backup and rollback.

## License

MIT. See [LICENSE](LICENSE).
