<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# Tesselware Repair Desk

Repair Desk 0.3.0 is a local-first Windows 11 diagnostic and recovery desk from Tesselware Labs. It collects system indicators, builds an explicit plan, exports reports, manages local history with backup and undo, and can call Windows SystemRestore WMI when the process is already elevated.

The product keeps high-risk Windows changes behind preview and confirmation. The current release never modifies the registry, services, drivers, Windows Update state or system files. Its one system write is an explicit Windows restore-point call that requires an already elevated process and reports the WMI result.

## Requirements

- Windows 11 x64
- .NET 8 SDK for building
- The framework-dependent build needs the .NET 8 Windows Desktop runtime
- The self-contained portable package includes the runtime

## Build and run

```powershell
dotnet build .\Tesselware.RepairDesk.sln --configuration Release
dotnet test .\Tesselware.RepairDesk.sln --configuration Release
dotnet run --project .\src\RepairDesk.App\RepairDesk.App.csproj --configuration Release
```

## Product flow

1. Choose a diagnostic profile.
2. Run the read-only Windows health scan.
3. Review the snapshot and open the repair plan.
4. Select an available action and read its consequence.
5. Export a JSON report or clear local history with a backup.
6. Use undo to restore the most recent local-history backup.

The plan also shows a preview-only Windows restore point action. It is intentionally blocked until the project has a signed elevation worker and a tested rollback story.

## Release packaging

Create a self-contained win-x64 ZIP

```powershell
.\scripts\package.ps1 -Version 0.3.0 -Runtime win-x64 -SelfContained
```

The package is written to `release\packages\Tesselware-RepairDesk-0.3.0-win-x64-portable.zip`.

Build the installer when Inno Setup is available

```powershell
.\scripts\build-installer.ps1 -Version 0.3.0
```

`installer\Tesselware.RepairDesk.iss` remains the reproducible source when `iscc` is unavailable.

## Persistence

- `%LocalAppData%\Tesselware\RepairDesk\history.json` stores bounded diagnostic runs.
- `settings.json` stores theme and selected profile.
- `profiles.json` stores user-created diagnostic profiles.
- `history.backup-*.json` files are created before local-history clearing.

## What the Windows scan reads

- Windows product name and display version from a fixed registry key
- OS architecture
- Uptime
- Physical memory estimate through the Windows kernel API with a managed fallback
- Free and total capacity on the system drive

## Project map

- `src/RepairDesk.Core` contains domain models and health policy.
- `src/RepairDesk.App` contains the WPF shell, services, resource dictionaries and view model.
- `tests/RepairDesk.Core.Tests` contains policy and persistence integration tests.
- `docs/architecture.md` describes modules, APIs, persistence and the safe write boundary.
- `docs/ux-ui.md` documents the Fluent desktop surface and interaction states.
- `docs/threat-model.md` defines the safe repair boundary.
- `docs/visual-qa.md` records GUI checks and environment limits.
- `LICENSE` contains the MIT license.
- `PRIVACY.md` describes local data handling.

## Design notes

The machine does not have the WinUI 3 workload installed, so the release uses WPF on .NET 8 with native Windows controls and local resource dictionaries. A QA-only `--qa-topmost` flag exists for isolated window inspection. Normal launches are not always-on-top.

Brand decisions use `A:\20ads\BRAND.md` as the source. The project name and visual identity remain temporary.

