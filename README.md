# Tesselware Repair Desk
[Product page](https://tesselware.github.io/site/apps/repair-desk/) · [Latest release](https://github.com/Tesselware/repair-desk/releases/latest) · [Actions](https://github.com/Tesselware/repair-desk/actions)


Version 0.1.0 is a local-first Windows 11 diagnostic shell from Tesselware Labs. The app gathers a few system indicators, shows them in a Fluent-inspired WPF interface, and stores the completed snapshot in the current user's local profile.

The app runs in read-only mode. It does not repair Windows, request administrator rights, modify the registry, change services, execute shell commands, or send telemetry.

## Requirements

- Windows 11 x64
- .NET 8 SDK for building
- The framework-dependent build needs the .NET 8 Windows Desktop runtime
- The self-contained portable package includes the runtime

## Build and run

Build the solution

```powershell
dotnet build .\Tesselware.RepairDesk.sln --configuration Release
```

Run the tests

```powershell
dotnet test .\Tesselware.RepairDesk.sln --configuration Release
```

Launch the app

```powershell
dotnet run --project .\src\RepairDesk.App\RepairDesk.App.csproj --configuration Release
```

The executable is written to `src\RepairDesk.App\bin\Release\net8.0-windows\Tesselware.RepairDesk.exe` after a build.

## Portable release

Create a self-contained win-x64 ZIP

```powershell
.\scripts\package.ps1 -Version 0.1.0 -Runtime win-x64 -SelfContained
```

The package is written to `release\packages\Tesselware-RepairDesk-0.1.0-win-x64-portable.zip`.

## Installer source

`installer\Tesselware.RepairDesk.iss` is the reproducible Inno Setup source. Run `scripts\build-installer.ps1` when `iscc` is installed. The current development environment does not include Inno Setup, so the portable ZIP is the release artifact produced locally.

## What the MVP checks

- Windows product name and display version
- Operating system architecture
- Approximate time since the last Windows start
- Process-visible memory estimate
- Free and total capacity on the system drive

Completed scans are stored at `%LocalAppData%\Tesselware\RepairDesk\history.json`.

## Project map

- `src/RepairDesk.Core` contains the platform-neutral health model and policy.
- `src/RepairDesk.App` contains the WPF shell, resources, services and view model.
- `tests/RepairDesk.Core.Tests` contains policy tests.
- `docs/architecture.md` describes modules, Windows APIs and data flow.
- `docs/ux-ui.md` documents the Fluent UI surface and interaction states.
- `docs/threat-model.md` defines the safe MVP boundary.
- `docs/visual-qa.md` records the release GUI checks and environment limits.
- `LICENSE` contains the MIT license.
- `PRIVACY.md` describes local data handling.

## Design notes

The machine does not have the WinUI 3 workload installed, so the MVP uses WPF on .NET 8 with native Windows controls and local resource dictionaries. The application keeps system-facing behavior in `SystemHealthService`, which leaves room for a later WinUI 3 shell or a separate privileged worker.

Brand decisions use `A:\20ads\BRAND.md` as the source. The project name and visual identity remain temporary.

