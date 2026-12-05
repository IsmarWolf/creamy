# 🍦 Creamy

**A two-click DLC unlocker for offline Steam games.** No terminal, no config files, no setup — open it, pick a game, click **Install**.

[![Download](https://img.shields.io/badge/⬇%20Download-Latest%20Release-ff5a3c?style=for-the-badge)](https://github.com/IsmarWolf/creamy/releases/latest)
[![Build](https://github.com/IsmarWolf/creamy/actions/workflows/build.yml/badge.svg)](https://github.com/IsmarWolf/creamy/actions/workflows/build.yml)
[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-GPL%20v3-blue?style=for-the-badge)](LICENSE)

![Creamy screenshot](docs/screenshot.png)

---

## Why

The tools that do this are powerful but built for people who already know what a proxy DLL is. Creamy is the opposite: it scans your Steam libraries, lists only the games it can actually help with, and swaps the files for you. It also tells you what it did, and puts everything back when you click **Uninstall**.

## What it does

| | |
|---|---|
| 🔍 **Finds your games** | Reads every Steam library on the PC, including extra drives. Handles Unity games that keep Steamworks in `Game_Data\Plugins\x86_64`. |
| ⚡ **One click install** | Backs up the real `steam_api64.dll` as `steam_api64_o.dll`, drops [SmokeAPI](https://github.com/acidicoala/SmokeAPI) in its place, writes a config that reports every DLC as owned. |
| ↩️ **Clean uninstall** | Deletes the proxy, restores your original DLL byte-for-byte, removes the config. If the file is not Creamy's, it leaves it alone. |
| 💾 **Backups** | **Backups** keeps timestamped copies of the original DLL in `ProgramData\Creamy\Backups`. Restore one at any time, even if the game folder copy is gone. |
| ❓ **DLC files help** | Select a game and click **DLC files** to see why a DLC can show as owned but have no content, with the SteamDB and Steam console links for that game. |
| 🛡️ **Won't break a running game** | Refuses to touch a game while *that* game is open, and tells you which process to close. Other games can stay open. |
| 🔎 **Filter** | `Ctrl+F` to search, `F5` to rescan. Installed games are highlighted green. |
| 📦 **Nothing to install** | The release build is a single self-contained `.exe`. No .NET runtime, no installer. |

## How to use

1. Download `Creamy.exe` from the [latest release](https://github.com/IsmarWolf/creamy/releases/latest).
2. Double-click it. Windows may show a SmartScreen warning because the file is unsigned — choose **More info → Run anyway**.
3. Select your game in the list.
4. Click **Install selected** and confirm.
5. Launch the game.

To undo: select the game again and click **Uninstall selected**.

Want extra safety? Select the game and click **Backups → Create backup** before installing. Creamy stores a copy of the original DLL under `C:\ProgramData\Creamy\Backups\<app id>\`, outside the game folder, so a Steam update or an accidental delete can't take it with it. **Restore selected** puts that copy back and removes the unlocker.

![Backups window](docs/backups.png)

> If your games live under `Program Files`, Creamy will ask to restart itself as administrator — that's expected, Windows blocks writes there otherwise.

## If your browser or antivirus blocks it

**It's a false positive.** Creamy is unsigned (no code-signing certificate), so it has no reputation, and it carries SmokeAPI inside — engines that label DLC unlockers as `HackTool`/`PUA` flag anything containing one. Single-file .NET bundles also look like packers to heuristics.

Pick a different download from the release, in this order:

| File | Needs | Why it helps |
|---|---|---|
| `Creamy-requires-dotnet.exe` | .NET 9 Desktop Runtime | 7.6 MB, no bundled runtime to hide |
| `Creamy-portable-win-x64.zip` | nothing | plain folder, no single-file packing at all |

Also worth trying: download with Edge/Chrome/Firefox instead of Opera, and turn off Opera's *Block dangerous downloads* just for this file.

Then verify the bytes:

```powershell
Get-FileHash .\Creamy.exe -Algorithm SHA256
# compare with SHA256SUMS.txt from the same release
```

If you trust it, `More info → Run anyway` on the SmartScreen prompt, or add a Defender exclusion for the folder. Please report the false positive to [Microsoft](https://www.microsoft.com/en-us/wdsi/filesubmission) and [Google Safe Browsing](https://safebrowsing.google.com/safebrowsing/report_error/) — that's what gets the blocklists fixed.


## How it works

```
your game folder
├── steam_api64.dll      ← SmokeAPI proxy (this is what the game loads)
├── steam_api64_o.dll    ← your original DLL, renamed and kept safe
└── SmokeAPI.config.json ← "everything is owned" config

C:\ProgramData\Creamy\Backups\<app id>\
└── steam_api64_YYYYMMDD-HHMMSS.dll  ← optional extra copy, made by the Backups button
```

SmokeAPI loads the original DLL and answers Steam's ownership questions itself. Nothing is downloaded, and no DLC files are installed — this only changes what the game is told you own.

## Why some DLCs don't appear

This is the one thing an unlocker cannot do for you. **An unlocker answers "do I own this DLC?" — it does not install the DLC files.** Depending on the game, that is enough or it isn't:

| How the game ships its DLC | Result |
|---|---|
| DLC files are inside the base install (many older games) | ✅ Works immediately |
| Game downloads DLC from its own servers once ownership is reported | ✅ Usually works — the game fetches it |
| Each DLC is a separate Steam depot (Beat Saber, most modern games) | ❌ Shows as owned, but the files are missing |

In the third case Steam only downloads that depot for owners, so the game has nothing to load. Creamy cannot invent those files.

Select the game and click **DLC files** for the same explanation plus links for that game:

![DLC files help](docs/dlc-help.png)

Your options there:

1. **Buy the DLC** — the only reliable way to get the official content.
2. **Use community content** — for Beat Saber, that's BeatSaver maps with BSManager or ModAssistant.
3. **Advanced:** download the DLC's depot through the Steam console (`download_depot <dlc_app_id> <depot_id>`, IDs on SteamDB, files land in `steamapps\content\`) and copy them into the game folder. Works for some games and is refused for others.

## Safety rules

- ✅ **Offline single-player games.** That's the whole point.
- ❌ **Never** on games with VAC, EAC or BattlEye.
- ❌ **Never** on online multiplayer games.
- ⚠️ Steam updates overwrite `steam_api64.dll` — just click **Install** again.
- ⚠️ This is not a guarantee. Community experience says unlockers don't trigger VAC in single-player, but that's observation, not a contract with Valve. Don't use it on an account you can't lose.

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/IsmarWolf/creamy.git
cd creamy
dotnet build -c Release
dotnet run
```

Single-file build for sharing:

```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Credits

Creamy is only a friendly front-end. The hard parts belong to other people:

- **[ubden](https://github.com/ubden) — [CreamApi-CreamInstaller](https://github.com/ubden/CreamApi-CreamInstaller)** (GPL-3.0): the original automatic DLC unlocker installer, and the reference for how to detect Steam libraries, locate the Steamworks DLL and generate the config. Creamy would not exist without it. Thank you.
- **[acidicoala](https://github.com/acidicoala) — [SmokeAPI](https://github.com/acidicoala/SmokeAPI)** (Unlicense): the actual unlocker that ships inside Creamy. Thank you for keeping it open.
- Everyone in the modding community who documented which proxy DLL works for which game.

Creamy is not affiliated with Valve, Steam, ubden or acidicoala.

## License

GPL-3.0. See [LICENSE](LICENSE). Creamy is distributed under the same license as the project it was inspired by, and it embeds SmokeAPI, which is public domain (Unlicense).

---

### 🇧🇷 Português

1. Baixe o `Creamy.exe` na [última release](https://github.com/IsmarWolf/creamy/releases/latest).
2. Clique duas vezes. Se o Windows reclamar, escolha **Mais informações → Executar assim mesmo**.
3. Selecione o jogo, clique em **Install selected** e confirme.
4. Abra o jogo.

Para desfazer, selecione o jogo e clique em **Uninstall selected**. Use apenas em jogos offline / single-player — nunca em jogos com anti-cheat ou multiplayer.

**Backups:** selecione o jogo e clique em **Backups → Create backup** para guardar uma cópia do DLL original em `C:\ProgramData\Creamy\Backups\`. **Restore selected** devolve essa cópia e remove o unlocker.

**DLC não aparece?** O unlocker só diz ao jogo que você possui a DLC; ele não instala os arquivos. Em muitos jogos modernos (Beat Saber incluído) cada DLC fica em um depot separado da Steam, e a Steam só baixa esse depot para quem comprou. Selecione o jogo e clique em **DLC files** para ver as opções.
