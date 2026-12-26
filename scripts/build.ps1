param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    dotnet build .\Tesselware.RepairDesk.sln --configuration $Configuration
}
finally {
    Pop-Location
}
