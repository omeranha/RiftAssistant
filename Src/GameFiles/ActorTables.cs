using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiftAssistant.GameFiles;

internal static class ActorTables
{
	private const int BodyStart = 0x10;
	private const int InventoryImagesOffset = 0x310;
	private const int InventoryImagesLength = 56;

	public static byte[] BuildInventoryIndex(DiabloAssets assets)
	{
		var entries = new List<(string Name, int Sno, byte[] Images)>();
		foreach (string name in assets.Names(SnoGroup.Actor)) {
			if (!assets.TryGetSno(SnoGroup.Actor, name, out int sno)) continue;
			if (!assets.TryRead(SnoGroup.Actor, name, "none", out var raw) || raw.Length < BodyStart + InventoryImagesOffset + InventoryImagesLength) continue;
			var images = raw.AsSpan(BodyStart + InventoryImagesOffset, InventoryImagesLength);
			if (images.IndexOfAnyExcept((byte)0) < 0) continue;
			entries.Add((name, sno, images.ToArray()));
		}

		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		foreach (var entry in entries.OrderBy(e => e.Name, StringComparer.InvariantCultureIgnoreCase)) {
			writer.Write(entry.Sno);
			writer.Write7BitEncodedInt(InventoryImagesLength / sizeof(uint));
			writer.Write(entry.Images);
		}

		writer.Flush();
		return output.ToArray();
	}
}
