# Changelog

## 1.1.4 — 2026-12-05

### Fixed

- **Install could target the wrong `steam_api64.dll`.** Games that bundle a launcher or updater with its own Steamworks copy (for example Yunyun Syndrome's `launcher\` folder) could get SmokeAPI applied to the helper instead of the game. The scanner now checks every match and prefers the copy the game actually loads: Unity's `<Game>_Data\Plugins` folder wins, bundled launcher/tool folders lose, and shallower paths win ties.

## 1.1.3 — 2026-12-05

### Changed

- **DLC files** no longer presents the Steam console as a workaround. Steam license-checks most DLC depots now, so the window says so and names the exact failure (`missing license for depot`). Buying the DLC or using community content are the only options for those games.

## 1.1.2 — 2026-12-05

### Changed

- **DLC files** help is written for any game now: no game-specific examples, just the general rule (buy it, use community content where supported, or import the depot manually).

## 1.1.1 — 2026-12-05

### Added

- **DLC files** button: explains that an unlocker only reports ownership and does not install DLC content, with the three cases (files in the base install, downloaded by the game, separate Steam depot). Includes a **SteamDB DLC list** link for the selected game, an **Open Steam console** button, and a copyable `download_depot` template.

### Changed

- Footer buttons shortened to **Install**, **Uninstall**, **Folder**, **DLC files**, **Backups**, **Refresh** so they fit without wrapping, and the status line is more compact.

## 1.1.0 — 2026-12-04

### Added

- **Backups window** for the selected game: timestamped copies of the original Steamworks DLL stored in `C:\ProgramData\Creamy\Backups\<app id>\`, with **Create**, **Restore** and **Delete**. Restoring puts the original back and removes the unlocker.

### Fixed

- **Uninstall could delete the game's real `steam_api64.dll`.** It now only removes a file it can identify as Creamy's own proxy, and refuses to delete anything when no original copy exists. This affected games that had never been modified (for example Beat Saber with a pre-existing `SmokeAPI.config.json.bak`).
- **The running-game check blocked installs for unrelated processes.** Any process sharing an executable name with the game (a launcher, another game's `Game.exe`) counted as "the game is running". Detection now matches the process path inside the game folder first and only falls back to the name when the path can't be read.
- The warning now names the process and PID to close, and states that other games can stay open.
- **Uninstall selected** on games without the unlocker now says so instead of silently reporting success.

## 1.0.0 — 2026-12-04

First release.

### Added

- Steam library discovery via the registry and every `libraryfolders.vdf`, so games on other drives are found.
- Game list showing name, install state, app ID and folder, with green highlighting for installed games and a filter box (`Ctrl+F`).
- One-click **Install**: backs up the original `steam_api(64).dll` to `*_o.dll`, installs SmokeAPI, and writes `SmokeAPI.config.json` reporting every DLC as owned.
- One-click **Uninstall**: deletes the proxy, restores the original DLL byte-for-byte, removes the config.
- Running-game guard: refuses to install or uninstall while the game's process is open.
- Automatic elevation offer when a game lives under `Program Files`.
- Self-contained single-file release build — no .NET runtime required.

### Notes

- Unlocks all DLC by default; individual DLC selection is not exposed in this UI.
- No DLC content is downloaded. If a game does not ship its DLC files, they will still be missing.
