# RiftAssistant

A Diablo 3 (Diablo III) overlay for Windows. It reads the game's memory, draws on top of the game window with Direct2D, and runs plugins that you can edit and reload while the game is running.

## Features

* Overlay panels: lobby heroes, player info, portrait stats (DPS, EHP), skill cooldowns, health and resource bars, cursor hints and a session stat tracker
* Plugins: `.cs` files compiled with Roslyn at startup and reloadable at runtime, see [Src/PluginApi/PLUGIN_API.md](Src/PluginApi/PLUGIN_API.md)
* Item filter that marks items as keep or sell, edited in its own menu
* In-game settings menu, tray icon and configurable hotkeys

## Requirements

* Windows, x64
* [.NET 10 SDK](https://dotnet.microsoft.com/download) to build
* Administrator rights, requested by the executable's manifest
* The game data files in a `data` folder next to the executable. They are not part of this repository and come with the release zip.

## Releases

* The main zip holds the executable, the `data` folder (with the English strings) and `plugins`. Unzip it anywhere and run `RiftAssistant.exe`.
* The language pack zip holds the other `strings_<code>.bin` files. Copy the ones you want into `data` and set `Language` in `settings/settings.json`.

## Build

```
dotnet build rift_assistant.sln
dotnet publish rift_assistant.sln
```

Publishing produces a single-file executable, with the plugin sources next to it. The game window is found by its title, `Diablo III`, which `DiabloWindowTitle` in `settings.json` can change.

## Usage

| Key | Action |
| --- | --- |
| `F12` | Open the settings menu (or click the **Settings** button in the bottom-right corner) |
| `F10` | Toggle the stat tracker |
| `F9` | Hide the overlay |
| `Ctrl+Alt+R` | Reset the session |
| `Ctrl+End` | Exit |

Hotkeys can be changed in the settings menu. The **Plugins** and **Item filter** entries in the menu open their own windows. Plugins are reloaded from the tray menu or the **Plugins** window, and automatically when a plugin file changed and you return to the game.

## Configuration

Settings and data live in `%LOCALAPPDATA%\RiftAssistant`, so replacing the program folder keeps them:

| Path | Purpose |
| --- | --- |
| `settings/` | `settings.json`, `hotkeys.json`, `plugins_states.json`, `plugin_settings.json` and `item_filters.json` |
| `stat_tracker/` | Stat tracker totals |
| `screenshots/` | Screenshots taken by plugins |
| `logs/` | `info.txt` and `exceptions.txt`, cleared on each start |

`settings.json` is picked up within a second while the program runs. `OverlayFps` sets how often the overlay and the game data update (default 60, `0` follows the monitor refresh rate), and `LogPerformance` writes a `[perf]` line to `info.txt` every 10 seconds. Set `Language` to one of `deDE`, `enUS`, `esES`, `esMX`, `frFR`, `itIT`, `koKR`, `plPL`, `ptBR`, `ptPT`, `ruRU`, `zhCN` or `zhTW` and restart. The matching `data/strings_<code>.bin` must exist, and an unknown code falls back to `enUS`.

## Disclaimer

This project is based on the latest free release of TurboHUD and was created by independently decompiling the publicly distributed binaries.

Large portions of the original infrastructure including authentication, licensing, telemetry, anti-tampering, and other non-essential components have been removed, rewritten, or modernized to keep the project lightweight and focused on its core functionality.

Due to its decompiled origins, some parts of the codebase may still contain legacy naming, decompiler artifacts, and code that has yet to be refactored.

This project is not affiliated with Blizzard Entertainment or the original TurboHUD project. Diablo and all related trademarks are the property of their respective owners.

Use any third-party tooling at your own risk.

## License

Provided for educational, research, preservation, and software modernization purposes.
