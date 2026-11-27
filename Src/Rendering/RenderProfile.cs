using System.Diagnostics;

namespace RiftAssistant.Rendering;

internal enum RenderPhase
{
	Begin,
	Map,
	Ground,
	Modules,
	Top,
	Interface,
	EndDraw,
	Present
}

internal static class RenderProfile
{
	private static readonly long[] Ticks = new long[8];

	private static int mapRegenerations;

	public static void CountMapRegeneration()
	{
		mapRegenerations++;
	}

	public static int TakeMapRegenerations()
	{
		int count = mapRegenerations;
		mapRegenerations = 0;
		return count;
	}

	public static void Lap(RenderPhase phase, ref long mark)
	{
		long now = Stopwatch.GetTimestamp();
		Ticks[(int)phase] += now - mark;
		mark = now;
	}

	public static long[] Take()
	{
		long[] copy = (long[])Ticks.Clone();
		System.Array.Clear(Ticks);
		return copy;
	}
}