using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiftAssistant.GameFiles;

internal static class WorldTables
{
	private const int BodyStart = 0x10;
	private const int WaypointsOffset = 0x20;
	private const int WaypointSize = 0x28;
	private const int WaypointSlots = 100;
	private const int ActCount = 5;
	private const int NavMeshOffset = 0x40;
	private const int NavSquaresField = 0x14;
	private const int NavSquareSize = 8;
	private const int NavZoneOffset = 0x180;
	private const int NavCellsField = 0x10;
	private const int NavCellSize = 32;
	private const int NavCellFlagsOffset = 0x18;
	private const int WalkableFlag = 1;
	private const int HeightDigits = 2;

	public static byte[] BuildActs(DiabloAssets assets)
	{
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		for (int number = 1; number <= ActCount; number++) {
			string name = "A" + number;
			if (!assets.TryGetSno(SnoGroup.Act, name, out int sno) || !assets.TryRead(SnoGroup.Act, name, "none", out var raw)) throw new FileNotFoundException($"The act {name} was not found.");

			var waypoints = new List<(uint World, uint Area)>();
			for (int i = 0; i < WaypointSlots; i++) {
				int entry = BodyStart + WaypointsOffset + i * WaypointSize;
				uint world = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(entry + 4));
				if (world == uint.MaxValue) continue;
				waypoints.Add((world, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(entry + 8))));
			}

			writer.Write((uint)sno);
			writer.Write7BitEncodedInt(number);
			writer.Write7BitEncodedInt(waypoints.Count);
			foreach (var (world, area) in waypoints) {
				writer.Write(world);
				writer.Write(area);
			}
		}

		writer.Flush();
		return output.ToArray();
	}

	public static (byte[] Scenes, byte[] Cells, byte[] Squares) BuildScenes(DiabloAssets assets)
	{
		using var scenes = new MemoryStream();
		using var cells = new MemoryStream();
		using var squares = new MemoryStream();
		using var sceneWriter = new BinaryWriter(scenes, Encoding.UTF8, true);
		using var cellWriter = new BinaryWriter(cells, Encoding.UTF8, true);
		using var squareWriter = new BinaryWriter(squares, Encoding.UTF8, true);
		foreach (string name in assets.Names(SnoGroup.Scene).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)) {
			if (!assets.TryGetSno(SnoGroup.Scene, name, out int sno) || !assets.TryRead(SnoGroup.Scene, name, "none", out var raw)) continue;

			long cellPosition = cells.Length;
			int cellCount = WriteCells(cellWriter, raw);
			int width = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + NavMeshOffset));
			int height = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(BodyStart + NavMeshOffset + 4));
			long squarePosition = squares.Length;
			int runCount = WriteSquares(squareWriter, raw);
			sceneWriter.Write((uint)sno);
			sceneWriter.Write7BitEncodedInt64(cellPosition);
			sceneWriter.Write7BitEncodedInt(cellCount);
			sceneWriter.Write7BitEncodedInt(width);
			sceneWriter.Write7BitEncodedInt(height);
			sceneWriter.Write7BitEncodedInt(runCount);
			sceneWriter.Write7BitEncodedInt64(squarePosition);
			sceneWriter.Write(name.ToLowerInvariant());
		}

		sceneWriter.Flush();
		cellWriter.Flush();
		squareWriter.Flush();
		return (scenes.ToArray(), cells.ToArray(), squares.ToArray());
	}

	private static int WriteCells(BinaryWriter writer, byte[] raw)
	{
		int start = BodyStart + NavZoneOffset + NavCellsField;
		int offset = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(start));
		int count = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(start + 4)) / NavCellSize;
		int written = 0;
		for (int i = 0; i < count; i++) {
			int cell = offset + i * NavCellSize;
			short flags = BinaryPrimitives.ReadInt16LittleEndian(raw.AsSpan(cell + NavCellFlagsOffset));
			if ((flags & WalkableFlag) == 0) continue;

			writer.Write(raw, cell, NavCellFlagsOffset);
			writer.Write((int)flags);
			written++;
		}

		return written;
	}

	private static int WriteSquares(BinaryWriter writer, byte[] raw)
	{
		int start = BodyStart + NavMeshOffset + NavSquaresField;
		int offset = BodyStart + BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(start));
		int count = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(start + 4)) / NavSquareSize;
		int runs = 0;
		int runLength = 0;
		float runValue = 0;
		bool runHasValue = false;
		for (int i = 0; i < count; i++) {
			int square = offset + i * NavSquareSize;
			bool walkable = (BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(square + 4)) & WalkableFlag) != 0;
			float value = (float)Math.Round(BinaryPrimitives.ReadSingleLittleEndian(raw.AsSpan(square)), HeightDigits);
			if (runLength > 0 && walkable == runHasValue && value == runValue) {
				runLength++;
				continue;
			}

			if (runLength > 0) WriteRun(writer, runLength, runHasValue, runValue);
			runs += runLength > 0 ? 1 : 0;
			runLength = 1;
			runHasValue = walkable;
			runValue = value;
		}

		if (runLength > 0) {
			WriteRun(writer, runLength, runHasValue, runValue);
			runs++;
		}

		return runs;
	}

	private static void WriteRun(BinaryWriter writer, int length, bool hasValue, float value)
	{
		writer.Write7BitEncodedInt(length);
		writer.Write(hasValue);
		if (hasValue) writer.Write(value);
	}
}
