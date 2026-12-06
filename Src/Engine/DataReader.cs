#nullable enable annotations
#nullable disable warnings
using System;
using System.IO;
using System.Text;

namespace RiftAssistant.Engine;

internal class DataReader : IDisposable
{
	protected Stream? stream;

	private byte[]? scratchBuffer = new byte[16];

	private static readonly Encoding encoder = Encoding.UTF8;

	private static readonly Decoder decoder = encoder.GetDecoder();

	private static readonly int bufferSize = 2048;

	private static readonly int charBufferSize = encoder.GetMaxCharCount(bufferSize);

	private byte[]? byteBuffer = new byte[bufferSize];

	private char[]? charBuffer = new char[charBufferSize];

	public Stream? Stream => stream;

	public DataReader() { }

	public DataReader(Stream stream)
	{
		this.stream = stream;
	}

	public DataReader(byte[] bytes)
	{
		this.stream = new MemoryStream(bytes) {
			Position = 0L
		};
	}

	protected void Close()
	{
		stream.Close();
		stream = null;
		scratchBuffer = null;
		byteBuffer = null;
		charBuffer = null;
	}

	public string ReadString()
	{
		int byteLength = 0;
		int shift = 0;
		byte b;
		do
		{
			if (shift == 35)
			{
				throw new FormatException("bad formatted 7-bit integer!");
			}
			b = (byte)stream.ReadByte();
			byteLength |= (b & 0x7F) << shift;
			shift += 7;
		}
		while ((b & 0x80) != 0);
		if (byteLength == 0)
		{
			return "";
		}
		if (byteLength <= bufferSize)
		{
			stream.ReadExactly(byteBuffer, 0, byteLength);
			return encoder.GetString(byteBuffer, 0, byteLength);
		}
		StringBuilder stringBuilder = new StringBuilder(byteLength);
		int totalRead = 0;
		int remaining = byteLength;
		while (remaining > 0)
		{
			int chunkSize = ((remaining > bufferSize) ? bufferSize : remaining);
			stream.ReadExactly(byteBuffer, 0, chunkSize);
			int chars = decoder.GetChars(byteBuffer, 0, chunkSize, charBuffer, 0);
			stringBuilder.Append(charBuffer, 0, chars);
			totalRead += chunkSize;
			remaining -= chunkSize;
		}
		return stringBuilder.ToString();
	}

	public byte ReadByte()
	{
		return (byte)stream.ReadByte();
	}

	public int ReadInt32()
	{
		stream.ReadExactly(scratchBuffer, 0, 4);
		return scratchBuffer[0] | (scratchBuffer[1] << 8) | (scratchBuffer[2] << 16) | (scratchBuffer[3] << 24);
	}

	public uint ReadUInt32()
	{
		stream.ReadExactly(scratchBuffer, 0, 4);
		return (uint)(scratchBuffer[0] | (scratchBuffer[1] << 8) | (scratchBuffer[2] << 16) | (scratchBuffer[3] << 24));
	}

	public ulong ReadUInt64()
	{
		stream.ReadExactly(scratchBuffer, 0, 8);
		uint lowPart = (uint)(scratchBuffer[0] | (scratchBuffer[1] << 8) | (scratchBuffer[2] << 16) | (scratchBuffer[3] << 24));
		return ((ulong)(uint)(scratchBuffer[4] | (scratchBuffer[5] << 8) | (scratchBuffer[6] << 16) | (scratchBuffer[7] << 24)) << 32) | lowPart;
	}

	public int ReadPackedInt32()
	{
		int value = 0;
		byte b = (byte)stream.ReadByte();
		value |= b & 0x7F;
		if ((b & 0x80) == 0)
		{
			return value;
		}
		b = (byte)stream.ReadByte();
		value |= (b & 0x7F) << 7;
		if ((b & 0x80) == 0)
		{
			return value;
		}
		b = (byte)stream.ReadByte();
		value |= (b & 0x7F) << 14;
		if ((b & 0x80) == 0)
		{
			return value;
		}
		b = (byte)stream.ReadByte();
		value |= (b & 0x7F) << 21;
		if ((b & 0x80) == 0)
		{
			return value;
		}
		b = (byte)stream.ReadByte();
		value |= (b & 0x7F) << 28;
		if ((b & 0x80) == 0)
		{
			return value;
		}
		b = (byte)stream.ReadByte();
		value |= (b & 0x7F) << 3;
		if ((b & 0x80) != 0)
		{
			throw new FormatException("bad formatted (1..5)*7-bit int!");
		}
		return value;
	}

	public long ReadPackedInt64()
	{
		long value = 0L;
		int shift = 0;
		byte b;
		do
		{
			if (shift == 105)
			{
				throw new FormatException("bad formatted (1..14)*7-bit long!");
			}
			b = (byte)stream.ReadByte();
			value |= (long)(b & 0x7F) << shift;
			shift += 7;
		}
		while ((b & 0x80) != 0);
		return value;
	}

	public unsafe float ReadSingle()
	{
		stream.ReadExactly(scratchBuffer, 0, 4);
		uint bits = (uint)(scratchBuffer[0] | (scratchBuffer[1] << 8) | (scratchBuffer[2] << 16) | (scratchBuffer[3] << 24));
		return *(float*)(&bits);
	}

	public bool ReadBoolean()
	{
		return stream.ReadByte() == 1;
	}

	public void Dispose()
	{
		stream?.Dispose();
		stream = null;
		scratchBuffer = null;
		byteBuffer = null;
		charBuffer = null;
	}
}
