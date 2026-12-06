#nullable enable annotations
#nullable disable warnings
using System.Diagnostics;

namespace RiftAssistant.Tracking;

internal class DebouncedValue<T>(T initialValue, int delayMs = 1000)
{
	private T currentValue = initialValue;

	private T pendingValue;

	private Stopwatch pendingTimer;

	public int DelayMs { get; set; } = delayMs;

	public T Value
	{
		get {
			return GetValue();
		}
		set {
			SetValue(value);
		}
	}

	private T GetValue()
	{
		Stopwatch stopwatch = pendingTimer;
		if (stopwatch != null && IsRunning(stopwatch) && GetElapsedMilliseconds(pendingTimer) >= DelayMs) {
			currentValue = pendingValue;
			StopTimer(pendingTimer);
		}
		return currentValue;
	}

	private void SetValue(T newValue)
	{
		if (!pendingValue.Equals(newValue)) {
			if (pendingTimer == null) {
				pendingTimer = StartNewTimer();
			} else {
				RestartTimer(pendingTimer);
			}
			pendingValue = newValue;
		}
	}

	public void ForceSet(T newValue)
	{
		currentValue = newValue;
		pendingValue = newValue;
		Stopwatch stopwatch = pendingTimer;
		if (stopwatch != null) {
			StopTimer(stopwatch);
		}
	}

	static bool IsRunning(Stopwatch stopwatch)
	{
		return stopwatch.IsRunning;
	}

	static long GetElapsedMilliseconds(Stopwatch stopwatch)
	{
		return stopwatch.ElapsedMilliseconds;
	}

	static void StopTimer(Stopwatch stopwatch)
	{
		stopwatch.Stop();
	}

	static Stopwatch StartNewTimer()
	{
		return Stopwatch.StartNew();
	}

	static void RestartTimer(Stopwatch stopwatch)
	{
		stopwatch.Restart();
	}
}
