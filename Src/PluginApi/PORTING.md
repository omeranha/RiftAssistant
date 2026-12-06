# Porting TurboHUD plugins to RiftAssistant

This guide is for people and for AI assistants. It turns the differences listed in [PLUGIN_API.md](PLUGIN_API.md#differences-from-the-turbohud-plugin-api) into steps. An AI assistant should be given both files and should read the "Differences from the TurboHUD plugin API" section of PLUGIN_API.md completely: the tables there are the mapping, and this file only says how to apply it.

## What a port is

A TurboHUD plugin is one or more `.cs` files for TurboHUD 1.4.3.0. The result of a port is the same files, edited so that they compile in the `plugins` folder of this application and do the same thing. The game model (players, monsters, items, SNO data, enums) is the same, so most of the work is renaming. A few TurboHUD members do not exist here, and for each of them this guide has a template.

Rules for the person or the AI doing the port:

- Do not use a member that you did not find in this repository. The plugin API is the public types in `Src/Model`, `Src/Controllers`, `Src/Sno`, `Src/Engine`, `Src/Rendering`, `Src/Input`, `Src/Memory`, the interfaces in `Src/PluginApi/PluginInterfaces.cs` and the plugins in `plugins`. Search for the member name before you write it.
- Keep what the plugin does. Do not remove a feature because porting it is work. If something cannot be ported, say so in the report at the end of the port.
- Do not edit the shipped plugins in `plugins` to make a port compile. Put the ported files in `plugins/User` (create the folder) or anywhere else under `plugins`.
- The files use tabs for indentation.

## Steps

1. **List the plugin.** Note the files, the classes, the handler interfaces each class implements, every `Hud.` member that is used, and every `SharpDX` and `Turbo.` name.
2. **Apply the rewrite rules** below in order. They are mechanical.
3. **Rewrite what does not exist here.** Go through [Members and interfaces that do not exist](PLUGIN_API.md#members-and-interfaces-that-do-not-exist) and use the template of the same name below.
4. **Compile.** In the repository run `dotnet build plugins/Plugins.csproj` (it compiles every file under `plugins`). Without the repository start `RiftAssistant.exe`: a compile error shows a message box with the first errors, and all of them are in `%LOCALAPPDATA%\RiftAssistant\logs\exceptions.txt`. Fix the errors with the table at the end.
5. **Report.** List what was renamed, what was rewritten with which template, and what could not be ported and why.

## Rewrite rules

Apply them to every file of the plugin, in this order. The regular expressions are .NET regular expressions.

1. Delete the lines `using Turbo.SNO;` and `using SharpDX...;` (`SharpDX`, `SharpDX.Direct2D1`, `SharpDX.DirectWrite`, `SharpDX.DirectInput`, `SharpDX.Mathematics.Interop`). The SNO types and the drawing types are imported for every plugin.
2. Replace `Turbo.Plugins` with `Plugins`. This fixes `namespace Turbo.Plugins.Default`, `Turbo.Plugins.<Author>.<Name>` and the `using` lines. A file that is not in the namespace `Plugins.Default` needs `using Plugins.Default;` for `BasePlugin` and the helper classes (decorators, painters, `HorizontalAlign`, ...), as it needed `using Turbo.Plugins.Default;`.
3. Remove `SharpDX.Direct2D1.` and `SharpDX.DirectWrite.` from qualified names: `SharpDX.Direct2D1.DashStyle.Dash` becomes `DashStyle.Dash`.
4. Replace `SharpDX.Vector2` with `System.Numerics.Vector2` and `SharpDX.RectangleF` with `System.Drawing.RectangleF`.
5. If the file uses an unqualified `Vector2` or `RectangleF`, add at the top `using Vector2 = System.Numerics.Vector2;` or `using RectangleF = System.Drawing.RectangleF;`.
6. Replace every whole word `I<Name>` that is in the "Names and types" table of PLUGIN_API.md (`IController`, `IItem`, `IPlayer`, `IPlayerSkill`, `ISnoPower`, `IWorldCoordinate`, `IWatch`, ...) with the class in the right column. `IBrush`, `IFont`, `ITransparent`, `ITransparentCollection`, `IPerfCounter`, `IStatTracker`, `IPlugin` and the handler interfaces keep their names. `IClickableActor` becomes `MapObject`.
7. Replace the name of a TurboHUD default plugin class (`StandardMonsterPlugin`, `GlobePlugin`, `PortalPlugin`, `OtherPlayersPlugin`, ...) with the class in "Plugins of this repository" of PLUGIN_API.md. This is only needed where the plugin names such a class, for example in `RunOnPlugin<T>()`. The ten buff list plugins have no counterpart, see "Other rewrites".
8. Replace the whole word `Hud` with `Assistant`. A parameter called `hud` keeps its name. `Load(IController hud)` becomes `Load(Controller hud)` through rule 6.
9. Replace `.Game.Me` with `.Game.LocalPlayer` (regex `\.Game\.Me\b`).
10. Replace `.MyBattleTag` with `.BattleTag`.
11. Replace `Assistant.Window.<X>` and `hud.Window.<X>` with `Window.<X>` when `<X>` is `Center`, `GroundRectangle`, `CreateScreenCoordinate`, `CreateWorldCoordinate` or `CalculateMidPointByDistance`. These five are static here. The other `Window` members stay on the instance.
12. Replace `<controller>.Time.Now` with `DateTime.Now`, `<controller>.Time.CreateWatch()` with `new Stopwatch()` and `<controller>.Time.CreateAndStartWatch()` with `Stopwatch.StartNew()`. Add `using System.Diagnostics;` when `Stopwatch` is new in the file.
13. Replace `.Render.CaptureScreenToFile(<folder>, <name>` with `.Render.ScreenshotToFile(<name>`. The folder argument is dropped.
14. Replace `.IsKeyDown(Keys.` with `.IsKeyDown(Vk.`. For another argument `x` of type `Keys` write `.IsKeyDown((Vk)(int)x)`.
15. Replace `<controller>.Debug(` with `Logger.Info(`.
16. Replace `.StrokeStyle.DashStyle` with `.DashStyle`.
17. Replace `OnKeyEvent(IKeyEvent <name>)` with `OnKeyEvent(InputEvent <name>)`, then use the key events template.
## Templates

The code in the templates compiles in this repository. They use the namespace `Plugins.Default`, as a ported TurboHUD plugin does.

### Key events

TurboHUD created an `IKeyEvent` with `Hud.Input.CreateKeyEvent(true, Key.X, true, false, false)` and compared it with `keyEvent.Matches(other)`. Here the handler gets an `InputEvent` with a `Vk` key and tests it with `Is`:

- `keyEvent.Matches(Hud.Input.CreateKeyEvent(isPressed, key, ctrl, alt, shift))` becomes `keyEvent.Is(Vk, isPressed, shift, ctrl, alt)`. The modifiers are in a different order: shift, ctrl, alt. `keyEvent.Is(Vk, isPressed)` does not look at the modifiers.
- `IsPressed` is `Down`, `ControlPressed` is `Ctrl`, `AltPressed` is `Alt` and `ShiftPressed` is `Shift`.
- Map `Key` names to `Vk` with the table in [Input](PLUGIN_API.md#input).
- A plugin that keeps the key in a property keeps a `Vk` property, plus `bool` properties for the modifiers it needs.

```csharp
public class HotkeyExamplePlugin : BasePlugin, IKeyEventHandler
{
	public Vk ToggleKey { get; set; } = Vk.X;
	public volatile bool Show = true;

	public void OnKeyEvent(InputEvent keyEvent)
	{
		if (keyEvent.Is(ToggleKey, true, false, true, false)) Show = !Show;
	}
}
```
`OnKeyEvent` runs on the raw input thread, so keep it to setting a field (mark the field `volatile` or use `Interlocked`) and do the work in `BeforeRender` or in a painter. A key that is held down can send repeated `Down` events, and each one flips the toggle.

### Mouse clicks (`IMouseClickHandler`)

`IMouseClickHandler` is never called here. Implement `InputEventHandler` and look at the left and right button. `MouseUp(MouseButtons.Left)` is `Key == Vk.LBUTTON && !Down`. The middle button is not reported.

```csharp
public void OnInputEvent(InputEvent inputEvent)
{
	if (inputEvent.Key == Vk.LBUTTON && inputEvent.Down) leftClicks++;
}
```

`IMouseClickBlocker` is the same as in TurboHUD.

### `Customize()` (`ICustomizer`)

`Customize()` ran once after every plugin was loaded, and was used to change other plugins. There is no such phase here and `Load` runs in file order, so `RunOnPlugin<T>()` in `Load` can miss plugins that load later. Do the work once in the first `BeforeRender()`:

```csharp
public class CustomizeExamplePlugin : BasePlugin, IBeforeRenderHandler
{
	private bool customized;

	public void BeforeRender()
	{
		if (!customized) {
			customized = true;
			Customize();
		}
	}

	private void Customize()
	{
		Assistant.RunOnPlugin<StandardMonster>(plugin => plugin.Enabled = true);
	}
}
```

This works for properties of plugins. Code that has to run before the first frame is painted cannot be ported this way.

### `AfterCollect()` (`IAfterCollectHandler`)

Rename the interface to `IBeforeRenderHandler` and the method to `BeforeRender()`. It runs once per frame before the painters, with the game data of that frame already read. It only runs while the overlay is drawn: when the game window is in front and the overlay is not hidden. `AfterCollect()` also ran in the other cases.

### Logging (`Hud.TextLog`)

```csharp
public static void WriteLog(string name, string text)
{
	var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiftAssistant", "logs");
	Directory.CreateDirectory(folder);
	File.AppendAllText(Path.Combine(folder, name + ".txt"), DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss.fff") + "\t" + text + Environment.NewLine);
}
```

`Hud.TextLog.Log(name, text, true, false)` (overwrite) is `File.WriteAllText`. `Logger.Info(text)` writes `info.txt`, `Logger.LogException(text)` writes `exceptions.txt`, `Logger.LogParagonLevel()` and `Logger.ExceptionCount` exist. `info.txt` and `exceptions.txt` are cleared at each start.

### Queue (`Hud.Queue`)

```csharp
public class QueueItemExample(string text, TimeSpan lifeTime)
{
	public string Text { get; } = text;
	public DateTime QueuedOn { get; } = DateTime.Now;
	public bool Expired => DateTime.Now - QueuedOn > lifeTime;
}
```

Keep the items in a `List<QueueItemExample>`, lock it when it is used from more than one thread, and call `RemoveAll(item => item.Expired)` when you add an item or read the list.

### Item perfection

`item.Perfection` was the average, over the affixes that are not minor, of how far the rolled value is between the minimum and the maximum of the affix.

```csharp
public static double Perfection(Item item)
{
	if (item.Unidentified || item.Affixes == null) return 0;

	double total = 0;
	var counted = 0;
	foreach (var affix in item.Affixes) {
		if (affix.Minor || affix.Mods == null) continue;

		foreach (var mod in affix.Mods) {
			if (mod.Attribute == null || mod.Max <= mod.Min) continue;
			if (!item.StatList2.TryGetValue(mod.Attribute.Code + "#" + mod.Modifier, out var stat)) continue;

			var percent = stat.DoubleValue < mod.Max ? (stat.DoubleValue - mod.Min) / (mod.Max - mod.Min) * 100.0 : 100.0;
			total += Math.Max(percent, 0.0);
			counted++;
		}
	}

	return counted == 0 ? 0 : total / counted;
}
```

TurboHUD also subtracted the stats of socketed gems from the rolled value. That is not done here.

### Arcs

`GeometrySink.AddArc(ArcSegment)` does not exist. Draw the arc as a polyline:

```csharp
public static void Arc(GeometrySink sink, Vector2 center, float radius, float startAngle, float endAngle, int steps)
{
	sink.BeginFigure(new Vector2(center.X + radius * MathF.Cos(startAngle), center.Y + radius * MathF.Sin(startAngle)), FigureBegin.Hollow);
	for (var i = 1; i <= steps; i++) {
		var angle = startAngle + (endAngle - startAngle) * i / steps;
		sink.AddLine(new Vector2(center.X + radius * MathF.Cos(angle), center.Y + radius * MathF.Sin(angle)));
	}

	sink.EndFigure(FigureEnd.Open);
	sink.Close();
}
```

### Other rewrites

- `rect.Center.X` and `rect.Center.Y` on a rectangle: `rect.X + rect.Width / 2` and `rect.Y + rect.Height / 2`.
- `Hud.Texture.BuffFrameTexture.Draw(x, y, w, h, opacity)` and the debuff version: `Assistant.Texture.DrawBuffFrame(x, y, w, h, false, opacity)` and `true` for the debuff frame.
- `plugin.PerformanceCounters`: `Assistant.Stat.GetPluginCounters(plugin)`, which has the same keys and values.
- `layout.SetFontSize(size, new TextRange(...))`: create a second font with `Assistant.Render.CreateFont(...)` and draw with it.
- `IActor.LastSpeak`: keep a `Stopwatch` of your own for the actor, or use `Assistant.Sound.LastSpeak`.
- `NormalChests`, `ResplendentChests` and `Doors`: an element is typed `IClickableActor` and has the click members only. Write `(MapObject)chest` to get `ScreenCoordinate`, `FloorCoordinate` and the other actor members.
- A class that implements `IPlugin` itself must derive from `BasePlugin`.
- The ten buff list plugins (`PlayerTopBuffListPlugin`, ...): the lists of the `BuffLists` plugin are edited in the settings menu. For a list the menu cannot make, copy the original plugin class into a plugin of your own and use `BuffPainter` and `BuffRuleCalculator`, which exist in `Plugins.Default`. `RunOnPlugin<PlayerTopBuffListPlugin>(...)` has no target.
- `using Newtonsoft.Json;`: not available. `System.Text.Json` is.
- A plugin that writes `.cs` plugin source for TurboHUD writes TurboHUD code, which has to be ported too. A plugin that builds on `ICustomizer`, `IAfterCollectHandler` and `IMouseClickHandler` together is a larger port than the templates cover.

## Compile errors and their fix

| Error | Cause and fix |
|---|---|
| `The type or namespace name 'SharpDX' does not exist` | Rule 1 and rules 3 to 5 |
| `The type or namespace name 'IController' could not be found` (or another `I*` type) | Rule 6 |
| `The name 'Hud' does not exist in the current context` | Rule 8 |
| `The type or namespace name 'BasePlugin' could not be found` | The file is not in the namespace `Plugins.Default`: add `using Plugins.Default;` (rule 2) |
| `'X' does not implement interface member 'IPlugin.Load()'` or `'IPlugin.Enabled'` | The class does not derive from `BasePlugin` |
| `'GameController' does not contain a definition for 'Me'` | Rule 9 |
| `Member 'Window.CreateWorldCoordinate(...)' cannot be accessed with an instance reference` (CS0176) | Rule 11 |
| `'Controller' does not contain a definition for 'Time'`, `'MyBattleTag'` or `'Debug'` | Rules 10, 12 and 15 |
| `'Controller' does not contain a definition for 'TextLog'` or `'Queue'` | The logging and queue templates |
| `The type or namespace name 'ICustomizer' could not be found` | The `Customize()` template |
| `The type or namespace name 'IAfterCollectHandler' could not be found` | The `AfterCollect()` template |
| `The type or namespace name 'IKeyEvent' could not be found`, `'InputController' does not contain a definition for 'CreateKeyEvent'`, `The name 'Key' does not exist` | The key events template |
| `'X' does not implement interface member 'IKeyEventHandler.OnKeyEvent(InputEvent)'` | Rule 17 |
| `'X' does not implement interface member 'IMouseClickHandler.MouseDown(Vk)'` | The mouse clicks template |
| `'RectangleF' does not contain a definition for 'Center'` | Other rewrites |
| `'GeometrySink' does not contain a definition for 'AddArc'`, `The type or namespace name 'ArcSegment' could not be found` | The arcs template |
| `'TextureController' does not contain a definition for 'BuffFrameTexture'` | Other rewrites |
| `'IBrush' does not contain a definition for 'StrokeStyle'` | Rule 16 |
| `'Item' does not contain a definition for 'Perfection'` or `'Perfections'` | The item perfection template |
| `'IPlugin' does not contain a definition for 'PerformanceCounters'` | Other rewrites |
| `Cannot implicitly convert type 'System.Collections.Generic.IEnumerable<...>' to '...[]'` | `Assistant.Game.Items` and the other collections are arrays. Declare the variable as `IEnumerable<Item>` |
| `Argument 1: cannot convert from 'System.Windows.Forms.Keys' to 'RiftAssistant.Model.Vk'` | Rule 14 |

## Example

TurboHUD:

```csharp
using System;
using Turbo.Plugins.Default;

namespace Turbo.Plugins.User
{
	public class ClockPlugin : BasePlugin, IInGameTopPainter, IKeyEventHandler
	{
		public IKeyEvent ToggleKey { get; set; }
		public bool Show { get; set; } = true;
		public TopLabelDecorator Decorator { get; set; }

		public ClockPlugin()
		{
			Enabled = true;
		}

		public override void Load(IController hud)
		{
			base.Load(hud);
			ToggleKey = Hud.Input.CreateKeyEvent(true, SharpDX.DirectInput.Key.F7, false, false, false);
			Decorator = new TopLabelDecorator(Hud) {
				TextFont = Hud.Render.CreateFont("tahoma", 8, 255, 255, 255, 255, false, false, true),
				TextFunc = () => Hud.Time.Now.ToString("HH:mm:ss"),
			};
		}

		public void OnKeyEvent(IKeyEvent keyEvent)
		{
			if (keyEvent.Is(ToggleKey, true)) Show = !Show;
		}

		public void PaintTopInGame(ClipState clipState)
		{
			if (!Show || clipState != ClipState.BeforeClip) return;

			Decorator.Paint(Hud.Window.Size.Width * 0.5f - 50, 5, 100, 20, HorizontalAlign.Center);
		}
	}
}
```

Ported:

```csharp
using System;
using Plugins.Default;

namespace Plugins.User
{

	public class ClockPlugin : BasePlugin, IInGameTopPainter, IKeyEventHandler
	{
		public Vk ToggleKey { get; set; } = Vk.F7;
		public volatile bool Show = true;
		public TopLabelDecorator Decorator { get; set; }

		public ClockPlugin()
		{
			Enabled = true;
		}

		public override void Load(Controller hud)
		{
			base.Load(hud);
			Decorator = new TopLabelDecorator(Assistant) {
				TextFont = Assistant.Render.CreateFont("tahoma", 8, 255, 255, 255, 255, false, false, true),
				TextFunc = () => DateTime.Now.ToString("HH:mm:ss"),
			};
		}

		public void OnKeyEvent(InputEvent keyEvent)
		{
			if (keyEvent.Is(ToggleKey, true)) Show = !Show;
		}

		public void PaintTopInGame(ClipState clipState)
		{
			if (!Show || clipState != ClipState.BeforeClip) return;

			Decorator.Paint(Assistant.Window.Size.Width * 0.5f - 50, 5, 100, 20, HorizontalAlign.Center);
		}
	}
}
```

The changes are the namespaces (rule 2), `IController` and `Hud` (rules 6 and 8), `Time.Now` (rule 12) and the key test (`Matches` becomes `Is`).
