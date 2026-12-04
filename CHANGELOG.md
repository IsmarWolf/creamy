# Changelog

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
