using System.Collections.Generic;
using System.IO;
using RiftAssistant.GameFiles;


namespace RiftAssistant.Sno;

internal static class SnoData
{
	public static readonly Dictionary<uint, string> GeneralTagMapEntries = [];

	public static readonly uint[] GeneralTagMapEntriesScriptFormulas = new uint[100];

	private static readonly Dictionary<uint, TextureIndexEntry> textureIndexEntriesByKey = [];

	private static readonly Dictionary<ulong, TextureIndexEntry> textureIndexEntriesBySnoAndAnimState = [];

	public static Strings Strings { get; private set; } = null!;

	public static Attributes Attributes { get; private set; } = null!;

	public static Areas Areas { get; private set; } = null!;

	public static Actors Actors { get; private set; } = null!;

	public static Monsters Monsters { get; private set; } = null!;

	public static Classes Classes { get; private set; } = null!;

	public static Powers Powers { get; private set; } = null!;

	public static Items Items { get; private set; } = null!;

	public static Experience Experience { get; private set; } = null!;

	public static Worlds Worlds { get; private set; } = null!;

	public static Quests Quests { get; private set; } = null!;

	public static Scenes Scenes { get; private set; } = null!;

	public static TextureIndexEntry? GetTextureIndexEntry(uint key)
	{
		if (textureIndexEntriesByKey.TryGetValue(key, out var value))
		{
			return value;
		}
		return null;
	}

	public static TextureIndexEntry? GetTextureIndexEntryBySnoIdWithAnimState(ulong key)
	{
		if (textureIndexEntriesBySnoAndAnimState.TryGetValue(key, out var value))
		{
			return value;
		}
		return null;
	}

	public static void Load()
	{
		LoadResourceIndex();
		LoadPowerTagMap();
		Strings = new Strings();
		Classes = new Classes();
		Powers = new Powers();
		Attributes = new Attributes();
		Actors = new Actors();
		Monsters = new Monsters();
		Items = new Items();
		Areas = new Areas();
		Quests = new Quests();
		Scenes = new Scenes();
		Worlds = new Worlds();
		Experience = new Experience();

	}

	private static void LoadResourceIndex()
	{
		using DataReader dataReader = new(File.ReadAllBytes(GameDataCache.PathOf("resource_index.bin")));
		while (dataReader.Stream!.Position < dataReader.Stream.Length) {
			ulong key = dataReader.ReadUInt64();
			uint textureId = dataReader.ReadUInt32();
			int atlasPosition = dataReader.ReadPackedInt32();
			int x = dataReader.ReadPackedInt32();
			int y = dataReader.ReadPackedInt32();
			int w = dataReader.ReadPackedInt32();
			int h = dataReader.ReadPackedInt32();
			TextureIndexEntry value = new() {
				Id = textureId,
				AtlasPosition = atlasPosition,
				X = x,
				Y = y,
				W = w,
				H = h
			};
			textureIndexEntriesByKey.TryAdd(textureId, value);
			textureIndexEntriesBySnoAndAnimState.Add(key, value);
		}
	}

	private static void LoadPowerTagMap()
	{
		using DataReader dataReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("tagmap_powers.bin")));
		while (dataReader.Stream!.Position < dataReader.Stream.Length) {
			uint tagId = dataReader.ReadUInt32();
			string tagName = dataReader.ReadString();
			if (GeneralTagMapEntries.TryAdd(tagId, tagName)) {
				if (tagName.StartsWith("TAG_POWER_SCRIPT_FORMULA_")) {
					int formulaIndex = int.Parse(tagName.Replace("TAG_POWER_SCRIPT_FORMULA_", ""));
					GeneralTagMapEntriesScriptFormulas[formulaIndex] = tagId;
				}
			}
		}
	}

	internal static string? ReplaceNewlines(string? stringByCode, string newValue = "<br>")
	{
		return stringByCode?.Replace("\n", newValue);
	}

}
