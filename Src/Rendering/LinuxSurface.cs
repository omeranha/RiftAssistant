using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace RiftAssistant.Rendering;

// Wine's window swap chain may lose alpha on XWayland. Keep Direct2D on the GPU
// and transfer premultiplied BGRA to the X11 presenter in Linux/overlay.c.
internal sealed unsafe class LinuxSurface : IDisposable
{
	private const int HeaderSize = 64;
	private const int Capacity = 64 * 1024 * 1024;
	private const int Magic = 0x31544152; // RAT1
	private readonly MemoryMappedFile file;
	private readonly MemoryMappedViewAccessor view;
	private readonly ID3D11DeviceContext context;
	private ID3D11Texture2D? target, staging;
	private int width, height;

	internal LinuxSurface(string path, ID3D11DeviceContext context)
	{
		this.context = context;
		using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
		using var reader = new BinaryReader(stream);
		if (stream.Length != Capacity || reader.ReadInt32() != Magic) {
			throw new InvalidDataException("Invalid Linux overlay buffer. Start RiftAssistant with the matching Linux launcher.");
		}
		file = MemoryMappedFile.CreateFromFile(stream, null, Capacity, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
		view = file.CreateViewAccessor();
		Logger.Info("[overlay] using Linux X11 output");
	}

	internal IDXGISurface Resize(ID3D11Device device, int w, int h)
	{
		w = Math.Max(1, w);
		h = Math.Max(1, h);
		if (w > 16384 || h > 16384 || (long)w * h > (Capacity - HeaderSize) / 4) {
			throw new InvalidOperationException("Resolution exceeds the Linux overlay buffer.");
		}

		staging?.Dispose();
		target?.Dispose();
		var desc = new Texture2DDescription {
			Width = (uint)w, Height = (uint)h, MipLevels = 1, ArraySize = 1,
			Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0),
			Usage = ResourceUsage.Default, BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource
		};
		target = device.CreateTexture2D(desc);
		desc.BindFlags = BindFlags.None;
		desc.Usage = ResourceUsage.Staging;
		desc.CPUAccessFlags = CpuAccessFlags.Read;
		staging = device.CreateTexture2D(desc);
		width = w;
		height = h;
		return target.QueryInterface<IDXGISurface>();
	}

	internal void Hide() => view.Write(8, 0);

	internal void Present()
	{
		byte* buffer = null;
		view.SafeMemoryMappedViewHandle.AcquirePointer(ref buffer);
		try {
			// One producer, one consumer. Skip a frame while X is reading the previous one.
			int* header = (int*)buffer;
			if (Volatile.Read(ref header[1]) != 0) return;
			context.CopyResource(staging!, target!);
			context.Map(staging!, 0, Vortice.Direct3D11.MapMode.Read, Vortice.Direct3D11.MapFlags.None, out var map).CheckError();
			try {
				byte* to = buffer + HeaderSize;
				byte* from = (byte*)map.DataPointer;
				int pitch = width * 4;
				if (pitch == map.RowPitch) {
					Buffer.MemoryCopy(from, to, Capacity - HeaderSize, pitch * height);
				} else {
					for (int i = 0; i < height; i++) {
						Buffer.MemoryCopy(from + i * map.RowPitch, to + i * pitch, pitch, pitch);
					}
				}
			} finally {
				context.Unmap(staging!, 0);
			}

			header[3] = width;
			header[4] = height;
			Volatile.Write(ref header[2], 1);
			Volatile.Write(ref header[1], 1);
		} finally {
			view.SafeMemoryMappedViewHandle.ReleasePointer();
		}
	}

	public void Dispose()
	{
		Hide();
		view.Dispose();
		file.Dispose();
		staging?.Dispose();
		target?.Dispose();
		context.Dispose();
	}
}
