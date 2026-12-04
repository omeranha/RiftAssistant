using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RiftAssistant.GameFiles;

// Builds strings_<language>.bin from the string lists in the game files.
internal static partial class StringTables
{
	private const int EntrySize = 40;
	private const int EntriesStart = 0x38;
	private const int BodyStart = 0x10;
	private const int EntryCountOffset = 0x2C;

	private static readonly HashSet<string> NamedLists = new(StringComparer.Ordinal) {
		"Affixes", "AttributeDescriptions", "Bnet_Classes", "Bnet_HeroSelect", "Bnet_Tooltips", "BuffTooltips", "Gizmos", "ItemPassivePowerDescriptions", "ItemQuality", "Items",
		"ItemTypeNames", "LevelAreaNames", "Lore", "LoreUI", "Map", "Minimap", "MonsterAffixNames", "Monsters", "Powers", "SkillPane", "X1_Waypoint", "Zones"
	};

	public static byte[] Build(DiabloAssets assets, string locale)
	{
		var names = assets.Names(SnoGroup.StringList).Where(IsNeeded).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		foreach (string name in names) {
			if (!assets.TryRead(SnoGroup.StringList, name, locale, out var data) || !assets.TryGetSno(SnoGroup.StringList, name, out int sno)) continue;

			var entries = Parse(data);
			writer.Write((uint)sno);
			writer.Write(name);
			writer.Write(entries.Count);
			foreach (var (id, code, text) in entries) {
				writer.Write(id);
				writer.Write(code);
				writer.Write(text);
			}
		}

		writer.Flush();
		return output.ToArray();
	}

	internal static List<(uint Id, string Code, string Text)> Parse(byte[] data)
	{
		int count = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(EntryCountOffset)) / EntrySize;
		var entries = new List<(uint, string, string)>(count);
		for (int i = 0; i < count; i++) {
			int entry = EntriesStart + i * EntrySize;
			string code = ReadText(data, BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 8)), BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 12)));
			string text = ReadText(data, BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 0x18)), BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 0x1C)));
			entries.Add((BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(entry + 0x20)), code, text));
		}

		return entries;
	}

	private static bool IsNeeded(string name)
	{
		return name.StartsWith("Quest_", StringComparison.Ordinal) || name.StartsWith("RareNameStrings_", StringComparison.Ordinal) || NamedLists.Contains(name);
	}

	private static string ReadText(byte[] data, int offset, int length)
	{
		if (length <= 1) return "";

		return ColorTags().Replace(Encoding.UTF8.GetString(data, BodyStart + offset, length - 1), "").Trim();
	}

	[GeneratedRegex(@"\{/?c(?:[_:][^}]*)?\}")]
	private static partial Regex ColorTags();
}
