using System;
using System.Linq;
using System.Text;

namespace RiftAssistant.PluginHost;

internal static class PluginWatcher
{
	private static volatile string loadedSignature = "";
	private static bool wasForeground;

	public static void Remember(string[] pluginFiles)
	{
		loadedSignature = ComputeSignature(pluginFiles);
	}

	public static void Tick()
	{
		bool foreground = GameWindowManager.Window.IsForeground;
		bool returned = foreground && !wasForeground;
		wasForeground = foreground;
		if (!returned || !Core.Settings.AutoReloadPlugins || Core.PluginHandler == null) return;

		string current = ComputeSignature(PluginHandler.EnumeratePluginFiles());
		if (current == loadedSignature) return;

		Logger.Info("[plugins] plugin files changed, reloading");
		Core.PluginListMenu.ReloadPlugins();
	}

	private static string ComputeSignature(string[] pluginFiles)
	{
		var signature = new StringBuilder();
		foreach (string file in pluginFiles.Order(StringComparer.OrdinalIgnoreCase)) {
			var info = new System.IO.FileInfo(file);
			signature.Append(file).Append('|').Append(info.LastWriteTimeUtc.Ticks).Append('|').Append(info.Length).Append('\n');
		}

		return signature.ToString();
	}
}
