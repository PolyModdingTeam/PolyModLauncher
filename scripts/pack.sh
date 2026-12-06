#!/bin/sh
set -e

runtime="${1:-linux-x64}"
root=$(cd "$(dirname "$0")/.." && pwd)
project="$root/Desktop/PolyModLauncher.Desktop.csproj"
publish_dir="$root/publish"
releases_dir="$root/Releases"

version=$(dotnet msbuild "$project" -getProperty:Version | tr -d '[:space:]')
if [ -z "$version" ]; then
    echo "Could not read Version from $project" >&2
    exit 1
fi

echo "Packing PolyModLauncher $version for $runtime"

if ! command -v vpk >/dev/null 2>&1; then
    dotnet tool install -g vpk
    PATH="$PATH:$HOME/.dotnet/tools"
fi

rm -rf "$publish_dir"
dotnet publish "$project" -c Release -r "$runtime" --self-contained -o "$publish_dir"

vpk pack \
    --packId PolyModLauncher \
    --packTitle "PolyMod Launcher" \
    --packVersion "$version" \
    --packDir "$publish_dir" \
    --mainExe PolyModLauncher.Desktop \
    --icon "$root/Shared/Assets/icon.png" \
    --runtime "$runtime" \
    --outputDir "$releases_dir"

echo ""
echo "Output in $releases_dir"
ls -1 "$releases_dir"
