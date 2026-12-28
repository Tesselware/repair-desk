# Installer source

The repository includes `Tesselware.RepairDesk.iss` for Inno Setup. The current environment does not have `iscc`, so the source is checked in and the installer compiler step reports the limitation without failing the portable release.

## Build

1. Publish the release files.

```powershell
.\scripts\publish.ps1 -Version 0.3.0 -Runtime win-x64 -SelfContained
```

2. Build the installer when Inno Setup is installed and `iscc` is on `PATH`.

```powershell
.\scripts\build-installer.ps1 -Version 0.3.0
```

The installer output goes to `release\installer`. The default install location is `{autopf}\Tesselware\Repair Desk` and the installer does not require administrator rights.

## Remove

Use Windows Installed apps or the generated uninstaller. Repair Desk history is kept in `%LocalAppData%\Tesselware\RepairDesk` so a user can review or remove it separately from the program files.

## Limitation

Release 0.3.0 does not include a signed installer or code-signing certificate. Inno Setup is an optional release tool and is not required for the portable ZIP.



