using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiftAssistant.GameFiles;

internal static class PowerTables
{
	private const int BodyStart = 0x10;
	private const int PowerDefOffset = 0x50;
	private const int FormulaTagType = 4;
	private static readonly int[] TagMapFields = [0x60, 0x80, 0x88, 0x90, 0x98];

	public static (byte[] Powers, byte[] FormulaData) Build(DiabloAssets assets)
	{
		var names = assets.Names(SnoGroup.Power).OrderBy(name => name, StringComparer.InvariantCultureIgnoreCase);
		using var powers = new MemoryStream();
		using var powersWriter = new BinaryWriter(powers, Encoding.UTF8, true);
		using var formulas = new MemoryStream();
		foreach (string name in names) {
			if (!assets.TryGetSno(SnoGroup.Power, name, out int sno)) continue;
			if (!assets.TryRead(SnoGroup.Power, name, "none", out var raw)) continue;
			powersWriter.Write((uint)sno);
			powersWriter.Write(name);
			foreach (int field in TagMapFields) WriteTagMap(powersWriter, formulas, raw, field);
		}

		powersWriter.Flush();
		return (powers.ToArray(), formulas.ToArray());
	}

	private static void WriteTagMap(BinaryWriter writer, MemoryStream formulas, byte[] raw, int field)
	{
		int offset = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + field));
		int size = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + field + 4));
		int count = size >= sizeof(uint) ? (int)UInt(raw, offset) : 0;
		writer.Write7BitEncodedInt(count);
		int position = offset + sizeof(uint);
		for (int i = 0; i < count; i++) {
			uint type = UInt(raw, position);
			uint key = UInt(raw, position + 4);
			position += 8;
			writer.Write((byte)type);
			writer.Write(key);
			if (type != FormulaTagType) {
				writer.Write(UInt(raw, position));
				position += 4;
				continue;
			}

			int nameLength = (int)UInt(raw, position + 20);
			int dataLength = (int)UInt(raw, position + 28);
			position += 32 + Align(nameLength);
			writer.Write7BitEncodedInt((int)formulas.Length);
			formulas.WriteByte((byte)dataLength);
			formulas.Write(raw, position, dataLength);
			position += Align(dataLength);
		}
	}

	private static int Align(int length) => (length + 3) & ~3;

	private static uint UInt(byte[] raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(offset));
}
