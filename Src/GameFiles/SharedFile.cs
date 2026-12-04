using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiftAssistant.GameFiles;

// The running game keeps its files open for writing, so reads must allow other writers.
internal static class SharedFile
{
	public static byte[] ReadAllBytes(string path)
	{
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		var bytes = new byte[stream.Length];
		stream.ReadExactly(bytes);
		return bytes;
	}

	public static string[] ReadAllLines(string path)
	{
		var lines = new List<string>();
		using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);
		while (reader.ReadLine() is { } line) lines.Add(line);
		return [.. lines];
	}
}
