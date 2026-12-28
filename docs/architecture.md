# Repair Desk architecture

## Scope

Repair Desk is a local Windows 11 utility from Tesselware Labs. The MVP reads a small set of system indicators and stores completed snapshots in the current user's local profile. It does not repair Windows, modify the registry, change services, run shell commands, or contact a remote service.

The brand file in `A:\20ads\BRAND.md` defines Tesselware as a temporary umbrella and gives the product family the line "Open-source tools for a calmer Windows." The current interface keeps that calm, local-first direction.

## Platform decision

The machine has .NET 8 and Windows Desktop runtime available, while the WinUI 3 workload is not installed. The MVP therefore uses WPF on .NET 8 with native Windows controls and a small Fluent-inspired style layer. The project keeps system-facing code behind services, so a later WinUI 3 shell can reuse the core domain and contracts.

## Solution layout

```text
Tesselware.RepairDesk.sln
  src/RepairDesk.Core
    HealthModels.cs
    HealthPolicy.cs
  src/RepairDesk.App
    App.xaml
    MainWindow.xaml
    Commands/
    Converters/
    Resources/
    Services/
    ViewModels/
  tests/RepairDesk.Core.Tests
  docs/
  scripts/
```

### Core

`RepairDesk.Core` is a platform-neutral .NET 8 library. It contains the health snapshot records, the diagnostic state enum, and the policy that maps disk and memory ratios to `Good`, `Attention`, or `Info`.

### App shell

`RepairDesk.App` owns the WPF window, navigation, theme resources, localized strings, commands, and local history. `MainViewModel` coordinates the read-only scan and exposes the screen state for binding.

### Services

`SystemHealthService` performs the read-only scan. It reads the Windows product name from the local registry, the OS architecture, uptime, process-visible memory information, and the system drive capacity.

`HistoryService` serializes completed snapshots as JSON to `%LocalAppData%\Tesselware\RepairDesk\history.json`. Writes use a temporary file followed by an atomic move.

`ThemeService` swaps the light and dark resource dictionaries while the process is running. `LocalizationService` resolves the current resource dictionary. The first release ships Russian resources and reserves an English dictionary for the next step.

## Read-only Windows surface

| Area | API | Access | MVP use |
| --- | --- | --- | --- |
| Product identity | `Microsoft.Win32.Registry` | Read | Product name and display version |
| OS architecture | `RuntimeInformation.OSArchitecture` | Read | x64 or other supported architecture |
| Uptime | `Environment.TickCount64` | Read | Time since the last Windows start |
| Memory | `GC.GetGCMemoryInfo` | Read | Process-visible memory estimate |
| System volume | `DriveInfo` | Read | Free and total capacity |

Registry and volume access are optional in the service. When a value cannot be read, the service returns a clear fallback string and does not fail the whole scan.

## Runtime flow

1. `MainViewModel` creates a cancellation token for a scan.
2. `SystemHealthService` reports progress while reading each indicator.
3. The service creates one `SystemHealthSnapshot` containing values and check items.
4. `HealthPolicy` determines the overall state.
5. The view model updates the overview and scan screens.
6. `HistoryService` persists at most twenty recent runs.
7. On the next launch, the most recent local run is restored into the overview.

The scan is deliberately staged with cancellation points. The stages make loading visible in the UI and give future diagnostics room to add an adapter without changing the user flow.

## Data model

```text
DiagnosticRun
  Id: Guid
  StartedAt: DateTimeOffset
  CompletedAt: DateTimeOffset
  Summary: string
  OverallState: HealthState
  Snapshot: SystemHealthSnapshot

SystemHealthSnapshot
  CapturedAt: DateTimeOffset
  WindowsVersion: string
  Architecture: string
  Uptime: TimeSpan
  MemoryTotalBytes: long
  MemoryAvailableBytes: long
  SystemDriveFreeBytes: long
  SystemDriveTotalBytes: long
  Checks: IReadOnlyList<HealthCheckItem>
```

The JSON file is a local report store. It does not contain document contents, user account tokens, or arbitrary command output.

## Future privileged boundary

High-risk repair operations remain isolated behind explicit services. When more operations are introduced, the UI must communicate with a separate worker through a versioned IPC contract. The worker must accept an allowlist of operation IDs and structured parameters. It must create a plan hash, perform a preflight check, request elevation only at execution time, and record each step in an audit log.

The UI must never accept a free-form command or construct a shell command from user input. An operation that cannot provide a preview, a rollback description, or a specific confirmation message stays out of the product.

## Known limitations

- The memory value is a process-visible estimate, not a full hardware inventory.
- The MVP does not validate Windows Update state or service health.
- A local history file is not encrypted. It contains only diagnostic values.
- The app currently uses WPF because the WinUI 3 workload is unavailable in this environment.
- The resource dictionaries provide the Russian surface. English localization is planned but not included in this MVP.


## Release 0.3.0 additions

`SettingsService` persists theme and selected profile. `ProfileService` stores named diagnostic profiles with explicit check keys. The scan service filters the read-only snapshot by the active profile and uses `GetPhysicallyInstalledSystemMemory` with a managed fallback.

`RepairActionService` is the current write boundary. It can write a user-selected JSON report and clear the local history file after creating a same-directory backup. `HistoryService.RestoreBackupAsync` accepts only backups inside the Repair Desk data directory. These operations are local application data changes, so they do not require elevation.

The plan exposes a Windows restore point action through a dedicated service. It runs only from an already elevated process and reports the WMI result. Future orchestration can move it to a separate worker after the audit and recovery flow are finalized.

`MainViewModel` owns the plan selection, execution log, undo state and keyboard commands. The shell binds to `Ctrl+R`, `Ctrl+1` through `Ctrl+6`, `Ctrl+Shift+E` and `Esc`.


## Release 0.3.0 additions

`WindowsRestorePointService` uses the Windows `SystemRestore` WMI class through `System.Management`. The plan exposes the action only when Windows is supported and the current process is elevated. Execution still asks for an explicit confirmation and reports the WMI return code.

`AppSettings.HasCompletedOnboarding` drives a first-run card that explains local-only behavior before the first scan. Existing settings files deserialize with the safe default and can complete onboarding without migration.

History persistence now uses a schema-versioned document. Legacy bare-array history files remain readable. A malformed history file is quarantined with a `.corrupt-*` suffix before the app starts a fresh local document.

