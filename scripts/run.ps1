$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    dotnet run --project .\src\RepairDesk.App\RepairDesk.App.csproj
}
finally {
    Pop-Location
}
