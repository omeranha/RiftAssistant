using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Plugins;

namespace RiftAssistant.PluginHost;

internal static class PluginProfile
{
	private sealed class Entry
	{
		public long Ticks;
		public long Bytes;
	}

	private static readonly ConcurrentDictionary<IPlugin, Entry> Entries = new();

	public static volatile bool Enabled;

	public static void Add(IPlugin plugin, long ticks, long bytes)
	{
		var entry = Entries.GetOrAdd(plugin, static _ => new Entry());
		Interlocked.Add(ref entry.Ticks, ticks);
		Interlocked.Add(ref entry.Bytes, bytes);
	}

	public static List<(string Name, long Ticks, long Bytes)> Take()
	{
		var result = Entries.Select(pair => (pair.Key.GetType().Name, Interlocked.Exchange(ref pair.Value.Ticks, 0), Interlocked.Exchange(ref pair.Value.Bytes, 0))).ToList();
		Entries.Clear();
		return result;
	}
}