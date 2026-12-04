using System;
using System.Buffers.Binary;

namespace RiftAssistant.GameFiles;

// Decodes the first mip level of a Diablo III texture. The DXT formats use the game's own planar layout, not the standard interleaved blocks.
internal static class TextureImages
{
	private const int BodyStart = 0x10;
	private const int FormatOffset = 0x10;
	private const int WidthOffset = 0x14;
	private const int HeightOffset = 0x18;
	private const int MipOffset = 0x28;

	public static bool TryDecode(byte[] raw, out int width, out int height, out byte[] bgra)
	{
		width = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + WidthOffset));
		height = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + HeightOffset));
		int format = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + FormatOffset));
		int offset = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + MipOffset));
		int size = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + MipOffset + 4));
		bgra = new byte[width * height * 4];
		if (width <= 0 || height <= 0 || offset < 0 || size <= 0 || offset + size > raw.Length) return false;

		var data = raw.AsSpan(offset, size);
		switch (format) {
			case 0:
				return Raw(data, width, height, bgra, 4, (source, target) => {
					target[0] = source[0];
					target[1] = source[1];
					target[2] = source[2];
					target[3] = source[3];
				});
			case 4:
				return Raw(data, width, height, bgra, 2, (source, target) => {
					int value = source[0] | (source[1] << 8);
					target[0] = (byte)((value & 31) << 3);
					target[1] = (byte)(((value >> 5) & 31) << 3);
					target[2] = (byte)(((value >> 10) & 31) << 3);
					target[3] = (byte)((value & 0x8000) != 0 ? 255 : 0);
				});
			case 9:
			case 10:
				return Dxt1(data, width, height, bgra);
			case 11:
				return Dxt3(data, width, height, bgra);
			case 12:
				return Dxt5(data, width, height, bgra);
			default:
				return false;
		}
	}

	private static bool Raw(ReadOnlySpan<byte> data, int width, int height, byte[] bgra, int stride, Action<ReadOnlySpan<byte>, Span<byte>> convert)
	{
		if (data.Length != width * height * stride) return false;

		for (int i = 0; i < width * height; i++) convert(data.Slice(i * stride, stride), bgra.AsSpan(i * 4, 4));
		return true;
	}

	private static bool Dxt1(ReadOnlySpan<byte> data, int width, int height, byte[] bgra)
	{
		if (data.Length != width * height / 2) return false;

		int colors = 0;
		int lookups = width * height / 4;
		Span<uint> palette = stackalloc uint[4];
		for (int y = 0; y < height; y += 4) {
			for (int x = 0; x < width; x += 4, colors += 4, lookups += 4) {
				int first = BinaryPrimitives.ReadUInt16LittleEndian(data[colors..]);
				int second = BinaryPrimitives.ReadUInt16LittleEndian(data[(colors + 2)..]);
				palette[0] = Color565(first);
				palette[1] = Color565(second);
				if (first > second) {
					palette[2] = Mix(palette[0], 2, palette[1], 1);
					palette[3] = Mix(palette[0], 1, palette[1], 2);
				} else {
					palette[2] = Mix(palette[0], 1, palette[1], 1);
					palette[3] = 0;
				}

				WriteBlock(bgra, width, x, y, palette, BinaryPrimitives.ReadUInt32LittleEndian(data[lookups..]), null);
			}
		}

		return true;
	}

	private static bool Dxt3(ReadOnlySpan<byte> data, int width, int height, byte[] bgra)
	{
		if (data.Length != width * height) return false;

		int alphas = 0;
		int colors = width * height / 2;
		int lookups = width * height * 3 / 4;
		Span<uint> palette = stackalloc uint[4];
		Span<byte> alpha = stackalloc byte[16];
		for (int y = 0; y < height; y += 4) {
			for (int x = 0; x < width; x += 4, alphas += 8, colors += 4, lookups += 4) {
				ulong bits = BinaryPrimitives.ReadUInt64LittleEndian(data[alphas..]);
				for (int i = 0; i < 16; i++, bits >>= 4) alpha[i] = (byte)((bits & 15) * 255 / 15);
				FourColors(data, colors, palette);
				WriteBlock(bgra, width, x, y, palette, BinaryPrimitives.ReadUInt32LittleEndian(data[lookups..]), alpha);
			}
		}

		return true;
	}

	private static bool Dxt5(ReadOnlySpan<byte> data, int width, int height, byte[] bgra)
	{
		if (data.Length != width * height) return false;

		int alphas = 0;
		int alphaMaps = width * height / 8;
		int colors = width * height / 2;
		int lookups = width * height * 3 / 4;
		Span<uint> palette = stackalloc uint[4];
		Span<byte> alpha = stackalloc byte[16];
		Span<uint> levels = stackalloc uint[8];
		for (int y = 0; y < height; y += 4) {
			for (int x = 0; x < width; x += 4, alphas += 2, alphaMaps += 6, colors += 4, lookups += 4) {
				uint a0 = data[alphas];
				uint a1 = data[alphas + 1];
				ulong map = 0;
				for (int i = 0; i < 6; i++) map |= (ulong)data[alphaMaps + i] << (i * 8);
				levels[0] = a0;
				levels[1] = a1;
				if (a0 > a1) {
					for (uint i = 1; i <= 6; i++) levels[(int)i + 1] = (a0 * (7 - i) + a1 * i + 3) / 7;
				} else {
					for (uint i = 1; i <= 4; i++) levels[(int)i + 1] = (a0 * (5 - i) + a1 * i + 2) / 5;
					levels[6] = 0;
					levels[7] = 255;
				}

				for (int i = 0; i < 16; i++, map >>= 3) alpha[i] = (byte)levels[(int)(map & 7)];
				FourColors(data, colors, palette);
				WriteBlock(bgra, width, x, y, palette, BinaryPrimitives.ReadUInt32LittleEndian(data[lookups..]), alpha);
			}
		}

		return true;
	}

	private static void FourColors(ReadOnlySpan<byte> data, int offset, Span<uint> palette)
	{
		palette[0] = Color565(BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]));
		palette[1] = Color565(BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 2)..]));
		palette[2] = Mix(palette[0], 2, palette[1], 1);
		palette[3] = Mix(palette[0], 1, palette[1], 2);
	}

	private static void WriteBlock(byte[] bgra, int width, int x, int y, ReadOnlySpan<uint> palette, uint lookup, ReadOnlySpan<byte> alpha)
	{
		for (int row = 0; row < 4; row++) {
			for (int column = 0; column < 4; column++, lookup >>= 2) {
				uint color = palette[(int)(lookup & 3)];
				int target = ((y + row) * width + x + column) * 4;
				bgra[target] = (byte)color;
				bgra[target + 1] = (byte)(color >> 8);
				bgra[target + 2] = (byte)(color >> 16);
				bgra[target + 3] = alpha.IsEmpty ? (byte)(color >> 24) : alpha[row * 4 + column];
			}
		}
	}

	private static uint Color565(int value)
	{
		uint blue = Expand5(value & 31);
		uint green = ExpandGreen((value >> 5) & 63);
		uint red = Expand5((value >> 11) & 31);
		return blue | (green << 8) | (red << 16) | 0xFF000000;
	}

	private static uint ExpandGreen(int value) => (uint)(value << 2 | value >> 3);

	private static byte Expand5(int value) => (byte)(value << 3 | value >> 2);

	private static uint Mix(uint first, int firstWeight, uint second, int secondWeight)
	{
		uint result = 0;
		for (int shift = 0; shift < 32; shift += 8) {
			uint a = (first >> shift) & 0xFF;
			uint b = (second >> shift) & 0xFF;
			uint total = (uint)(firstWeight + secondWeight);
			result |= ((a * (uint)firstWeight + b * (uint)secondWeight + total / 2) / total) << shift;
		}

		return result;
	}
}
