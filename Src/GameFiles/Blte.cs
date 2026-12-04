using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace RiftAssistant.GameFiles;

internal static class Blte
{
	private const uint Magic = 0x45544C42;
	private const int ChunkHeaderEntrySize = 24;

	public static byte[] Decode(ReadOnlySpan<byte> source)
	{
		if (source.Length < 9 || BinaryPrimitives.ReadUInt32LittleEndian(source) != Magic) throw new InvalidDataException("The data is not a BLTE container.");

		int headerSize = BinaryPrimitives.ReadInt32BigEndian(source[4..]);
		if (headerSize == 0) return DecodeBlock(source[8..], -1);

		int tableFlags = source[8];
		int blockCount = (source[9] << 16) | (source[10] << 8) | source[11];
		if (tableFlags != 0x0F || blockCount == 0 || headerSize != 12 + blockCount * ChunkHeaderEntrySize) throw new InvalidDataException("The BLTE chunk table is invalid.");

		var blocks = new (int Compressed, int Decompressed)[blockCount];
		long total = 0;
		for (int i = 0; i < blockCount; i++) {
			var entry = source[(12 + i * ChunkHeaderEntrySize)..];
			blocks[i] = (BinaryPrimitives.ReadInt32BigEndian(entry), BinaryPrimitives.ReadInt32BigEndian(entry[4..]));
			total += blocks[i].Decompressed;
		}

		var output = new byte[total];
		int outputOffset = 0;
		int inputOffset = headerSize;
		foreach (var (compressed, decompressed) in blocks) {
			var block = DecodeBlock(source.Slice(inputOffset, compressed), decompressed);
			block.CopyTo(output, outputOffset);
			outputOffset += decompressed;
			inputOffset += compressed;
		}

		return output;
	}

	private static byte[] DecodeBlock(ReadOnlySpan<byte> block, int expectedLength)
	{
		byte type = block[0];
		var payload = block[1..];
		switch (type) {
			case (byte)'N':
				return payload.ToArray();
			case (byte)'Z': {
				using var stream = new ZLibStream(new MemoryStream(payload.ToArray()), CompressionMode.Decompress);
				if (expectedLength < 0) {
					var buffer = new MemoryStream();
					stream.CopyTo(buffer);
					return buffer.ToArray();
				}

				var result = new byte[expectedLength];
				stream.ReadExactly(result);
				return result;
			}
			default:
				throw new InvalidDataException($"The BLTE block type '{(char)type}' is not supported.");
		}
	}
}
