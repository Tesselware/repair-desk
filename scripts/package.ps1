param(
    [string]$Version = "0.3.0",
    [string]$Runtime = "win-x64",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishScript = Join-Path $PSScriptRoot "publish.ps1"
& $publishScript -Configuration Release -Runtime $Runtime -Version $Version -SelfContained:$SelfContained

$publishDir = Join-Path $root "release\publish\$Runtime"
$packageDir = Join-Path $root "release\packages"
$zipPath = Join-Path $packageDir "Tesselware-RepairDesk-$Version-$Runtime-portable.zip"
New-Item -ItemType Directory -Force -Path $packageDir | Out-Null
if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
Write-Host "Created $zipPath"


