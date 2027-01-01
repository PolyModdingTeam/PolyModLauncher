#!/bin/sh
set -e

app_name="PolyMod Launcher"
app_exe="PolyModLauncher.Desktop"
default_url="https://github.com/PolyModdingTeam/PolyModLauncher/releases/latest/download/PolyModLauncher-linux-x64.tar.gz"
url="${POLYMOD_LAUNCHER_URL:-$default_url}"

data_dir="${XDG_DATA_HOME:-$HOME/.local/share}"
install_dir="$data_dir/PolyModLauncher"
shortcut="$data_dir/applications/polymod-launcher.desktop"
file_type="$data_dir/mime/packages/polymod-launcher.xml"

refresh_file_types() {
    update-mime-database "$data_dir/mime" 2>/dev/null || true
    update-desktop-database "$data_dir/applications" 2>/dev/null || true
}

uninstall() {
    rm -rf "$install_dir"
    rm -f "$shortcut" "$file_type"
    refresh_file_types
    echo "$app_name was uninstalled."
}

install() {
    if [ "$(uname -m)" != "x86_64" ]; then
        echo "$app_name only supports x86_64." >&2
        exit 1
    fi

    temp_dir=$(mktemp -d)
    trap 'rm -rf "$temp_dir"' EXIT

    echo "Downloading $app_name..."
    curl -fL --progress-bar "$url" -o "$temp_dir/launcher.tar.gz"
    mkdir "$temp_dir/launcher"
    tar -xzf "$temp_dir/launcher.tar.gz" -C "$temp_dir/launcher"

    rm -rf "$install_dir"
    mkdir -p "$data_dir/applications" "$data_dir/mime/packages"
    mv "$temp_dir/launcher" "$install_dir"

    cat > "$shortcut" <<END
[Desktop Entry]
Type=Application
Name=$app_name
Comment=Install PolyMod and play modded Polytopia
Exec="$install_dir/$app_exe" %f
Icon=$install_dir/icon.png
Terminal=false
Categories=Game;
MimeType=application/x-polymod;
StartupWMClass=$app_exe
END

    cat > "$file_type" <<END
<?xml version="1.0" encoding="UTF-8"?>
<mime-info xmlns="http://www.freedesktop.org/standards/shared-mime-info">
  <mime-type type="application/x-polymod">
    <comment>PolyMod mod</comment>
    <glob pattern="*.polymod"/>
  </mime-type>
</mime-info>
END
    refresh_file_types

    echo "$app_name was installed. Open it from your applications menu."
}

case "${1:-install}" in
    install) install ;;
    uninstall) uninstall ;;
    *)
        echo "Usage: $0 [install|uninstall]" >&2
        exit 1
        ;;
esac
