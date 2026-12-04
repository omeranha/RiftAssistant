using System;
using Vortice.Direct3D11;
using Vortice.DirectComposition;
using Vortice.DXGI;

namespace RiftAssistant.Rendering;

// The visual, target and device must stay referenced for as long as the overlay lives, or the content stops being displayed.
internal sealed class OverlayComposition : IDisposable
{
	public const uint BufferCount = 2;
	public const Format BufferFormat = Format.B8G8R8A8_UNorm;

	private readonly IDCompositionDevice compositionDevice;
	private readonly IDCompositionTarget target;
	private readonly IDCompositionVisual visual;

	public IDXGISwapChain1 SwapChain { get; }

	private OverlayComposition(IDCompositionDevice compositionDevice, IDCompositionTarget target, IDCompositionVisual visual, IDXGISwapChain1 swapChain)
	{
		this.compositionDevice = compositionDevice;
		this.target = target;
		this.visual = visual;
		SwapChain = swapChain;
	}

	public static OverlayComposition Create(ID3D11Device device, IntPtr windowHandle, int width, int height)
	{
		using var dxgiDevice = device.QueryInterface<IDXGIDevice>();
		using var adapter = dxgiDevice.GetAdapter();
		using var factory = adapter.GetParent<IDXGIFactory2>();
		var description = new SwapChainDescription1 {
			Width = (uint)Math.Max(1, width),
			Height = (uint)Math.Max(1, height),
			Format = BufferFormat,
			SampleDescription = new SampleDescription(1, 0),
			BufferUsage = Usage.RenderTargetOutput,
			BufferCount = BufferCount,
			Scaling = Scaling.Stretch,
			SwapEffect = SwapEffect.FlipSequential,
			AlphaMode = Vortice.DXGI.AlphaMode.Premultiplied
		};

		var swapChain = factory.CreateSwapChainForComposition(device, description);
		DComp.DCompositionCreateDevice(dxgiDevice, out IDCompositionDevice? createdDevice).CheckError();
		var compositionDevice = createdDevice!;
		compositionDevice.CreateTargetForHwnd(windowHandle, true, out IDCompositionTarget? target).CheckError();
		compositionDevice.CreateVisual(out IDCompositionVisual? visual).CheckError();
		visual!.SetContent(swapChain).CheckError();
		target!.SetRoot(visual!).CheckError();
		compositionDevice.Commit().CheckError();
		return new OverlayComposition(compositionDevice, target, visual, swapChain);
	}

	public void Dispose()
	{
		visual.Dispose();
		target.Dispose();
		compositionDevice.Dispose();
		SwapChain.Dispose();
	}
}
