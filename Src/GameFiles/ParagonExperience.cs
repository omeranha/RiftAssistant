using System.IO;
using System.Text;

namespace RiftAssistant.GameFiles;

// The experience needed for each paragon level, as a table of packed integers. The game computes it, so it is not in the game files.
internal static class ParagonExperience
{
	private const int LevelCount = 20000;
	private const long FirstLevel = 7_200_000;
	private const int QuadraticStart = 2249;
	private const long QuadraticFirstStep = 229_602_000;
	private const long QuadraticIncrement = 102_000;

	private static readonly (int FirstStepIndex, long Step)[] Segments = [
		(0, 1_440_000), (59, 2_880_000), (69, 5_040_000), (72, 3_660_000), (73, 1_020_000), (148, 2_040_000), (249, 4_080_000), (349, 6_120_000),
		(448, 8_160_000), (499, 20_400_000), (549, 40_800_000), (599, 61_200_000), (649, 81_600_000), (699, 102_000_000), (749, 122_400_000)
	];

	public static byte[] Build()
	{
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		long value = FirstLevel;
		for (int level = 0; level < LevelCount; level++) {
			writer.Write7BitEncodedInt64(value);
			value += StepAt(level);
		}

		writer.Flush();
		return output.ToArray();
	}

	private static long StepAt(int index)
	{
		if (index >= QuadraticStart) return QuadraticFirstStep + (index - QuadraticStart) * QuadraticIncrement;

		long step = Segments[0].Step;
		foreach (var segment in Segments) {
			if (segment.FirstStepIndex > index) break;

			step = segment.Step;
		}

		return step;
	}
}
