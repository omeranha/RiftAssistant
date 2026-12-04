using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiftAssistant.GameFiles;

internal sealed class GameExecutable
{
	private const int MaxStringLength = 256;
	private readonly byte[] image;
	private readonly long imageBase;
	private readonly List<(uint VirtualAddress, uint RawOffset, uint RawSize)> sections = [];

	private GameExecutable(byte[] image)
	{
		this.image = image;
		int header = BitConverter.ToInt32(image, 0x3C);
		int sectionCount = BitConverter.ToUInt16(image, header + 6);
		int optionalSize = BitConverter.ToUInt16(image, header + 20);
		imageBase = BitConverter.ToInt64(image, header + 24 + 24);
		int firstSection = header + 24 + optionalSize;
		for (int i = 0; i < sectionCount; i++) {
			int section = firstSection + i * 40;
			sections.Add((BitConverter.ToUInt32(image, section + 12), BitConverter.ToUInt32(image, section + 20), BitConverter.ToUInt32(image, section + 16)));
		}
	}

	public static GameExecutable Open(string installFolder)
	{
		string path = Path.Combine(installFolder, "x64", "Diablo III64.exe");
		if (!File.Exists(path)) throw new FileNotFoundException("The 64-bit game executable was not found.", path);

		return new GameExecutable(SharedFile.ReadAllBytes(path));
	}

	public IEnumerable<(int Offset, string Text)> PointedStrings(Func<string, bool> accept)
	{
		foreach (var section in sections) {
			long end = section.RawOffset + section.RawSize;
			for (long offset = section.RawOffset; offset + 8 <= end; offset += 8) {
				long address = BitConverter.ToInt64(image, (int)offset);
				string? text = StringAt(address);
				if (text != null && accept(text)) yield return ((int)offset, text);
			}
		}
	}

	public uint UInt(int offset) => BitConverter.ToUInt32(image, offset);

	public string? StringAt(long address)
	{
		int offset = FileOffset(address);
		if (offset < 0) return null;

		int end = Array.IndexOf(image, (byte)0, offset, Math.Min(MaxStringLength, image.Length - offset));
		return end < 0 ? null : Encoding.ASCII.GetString(image, offset, end - offset);
	}

	private int FileOffset(long address)
	{
		long rva = address - imageBase;
		if (rva < 0) return -1;
		foreach (var section in sections) {
			if (rva >= section.VirtualAddress && rva < section.VirtualAddress + section.RawSize) return (int)(section.RawOffset + rva - section.VirtualAddress);
		}

		return -1;
	}
}
