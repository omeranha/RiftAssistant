using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiftAssistant.GameFiles;

internal readonly record struct Key16(ulong Low, ulong High)
{
	public static Key16 From(ReadOnlySpan<byte> bytes) => new(BinaryPrimitives.ReadUInt64LittleEndian(bytes), BinaryPrimitives.ReadUInt64LittleEndian(bytes[8..]));

	public static Key16 FromHex(string hex)
	{
		var bytes = Convert.FromHexString(hex);
		return From(bytes);
	}

	public Key9 Prefix => new(Low, (byte)High);
}

internal readonly record struct Key9(ulong Low, byte High);

// Reads the local Blizzard content storage (CASC) of an installed game: Data\data\*.idx indexes and data.NNN archives.
internal sealed class CascStorage : IDisposable
{
	private const int IndexEntrySize = 18;
	private const int DataEntryHeaderSize = 30;

	private readonly string dataFolder;
	private readonly Dictionary<Key9, IndexEntry> localIndex = [];
	private readonly Dictionary<Key16, Key16> encoding = [];
	private readonly Dictionary<Key16, Key16[]> alternativeEncodings = [];
	private readonly Dictionary<int, FileStream> archives = [];

	private readonly record struct IndexEntry(int Archive, int Offset, int Size);

	private CascStorage(string dataFolder)
	{
		this.dataFolder = dataFolder;
	}

	public string Version { get; private set; } = "";

	public Key16 RootContentKey { get; private set; }

	public static CascStorage Open(string installFolder)
	{
		string buildInfoPath = Path.Combine(installFolder, ".build.info");
		if (!File.Exists(buildInfoPath)) throw new FileNotFoundException("The game folder has no .build.info file.", buildInfoPath);

		var row = ReadBuildInfo(buildInfoPath);
		var storage = new CascStorage(Path.Combine(installFolder, "Data"));
		storage.Version = row.GetValueOrDefault("Version", "");

		string buildKey = row["BuildKey"];
		var buildConfig = ReadKeyValueConfig(Path.Combine(storage.dataFolder, "config", buildKey[..2], buildKey.Substring(2, 2), buildKey));
		storage.RootContentKey = Key16.FromHex(buildConfig["root"][0]);

		storage.LoadLocalIndex();
		storage.LoadEncoding(Key16.FromHex(buildConfig["encoding"][1]));
		return storage;
	}

	public bool TryReadByContentKey(Key16 contentKey, out byte[] data)
	{
		data = [];
		if (!encoding.TryGetValue(contentKey, out var encodingKey)) return false;

		if (!localIndex.ContainsKey(encodingKey.Prefix) && alternativeEncodings.TryGetValue(contentKey, out var alternatives)) {
			foreach (var alternative in alternatives) {
				if (!localIndex.ContainsKey(alternative.Prefix)) continue;

				encodingKey = alternative;
				break;
			}
		}

		if (!localIndex.ContainsKey(encodingKey.Prefix)) return false;

		data = ReadByEncodingKey(encodingKey);
		return true;
	}

	public byte[] ReadByEncodingKey(Key16 encodingKey)
	{
		if (!localIndex.TryGetValue(encodingKey.Prefix, out var entry)) throw new FileNotFoundException("The file is not in the local index.");

		var archive = OpenArchive(entry.Archive);
		var buffer = new byte[entry.Size];
		archive.Position = entry.Offset;
		archive.ReadExactly(buffer);
		if (BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(16)) != entry.Size) throw new InvalidDataException("The local data entry is corrupted.");

		return Blte.Decode(buffer.AsSpan(DataEntryHeaderSize));
	}

	public void Dispose()
	{
		foreach (var archive in archives.Values) archive.Dispose();
		archives.Clear();
	}

	private FileStream OpenArchive(int index)
	{
		if (!archives.TryGetValue(index, out var stream)) {
			stream = new FileStream(Path.Combine(dataFolder, "data", $"data.{index:D3}"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
			archives[index] = stream;
		}

		return stream;
	}

	private void LoadLocalIndex()
	{
		string folder = Path.Combine(dataFolder, "data");
		for (int bucket = 0; bucket < 16; bucket++) {
			string? latest = Directory.EnumerateFiles(folder, $"{bucket:x2}*.idx").OrderBy(path => path, StringComparer.OrdinalIgnoreCase).LastOrDefault();
			if (latest != null) ReadIndexFile(latest);
		}

		if (localIndex.Count == 0) throw new FileNotFoundException("The local index files are missing.", folder);
	}

	private void ReadIndexFile(string path)
	{
		var bytes = SharedFile.ReadAllBytes(path);
		int headerHashSize = BinaryPrimitives.ReadInt32LittleEndian(bytes);
		int entriesOffset = (8 + headerHashSize + 0x0F) & ~0x0F;
		int entriesSize = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(entriesOffset));
		int position = entriesOffset + 8;
		for (int i = 0; i < entriesSize / IndexEntrySize; i++, position += IndexEntrySize) {
			var entry = bytes.AsSpan(position, IndexEntrySize);
			var key = new Key9(BinaryPrimitives.ReadUInt64LittleEndian(entry), entry[8]);
			int high = entry[9];
			int low = BinaryPrimitives.ReadInt32BigEndian(entry[10..]);
			int archive = (high << 2) | (int)((uint)low >> 30);
			localIndex.TryAdd(key, new IndexEntry(archive, low & 0x3FFFFFFF, BinaryPrimitives.ReadInt32LittleEndian(entry[14..])));
		}
	}

	private void LoadEncoding(Key16 encodingKey)
	{
		var data = ReadByEncodingKey(encodingKey);
		if (data.Length < 22 || data[0] != 'E' || data[1] != 'N') throw new InvalidDataException("The encoding table is invalid.");

		int contentPageSize = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(5)) * 1024;
		int contentPageCount = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(9));
		int specSize = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(18));
		int position = 22 + specSize + contentPageCount * 32;
		for (int page = 0; page < contentPageCount; page++, position += contentPageSize) {
			int cursor = position;
			int pageEnd = position + contentPageSize;
			while (cursor + 1 < pageEnd) {
				int keyCount = data[cursor];
				if (keyCount == 0) break;

				var contentKey = Key16.From(data.AsSpan(cursor + 6));
				encoding.TryAdd(contentKey, Key16.From(data.AsSpan(cursor + 22)));
				if (keyCount > 1) alternativeEncodings.TryAdd(contentKey, [.. Enumerable.Range(1, keyCount - 1).Select(index => Key16.From(data.AsSpan(cursor + 22 + index * 16)))]);
				cursor += 22 + keyCount * 16;
			}
		}
	}

	private static Dictionary<string, string> ReadBuildInfo(string path)
	{
		var lines = SharedFile.ReadAllLines(path).Where(line => line.Length > 0 && line[0] != '#').ToList();
		var names = lines[0].Split('|').Select(field => field.Split('!')[0].Replace(" ", "")).ToArray();
		var rows = lines.Skip(1).Select(line => line.Split('|')).Select(values => names.Zip(values).ToDictionary(pair => pair.First, pair => pair.Second)).ToList();
		return rows.FirstOrDefault(row => row.GetValueOrDefault("Active") == "1") ?? rows.First();
	}

	private static Dictionary<string, List<string>> ReadKeyValueConfig(string path)
	{
		var result = new Dictionary<string, List<string>>();
		foreach (string line in SharedFile.ReadAllLines(path)) {
			if (line.Length == 0 || line[0] == '#') continue;

			int separator = line.IndexOf('=');
			if (separator < 0) continue;

			result[line[..separator].Trim()] = [.. line[(separator + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)];
		}

		return result;
	}
}
