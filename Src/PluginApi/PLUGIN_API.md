# Plugin API

Plugins are `.cs` files in the `plugins` folder next to the executable (`bin` and `obj` folders directly inside it are ignored). The plugin sources are in the `plugins` folder of the repository and are copied next to the executable on build. They are compiled with Roslyn at startup (cached by source hash) and reloaded at runtime: from the tray menu or the **Plugins** window, and automatically when a `.cs` file in the folder changed and the game window gets focus again (setting **Reload plugins when files change**, on by default). A failed reload keeps the loaded plugins, shows `Error reloading plugins` in the overlay and logs the errors; a compile error at startup closes the application. A compile error is logged to `logs/exceptions.txt` in `%LOCALAPPDATA%\RiftAssistant`. Settings files such as `settings/settings.json` live in that folder too.

The API is that of TurboHUD with different names in some places and some members missing. TurboHUD plugins have to be ported, see [Differences from the TurboHUD plugin API](#differences-from-the-turbohud-plugin-api). [PORTING.md](PORTING.md) is a step by step guide for porting a plugin, written for people and for AI assistants.

## Writing a plugin

```csharp
namespace Plugins;

public class Example : BasePlugin, IInGameTopPainter
{
	public Example()
	{
		Enabled = true;
	}

	public override void Load(Controller assistant)
	{
		base.Load(assistant);
	}

	public void PaintTopInGame(ClipState clipState)
	{
	}
}
```

`BasePlugin` (in `plugins/Shared`) implements `IPlugin`, exposes `Assistant` (the `Controller`), `Enabled`, `Order` and `ValueToString(value, ValueFormat)`. `ValueFormat.LongNumber` writes numbers of 10,000 and above in compact form with the suffixes `K`, `M`, `B`, `T` and `Qa` (`12.3K`, `1.23M`, `4.5B`); `LongTime` writes `1h 02m 03s`.

## Editor support
`plugins/Plugins.csproj` exists only for the editor. It compiles every plugin file against the application project, so completion, go to definition and error squiggles work for the plugin API. Open `rift_assistant.sln` (Visual Studio, Rider) or the repository folder (VS Code with the C# extension) and edit the files under `plugins/`. Building the project is also a quick way to check that the plugins compile before reloading them.
The global usings in `Plugins.csproj` mirror `PluginGlobalUsings` in `PluginHandler.cs`. When one list changes, change the other. The editor project can report warnings that the runtime compile does not, and the application ignores its output: plugins are still compiled from the source files at startup.

## Controller (`Assistant`)

| Member | Purpose |
|---|---|
| `Game` | Game state: `LocalPlayer`, `Items`, `Actors`, `Monsters`, areas, quests |
| `Render` | UI elements, fonts, brushes, screenshots (`ScreenshotToFile`) |
| `Texture`, `Sno`, `SceneReveal`, `Tracker`, `Inventory` | As in the original |
| `Window` | Game window offset, size and foreground state |
| `Stat` | Performance counters (see below) |
| `Sound` | Speech, sound files and in-game volume (see below) |
| `Input` | Simulated mouse and keyboard input (see below) |
| `BattleTag`, `AccountHeroes`, `AllPlugins` | Account and plugin lists |
| `GetPlugin<T>()`, `RunOnPlugin<T>()`, `TogglePlugin<T>()` | Plugin lookup and toggling |

### `Assistant.Stat`

- `RenderPerfCounter`: `LastValue` is milliseconds of render time per second, `LastCount` is frames per second. Render time is measured up to `Present`, so vsync wait is excluded.
- `MemoryReadPerfCounter`: `LastValue` is game memory read calls per second.
- `MonsterHitpointDecreasePerfCounter`: `LastValue` is monster hitpoints removed per second.
- `GetPluginCounters(plugin)`: time spent in each handler of a plugin, keyed by handler interface name. Used by the `Debug` plugin.

### `Assistant.Sound`

- `Speak(text)`, `StopSpeak()`, `IsSpeakEnabled`, `LastSpeak` (a `Stopwatch`; `TimerTest(ms)` is an extension method with the original semantics: true when never started or when `ms` elapsed).
- `LoadSoundPlayer(fileName)`: loads a `.wav` from the `sounds` folder, or returns `null`.
- `IsIngameSoundEnabled`, `IngameMasterVolume`, `IngameEffectsVolume`: read from the game's sound settings.
- `VolumeMode`, `VolumeMultiplier`, `ConstantVolume`: the Windows wave volume follows the game volume (same as the original). `VolumeMode.Constant` pins it.

### `Assistant.Input`

`IsKeyDown(Vk)`, `GetMousePosition()`, `SetMousePosition(x, y)`, `Click(Vk button, bool hold = false)`, `PressKey(Vk, bool release = true)`, `ReleaseKey(Vk)`. These use `SendInput`. A click is sent as one atomic down and up pair.

## Handler interfaces

Implement the interfaces a plugin needs. Handlers run only while the plugin is enabled, and an exception in one is logged and does not stop the others.

| Interface | Method | Called |
|---|---|---|
| `IInGameWorldPainter` | `PaintWorld(WorldLayer layer)` | Every frame, for `Ground` and `Map` |
| `IInGameTopPainter` | `PaintTopInGame(ClipState clipState)` | Every frame, for `BeforeClip`, `Inventory` and `AfterClip` |
| `IBeforeRenderHandler` | `BeforeRender()` | Before each frame is drawn |
| `INewAreaHandler` | `OnNewArea(bool newGame, SnoArea area)` | When the area changes; `newGame` is false for a false area change |
| `IItemIdentifiedHandler` | `OnItemIdentified(Item item)` | An item got identified |
| `IItemLocationChangedHandler` | `OnItemLocationChanged(Item item, ItemLocation from, ItemLocation to)` | An item moved |
| `ILootGeneratedHandler` | `OnLootGenerated(Item item, bool gambled)` | An item dropped or was gambled |
| `IItemPickedHandler` | `OnItemPicked(Item item)` | An item was picked up |
| `IMonsterKilledHandler` | `OnMonsterKilled(Monster monster)` | A monster died |
| `IPortalFoundHandler` | `OnPortalFound(Portal portal)` | A portal appeared |
| `ISkillCooldownHandler` | `OnCooldown(Skill playerSkill, bool expired)` | A skill went on cooldown or came back |
| `IChatLineChangedHandler` | `OnChatLineChanged(string currentLine, string previousLine)` | The last chat line changed |
| `IKeyEventHandler` | `OnKeyEvent(InputEvent keyEvent)` | A keyboard key went down or up while the game is in front. Runs on the raw input thread |
| `InputEventHandler` | `OnInputEvent(InputEvent inputEventEvent)` | Like `IKeyEventHandler`, and also for the left and right mouse buttons (`Vk.LBUTTON`, `Vk.RBUTTON`). Runs on the raw input thread |
| `IMouseClickBlocker` | `MouseClickShouldBeBlocked(MouseButtons button, int x, int y)` | Before a click reaches the game; return true to swallow it. Runs on the mouse hook thread |
| `IItemKeepDecisionHandler` | `CalculateItemKeepDecision(Item item, ItemKeepDecision previousDecision)` | When the keep decision of an item is computed |

Other interfaces in the `Plugins` namespace: `IClickableActor` (click bookkeeping for `AutoLoot`-style plugins), `ITransparent` and `ITransparentCollection` (`Opacity`), `IUIComponent` and `IMenuOption` (settings menu rows), `IPerfCounter`, `IStatTracker`, `IPluginSettings`, `IBrush` and `IFont`.

Notes:

- `InputEvent` is a struct: `Key` (`Vk`), `Down`, `Shift`, `Ctrl`, `Alt`, `Is(Vk, bool down)` and `Is(Vk, bool down, bool shift, bool ctrl, bool alt)`, which compares the key, `Down` and the three modifiers.
- `IMouseClickHandler` (`MouseDown(Vk)` and `MouseUp(Vk)`) is declared but nothing calls it. Use `InputEventHandler` for mouse buttons.
- Plugins are not sorted: `BasePlugin.Order` has no effect, and the handlers of an interface run in the order the plugins were loaded.
- `IMouseClickBlocker`: `x` and `y` are relative to the game window. A blocked press also blocks its release. The handler runs on the mouse hook thread and must return quickly.
- `IItemKeepDecisionHandler` handlers are chained in plugin order.

## Controller members

| Object | Members |
|---|---|
| `Assistant.Game` | `LocalPlayer`, `Players`, `Items`, `Actors`, `Monsters`, `AliveMonsters`, `MonsterPacks`, `Shrines`, `Portals`, `NormalChests`, `ResplendentChests`, `Doors`, `SceneHints`, `Banners`, `Markers`, `HeadStones`, `Quests`, `Bounties`, `ActMapWaypoints`, `SelectedMonster1`, `SelectedMonster2`, `SelectedActor` |
| | `IsInGame`, `IsInTown`, `IsLoading`, `IsPaused`, `GameDifficulty`, `CurrentAct`, `SpecialArea`, `MapMode`, `NumberOfPlayersInGame`, `IsEliteOnScreen`, `IsEliteNearby`, `IsGoblinOnScreen`, `MaxPriorityOnScreen`, `RiftPercentage`, `CurrentQuestProgress`, `MaxQuestProgress`, `InventorySpaceUsed`, `ExperiencePerHourToday` |
| | `CurrentGameTick`, `CurrentRealTimeMilliseconds`, `CurrentTimedEventStartTick`, `CurrentTimedEventEndTick`, `CurrentTimedEventEndTickMod`, `AverageLatency`, `CurrentLatency`, `ServerIpAddress` |
| | `CurrentHeroTotal`, `CurrentHeroYesterday`, `CurrentHeroToday` and their `...OnCurrentDifficulty` variants, `CurrentAccountTotalOnCurrentDifficulty`, `CurrentAccountYesterdayOnCurrentDifficulty`, `CurrentAccountTodayOnCurrentDifficulty` |
| `Assistant.Render` | `CreateBrush`, `CreateFont`, `CreateGeometry`, `GetUiElement`, `RegisterUiElement`, `GetPlayerSkillUiElement`, `GetMinimapCoordinates`, `SetHint`, `TurnOnAliasing`, `TurnOffAliasing`, `ScreenshotToFile`, `IsRenderEnabled`, `IsConfirmationDialogVisible`, `ChatOpened`, `UiHidden`, `MinimapScale` and the well-known UI elements (`InGameBottomHudUiElement`, `MonsterHpBarUiElement`, `MinimapUiElement`, `WorldMapUiElement`, `ActMapUiElement`, the rift bars, `BuffBarUiElements`, the salvage buttons, ...) |
| `Assistant.Texture` | `GetTexture`, `GetItemTexture`, `GetItemBackgroundTexture`, `DrawBuffFrame` and ready-made textures (`EmptySocketTexture`, `UnidTexture`, `KanaiCubeTexture`, the `Button*` and `BackgroundTexture*` sets, the inventory slot and legendary and set backgrounds) |
| `Assistant.Sno` | `GetSnoPower`, `GetSnoQuest`, `SnoPowers`, `AllSnoPower`, `SnoQuests`, `AllSnoQuest`, `SnoItems`, `Attributes`, `TotalParagonExperienceRequired` |
| `Assistant.SceneReveal` | `MinimapEnabled`, `MapEnabled`, `MinimapOpacity`, `MapOpacity`, `MinimapClip`, `DisplaySceneBorder`, `SceneBorderPen`, `BrushKnown`, `BrushUnknown` |
| `Assistant.Tracker` | `Session`, `SessionAlwaysRunning`, `CurrentAccountTotal`, `CurrentAccountLastMonth`, `CurrentAccountLastWeek`, `CurrentAccountYesterday`, `CurrentAccountToday` |
| `Assistant.Inventory` | `ItemsInInventory`, `ItemsInStash`, `HoveredItem`, `InventoryLockArea`, the stash page and tab indexes and counts, the main UI elements, `GetItemRect`, `GetRectInInventory`, `GetRectInStash`, `GetSnoItem`, `GetEquippedItemUiElement`, `GetStashTabUsedSpace` |
| `Assistant.SettingsMenu` | `AddSection(name, components)` adds a plugin page to the settings menu |
## Plugin settings

A public `bool`, `int`, `string` or enum property with a getter and a setter becomes a setting when it has `[PluginSetting("Label")]`. After `Load()` the saved value replaces the property's value, and the plugin gets an entry on the **Plugin settings** page of the settings menu, titled with the plugin name (`InventoryAndStash` becomes `Inventory And Stash`), where the value can be changed. Changes apply to the running plugin at once and are saved to `settings/plugin_settings.json` half a second later, keyed by the plugin class name and the property name. For `int` properties `Min`, `Max` and `Step` (default 0, 100 and 1) set the stepper range, and a saved value outside it is clamped. `Group` puts a heading above the property and the ones after it that share the group. An enum marked `[Flags]` is shown as one toggle per member (the member with value 0 is left out) and saved as text such as `Skill1, Skill2`, and a saved value with undefined bits is ignored.

```csharp
[PluginSetting("Mark items to keep")]
public bool LooksGoodDisplayEnabled { get; set; }

[PluginSetting("Opacity (%)", Min = 10, Max = 100, Step = 10)]
public int Opacity { get; set; } = 80;

[PluginSetting("Wizard", Group = "Skills to auto cast, per class")]
public CastSlots Wizard { get; set; } = CastSlots.Skill1 | CastSlots.Skill2;
```

A plugin that builds its own menu components can show them in its own entry on the **Plugin settings** page with `Assistant.SettingsMenu.AddSection(name, components)`, and read and write values itself with `Assistant.GetPluginSettings(this)`, which returns an `IPluginSettings` (`GetBool`, `GetInt`, `GetString` with a default, and `Set`). Which plugins are enabled is stored separately in `settings/plugins_states.json` and is changed in the **Plugins** window of the settings menu.

## Item keep decision

`Item.KeepDecision` is `LooksGood`, `Irrelevant` or `DefinitelyBad`. It is computed once when an item is first seen and again when it gets identified.

1. Unidentified items and the Demonic Trebuchet key are `LooksGood`.
2. Otherwise the first matching filter from the item filter menu (opened from the settings menu) (saved in `settings/item_filters.json`, checked in the order shown there) decides. A filter's result is `LooksGood` (keep) or `DefinitelyBad` (sell). There are no built-in filters.
3. No matching rule gives `Irrelevant`.
4. `IItemKeepDecisionHandler` plugins adjust the result.

Every item is re-evaluated when a filter changes and when the plugins are reloaded. Items are matched by their English name.

## Inventory lock

`Settings.InventoryLock` in `settings/settings.json` (`LeftColumn`, `TopRow`, `RightColumn`, `BottomRow`, all `-1` when unused) defines a protected inventory area. `Assistant.Inventory.InventoryLockArea` returns it as a `Rectangle` and `Item.IsInventoryLocked` is true for items that overlap it.

## Stat trackers

`Assistant.Tracker` (`Session`, `CurrentAccountToday`, ...) and `Assistant.Game` (`CurrentHeroToday`, `CurrentHeroTotalOnCurrentDifficulty`, ...) return `IStatTracker`, as in the original API. The interface is read-only: counters, times, and the per-hour and per-second rates. Plugins cannot change, reset or save a tracker, and the tracker class itself is internal.

The values are stored in `stat_tracker/` and the "today" trackers start fresh at midnight.

## Differences from the TurboHUD plugin API

Plugins written for TurboHUD 1.4.3.0 do not compile here without changes. The game model is the same and almost every member has the same name, so most of a port is renaming. This section lists every difference. [PORTING.md](PORTING.md) turns the list into steps, rewrite rules and code templates, written so that a person or an AI assistant can follow them.

Checked against the 113 source files of the TurboHUD `Default` and `Enhanced` plugin folders and against community plugins: after the renames in [Names and types](#names-and-types), [Members that are renamed or moved](#members-that-are-renamed-or-moved) and [Drawing and SharpDX](#drawing-and-sharpdx), every compile error that is left is for a member in [Members and interfaces that do not exist](#members-and-interfaces-that-do-not-exist).

### Names and types

| TurboHUD | Here |
|---|---|
| Namespaces `Turbo.Plugins`, `Turbo.Plugins.Default`, `Turbo.Plugins.<Author>` | `Plugins` for the shipped plugins and `Plugins.<Author>` for others. There is no `Plugins.Default`: the handler interfaces, `IPlugin`, `BasePlugin` and the helper classes are all in `Plugins`, which every plugin imports |
| `using Turbo.SNO;` and `using Turbo.Plugins;` | Delete them. The SNO types live in `RiftAssistant.Sno` and every `RiftAssistant.*` namespace and `Plugins` are imported for all plugins |
| `Hud` (the property of `BasePlugin` and of helper classes such as `TopLabelDecorator`) | `Assistant` |
| `IController` and the controller interfaces | `Controller`, `GameController`, `RenderController`, `TextureController`, `SnoController`, `SceneRevealController`, `InventoryController`, `InputController`, `SoundController`, `StatController`, `TrackerController` |
| `IActor`, `IItem`, `IMonster`, `IPlayer`, `IPlayerSkill`, `IHero`, `IHeadStone`, `IPortal`, `IShrine`, `IMonsterPack`, `IBanner`, `IMarker`, `ISceneHint`, `IWaypoint`, `IQuest`, `IBuff`, `IScene`, `IItemStat` | `Actor`, `Item`, `Monster`, `Player`, `Skill`, `Hero`, `HeadStone`, `Portal`, `Shrine`, `MonsterPack`, `Banner`, `Marker`, `SceneHint`, `Waypoint`, `Quest`, `Buff`, `Scene`, `ItemStat` |
| `IClickableActor` | `MapObject` (the class behind chests, doors and shrines). The `IClickableActor` interface that exists here only has the click members, and `Game.NormalChests`, `ResplendentChests` and `Doors` return arrays of it. Cast an element to `MapObject` to read the actor members |
| `IWorldCoordinate`, `IScreenCoordinate`, `IWindow`, `ITexture`, `IUiElement` | `WorldCoordinate`, `ScreenCoordinate`, `Window`, `Texture`, `UiElement` |
| `IPlayerOffenseInfo`, `IPlayerDefenseInfo`, `IPlayerDamageInfo`, `IPlayerStatInfo`, `IPlayerMaterialInfo`, `IPlayerPowerInfo`, `IPlayerArmorySet`, `IHeroClassDefinition` | `PlayerOffense`, `PlayerDefense`, `PlayerDamage`, `PlayerStats`, `PlayerMaterialInfo`, `PlayerPowerInfo`, `PlayerArmorySet`, `HeroClassDefinition` |
| `IBarbarianPowerInfo`, `ICrusaderPowerInfo`, `IDemonHunterPowerInfo`, `IMonkPowerInfo`, `INecromancerPowerInfo`, `IWitchDoctorPowerInfo`, `IWizardPowerInfo`, `ILegendaryGemInfo`, `ILegendaryPowerInfo` | The same names without the `I` |
| `ISnoAct`, `ISnoActor`, `ISnoArea`, `ISnoItem`, `ISnoItemAffix`, `ISnoItemAffixGroup`, `ISnoItemAffixGroupLink`, `ISnoItemList`, `ISnoItemMod`, `ISnoItemType`, `ISnoMonster`, `ISnoMonsterAffix`, `ISnoPower`, `ISnoPowerList`, `ISnoQuest`, `ISnoQuestList`, `ISnoQuestStep`, `ISnoScene`, `ISnoSocketedEffect`, `ISnoWorld` | The same names without the `I` |
| `IAttribute`, `IAttributeList`, `IAttributeProcessor` | `AcdAttribute`, `AttributeList`, `AttributeProcessor` |
| `IWatch`, `Hud.Time.CreateWatch()` | `System.Diagnostics.Stopwatch`. `TimerTest(milliseconds)` is an extension method with the same meaning |
| `IBrush`, `IFont`, `ITransparent`, `ITransparentCollection`, `IPerfCounter`, `IStatTracker`, `IStatTrackerCore` and the handler interfaces | Not renamed |
| `IPlugin.Load(IController hud)` | `Load(Controller assistant)`, which `BasePlugin` provides as `virtual`. `IPlugin` itself only has `Enabled` and `Load()`, so a class that implements `IPlugin` directly must derive from `BasePlugin` instead |
| Enums (`ActorKind`, `ItemQuality`, `ClipState`, `WorldLayer`, `ValueFormat`, ...) and the generated lists (`ActorSnoEnum`, `SnoPowerList`, ...) | The same names and members |

### Members that are renamed or moved

| TurboHUD | Here |
|---|---|
| `Hud.Game.Me` | `Assistant.Game.LocalPlayer` |
| `Hud.MyBattleTag` | `Assistant.BattleTag` |
| `Hud.Window.GroundRectangle`, `Center`, `CreateScreenCoordinate(...)`, `CreateWorldCoordinate(...)`, `CalculateMidPointByDistance(...)` | Static members of the type: `Window.GroundRectangle`, `Window.Center`, `Window.CreateWorldCoordinate(...)`. The other `Hud.Window` members (`Size`, `Offset`, `IsForeground`, `CursorX`, `WorldToScreenCoordinate`, `CalculateMidPointByRatio`, ...) are instance members as before |
| `screenCoordinate.Window`, `worldCoordinate.Window` | `Assistant.Window` |
| `Hud.Time.Now` | `DateTime.Now` |
| `Hud.Time.CreateWatch()`, `Hud.Time.CreateAndStartWatch()` | `new Stopwatch()`, `Stopwatch.StartNew()` |
| `Hud.Debug(text)` | `Logger.Info(text)` |
| `Hud.TextLog.LogParagonLevel()`, `ExceptionCount` | `Logger.LogParagonLevel()`, `Logger.ExceptionCount` |
| `Hud.Render.CaptureScreenToFile(folder, fileName)` | `Assistant.Render.ScreenshotToFile(fileName)`. The file goes to the `screenshots` folder, and a sub folder is not created |
| `Hud.Input.IsKeyDown(Keys.X)` | `Assistant.Input.IsKeyDown(Vk.X)`. `Vk` has the same values as `System.Windows.Forms.Keys`, so `(Vk)(int)keys` also works |
| `ITexture.Draw(SharpDX.RectangleF rect, opacity)` | `Texture.Draw(System.Drawing.RectangleF rect, opacity)` |
| `IWatch` members `Start`, `Stop`, `Reset`, `Restart`, `IsRunning`, `ElapsedMilliseconds` | The same members of `Stopwatch` |
| `IPlayerOffenseInfo.PlainDamageBonuses` (`List<Tuple<ISnoPower, float>>`) | `List<(SnoPower, float)>`. `Item1` and `Item2` work on both |
| `IActor.LastSpeak` | `Item.LastSpeak` and `Monster.LastSpeak` exist, other actors have none. `Assistant.Sound.LastSpeak` is the `Stopwatch` of the speech engine |

### Members and interfaces that do not exist

These cannot be renamed. Each needs a small rewrite, and [PORTING.md](PORTING.md) has a template for every one.

| TurboHUD | What to do here |
|---|---|
| `ICustomizer.Customize()`. It runs once after all plugins are loaded | There is no such phase, and plugins are not sorted. `Load` runs for each plugin in file order, so `GetPlugin<T>()` in `Load` only finds the plugins that loaded before. Run the code once from the first `BeforeRender()` instead |
| `IAfterCollectHandler.AfterCollect()` | Use `IBeforeRenderHandler.BeforeRender()`. It runs once per frame before painting, and only while the overlay is drawn (the game window is in front and the overlay is not hidden) |
| `IKeyEventHandler.OnKeyEvent(IKeyEvent keyEvent)` | `IKeyEventHandler.OnKeyEvent(InputEvent keyEvent)`. `InputEvent` has `Key` (a `Vk`), `Down`, `Shift`, `Ctrl`, `Alt` and `Is(...)` |
| `IKeyEvent`, `Hud.Input.CreateKeyEvent(isPressed, Key, ctrl, alt, shift)`, `IsPressed`, `ControlPressed`, `AltPressed`, `ShiftPressed`, `SharpDX.DirectInput.Key` | `InputEvent`. `keyEvent.Matches(CreateKeyEvent(isPressed, key, ctrl, alt, shift))` becomes `keyEvent.Is(Vk, isPressed, shift, ctrl, alt)` (the modifier order differs). `IsPressed` is `Down`, `ControlPressed` is `Ctrl`, `AltPressed` is `Alt` and `ShiftPressed` is `Shift`. Key names are mapped in [Input](#input) |
| `IMouseClickHandler.MouseDown(MouseButtons)`, `MouseUp(MouseButtons)` | The interface exists here with `Vk` parameters, but nothing calls it. Implement `InputEventHandler` and check `Vk.LBUTTON` or `Vk.RBUTTON`. The middle button is not reported |
| `Hud.TextLog.Log(fileName, text, appendTimeStamp, append)` and `Delete(fileName)` | `Logger.Info(text)` writes `info.txt`. For a file of your own use `System.IO.File` in `%LOCALAPPDATA%\RiftAssistant\logs` (`Program` is internal) |
| `plugin.PerformanceCounters` | `Assistant.Stat.GetPluginCounters(plugin)` |
| `IBrush.StrokeStyle.DashStyle` | `IBrush.DashStyle` |
| `Hud.Texture.BuffFrameTexture.Draw(...)`, `DebuffFrameTexture.Draw(...)` | `Assistant.Texture.DrawBuffFrame(x, y, width, height, harmful, opacity)` draws the frame with brushes |
| `Hud.Queue` and `IQueueItem` | Keep your own list and drop the items whose time has passed |
| `IItem.Perfection`, `IItem.Perfections`, `IItemPerfection` | None. The affix ranges are in `item.Affixes[i].Mods` (`Min`, `Max`, `Attribute`, `Modifier`) and the rolled values in `item.StatsByCode` (key `attribute.Code + "#" + modifier`) |
| `IAttribute.GetDescription(modifier)`, `OrderIndexPrimary`, `GetModLowestOrderIndex(mod)` | None. The attribute descriptions are not part of the game data this application reads |
| `ISkillEffect`, `ISkillEffectRule`, `ITownBanner` | None |
| `SharpDX.RectangleF.Center` | `System.Drawing.RectangleF` has no `Center`: `rect.X + rect.Width / 2` and `rect.Y + rect.Height / 2` |
| `GeometrySink.AddArc(ArcSegment)`, `ArcSegment`, `ArcSize`, `SweepDirection`, `Size2F` | Draw the arc as a polyline with `AddLine` (template in PORTING.md) |
| `TextLayout.SetFontSize(size, new TextRange(...))` | None. Create a second `IFont` with that size |
| `PlayerTopBuffListPlugin`, `PlayerBottomBuffListPlugin`, `PlayerLeftBuffListPlugin`, `PlayerRightBuffListPlugin`, `TopLeftBuffListPlugin`, `TopRightBuffListPlugin`, `MiniMapLeftBuffListPlugin`, `MiniMapRightBuffListPlugin`, `ConventionOfElementsBuffListPlugin`, `CheatDeathBuffFeederPlugin` | They are merged into the single `BuffLists` plugin, whose lists are edited in the settings menu, so `RuleCalculator.Rules.Add(...)` customizations have no target. A plugin that needs its own list can copy one of the original classes: `BuffPainter`, `BuffRuleCalculator`, `BuffRule` and `BuffPaintInfo` exist in `Plugins.Default` |
| `Newtonsoft.Json`, `SharpDX.Color`, `SharpDX.Matrix`, SharpDX bitmaps and the rest of SharpDX that is not in the next section | Not available. `System.Text.Json` is |

### Drawing and SharpDX

The overlay is drawn with Vortice.Windows, so a plugin cannot use SharpDX, and every `using SharpDX...;` line has to go. Types that plugins used are replaced as follows.

| TurboHUD | Here |
|---|---|
| `SharpDX.Vector2` | `System.Numerics.Vector2` (`new Vector2(x, y)`, `.X`, `.Y`) |
| `SharpDX.RectangleF` (`new RectangleF(x, y, w, h)`) | `System.Drawing.RectangleF`, which has `X`, `Y`, `Width`, `Height`, `Left`, `Top`, `Right` and `Bottom` |
| `SharpDX.Direct2D1.DashStyle`, `CapStyle`, `FigureBegin`, `FigureEnd` | The enums with the same names in `RiftAssistant.Rendering`, which every plugin imports. `DashStyle.Custom` does not exist |
| `Hud.Render.CreateBrush(a, r, g, b, width, DashStyle, CapStyle, CapStyle)` | The same call |
| `Hud.Render.CreateGeometry()`, `PathGeometry`, `GeometrySink` | The same names in `RiftAssistant.Rendering`. The sink has `BeginFigure(Vector2, FigureBegin)`, `AddLine(Vector2)`, `EndFigure(FigureEnd)`, `Close()` and `Dispose()`. It has no `AddArc`, `AddBezier` or `AddQuadraticBezier` |
| `SharpDX.DirectWrite.TextLayout` from `IFont.GetTextLayout(text)` | `RiftAssistant.Rendering.TextLayout` with `Metrics.Width` and `Metrics.Height`. Dispose it only when it came from `GetTextLayoutManualDispose` |
| `IBrush.DrawGeometry(SharpDX.Direct2D1.Geometry)` | `IBrush.DrawGeometry(PathGeometry)` |

### Input

`IKeyEventHandler` and `InputEventHandler` receive `InputEvent` values with `Vk` keys, which are Windows virtual-key codes. TurboHUD used DirectInput `Key` values, which are the scan codes of the physical keys. Both names are the same for letters, digits and function keys.

| `SharpDX.DirectInput.Key` | `Vk` |
|---|---|
| `A` to `Z`, `D0` to `D9`, `F1` to `F15` | The same name |
| `Escape`, `Tab`, `Back`, `Return`, `Space`, `Capital`, `Pause`, `ScrollLock`, `NumberLock` | `ESCAPE`, `TAB`, `BACK`, `RETURN`, `SPACE`, `CAPITAL`, `PAUSE`, `SCROLL`, `NUMLOCK` |
| `LeftControl`, `RightControl`, `LeftShift`, `RightShift`, `LeftAlt`, `RightAlt`, `LeftWindowsKey`, `RightWindowsKey`, `Applications` | `LCONTROL`, `RCONTROL`, `LSHIFT`, `RSHIFT`, `LMENU`, `RMENU`, `LWIN`, `RWIN`, `APPS` |
| `Home`, `End`, `PageUp`, `PageDown`, `Insert`, `Delete`, `PrintScreen` | `HOME`, `END`, `PRIOR`, `NEXT`, `INSERT`, `DELETE`, `SNAPSHOT` |
| `Up`, `Down`, `Left`, `Right` | `UP`, `DOWN`, `LEFT`, `RIGHT` |
| `NumberPad0` to `NumberPad9`, `Add`, `Subtract`, `Multiply`, `Divide`, `Decimal` | `NUMPAD0` to `NUMPAD9`, `ADD`, `SUBTRACT`, `MULTIPLY`, `DIVIDE`, `DECIMAL` |
| `NumberPadEnter` | `RETURN` (the numpad Enter key is not told apart from Enter) |
| `Grave`, `Minus`, `Equals`, `LeftBracket`, `RightBracket`, `Backslash`, `Semicolon`, `Apostrophe`, `Comma`, `Period`, `Slash` | `OEM_3`, `OEM_MINUS`, `OEM_PLUS`, `OEM_4`, `OEM_6`, `OEM_5`, `OEM_1`, `OEM_7`, `OEM_COMMA`, `OEM_PERIOD`, `OEM_2` (the keys of a US keyboard) |

`Vk` follows the keyboard layout and `Key` followed the physical position, so a key bound to `Key.Q` can be a different letter on an AZERTY keyboard. The other keys of `Key` (the Japanese keyboard keys and the media keys) have no `Vk` that this application reports.

### Loading plugins

- A TurboHUD plugin is a `.cs` file in `plugins\Default`, `plugins\Enhanced` or `plugins\User`. Here every `.cs` file under `plugins`, in any sub folder, is compiled into one assembly. Copy the files you port into `plugins` or `plugins/User`, and do not copy the `Default` and `Enhanced` folders: their plugins are already there as the ported set, under the class names in [Plugins of this repository](#plugins-of-this-repository).
- The code is compiled for .NET 10 (C# preview), not .NET Framework 4.7.2. Code that uses an API that .NET removed does not compile.
- `Order` is not used. The handlers of an interface run in the order the plugins were loaded, which follows the order of the files in the folder.
- `IPlugin` classes are created with a public parameterless constructor, as in TurboHUD. Enabled states and plugin settings are saved by class name, so a class name must not be used twice in different namespaces.

### Behavior

- `Hud.Game.Items`, `Actors`, `Monsters`, `AliveMonsters`, `Players`, `Quests` and the other collections of `Game` are arrays, and TurboHUD returned `IEnumerable<T>`. `var items = Assistant.Game.Items; items = items.Where(...);` does not compile, assign to an `IEnumerable<Item>` variable instead.
- `IKeyEventHandler` and `InputEventHandler` run on the raw input thread, and `IMouseClickBlocker` runs on the mouse hook thread. The painters, `IBeforeRenderHandler` and the event handlers run on the main thread. A key handler should only set a flag or a field and leave the work to `BeforeRender` or a painter.
- Numbers from `BasePlugin.ValueToString` use the suffixes `K`, `M`, `B`, `T` and `Qa`, TurboHUD used `k`, `M`, `bn`, `tr` and `qd`.
- `Hud.Time.Now` could be corrected with an NTP server, `DateTime.Now` is the clock of the PC.
- Stat trackers are read-only (see [Stat trackers](#stat-trackers)).

### Plugins of this repository

The plugins in `plugins` are the TurboHUD plugins with shorter class names. Code that customizes one of them with `RunOnPlugin<T>()`, `GetPlugin<T>()` or `TogglePlugin<T>()` has to use the name in the right column.

The folders group them by what they do: `Automation` (auto cast, auto loot, salvage), `Buffs`, `Hud` (labels and bars on the screen), `Items` (inventory, stash and item labels), `Progression` (rifts and bounties), `Skills` and `World` (actors, monsters, players and the map). `Shared` holds `BasePlugin` and the helper classes that are not plugins themselves: decorators, painters, faders, label lists, item renderers and transformators. Folders are only for people: every file is in the namespace `Plugins`.

| TurboHUD class | Class here |
|---|---|
| `BountyTablePlugin`, `DamageBonusPlugin`, `DebugPlugin`, `ExperienceOverBarPlugin`, `GameInfoPlugin`, `NetworkLatencyPlugin`, `NotifyAtRiftPercentagePlugin`, `ParagonCapturePlugin`, `PortraitBottomStatsPlugin`, `ResourceOverGlobePlugin`, `RiftPlugin`, `WaypointQuestsPlugin`, `UiElementClickBlockerPlugin` | The same name without `Plugin`: `BountyTable`, `DamageBonus`, `Debug`, ... |
| `ChestPlugin`, `ClickableChestGizmoPlugin`, `CursedEventPlugin`, `DeadBodyPlugin`, `GlobePlugin`, `OculusPlugin`, `RackPlugin` | `Chest`, `ClickableChestGizmo`, `CursedEvent`, `DeadBody`, `Globe`, `Oculus`, `Rack` |
| `PortalPlugin` | `Portals` |
| `CooldownSoundPlayerPlugin`, `GroundLabelDecoratorPainterPlugin` | `CooldownSoundPlayer`, `GroundLabelDecoratorPainter` |
| `BloodShardPlugin`, `InventoryAndStashPlugin`, `InventoryFreeSpacePlugin`, `InventoryKanaiCubedItemsPlugin`, `InventoryMaterialCountPlugin`, `StashPreviewPlugin`, `StashUsedSpacePlugin` | `BloodShard`, `InventoryAndStash`, `InventoryFreeSpace`, `InventoryKanaiCubedItems`, `InventoryMaterialCount`, `StashPreview`, `StashUsedSpace` |
| `CosmeticItemsPlugin`, `HoveredItemInfoPlugin`, `ItemsPlugin`, `PickupRangePlugin` | `CosmeticItems`, `HoveredItemInfo`, `Items`, `PickupRange` |
| `AttributeLabelListPlugin`, `TopExperienceStatistics` | `AttributeLabelList`, `TopExperienceStatistics` (unchanged) |
| `MarkerPlugin`, `SceneHintPlugin` | `Markers`, `SceneHints` |
| `DangerousMonsterPlugin`, `EliteMonsterAffixPlugin`, `EliteMonsterSkillPlugin`, `ExplosiveMonsterPlugin`, `GoblinPlugin`, `MonsterRiftProgressionColoringPlugin`, `StandardMonsterPlugin`, `TopMonsterHealthBarPlugin` | `DangerousMonster`, `EliteMonsterAffix`, `EliteMonsterSkill`, `ExplosiveMonster`, `Goblin`, `MonsterRiftProgressionColoring`, `StandardMonster`, `TopMonsterHealthBar` |
| `MonsterPackPlugin` | `MonsterPacks` |
| `BannerPlugin` | `Banners` |
| `OtherPlayersPlugin` | `AlivePlayerNames` |
| `HeadStonePlugin` | `DeadPlayerNames` |
| `MultiplayerExperienceRangePlugin`, `PlayerSkillPlugin`, `SkillRangeHelperPlugin` | `MultiplayerExperienceRange`, `PlayerSkill`, `SkillRangeHelper` |
| `OriginalHealthPotionSkillPlugin`, `OriginalSkillBarPlugin`, `UiHiddenPlayerSkillBarPlugin` | `OriginalHealthPotionSkill`, `OriginalSkillBar`, `UiHiddenPlayerSkillBar` |
| The ten buff list plugins | `BuffLists`, see above |
| `BasePlugin`, `ValueFormat`, the decorators, shape painters, faders, `WorldDecoratorCollection`, `TopLabelDecorator`, `BuffPainter`, `SkillPainter`, `HorizontalAlign` and the other helper classes | The same names, in `Plugins`. Their constructors take a `Controller` and they expose `Assistant` instead of `Hud` |

## Porting an original plugin

[PORTING.md](PORTING.md) has the full procedure with rewrite rules, templates and a table of compile errors with their fixes. In short:

1. Rename the namespaces, `Hud` and the `I*` types as above, delete the `using Turbo.*` and `using SharpDX.*` lines, and add `using Vector2 = System.Numerics.Vector2;` or `using RectangleF = System.Drawing.RectangleF;` where `Vector2` or `RectangleF` is used without a namespace.
2. Apply the member renames, then rewrite what is under [Members and interfaces that do not exist](#members-and-interfaces-that-do-not-exist).
3. Build `plugins/Plugins.csproj`, or start the application and read `logs/exceptions.txt`. Every remaining error is a row in the tables above or a real gap to report.

## Plugin set status

All plugin sources from TurboHUD 1.4.3.0 (`Default` and `Enhanced`) compile against this API, apart from two that were rewritten for the new input and logging model: `BountyTable` (Vk-based key handling) and `ParagonCapture` (`Logger` and `ScreenshotToFile`).

## Public API surface

Plugins are compiled against the public types of the application assembly. Only types a plugin can reach (the game model, the SNO data types, enums, the controllers and the interfaces in `Plugins`) are public; everything else is internal, apart from a few implementation types that are public by accident (such as `Core` and `Hotkey`). Those are not part of the API and can change at any time.

The graphics library (Vortice.Windows) is not part of the plugin API. The overlay is drawn through `IBrush`, `IFont` and `Texture`, and the few graphics types plugins need are listed in the differences table above.
