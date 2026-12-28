param([int]$BuildNumber = 1)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "Android/PolyModLauncher.Android.csproj"
$binDir = Join-Path $root "Android/bin/Release"
$objDir = Join-Path $root "Android/obj/Release"
$publishDir = Join-Path $root "publish"
$releasesDir = Join-Path $root "Releases"
$apkPath = Join-Path $releasesDir "PolyModLauncher-android-arm64.apk"

if (Test-Path $binDir) { Remove-Item $binDir -Recurse -Force }
if (Test-Path $objDir) { Remove-Item $objDir -Recurse -Force }
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $releasesDir) { Remove-Item $releasesDir -Recurse -Force }
New-Item -ItemType Directory $releasesDir | Out-Null

dotnet publish $project -c Release -warnaserror "-p:ApplicationVersion=$BuildNumber" -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Copy-Item (Join-Path $publishDir "dev.polymod.launcher-Signed.apk") $apkPath

Write-Host ""
Write-Host "Output in $apkPath"
