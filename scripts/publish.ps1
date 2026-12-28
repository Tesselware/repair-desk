param(
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "0.3.0",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\RepairDesk.App\RepairDesk.App.csproj"
$releaseRoot = Join-Path $root "release"
$publishDir = Join-Path $releaseRoot "publish\$Runtime"

if (Test-Path -LiteralPath $publishDir) {
    Get-ChildItem -LiteralPath $publishDir -Force | Remove-Item -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$publishArgs = @(
    "publish", $project,
    "--configuration", $Configuration,
    "--runtime", $Runtime,
    "--output", $publishDir,
    "--property:Version=$Version",
    "--property:AssemblyVersion=$Version.0",
    "--property:FileVersion=$Version.0"
)
if ($SelfContained) {
    $publishArgs += "--self-contained"
} else {
    $publishArgs += "--no-self-contained"
}

dotnet @publishArgs
Write-Host "Published $Version to $publishDir"


