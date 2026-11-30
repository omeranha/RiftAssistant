using System;
using System.Diagnostics;

namespace RiftAssistant.Collectors;

internal enum CollectStage
{
	Validation,
	Memory,
	Heroes,
	UiElements,
	Settings,
	Scenes,
	Players,
	Acds,
	Actors,
	Snapshots,
	SceneHints,
	Markers,
	FloatingNumbers,
	Quests,
	Items
}

internal readonly struct CollectMark(long ticks, long bytes)
{
	public long Ticks { get; } = ticks;

	public long Bytes { get; } = bytes;
}

internal static class CollectProfile
{
	private static readonly long[] Ticks = new long[Enum.GetValues<CollectStage>().Length];
	private static readonly long[] Bytes = new long[Ticks.Length];

	public static volatile bool Enabled;

	public static CollectMark Start()
	{
		return Enabled ? new CollectMark(Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread()) : default;
	}

	public static void Stop(CollectStage stage, CollectMark mark)
	{
		if (mark.Ticks == 0) return;

		Ticks[(int)stage] += Stopwatch.GetTimestamp() - mark.Ticks;
		Bytes[(int)stage] += GC.GetAllocatedBytesForCurrentThread() - mark.Bytes;
	}

	public static (CollectStage Stage, long Ticks, long Bytes)[] Take()
	{
		var result = new (CollectStage, long, long)[Ticks.Length];
		for (int i = 0; i < result.Length; i++) {
			result[i] = ((CollectStage)i, Ticks[i], Bytes[i]);
		}

		Array.Clear(Ticks);
		Array.Clear(Bytes);
		return result;
	}
}