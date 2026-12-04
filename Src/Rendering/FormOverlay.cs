using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RiftAssistant.Rendering;

internal partial class FormOverlay : Form
{
	protected override CreateParams CreateParams
	{
		get {
			const int WS_EX_LAYERED = 0x00080000;
			const int WS_EX_TRANSPARENT = 0x00000020;
			const int WS_EX_TOOLWINDOW = 0x00000080;
		const int WS_EX_NOACTIVATE = 0x08000000;
		const int WS_EX_NOREDIRECTIONBITMAP = 0x00200000;

			var cp = base.CreateParams;
			cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
			if (composition) cp.ExStyle |= WS_EX_NOREDIRECTIONBITMAP;
			return cp;
		}
	}

	private const int GWL_EXSTYLE = -20;
	private const int WS_EX_TOPMOST = 0x00000008;
	private const uint SWP_NOSIZE = 0x0001;
	private const uint SWP_NOMOVE = 0x0002;
	private const uint SWP_NOACTIVATE = 0x0010;
	private static readonly IntPtr HWND_TOPMOST = new(-1);

	protected override bool ShowWithoutActivation => true;

	public bool EnsureTopMost()
	{
		if (!IsHandleCreated || (GetWindowLong(Handle, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0) return false;

		SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
		return true;
	}

	private readonly bool composition;

	public FormOverlay(bool composition = false)
	{
		this.composition = composition;
		FormBorderStyle = FormBorderStyle.None;
		TopMost = true;
		ShowInTaskbar = false;
		DoubleBuffered = false;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		SetLayeredWindowAttributes(Handle, 0, 255, 2);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (composition) return;

		int[] margins = [0, 0, Width, Height];
		DwmExtendFrameIntoClientArea(Handle, ref margins);
	}

	[DllImport("dwmapi.dll")]
	private static extern void DwmExtendFrameIntoClientArea(IntPtr handle, ref int[] margins);


	[LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
	private static partial int GetWindowLong(IntPtr hwnd, int index);

	[LibraryImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

	[LibraryImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool SetLayeredWindowAttributes(IntPtr hwnd, int key, byte alpha, int flags);
}