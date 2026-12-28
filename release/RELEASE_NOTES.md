# Repair Desk 0.3.0 release notes

## Highlights

- Added named diagnostic profiles with persistent settings.
- Added Plan and Execution sections with explicit risk, consequence and blocked-state copy.
- Added JSON report export through the standard save dialog.
- Added local-history clearing with same-directory backup and undo.
- Added execution log, cancellation, error state and keyboard shortcuts.
- Added a Windows physical-memory read through the kernel API with fallback.
- Added persistence integration fixtures for history, profiles, settings, backup restore and export.
- Improved dark-theme contrast and input surfaces.

## Safety boundary

The release does not change registry values, services, drivers or Windows Update state. The restore-point row calls SystemRestore WMI only when the process is already elevated and the user confirms the action. It reports failure codes and has no false success state.

## Packaging

- Portable artifact `Tesselware-RepairDesk-0.3.0-win-x64-portable.zip`
- Inno Setup source `installer/Tesselware.RepairDesk.iss`
- Installer binary not generated locally because `iscc` is unavailable


## Release 0.3.0 additions

- First-run onboarding with persisted completion state.
- Real Windows SystemRestore WMI integration with administrator preflight and confirmation.
- Schema-versioned history persistence with corrupt-file quarantine and legacy-array migration.
- Added `System.Management` dependency only for the explicit restore-point path.
- Expanded persistence fixture coverage to 10 passing tests.
