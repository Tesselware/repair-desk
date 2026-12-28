# Release 0.3.0

The portable release contains the published WPF application for Windows x64. The app runs in read-only mode and stores diagnostic history under `%LocalAppData%\Tesselware\RepairDesk`.

## Build the portable ZIP

```powershell
.\scripts\package.ps1 -Version 0.3.0 -Runtime win-x64 -SelfContained
```

The ZIP is written to `release\packages\Tesselware-RepairDesk-0.3.0-win-x64-portable.zip`.

## Requirements

- Windows 11 x64
- The self-contained package includes the .NET runtime. The framework-dependent publish requires the .NET 8 Windows Desktop runtime.
- No administrator rights are needed for the MVP.

## Installer

`installer\Tesselware.RepairDesk.iss` is the reproducible Inno Setup source. The local environment does not include the Inno Setup compiler, so an installer binary is not generated here.


