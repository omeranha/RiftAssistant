# RiftAssistant

A Diablo 3 (Diablo III) overlay for Windows. It reads the game's memory, draws on top of the game window with Direct2D, and runs plugins that you can edit and reload while the game is running.

For experimental Linux support with Proton and X11 or XWayland, see the [Linux build and launch guide](Linux/README.md).

## Features

* Overlay panels: lobby heroes, player info, portrait stats (DPS, EHP), skill cooldowns, health and resource bars, cursor hints and a session stat tracker
* Plugins: `.cs` files compiled with Roslyn at startup and reloadable at runtime, see [Src/PluginApi/PLUGIN_API.md](Src/PluginApi/PLUGIN_API.md). TurboHUD plugins have to be ported, see [Src/PluginApi/PORTING.md](Src/PluginApi/PORTING.md)
* Item filter that marks items as keep or sell, edited in its own menu
* In-game settings menu, tray icon and configurable hotkeys

## Requirements

* Windows, x64
* [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) to run the executable
* [.NET 10 SDK](https://dotnet.microsoft.com/download) to build
* Administrator rights, requested by the executable's manifest
* Diablo III installed on the same PC. The game data (items, powers, strings, scenes, icons) is read from the game files on first start and cached.

## Releases

* The zip holds the executable and `plugins`. Unzip it anywhere and run `RiftAssistant.exe`.
* On first start the program looks for Diablo III in `Program Files (x86)` and `Program Files`. If it is not there, it asks you to pick the game folder and remembers it as `GamePath` in `settings.json`.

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

Settings and data live in `%LOCALAPPDATA%\RiftAssistant`:

| Path | Purpose |
| --- | --- |
| `data/` | Game data generated from the installed game on first start (a few seconds), including the icon atlases in `data/atlas/`. Delete the folder to rebuild it |
| `settings/` | `settings.json`, `hotkeys.json`, `plugins_states.json`, `plugin_settings.json` and `item_filters.json` |
| `stat_tracker/` | Stat tracker totals |
| `screenshots/` | Screenshots taken by plugins |
| `logs/` | `info.txt` and `exceptions.txt`, cleared on each start |

`settings.json` is picked up within a second while the program runs. `OverlayFps` sets how often the overlay and the game data update (default 60, `0` follows the monitor refresh rate), and `LogPerformance` writes a `[perf]` line to `info.txt` every 10 seconds. Set `Language` to one of `deDE`, `enUS`, `esES`, `esMX`, `frFR`, `itIT`, `koKR`, `plPL`, `ptBR`, `ptPT`, `ruRU`, `zhCN` or `zhTW` and restart. Only languages installed in the game are available, and an unknown code falls back to `enUS`. A language installed in the game later is picked up after deleting the `data/` folder.

## Disclaimer

This project is based on the latest free release of TurboHUD and was created by independently decompiling the publicly distributed binaries.

Large portions of the original infrastructure including authentication, licensing, telemetry, anti-tampering, and other non-essential components have been removed, rewritten, or modernized to keep the project lightweight and focused on its core functionality.

Due to its decompiled origins, some parts of the codebase may still contain legacy naming, decompiler artifacts, and code that has yet to be refactored.

This project is not affiliated with Blizzard Entertainment or the original TurboHUD project. Diablo and all related trademarks are the property of their respective owners.

Use any third-party tooling at your own risk.

## License

Provided for educational, research, preservation, and software modernization purposes.
