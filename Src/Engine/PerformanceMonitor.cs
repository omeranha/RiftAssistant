using System;
using System.Diagnostics;
using System.Linq;
using RiftAssistant.Collectors;
using RiftAssistant.PluginHost;
using RiftAssistant.Rendering;

namespace RiftAssistant.Engine;

internal sealed class PerformanceMonitor
{
	private static readonly long ReportIntervalTicks = Stopwatch.Frequency * 10;
	private static readonly string[] PhaseNames = ["begin", "map", "ground", "modules", "top", "ui", "end", "present"];

	private long windowStart = Stopwatch.GetTimestamp();
	private long collectTicks;
	private long renderTicks;
	private long collectBytes;
	private long renderBytes;
	private int frames;
	private int renderedFrames;
	private int overBudgetFrames;
	private long allocatedBytes = GC.GetTotalAllocatedBytes();
	private int gen0 = GC.CollectionCount(0);
	private int gen1 = GC.CollectionCount(1);
	private int gen2 = GC.CollectionCount(2);

	public void AddCollect(long ticks, long bytes)
	{
		collectTicks += ticks;
		collectBytes += bytes;
	}

	public void AddRender(long ticks, long bytes)
	{
		renderTicks += ticks;
		renderBytes += bytes;
		renderedFrames++;
	}

	public void EndFrame(long workTicks, long budgetTicks, int targetFps, bool enabled)
	{
		PluginProfile.Enabled = enabled;
		CollectProfile.Enabled = enabled;
		frames++;
		if (workTicks > budgetTicks) overBudgetFrames++;

		long now = Stopwatch.GetTimestamp();
		long elapsed = now - windowStart;
		if (elapsed < ReportIntervalTicks) return;

		if (enabled && renderedFrames > 0) Report(elapsed, targetFps);
		Reset(now);
	}

	private void Report(long elapsedTicks, int targetFps)
	{
		double seconds = elapsedTicks / (double)Stopwatch.Frequency;
		double collectMs = TicksToMilliseconds(collectTicks) / frames;
		double renderMs = TicksToMilliseconds(renderTicks) / renderedFrames;
		double allocatedMb = (GC.GetTotalAllocatedBytes() - allocatedBytes) / 1048576.0 / seconds;
		using var process = Process.GetCurrentProcess();
		var heap = GC.GetGCMemoryInfo();
		string target = targetFps > 0 ? targetFps.ToString() : "monitor";
		long[] phases = RenderProfile.Take();
		string phaseText = string.Join(", ", phases.Select((ticks, index) => $"{PhaseNames[index]} {TicksToMilliseconds(ticks) / renderedFrames:F2}")) + $", map rebuilt {RenderProfile.TakeMapRegenerations()}x";
		Logger.Info(
			$"[perf] {frames / seconds:F1} fps (target {target}), collect {collectMs:F2} ms, render {renderMs:F2} ms ({phaseText}), over budget {overBudgetFrames * 100.0 / frames:F0}%, "
			+ $"allocated {allocatedMb:F1} MB/s (collect {collectBytes / 1024.0 / frames:F0} KB/frame, render {renderBytes / 1024.0 / renderedFrames:F0} KB/frame), "
			+ $"gc {GC.CollectionCount(0) - gen0}/{GC.CollectionCount(1) - gen1}/{GC.CollectionCount(2) - gen2}, working set {process.WorkingSet64 / 1048576.0:F0} MB, managed heap {heap.HeapSizeBytes / 1048576.0:F0} MB (large objects {heap.GenerationInfo[3].SizeAfterBytes / 1048576.0:F0} MB), text layouts {RenderFont.CachedLayoutCount}");

		var stages = CollectProfile.Take();
		string stageText = string.Join(", ", stages.OrderByDescending(s => s.Bytes).Take(6).Select(s => $"{s.Stage} {s.Bytes / 1024.0 / frames:F0} KB ({TicksToMilliseconds(s.Ticks) / frames:F2} ms)"));
		Logger.Info($"[perf] collect per frame, largest allocators: {stageText}");

		var plugins = PluginProfile.Take();
		string byTime = string.Join(", ", plugins.OrderByDescending(p => p.Ticks).Take(4).Select(p => $"{p.Name} {TicksToMilliseconds(p.Ticks) / seconds:F0}"));
		string byAllocation = string.Join(", ", plugins.OrderByDescending(p => p.Bytes).Take(4).Select(p => $"{p.Name} {p.Bytes / 1048576.0 / seconds:F1}"));
		if (plugins.Count > 0) Logger.Info($"[perf] plugins by time (ms/s): {byTime} | by allocation (MB/s): {byAllocation}");
	}

	private void Reset(long now)
	{
		windowStart = now;
		collectTicks = 0;
		renderTicks = 0;
		collectBytes = 0;
		renderBytes = 0;
		frames = 0;
		renderedFrames = 0;
		overBudgetFrames = 0;
		allocatedBytes = GC.GetTotalAllocatedBytes();
		gen0 = GC.CollectionCount(0);
		gen1 = GC.CollectionCount(1);
		gen2 = GC.CollectionCount(2);
	}

	private static double TicksToMilliseconds(long ticks)
	{
		return ticks * 1000.0 / Stopwatch.Frequency;
	}
}