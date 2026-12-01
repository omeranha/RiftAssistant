#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RiftAssistant.PluginHost;

internal class PluginHandler
{
	private AssemblyLoadContext? loadContext;
	private WeakReference loadContextReference;
	private const int MaxListedErrors = 6;
	private const string PluginGlobalUsings = "global using RiftAssistant; global using RiftAssistant.Collectors; global using RiftAssistant.Controllers; global using RiftAssistant.Engine; global using RiftAssistant.Input; global using RiftAssistant.Memory; global using RiftAssistant.Model; global using RiftAssistant.Modules; global using RiftAssistant.PluginHost; global using RiftAssistant.Rendering; global using RiftAssistant.Sno; global using RiftAssistant.Tracking; global using Plugins;";

	private readonly Lock pluginLock = new();
	private volatile IMouseClickBlocker[] mouseBlockers = [];
	private readonly MetadataReference[] references;

	public readonly List<IPlugin> Plugins = [];
	public bool Reloading { get; private set; } = false;
	public bool Reloaded { get; private set; } = false;
	public bool Errored { get; private set; } = false;

	internal PluginHandler()
	{
		references = BuildReferences();

		var overlay = Overlay.Instance;
		overlay.PaintWorld_Ground += (_, _) => Dispatch<IInGameWorldPainter>(h => h.PaintWorld(WorldLayer.Ground));
		overlay.PaintWorld_Map += (_, _) => Dispatch<IInGameWorldPainter>(h => h.PaintWorld(WorldLayer.Map));
		overlay.PaintTop_BeforeClip += (_, _) => Dispatch<IInGameTopPainter>(h => h.PaintTopInGame(ClipState.BeforeClip));
		overlay.PaintTop_Inventory += (_, _) => Dispatch<IInGameTopPainter>(h => h.PaintTopInGame(ClipState.Inventory));
		overlay.PaintTop_AfterClip += (_, _) => Dispatch<IInGameTopPainter>(h => h.PaintTopInGame(ClipState.AfterClip));
		overlay.BeforeRender += (_, _) => Dispatch<IBeforeRenderHandler>(h => h.BeforeRender());

		CoreCollector.OnNewArea += (_, _) => Dispatch<INewAreaHandler>(h => h.OnNewArea(true, CoreCollector.LocalPlayer.SnoArea));
		CoreCollector.OnFalseNewArea += (_, area) => Dispatch<INewAreaHandler>(h => h.OnNewArea(false, area));

		var items = CoreCollector.ItemCollector;
		items.OnItemIdentified += (_, item) => Dispatch<IItemIdentifiedHandler>(h => h.OnItemIdentified(item));
		items.OnItemLocationChanged += (_, e) => Dispatch<IItemLocationChangedHandler>(h => h.OnItemLocationChanged(e.Item, e.From, e.To));
		items.OnLootGenerated += (_, e) => Dispatch<ILootGeneratedHandler>(h => h.OnLootGenerated(e.item, e.gambled));
		items.OnItemPicked += (_, e) => Dispatch<IItemPickedHandler>(h => h.OnItemPicked(e.Item));

		var actors = CoreCollector.ActorCollector;
		actors.onMonsterKilled += (_, monster) => Dispatch<IMonsterKilledHandler>(h => h.OnMonsterKilled(monster));
		actors.OnPortalFound += (_, portal) => Dispatch<IPortalFoundHandler>(h => h.OnPortalFound(portal));
		CoreCollector.OnCooldown += (_, skill) => Dispatch<ISkillCooldownHandler>(h => h.OnCooldown(skill, false));
		CoreCollector.OnTrueCooldown += (_, skill) => Dispatch<ISkillCooldownHandler>(h => h.OnCooldown(skill, true));
		CoreCollector.ItemCollector.KeepDecisionFilter = ApplyKeepDecisionHandlers;
		CoreCollector.UiElements.ChatChanged += (_, e) => Dispatch<IChatLineChangedHandler>(h => h.OnChatLineChanged(e.Current, e.Previous));
	}

	// Loaded assemblies alone miss framework assemblies the host has not touched yet, for example System.Windows.Extensions (System.Media.SoundPlayer).
	internal static MetadataReference[] BuildReferences()
	{
		var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
			if (!assembly.IsDynamic && !string.IsNullOrWhiteSpace(assembly.Location) && File.Exists(assembly.Location)) paths.TryAdd(assembly.GetName().Name, assembly.Location);
		}

		foreach (string path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator)) {
			if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && File.Exists(path)) paths.TryAdd(Path.GetFileNameWithoutExtension(path), path);
		}

		return [.. paths.Values.Select(path => MetadataReference.CreateFromFile(path))];
	}

	internal static string[] EnumeratePluginFiles()
	{
		var pluginDir = Path.Combine(Program.AppDir, "plugins");
		return [.. Directory.GetFiles(pluginDir, "*.cs", SearchOption.AllDirectories).Where(file => !IsBuildOutput(Path.GetRelativePath(pluginDir, file)))];
	}

	// Copying the repository plugins folder also copies the editor project's bin and obj folders, whose generated files break the compile.
	private static bool IsBuildOutput(string relativePath)
	{
		string firstFolder = relativePath.Split(Path.DirectorySeparatorChar)[0];
		return firstFolder.Equals("bin", StringComparison.OrdinalIgnoreCase) || firstFolder.Equals("obj", StringComparison.OrdinalIgnoreCase);
	}

	internal void LoadPlugins(bool reloading = false)
	{
		var pluginDir = Path.Combine(Program.AppDir, "plugins");
		if (!Directory.Exists(pluginDir)) {
			Logger.Info($"plugins folder not found at {pluginDir}, no plugins were loaded");
			return;
		}

		Errored = false;
		Reloaded = false;
		Reloading = reloading;
		var pluginFiles = EnumeratePluginFiles();
		PluginWatcher.Remember(pluginFiles);
		var assemblyBytes = CompilePlugins(pluginFiles, !reloading);
		if (assemblyBytes == null) {
			Reloading = false;
			Errored = true;
			return;
		}

		bool success;
		lock (pluginLock) {
			if (reloading) Core.SettingsMenu.ClearPluginSections();
			UnloadPlugins();
			if (reloading) ItemFilter.Load();
			success = InstantiatePlugins(assemblyBytes, !reloading);
		}

		Reloading = false;
		if (!success) {
			Errored = true;
			return;
		}

		if (reloading) {
			Task.Run(async () => {
				Reloaded = true;
				await Task.Delay(2000);
				Reloaded = false;
			});
		}
	}

	private void Dispatch<T>(Action<T> action)
	{
		List<T> handlers;
		lock (pluginLock) {
			handlers = [.. GetPlugins<T>()];
		}

		foreach (var handler in handlers) {
			long start = Stopwatch.GetTimestamp();
			long allocated = PluginProfile.Enabled ? GC.GetAllocatedBytesForCurrentThread() : 0;
			try {
				action(handler);
			} catch (Exception ex) {
				Logger.LogException($"[Plugin: {handler.GetType().Name}] {typeof(T).Name} failed: {ex}");
			}

			if (handler is IPlugin plugin) {
				Core.Controller?.Stat.Measure(plugin, typeof(T).Name, start);
				if (PluginProfile.Enabled) PluginProfile.Add(plugin, Stopwatch.GetTimestamp() - start, GC.GetAllocatedBytesForCurrentThread() - allocated);
			}
		}
	}

	// Runs on the low-level mouse hook thread, so it must not take pluginLock: a plugin reload holds it while compiling.
	private ItemKeepDecision ApplyKeepDecisionHandlers(Item item, ItemKeepDecision decision)
	{
		List<IItemKeepDecisionHandler> handlers;
		lock (pluginLock) {
			handlers = [.. GetPlugins<IItemKeepDecisionHandler>()];
		}

		foreach (var handler in handlers) {
			decision = handler.CalculateItemKeepDecision(item, decision);
		}

		return decision;
	}

	internal bool ShouldBlockMouse(MouseButtons button, int x, int y)
	{
		foreach (var blocker in mouseBlockers) {
			if (blocker.Enabled && blocker.MouseClickShouldBeBlocked(button, x, y)) return true;
		}

		return false;
	}

	internal IEnumerable<T> GetPlugins<T>()
	{
		return Plugins.Where(p => p.Enabled).OfType<T>();
	}

	public void DispatchKeyEvent(InputEvent e)
	{
		if (!GameWindowManager.Window.IsForeground) return;

		bool isMouseButton = e.Key is Vk.LBUTTON or Vk.RBUTTON or Vk.MBUTTON;
		List<InputEventHandler> inputHandlers;
		List<IKeyEventHandler> keyHandlers;
		lock (pluginLock) {
			var enabled = Plugins.Where(p => p.Enabled).ToList();
			inputHandlers = [.. enabled.OfType<InputEventHandler>()];
			keyHandlers = isMouseButton ? [] : [.. enabled.OfType<IKeyEventHandler>()];
		}

		foreach (var handler in inputHandlers) {
			RunInputHandler(handler, nameof(InputEventHandler.OnInputEvent), () => handler.OnInputEvent(e));
		}

		foreach (var handler in keyHandlers) {
			RunInputHandler(handler, nameof(IKeyEventHandler.OnKeyEvent), () => handler.OnKeyEvent(e));
		}
	}

	private static void RunInputHandler(IPlugin plugin, string method, Action call)
	{
		try {
			call();
		} catch (Exception ex) {
			Logger.LogException($"[Plugin: {plugin.GetType().Name}] {method} failed: {ex}");
		}
	}

	private static void ReportFatalError(string text, string title, bool fatal)
	{
		if (!fatal) return;

		MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
		Core.Exit();
	}

	private byte[]? CompilePlugins(string[] pluginFiles, bool fatal)
	{
		var pluginsDir = Path.Combine(Program.AppDir, "plugins");
		var combinedSource = new StringBuilder();
		try {
			var sources = pluginFiles.Select(file => new {
				Path = file,
				Source = File.ReadAllText(file)
			}).ToList();

			foreach (var source in sources) {
				combinedSource.Append(source.Source);
			}

			combinedSource.Append(typeof(IPlugin).Assembly.ManifestModule.ModuleVersionId);
			combinedSource.Append(typeof(Controller).Assembly.ManifestModule.ModuleVersionId);

			if (sources.Count == 0) {
				Logger.Info($"no .cs files found in {pluginsDir}, no plugins were loaded");
				return null;
			}

			var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(combinedSource.ToString()));
			var hash = Convert.ToHexString(bytes).ToLowerInvariant();
			Directory.CreateDirectory(Program.CacheFolder);
			string outputPath = Path.Combine(Program.CacheFolder, $"compiled_plugins_{hash}.dll");
			var stopwatch = Stopwatch.StartNew();
			byte[]? assemblyBytes = null;
			if (File.Exists(outputPath)) {
				try {
					assemblyBytes = File.ReadAllBytes(outputPath);
					Logger.Info($"plugins loaded from cache in {stopwatch.ElapsedMilliseconds} ms");
				} catch {
				}
			}

			if (assemblyBytes == null) {
				var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
				var syntaxTrees = sources.Select(source => CSharpSyntaxTree.ParseText(source.Source, parseOptions, source.Path)).ToList();
				syntaxTrees.Add(CSharpSyntaxTree.ParseText(PluginGlobalUsings, parseOptions, "PluginGlobalUsings.cs"));

				var compilation = CSharpCompilation.Create(
					Path.GetFileNameWithoutExtension(outputPath),
					syntaxTrees,
					references,
					new CSharpCompilationOptions(
						OutputKind.DynamicallyLinkedLibrary)
						.WithOptimizationLevel(OptimizationLevel.Release)
						.WithAllowUnsafe(true)
				);

				using var peStream = new MemoryStream();
				var result = compilation.Emit(peStream);
				if (!result.Success) {
					Logger.Info($"plugins compilation failed after {stopwatch.ElapsedMilliseconds} ms");
					var errors = new List<string>();
					foreach (var diagnostic in result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)) {
						var location = diagnostic.Location.GetLineSpan();
						string file = Path.GetFileName(location.Path);
						int line = location.StartLinePosition.Line + 1;
						int column = location.StartLinePosition.Character + 1;
						Logger.LogException($"[Plugin: {file}] {diagnostic.Id}: {diagnostic.GetMessage()} (line {line}, col {column})");
						errors.Add($"{file} line {line}: {diagnostic.Id} {diagnostic.GetMessage()}");
					}

					string listed = string.Join("\n", errors.Take(MaxListedErrors));
					string more = errors.Count > MaxListedErrors ? $"\n... and {errors.Count - MaxListedErrors} more" : "";
					ReportFatalError($"{errors.Count} error(s) while compiling the plugins in:\n{pluginsDir}\n\n{listed}{more}\n\nAll errors are in:\n{Path.Combine(Program.LogFolder, "exceptions.txt")}\n\nRiftAssistant will close. Fix or remove the plugin files listed above, then start it again.", "Plugin compilation failed", fatal);
					return null;
				}

				assemblyBytes = peStream.ToArray();
				File.WriteAllBytes(outputPath, assemblyBytes);
				Logger.Info($"plugins compiled in {stopwatch.ElapsedMilliseconds} ms");
			}

			foreach (var file in Directory.GetFiles(Program.CacheFolder, "compiled_plugins_*")) {
				if (file == outputPath) continue;

				try {
					File.Delete(file);
				} catch {
				}
			}

			return assemblyBytes;
		} catch (Exception ex) {
			Logger.LogException(ex.ToString());
			ReportFatalError($"An error occurred while loading the plugins.\n\n{ex.GetType().Name}: {ex.Message}\n\nThe full details are in:\n{Path.Combine(Program.LogFolder, "exceptions.txt")}", "Plugin error", fatal);
			return null;
		}
	}

	private bool InstantiatePlugins(byte[] assemblyBytes, bool fatal)
	{
		try {
			loadContext = new AssemblyLoadContext("PluginContext", isCollectible: true);
			loadContextReference = new WeakReference(loadContext);
			using var stream = new MemoryStream(assemblyBytes);
			var assembly = loadContext.LoadFromStream(stream);
			foreach (var type in assembly.GetTypes()) {
				if (!type.IsClass) continue;

				var plugin = CreateAndLoadPlugin(type);
				if (plugin != null) {
					Plugins.Add(plugin);
				}
			}

			mouseBlockers = [.. Plugins.OfType<IMouseClickBlocker>()];
			Logger.Info($"{Plugins.Count} plugins loaded");
			return true;
		} catch (Exception ex) {
			Logger.LogException(ex.ToString());
			ReportFatalError($"An error occurred while loading the plugins.\n\n{ex.GetType().Name}: {ex.Message}\n\nThe full details are in:\n{Path.Combine(Program.LogFolder, "exceptions.txt")}", "Plugin error", fatal);
			return false;
		}
	}
	private IPlugin? CreateAndLoadPlugin(Type type)
	{
		if (!typeof(IPlugin).IsAssignableFrom(type) || type.IsAbstract) return null;

		IPlugin? plugin;
		var name = type.FullName;
		try {
			plugin = Activator.CreateInstance(type) as IPlugin;
			if (plugin == null) return null;
		} catch (Exception ex) {
			Logger.Info($"[ERROR] instantiating plugin {name} {ex.Message}");
			Logger.LogException(ex.ToString());
			return null;
		}

		try {
			plugin.Load();
		} catch (Exception ex) {
			Logger.Info($"[ERROR] loading plugin {name} {ex.Message}");
			Logger.LogException($"[Plugin: {name}] {ex}");
			return null;
		}

		try {
			PluginSettingsBinder.Attach(plugin);
		} catch (Exception ex) {
			Logger.LogException($"[Plugin: {name}] settings could not be attached: {ex}");
		}

		return plugin;
	}

	private void UnloadPlugins()
	{
		mouseBlockers = [];
		Plugins.Clear();

		if (loadContext == null) return;

		loadContext.Unload();
		loadContext = null;
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		Logger.Info($"PluginContext unloaded: {!loadContextReference?.IsAlive}");
	}

	public T GetPlugin<T>() where T : IPlugin
	{
		lock (pluginLock) {
			foreach (IPlugin item in Plugins) {
				if (item is T t) {
					return t;
				}
			}
		}
		return default;
	}
}
