param([string]$Runtime = "win-x64")

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "Desktop\PolyModLauncher.Desktop.csproj"
$publishDir = Join-Path $root "publish"
$releasesDir = Join-Path $root "Releases"

$version = (dotnet msbuild $project -getProperty:Version).Trim()
if (-not $version) { throw "Could not read Version from $project" }

Write-Host "Packing PolyModLauncher $version for $Runtime"

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    dotnet tool install -g vpk
}

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish $project -c Release -r $Runtime --self-contained -o $publishDir

if ($Runtime -like "win-*") {
    $mainExe = "PolyModLauncher.Desktop.exe"
    $icon = Join-Path $root "Shared\Assets\icon.ico"
} else {
    $mainExe = "PolyModLauncher.Desktop"
    $icon = Join-Path $root "Shared\Assets\icon.png"
}

vpk pack `
    --packId PolyModLauncher `
    --packTitle "PolyMod Launcher" `
    --packVersion $version `
    --packDir $publishDir `
    --mainExe $mainExe `
    --icon $icon `
    --runtime $Runtime `
    --outputDir $releasesDir

Write-Host ""
Write-Host "Output in $releasesDir"
Get-ChildItem $releasesDir | ForEach-Object { Write-Host "  $($_.Name)" }
