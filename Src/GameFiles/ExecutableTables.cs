using System;
using System.IO;
using System.Linq;
using System.Text;

namespace RiftAssistant.GameFiles;

internal static class ExecutableTables
{
	private const int TagNameOffset = 0x20;

	private static bool IsPowerTag(string name) => name.StartsWith("TAG_POWER", StringComparison.Ordinal) || name.StartsWith("TAG_BLIND", StringComparison.Ordinal);

	public static byte[] BuildPowerTags(GameExecutable executable)
	{
		using var output = new MemoryStream();
		using var writer = new BinaryWriter(output, Encoding.UTF8, true);
		foreach (var (offset, text) in executable.PointedStrings(IsPowerTag)) {
			if (offset < TagNameOffset) continue;
			writer.Write(executable.UInt(offset - TagNameOffset));
			writer.Write(text);
		}

		writer.Flush();
		return output.ToArray();
	}
}
