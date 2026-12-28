#!/bin/sh
set -e

runtime="${1:-linux-x64}"
root=$(cd "$(dirname "$0")/.." && pwd)
project="$root/Desktop/PolyModLauncher.Desktop.csproj"
publish_dir="$root/publish"
releases_dir="$root/Releases"
archive_path="$releases_dir/PolyModLauncher-$runtime"

version=$(dotnet msbuild "$project" -getProperty:Version | tr -d '[:space:]')
if [ -z "$version" ]; then
    echo "Could not read Version from $project" >&2
    exit 1
fi

echo "Packing PolyModLauncher $version for $runtime"

rm -rf "$publish_dir" "$releases_dir"
mkdir -p "$releases_dir"

dotnet publish "$project" -c Release -r "$runtime" --self-contained -p:DebugType=None -o "$publish_dir"

cp "$root/Shared/Assets/icon.png" "$publish_dir/icon.png"
cp "$root/installer/PolyModLauncher-Setup.sh" "$releases_dir/"

cd "$publish_dir"
zip -qr "$archive_path.zip" .
tar -czf "$archive_path.tar.gz" .

echo ""
echo "Output in $releases_dir"
ls -lh "$releases_dir"
