using System;
using System.Diagnostics;

namespace RiftAssistant.Tracking;

internal static class StatTrackerAutosave
{
	private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
	private static long lastSave = Stopwatch.GetTimestamp();

	public static void Tick()
	{
		if (Stopwatch.GetElapsedTime(lastSave) < Interval) return;

		lastSave = Stopwatch.GetTimestamp();
		foreach (var tracker in CoreCollector.Trackers) {
			tracker.Save();
		}
	}
}