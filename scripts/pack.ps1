param([string]$Runtime = "win-x64")

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "Desktop\PolyModLauncher.Desktop.csproj"
$installerScript = Join-Path $root "installer\PolyModLauncher.iss"
$publishDir = Join-Path $root "publish"
$releasesDir = Join-Path $root "Releases"
$zipPath = Join-Path $releasesDir "PolyModLauncher-$Runtime.zip"

$version = (dotnet msbuild $project -getProperty:Version).Trim()
if (-not $version) { throw "Could not read Version from $project" }

Write-Host "Packing PolyModLauncher $version for $Runtime"

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $releasesDir) { Remove-Item $releasesDir -Recurse -Force }
New-Item -ItemType Directory $releasesDir | Out-Null

dotnet publish $project -c Release -r $Runtime --self-contained -p:DebugType=None -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)

if ($Runtime -like "win-*") {
    $iscc = @(
        (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
        (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe")
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1

    if ($iscc) {
        & $iscc "/DAppVersion=$version" $installerScript
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed" }
    } else {
        Write-Host "Inno Setup 6 was not found, skipping the installer"
    }
}

Write-Host ""
Write-Host "Output in $releasesDir"
Get-ChildItem $releasesDir | ForEach-Object { Write-Host ("  {0}  ({1:N1} MB)" -f $_.Name, ($_.Length / 1MB)) }
