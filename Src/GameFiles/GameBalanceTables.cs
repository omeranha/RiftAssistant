using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiftAssistant.GameFiles;

// Builds the tables of the GameBalance files into the layouts the loaders in Model read.
internal static class GameBalanceTables
{
	private const int BodyStart = 0x10;
	private const int TextLength = 256;
	private const int ItemTypesField = 0x18;
	private const int ItemTypeSize = 0x150;
	private const int ItemTypeParentOffset = 0x108;
	private const int MonsterAffixesField = 0xD8;
	private const int MonsterAffixSize = 0x388;
	private const int ItemAffixesField = 0x78;
	private const int ItemAffixSize = 0x310;
	private const int ItemAffixGroupOffset = 0x16C;
	private const int ItemAffixHeroClassOffset = 0x174;
	private const int ItemAffixAttributesOffset = 0x25C;
	private const int ItemAffixModsOffset = 0x260;
	private const int ItemAffixFlagOffset = 0x308;
	private const int ItemAffixModSize = 0x18;
	private const int ItemAffixModCount = 4;
	private const int SocketedEffectsField = 0xF8;
	private const int SocketedEffectSize = 0x588;
	private const int SocketedEffectItemOffset = 0x108;
	private const int SocketedEffectModsOffset = 0x110;
	private const int SocketedEffectModCount = 5;
	private const int PowerFormulasField = 0x198;
	private const int PowerFormulaSize = 0x530;
	private const int PowerFormulaValuesOffset = 0x400;
	private const int PowerFormulaValueCount = 76;
	private const uint ParamMask = 0xFFFFF;

	// The id of a game balance entry is the 33-multiplier hash of its lower-case name.
	public static uint IdOf(string name)
	{
		uint hash = 0;
		foreach (char character in name) hash = unchecked(hash * 33 + char.ToLowerInvariant(character));
		return hash;
	}

	public static byte[] BuildItemTypes(DiabloAssets assets)
	{
		var raw = Read(assets, "ItemTypes");
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		var (start, count) = Table(raw, ItemTypesField, ItemTypeSize);
		for (int i = 0; i < count; i++) {
			int entry = start + i * ItemTypeSize;
			string code = TextAt(raw, entry);
			uint parent = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(entry + ItemTypeParentOffset));
			writer.Write(IdOf(code));
			writer.Write(code);
			writer.Write(parent == uint.MaxValue ? 0u : parent);
		}

		writer.Flush();
		return output.ToArray();
	}

	public static byte[] BuildMonsterAffixes(DiabloAssets assets)
	{
		var raw = Read(assets, "MonsterAffixes");
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		var (start, count) = Table(raw, MonsterAffixesField, MonsterAffixSize);
		for (int i = 0; i < count; i++) {
			string code = TextAt(raw, start + i * MonsterAffixSize);
			writer.Write(IdOf(code));
			writer.Write(code);
		}

		writer.Flush();
		return output.ToArray();
	}

	public static byte[] BuildItemAffixes(DiabloAssets assets)
	{
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		foreach (string name in new[] { "1xx_AffixList", "AffixList", "x1_AffixList" }) {
			var raw = Read(assets, name);
			var (start, count) = Table(raw, ItemAffixesField, ItemAffixSize);
			for (int i = 0; i < count; i++) WriteItemAffix(writer, raw, start + i * ItemAffixSize);
		}

		writer.Flush();
		return output.ToArray();
	}

	public static byte[] BuildPowerFormulas(DiabloAssets assets)
	{
		var raw = Read(assets, "PowerFormulaTables");
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		var (start, count) = Table(raw, PowerFormulasField, PowerFormulaSize);
		for (int i = 0; i < count; i++) {
			int entry = start + i * PowerFormulaSize;
			writer.Write(TextAt(raw, entry));
			writer.Write7BitEncodedInt(PowerFormulaValueCount);
			writer.Write(raw, entry + PowerFormulaValuesOffset, PowerFormulaValueCount * sizeof(float));
		}

		writer.Flush();
		return output.ToArray();
	}
	public static byte[] BuildSocketedEffects(DiabloAssets assets)
	{
		var raw = Read(assets, "SocketedEffects");
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		var (start, count) = Table(raw, SocketedEffectsField, SocketedEffectSize);
		for (int i = 0; i < count; i++) {
			int entry = start + i * SocketedEffectSize;
			uint item = UInt(raw, entry + SocketedEffectItemOffset);
			if (item == 0 || IsExcludedSocketedEffect(TextAt(raw, entry))) continue;
			writer.Write(item);
			writer.Write(UInt(raw, entry + SocketedEffectItemOffset + 4));
			WriteMods(writer, raw, entry + SocketedEffectModsOffset, SocketedEffectModCount);
		}

		writer.Flush();
		return output.ToArray();
	}
	// The table the app originally shipped omitted legendary gems and soulshards, so the loader is only validated without them.
	private static bool IsExcludedSocketedEffect(string name) => name.Contains("Unique_Gem", StringComparison.Ordinal) || name.StartsWith("Soulshard", StringComparison.Ordinal);

	private static void WriteItemAffix(BinaryWriter writer, byte[] raw, int entry)
	{
		string code = TextAt(raw, entry);
		writer.Write(IdOf(code));
		writer.Write(code);
		writer.Write(UInt(raw, entry + ItemAffixAttributesOffset));
		writer.Write(NoneAsZero(UInt(raw, entry + ItemAffixGroupOffset)));
		writer.Write(NoneAsZero(UInt(raw, entry + ItemAffixGroupOffset + 4)));
		writer.Write(UInt(raw, entry + ItemAffixHeroClassOffset));
		writer.Write(UInt(raw, entry + ItemAffixFlagOffset) == 1);

		WriteMods(writer, raw, entry + ItemAffixModsOffset, ItemAffixModCount);
	}

	private static void WriteMods(BinaryWriter writer, byte[] raw, int firstMod, int slots)
	{
		var mods = new List<(int Attribute, uint Param, float Min, float Max)>();
		for (int i = 0; i < slots; i++) {
			int mod = firstMod + i * ItemAffixModSize;
			int attribute = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(mod));
			if (attribute < 0) continue;
			int formula = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(mod + 0x10));
			var (min, max) = EvaluateRange(raw, formula);
			mods.Add((attribute, UInt(raw, mod + 4) & ParamMask, min, max));
		}

		writer.Write((byte)mods.Count);
		foreach (var (attribute, param, min, max) in mods) {
			writer.Write7BitEncodedInt(attribute);
			writer.Write(param);
			writer.Write(min);
			writer.Write(max);
		}
	}
	private static (float Min, float Max) EvaluateRange(byte[] raw, int offset)
	{
		var stack = new Stack<(float Min, float Max)>();
		for (; ; offset += 4) {
			uint token = UInt(raw, offset);
			switch (token) {
				case 0:
					return stack.Count == 1 ? stack.Pop() : throw new InvalidDataException("Unsupported affix formula.");
				case 6:
					offset += 4;
					float value = BitConverter.ToSingle(raw, offset);
					stack.Push((value, value));
					break;
				case 1 when UInt(raw, offset + 4) == 4 && stack.Count >= 2:
					offset += 4;
					var high = stack.Pop();
					var low = stack.Pop();
					stack.Push((low.Min, high.Min));
					break;
				case 0xE when stack.Count >= 2:
					var divisor = stack.Pop();
					var dividend = stack.Pop();
					stack.Push((dividend.Min / divisor.Min, dividend.Max / divisor.Min));
					break;
				case 0xC when stack.Count >= 2:
					var subtrahend = stack.Pop();
					var minuend = stack.Pop();
					stack.Push((minuend.Min - subtrahend.Min, minuend.Max - subtrahend.Max));
					break;
				default:
					throw new InvalidDataException("Unsupported affix formula.");
			}
		}
	}

	private static uint UInt(byte[] raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(offset));

	private static uint NoneAsZero(uint value) => value == uint.MaxValue ? 0u : value;

	private static byte[] Read(DiabloAssets assets, string name)
	{
		if (!assets.TryRead(SnoGroup.GameBalance, name, "none", out var raw)) throw new FileNotFoundException($"The game balance file {name} was not found.");

		return raw;
	}

	private static (int Start, int Count) Table(byte[] raw, int fieldOffset, int entrySize)
	{
		int offset = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + fieldOffset));
		int size = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + fieldOffset + 4));
		return (BodyStart + offset, size / entrySize);
	}

	private static string TextAt(byte[] raw, int offset)
	{
		int end = Array.IndexOf(raw, (byte)0, offset, TextLength);
		return Encoding.ASCII.GetString(raw, offset, (end < 0 ? offset + TextLength : end) - offset).Trim();
	}
}
