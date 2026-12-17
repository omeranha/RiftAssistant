using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Engine;

public static class Core
{
	private const int WaitingForGameInterval = 500;

	private const int HiddenOverlayFps = 60;

	public static Settings Settings => SettingsManager.Current;

	public static IReadOnlyList<Hotkey> HotkeyList { get; private set; } = null!;

	public static Controller Controller { get; private set; } = null!;

	public static SettingsMenu SettingsMenu { get; set; } = null!;

	internal static SettingsButton SettingsButton { get; private set; } = null!;

	internal static PluginListMenu PluginListMenu => SettingsMenu.PluginList;

	internal static PluginHandler PluginHandler { get; private set; } = null!;

	private static readonly CancellationTokenSource shutdown = new();

	public static void Init()
	{
		RawInput.Start();
		MouseBlocker.Start();
		KeyboardCapture.Start();
		SettingsManager.Load();
		HotkeyList = Hotkeys.Load();
		LoadGameData();
		ItemFilter.Load();

		Controller = new Controller();
		CoreCollector.Controller = Controller;
		new Overlay();

		CoreCollector.ItemCollector.OnLootGenerated += ProcessLoot;

		CoreCollector.OnNewArea += (_, _) => {
			Overlay.Instance.mapRenderer.ResetRenderer();
			Overlay.Instance.ModuleStatTracker!.Show = false;
		};

		CoreCollector.GameStateReset += (_, _) => {
			Overlay.Instance.mapRenderer.ResetRenderer();
		};

		Application.ThreadException += (_, e) => {
			if (e.Exception != null) {
				Logger.LogException(e.Exception.ToString());
			}
		};
		AppDomain.CurrentDomain.UnhandledException += (_, e) => {
			if (e.ExceptionObject is Exception ex) {
				Logger.LogException(ex.ToString());
			}
		};

		SettingsManager.Changed += ApplySettings;
		GameWindowManager.Window.WindowTitle = Settings.DiabloWindowTitle;
		CoreCollector.ClearAllCaches();
		Overlay.Instance.RecreateSharedFonts();
		Overlay.Instance.InitializeModulesFromConfig(Settings);

		SettingsMenu = new();
		SettingsButton = new SettingsButton();
		PluginHandler = new PluginHandler();
		PluginHandler.LoadPlugins();
		if (shutdown.IsCancellationRequested) return;

		PluginListMenu.Reload();

		// The handlers use the plugin host, menu and overlay, so they must not run before those exist.
		RawInput.MouseEvent += e => PluginHandler.DispatchKeyEvent(e);
		RawInput.KeyboardEvent += OnKeyboardEvent;
		CoreCollector.Update();
	}

	private static void LoadGameData()
	{
		GameDataCache.Prepare(Settings.GamePath);
		try {
			SnoData.Load();
		} catch (Exception ex) when (ex is not StartupException) {
			throw new StartupException($"The game data could not be loaded.\n\n{ex.GetType().Name}: {ex.Message}\n\nThe generated files in {GameDataCache.Folder} may be damaged. Delete that folder and start again to rebuild them from the game.", ex);
		}
	}

	private static void ApplySettings()
	{
		GameWindowManager.Window.WindowTitle = Settings.DiabloWindowTitle;
		Overlay.Instance.ApplySettings(Settings);
	}

	private static void ProcessLoot(object? sender, LootGenerated e)
	{
		if (e.item.SnoItem.Kind == ItemKind.goldcoin) {
			uint amount = e.item.Amount;
			string goldKey = e.item.FloorCoordinate.ToStringCompactPrecise() + "/" + amount.ToString("D", CultureInfo.InvariantCulture);
			if (!CoreCollector.RunTracker!.TrackedStrings.Contains(goldKey)) {
				foreach (StatTracker tracker in CoreCollector.Trackers) {
					tracker.DropGold += amount;
				}

				CoreCollector.RunTracker!.TrackedStrings.Add(goldKey);
			}
		}

		if ((e.item.SnoItem.Kind != ItemKind.loot && e.item.SnoItem.Kind != ItemKind.uberstuff && e.item.SnoItem.Kind != ItemKind.gem && e.item.SnoItem.Kind != ItemKind.craft) || CoreCollector.RunTracker!.TrackedLongs.Contains(e.item.Seed)) {
			return;
		}

		foreach (StatTracker tracker in CoreCollector.Trackers) {
			tracker.DropAll++;
		}

		if ((int)e.item.Quality >= 0 && (int)e.item.Quality <= 2) {
			foreach (StatTracker tracker in CoreCollector.Trackers) {
				tracker.DropWhite++;
			}
		}
		else if ((int)e.item.Quality >= 3 && (int)e.item.Quality <= 5) {
			foreach (StatTracker tracker in CoreCollector.Trackers) {
				tracker.DropMagic++;
			}
		}
		else if ((int)e.item.Quality >= 6 && (int)e.item.Quality <= 8) {
			foreach (StatTracker tracker in CoreCollector.Trackers) {
				tracker.DropRare++;
			}
		}

		if (e.item.Unidentified && e.item.Quality == ItemQuality.Legendary) {
			foreach (StatTracker tracker in CoreCollector.Trackers) {
				tracker.DropLegendary++;
			}

			int ancientRank = e.item.AncientRank;
			if (ancientRank > 0) {
				foreach (StatTracker tracker in CoreCollector.Trackers) {
					tracker.DropAncient++;
				}

				if (ancientRank > 1) {
					foreach (StatTracker tracker in CoreCollector.Trackers) {
						tracker.DropPrimalAncient++;
					}
				}
			}
		}

		if (e.item.SnoItem.Sno == 2603730171u) {
			foreach (StatTracker tracker in CoreCollector.Trackers) {
				tracker.DropBloodShard += (uint)Math.Max(0L, e.item.Quantity);
			}
		}

		CoreCollector.RunTracker.TrackedLongs.Add(e.item.Seed);
	}

	private static void OnKeyboardEvent(InputEvent e)
	{
		if (KeyboardCapture.SuppressesInput) {
			if (e.Down && HotkeyList.Any(hotkey => hotkey.Key == e.Key)) Logger.Info($"[hotkey] {e.Key} ignored while a key capture is active");
			return;
		}

		PluginHandler?.DispatchKeyEvent(new InputEvent(e.Key, e.Down, e.Shift, e.Ctrl, e.Alt));

		if (!e.Down) return;
		foreach (var hotkey in HotkeyList) {
			if (hotkey.Key != e.Key || e.Key == Vk.None) continue;

			bool requiresShift = hotkey.Modifiers.Contains("shift");
			bool requiresCtrl = hotkey.Modifiers.Contains("ctrl");
			bool requiresAlt = hotkey.Modifiers.Contains("alt");

			if (requiresShift != e.Shift || requiresCtrl != e.Ctrl || requiresAlt != e.Alt) {
				Logger.Info($"[hotkey] {hotkey.Name} ignored, modifiers differ (shift {e.Shift}, ctrl {e.Ctrl}, alt {e.Alt})");
				continue;
			}

			Logger.Info($"[hotkey] {hotkey.Name}");

			switch (hotkey.Name) {
				case "statTracker":
					Overlay.Instance.ModuleStatTracker!.Show = !Overlay.Instance.ModuleStatTracker!.Show;
					break;
				case "resetSession":
					if (CoreCollector.Session != null && Overlay.Instance.ModuleStatTracker!.Show) {
						CoreCollector.Session.Reset();
						CoreCollector.SessionAlwaysRunning.Reset();
					}

					break;
				case "hideOverlay":
					switch (Overlay.Instance.State) {
							case OverlayDisplayState.Normal:
								Overlay.Instance.State = OverlayDisplayState.Hidden;
								break;
							case OverlayDisplayState.Hidden:
								Overlay.Instance.State = OverlayDisplayState.Normal;
								break;
						}
						break;
				case "openSettings":
					SettingsMenu.ShowMenu = !SettingsMenu.ShowMenu;
					break;
				case "exit":
					Exit();
					break;
			}
		}
	}

	public static void MainLoop()
	{
		using var pacer = new FramePacer(shutdown.Token.WaitHandle);
		var performance = new PerformanceMonitor();
		while (!shutdown.IsCancellationRequested) {
			long frameStart = Stopwatch.GetTimestamp();
			KeyboardCapture.EndIfStale();
			SettingsManager.Tick();
			PluginSettingsStore.Tick();
			StatTrackerAutosave.Tick();
			if (!GameWindowManager.Update()) {
				HideOverlay();
				Delay(WaitingForGameInterval);
				pacer.Restart();
				continue;
			}

			long collectBytes = GC.GetAllocatedBytesForCurrentThread();
			CoreCollector.Update();
			ItemFilter.ReloadIfChanged();
			PluginWatcher.Tick();
			performance.AddCollect(Stopwatch.GetTimestamp() - frameStart, GC.GetAllocatedBytesForCurrentThread() - collectBytes);
			Overlay overlay = Overlay.Instance;
			bool visible = GameWindowManager.Window.IsForeground && overlay.State != OverlayDisplayState.Hidden;
			if (overlay.Frm.Visible != visible) {
				overlay.Frm.Visible = visible;
			}

			if (visible) Application.DoEvents();
			if (visible && overlay.Frm.EnsureTopMost()) Logger.Info("[overlay] the window lost its topmost style, restored");

			if (visible) {
				long renderStart = Stopwatch.GetTimestamp();
				long renderBytes = GC.GetAllocatedBytesForCurrentThread();
				overlay.Update();
				performance.AddRender(Stopwatch.GetTimestamp() - renderStart, GC.GetAllocatedBytesForCurrentThread() - renderBytes);
			}

			int fps = Math.Max(0, Settings.OverlayFps);
			long interval = Stopwatch.Frequency / (fps > 0 ? fps : HiddenOverlayFps);
			long work = Stopwatch.GetTimestamp() - frameStart;
			performance.EndFrame(work, interval, fps, Settings.LogPerformance);
			bool pacedByPresent = fps == 0 && visible && work >= Stopwatch.Frequency / 500;
			if (pacedByPresent ? shutdown.IsCancellationRequested : !pacer.WaitForNextFrame(interval)) break;
		}
	}
	private static void HideOverlay()
	{
		var form = Overlay.Instance?.Frm;
		if (form != null && form.Visible) form.Visible = false;
	}

	internal static bool Delay(int milliseconds)
	{
		return !shutdown.Token.WaitHandle.WaitOne(milliseconds);
	}

	internal static void Clear()
	{
		GameWindowManager.Window.Handle = IntPtr.Zero;
		foreach (StatTracker tracker in CoreCollector.Trackers) {
			tracker.Save(force: true);
		}

		StatTrackerStorage.Flush();
		CoreCollector.ResetGameState();
	}

	internal static void Exit()
	{
		shutdown.Cancel();
	}

	internal static void Shutdown()
	{
		RunShutdownStep(SettingsManager.Flush);
		RunShutdownStep(PluginSettingsStore.Flush);
		RunShutdownStep(ItemFilterStore.Flush);
		RunShutdownStep(Clear);
		RunShutdownStep(KeyboardCapture.Stop);
		RunShutdownStep(MouseBlocker.Stop);
		RunShutdownStep(RawInput.Stop);
		RunShutdownStep(TrayIconManager.Close);
	}

	private static void RunShutdownStep(Action step)
	{
		try {
			step();
		} catch (Exception ex) {
			Logger.LogException(ex.ToString());
		}
	}

	public static T Measure<T>(string name, Func<T> func)
	{
		long start = Stopwatch.GetTimestamp();
		T result = func();
		double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
		if (ms > 10) {
			Logger.Info($"{name}: {ms:F2} ms");
		}

		return result;
	}
}
