using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiftAssistant.GameFiles;

internal enum SnoGroup
{
	Actor = 1,
	GameBalance = 20,
	Power = 29,
	Quest = 31,
	Scene = 33,
	StringList = 42,
	Textures = 44,
	Worlds = 48,
	Act = 56,
}

// The Diablo III file tree: assets are addressed by SNO id and grouped into a base package and one package per language.
internal sealed class DiabloAssets : IDisposable
{
	private const int GroupCount = 70;
	private const int TocHeaderSize = GroupCount * 3 * sizeof(int) + sizeof(int);
	private const string BasePackage = "Base";

	private readonly CascStorage storage;
	private readonly Dictionary<string, Package> packages = [];
	private readonly Dictionary<(int Group, string Name), int> snoByName = new();

	private sealed class Package
	{
		public readonly Dictionary<int, Key16> Files = [];
		public readonly Dictionary<(int Sno, int Index), Key16> Parts = [];
		public readonly Dictionary<string, Key16> Named = new(StringComparer.OrdinalIgnoreCase);
	}

	private DiabloAssets(CascStorage storage)
	{
		this.storage = storage;
	}

	public string Version => storage.Version;

	public IReadOnlyCollection<string> Locales => packages.Keys;

	public static DiabloAssets Open(string installFolder)
	{
		var storage = CascStorage.Open(installFolder);
		var assets = new DiabloAssets(storage);
		assets.LoadRoot();
		return assets;
	}

	public bool TryRead(SnoGroup group, string name, string locale, out byte[] data)
	{
		data = [];
		if (!snoByName.TryGetValue(((int)group, name), out int sno)) return false;

		foreach (string packageName in new[] { locale, BasePackage }) {
			if (packages.TryGetValue(packageName, out var package) && package.Files.TryGetValue(sno, out var key) && storage.TryReadByContentKey(key, out data)) return true;
		}

		return false;
	}

	public bool TryReadSno(int sno, out byte[] data)
	{
		data = [];
		return packages.TryGetValue(BasePackage, out var package) && package.Files.TryGetValue(sno, out var key) && storage.TryReadByContentKey(key, out data);
	}
	public bool TryGetSno(SnoGroup group, string name, out int sno) => snoByName.TryGetValue(((int)group, name), out sno);

	public IEnumerable<string> Names(SnoGroup group)
	{
		foreach (var (key, _) in snoByName) {
			if (key.Group == (int)group) yield return key.Name;
		}
	}

	public void Dispose()
	{
		storage.Dispose();
	}

	private void LoadRoot()
	{
		if (!storage.TryReadByContentKey(storage.RootContentKey, out var root)) throw new InvalidDataException("The root file is missing.");

		int count = BinaryPrimitives.ReadInt32LittleEndian(root.AsSpan(4));
		int position = 8;
		for (int i = 0; i < count; i++) {
			var contentKey = Key16.From(root.AsSpan(position, 16));
			string name = ReadCString(root, ref position, position + 16);
			if (storage.TryReadByContentKey(contentKey, out var packageData)) packages[name] = ReadPackage(packageData);
		}

		var basePackage = packages[BasePackage];
		if (!basePackage.Named.TryGetValue("CoreTOC.dat", out var tocKey) || !storage.TryReadByContentKey(tocKey, out var toc)) throw new InvalidDataException("CoreTOC.dat is missing.");

		LoadTableOfContents(toc);
	}

	private static Package ReadPackage(byte[] data)
	{
		var package = new Package();
		int position = 4;
		int plain = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
		position += 4;
		for (int i = 0; i < plain; i++, position += 20) {
			package.Files[BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position + 16))] = Key16.From(data.AsSpan(position, 16));
		}

		int parts = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
		position += 4;
		for (int i = 0; i < parts; i++, position += 24) {
			var key = Key16.From(data.AsSpan(position, 16));
			package.Parts[(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position + 16)), BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position + 20)))] = key;
		}

		int named = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
		position += 4;
		for (int i = 0; i < named; i++) {
			var key = Key16.From(data.AsSpan(position, 16));
			package.Named[ReadCString(data, ref position, position + 16)] = key;
		}

		return package;
	}

	private void LoadTableOfContents(byte[] toc)
	{
		for (int group = 0; group < GroupCount; group++) {
			int entryCount = BinaryPrimitives.ReadInt32LittleEndian(toc.AsSpan(group * 4));
			if (entryCount <= 0) continue;

			int tableStart = BinaryPrimitives.ReadInt32LittleEndian(toc.AsSpan((GroupCount + group) * 4)) + TocHeaderSize;
			int namesStart = tableStart + entryCount * 12;
			for (int i = 0; i < entryCount; i++) {
				int entry = tableStart + i * 12;
				int groupId = BinaryPrimitives.ReadInt32LittleEndian(toc.AsSpan(entry));
				int sno = BinaryPrimitives.ReadInt32LittleEndian(toc.AsSpan(entry + 4));
				int nameOffset = BinaryPrimitives.ReadInt32LittleEndian(toc.AsSpan(entry + 8));
				int cursor = namesStart + nameOffset;
				string name = ReadCString(toc, ref cursor, cursor);
				snoByName[(groupId, name)] = sno;
			}
		}
	}

	private static string ReadCString(byte[] data, ref int position, int start)
	{
		int end = Array.IndexOf(data, (byte)0, start);
		position = end + 1;
		return Encoding.UTF8.GetString(data, start, end - start);
	}
}
