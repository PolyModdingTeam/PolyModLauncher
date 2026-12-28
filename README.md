# [PolyMod Launcher](https://polymod.dev)

![](https://img.shields.io/github/downloads/PolyModdingTeam/PolyModLauncher/total)
![](https://img.shields.io/codefactor/grade/github/PolyModdingTeam/PolyModLauncher)
![](https://img.shields.io/github/actions/workflow/status/PolyModdingTeam/PolyModLauncher/cicd.yml)

**The easiest way to play modded Polytopia.**

PolyMod Launcher installs [PolyMod](https://github.com/PolyModdingTeam/PolyMod), the mod loader for The Battle of Polytopia, and starts the game with it. Browse and install community mods, keep them up to date, and jump into a modded game in a few clicks.

|         | x86 | ARM |
|:-------:|:---:|:---:|
| Windows |  ✅  |  ❌  |
|  Linux  |  ✅  |  ❌  |
|  MacOS  |  ❌  |  ❌  |
| Android |  ➖  |  ✅  |
|   IOS   |  ➖  |  ❌  |

## Features

- **One-click setup.** Pick a PolyMod version that fits your copy of Polytopia, install it once, and press Play.
- **Mod catalogue.** Browse, search and install community mods without leaving the launcher. Installed mods show when an update is available.
- **Steam and Epic.** Start the game through your store, or point the launcher at the game executable yourself. On Linux, Epic games run through the [Heroic Games Launcher](https://heroicgameslauncher.com).
- **Keep your vanilla game.** Turn PolyMod off in the settings to play plain Polytopia without uninstalling anything, or just open the game without Launcher!
- **Account.** Sign in to publish and manage your own mods.
- **Updates itself.** The launcher checks for new versions and installs them for you.

## Installation

### Windows

1. Download `PolyModLauncher-Setup.exe` from the [latest release](https://github.com/PolyModdingTeam/PolyModLauncher/releases/latest).
2. Run it and follow the installer.
3. Open the launcher, pick your game and press **Play**.

If you'd rather not install it, download `PolyModLauncher-win-x64.zip` from the same release, extract it anywhere and run `PolyModLauncher.Desktop.exe`.

### Linux

Run this in a terminal, then open **PolyMod Launcher** from your applications menu:

```bash
curl -fsSL https://github.com/PolyModdingTeam/PolyModLauncher/releases/latest/download/PolyModLauncher-Setup.sh | sh
```

The launcher is a native Linux app, but PolyMod needs the Windows version of Polytopia, which runs through Proton. The launcher installs Proton and selects it for the game in Steam or Heroic. This is about 600 MB to download, and Steam or Heroic has to be closed while it happens.

If Steam has installed the Linux version of the game, press **Install Proton** first and let Steam update the game to the Windows version.

To remove the launcher:

```bash
curl -fsSL https://github.com/PolyModdingTeam/PolyModLauncher/releases/latest/download/PolyModLauncher-Setup.sh | sh -s -- uninstall
```

> [!NOTE]
> Modded multiplayer is not supported yet. See the [PolyMod readme](https://github.com/PolyModdingTeam/PolyMod#readme) for what changes while mods are active.

## Making mods

Want to make your own tribe, unit or skin? Everything you need is on the [PolyMod wiki](https://github.com/PolyModdingTeam/PolyMod/wiki), and the community on [Discord](https://discord.gg/eWPdhWtfVy) is always happy to help.

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0.400 or later). The launcher is built with [Avalonia](https://avaloniaui.net).

```bash
git clone https://github.com/PolyModdingTeam/PolyModLauncher.git
cd PolyModLauncher
dotnet run --project Desktop
```

### Packaging

```powershell
.\scripts\pack.ps1
```

This publishes a self-contained build into `Releases/PolyModLauncher-win-x64.zip`. With [Inno Setup 6](https://jrsoftware.org/isinfo.php) installed it also builds `PolyModLauncher-Setup.exe`. On Linux, use `scripts/pack.sh linux-x64`, which builds `PolyModLauncher-linux-x64.zip` for the launcher's own updates and `PolyModLauncher-linux-x64.tar.gz` for the installer script.

For Android, install the workload once with `dotnet workload install android`, then run:

```powershell
.\scripts\pack-android.ps1
```

This builds `Releases/PolyModLauncher-android-arm64.apk`, signed with your local debug key.

### Releasing

1. Bump `LauncherVersion` in [Directory.Build.props](Directory.Build.props).
2. Run the **CI/CD** workflow by hand from the Actions tab.

The workflow publishes a GitHub release tagged `v<version>`. Installed desktop launchers find it on their next update check.

The Android build needs two repository secrets, and the release fails without them:

- `ANDROID_KEYSTORE_BASE64`: the signing keystore, encoded as base64. The key alias must be `polymod`.
- `ANDROID_KEYSTORE_PASSWORD`: the password of the keystore.

Keep a backup of the keystore. Android only installs an update when it is signed with the same key as before.

## License

PolyMod Launcher is licensed under [CC BY-NC-ND 4.0](LICENSE).
