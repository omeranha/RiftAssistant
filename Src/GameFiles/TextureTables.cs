using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiftAssistant.GameFiles;

internal static class TextureTables
{
	private const int BodyStart = 0x10;
	private const int WidthOffset = 0x14;
	private const int HeightOffset = 0x18;
	private const int FramesField = 0x20C;
	private const int FrameSize = 80;
	private const int FrameNameLength = 64;

	private static readonly string[] IconPrefixes = ["2DInventory", "Marker", "2DUI_Skills", "2DUI_Traits", "2DUIBuffIcons", "2DUIPortraits", "2DUIPrestige", "2DUISkills", "2DUIInventoryClasses"];

	private static readonly HashSet<string> IconNames = new(StringComparer.OrdinalIgnoreCase) {
		"2DMapGeneric", "2DUI_Bnet_ContextMenu", "2DUI_Bnet_HeroCreate", "2DUIEquipmentManager", "2DUIInventoryGrid", "2DUIInventoryGridIcons", "2DUIItemComponents", "2DUIStash", "2DUITabs", "2DUITooltip",
		"2DUITraitsList", "2DUIWaypointMap"
	};
	public static bool IsIconTexture(string name)
	{
		foreach (string prefix in IconPrefixes) {
			if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
		}

		return IconNames.Contains(name);
	}
	public static (byte[] Index, List<int> Atlases) BuildIndex(DiabloAssets assets)
	{
		var atlases = new List<int>();
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		foreach (string name in assets.Names(SnoGroup.Textures).Where(IsIconTexture).OrderBy(name => name, StringComparer.InvariantCultureIgnoreCase)) {
			if (!assets.TryGetSno(SnoGroup.Textures, name, out int sno) || !assets.TryRead(SnoGroup.Textures, name, "none", out var raw)) continue;

			int width = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + WidthOffset));
			int height = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + HeightOffset));
			int framesStart = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + FramesField));
			int frameCount = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + FramesField + 4)) / FrameSize;
			for (int i = 0; i < frameCount; i++) {
				int frame = framesStart + i * FrameSize;
				int nameEnd = Array.IndexOf(raw, (byte)0, frame, FrameNameLength);
				string frameName = Encoding.ASCII.GetString(raw, frame, (nameEnd < 0 ? frame + FrameNameLength : nameEnd) - frame);
				float left = BitConverter.ToSingle(raw, frame + FrameNameLength);
				float top = BitConverter.ToSingle(raw, frame + FrameNameLength + 4);
				float right = BitConverter.ToSingle(raw, frame + FrameNameLength + 8);
				float bottom = BitConverter.ToSingle(raw, frame + FrameNameLength + 12);
				if (frameName.Length == 0 && frameCount > 1) continue;
				writer.Write(((ulong)(uint)sno << 32) + (uint)i);
				writer.Write(HashOf(frameName.Length == 0 ? name : frameName));
				writer.Write7BitEncodedInt(sno);
				writer.Write7BitEncodedInt((int)Math.Round(left * width));
				writer.Write7BitEncodedInt((int)Math.Round(top * height));
				writer.Write7BitEncodedInt((int)Math.Round((right - left) * width));
				writer.Write7BitEncodedInt((int)Math.Round((bottom - top) * height));
				if (atlases.Count == 0 || atlases[^1] != sno) atlases.Add(sno);
			}
		}

		writer.Flush();
		return (output.ToArray(), atlases);
	}

	private static uint HashOf(string text)
	{
		uint hash = 0;
		foreach (char character in text) hash = unchecked(hash * 33 + character);
		return hash;
	}
}
