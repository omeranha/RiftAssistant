using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace RiftAssistant.GameFiles;

internal static class PngWriter
{
	private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
	private static readonly uint[] CrcTable = BuildCrcTable();

	public static byte[] Encode(int width, int height, byte[] bgra)
	{
		var raw = new byte[height * (width * 4 + 1)];
		int target = 0;
		for (int y = 0; y < height; y++) {
			raw[target++] = 0;
			int source = y * width * 4;
			for (int x = 0; x < width; x++, source += 4) {
				raw[target++] = bgra[source + 2];
				raw[target++] = bgra[source + 1];
				raw[target++] = bgra[source];
				raw[target++] = bgra[source + 3];
			}
		}

		using var compressed = new MemoryStream();
		using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, true)) zlib.Write(raw);

		using var output = new MemoryStream();
		output.Write(Signature);
		var header = new byte[13];
		BinaryPrimitives.WriteInt32BigEndian(header, width);
		BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
		header[8] = 8;
		header[9] = 6;
		WriteChunk(output, "IHDR", header);
		WriteChunk(output, "IDAT", compressed.ToArray());
		WriteChunk(output, "IEND", []);
		return output.ToArray();
	}

	private static void WriteChunk(Stream output, string type, byte[] data)
	{
		var length = new byte[4];
		BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
		output.Write(length);
		var body = new byte[4 + data.Length];
		for (int i = 0; i < 4; i++) body[i] = (byte)type[i];
		data.CopyTo(body, 4);
		output.Write(body);
		var crc = new byte[4];
		BinaryPrimitives.WriteUInt32BigEndian(crc, Crc(body));
		output.Write(crc);
	}

	private static uint Crc(byte[] data)
	{
		uint crc = 0xFFFFFFFF;
		foreach (byte value in data) crc = CrcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);
		return ~crc;
	}

	private static uint[] BuildCrcTable()
	{
		var table = new uint[256];
		for (uint n = 0; n < 256; n++) {
			uint c = n;
			for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
			table[n] = c;
		}

		return table;
	}
}
