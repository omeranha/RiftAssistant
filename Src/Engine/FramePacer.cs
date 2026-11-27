using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace RiftAssistant.Engine;

internal sealed partial class FramePacer : IDisposable
{
	private const uint CreateWaitableTimerHighResolution = 0x00000002;
	private const uint TimerAllAccess = 0x1F0003;

	private readonly ManualResetEvent? timer;
	private readonly WaitHandle[] handles;
	private readonly WaitHandle cancelHandle;
	private long nextFrame = Stopwatch.GetTimestamp();

	public FramePacer(WaitHandle cancelHandle)
	{
		this.cancelHandle = cancelHandle;
		IntPtr raw = CreateWaitableTimerExW(IntPtr.Zero, IntPtr.Zero, CreateWaitableTimerHighResolution, TimerAllAccess);
		if (raw != IntPtr.Zero) timer = new ManualResetEvent(false) { SafeWaitHandle = new SafeWaitHandle(raw, true) };

		handles = timer == null ? [cancelHandle] : [timer, cancelHandle];
	}

	public void Restart()
	{
		nextFrame = Stopwatch.GetTimestamp();
	}

	// Waits for the end of the current frame slot. A frame that overran its slot does not make the next ones run back to back.
	public bool WaitForNextFrame(long intervalTicks)
	{
		long now = Stopwatch.GetTimestamp();
		nextFrame += intervalTicks;
		if (nextFrame < now - intervalTicks) nextFrame = now;

		return WaitUntil(nextFrame);
	}

	public bool WaitUntil(long deadline)
	{
		long remaining = deadline - Stopwatch.GetTimestamp();
		if (remaining <= 0) return !cancelHandle.WaitOne(0);

		if (timer == null) return !cancelHandle.WaitOne((int)Math.Ceiling(remaining * 1000.0 / Stopwatch.Frequency));

		long dueTime = -(remaining * 10_000_000 / Stopwatch.Frequency);
		if (!SetWaitableTimer(timer.SafeWaitHandle.DangerousGetHandle(), in dueTime, 0, IntPtr.Zero, IntPtr.Zero, false)) {
			return !cancelHandle.WaitOne((int)Math.Ceiling(remaining * 1000.0 / Stopwatch.Frequency));
		}

		return WaitHandle.WaitAny(handles) == 0;
	}

	public void Dispose()
	{
		timer?.Dispose();
	}

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial IntPtr CreateWaitableTimerExW(IntPtr attributes, IntPtr name, uint flags, uint desiredAccess);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool SetWaitableTimer(IntPtr timer, in long dueTime, int period, IntPtr completionRoutine, IntPtr argument, [MarshalAs(UnmanagedType.Bool)] bool resume);
}
