$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    dotnet test .\Tesselware.RepairDesk.sln --configuration Debug
}
finally {
    Pop-Location
}
