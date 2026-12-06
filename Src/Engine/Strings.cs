#nullable enable annotations
#nullable disable warnings
using System.Collections.Generic;
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Engine;

internal sealed class Strings
{
	private const string DefaultLanguage = "enUS";

	public readonly string Language;

	private readonly Dictionary<string, string> stringsByCode = new Dictionary<string, string>();

	private readonly Dictionary<string, string> stringsByCodeEnglish;

	private readonly Dictionary<StringListSnoEnum, Dictionary<string, string>> stringsByEnumAndCode = new Dictionary<StringListSnoEnum, Dictionary<string, string>>();

	private readonly Dictionary<StringListSnoEnum, Dictionary<string, string>> stringsByEnumAndCodeEnglish;

	private readonly Dictionary<StringListSnoEnum, Dictionary<uint, string>> stringsByEnumAndId = new Dictionary<StringListSnoEnum, Dictionary<uint, string>>();

	private readonly Dictionary<StringListSnoEnum, Dictionary<uint, string>> stringsByEnumAndIdEnglish;

	private readonly Dictionary<uint, List<string>> stringListsByEnum = new Dictionary<uint, List<string>>();

	public string? GetStringByCode(string code)
	{
		stringsByCode.TryGetValue(code, out var value);
		return value;
	}

	public string? GetStringByCodeEnglish(string code)
	{
		stringsByCodeEnglish.TryGetValue(code, out var value);
		return value;
	}

	public string? GetStringByCode(StringListSnoEnum snoEnum, string code)
	{
		if (!stringsByEnumAndCode.TryGetValue(snoEnum, out var value))
		{
			return string.Empty;
		}
		value.TryGetValue(code, out var text);
		return text;
	}

	public string? GetStringByCodeEnglish(StringListSnoEnum snoEnum, string code)
	{
		if (!stringsByEnumAndCodeEnglish.TryGetValue(snoEnum, out var value))
		{
			return string.Empty;
		}
		value.TryGetValue(code, out var text);
		return text;
	}

	public string? GetStringById(StringListSnoEnum snoEnum, uint id)
	{
		if (!stringsByEnumAndId.TryGetValue(snoEnum, out var value))
		{
			return string.Empty;
		}
		value.TryGetValue(id, out var text);
		return text;
	}

	public string? GetStringByIdEnglish(StringListSnoEnum snoEnum, uint id)
	{
		if (!stringsByEnumAndIdEnglish.TryGetValue(snoEnum, out var value))
		{
			return string.Empty;
		}
		value.TryGetValue(id, out var text);
		return text;
	}

	public string GetStringByIndex(uint snoEnum, int index)
	{
		if (index < 0 || !stringListsByEnum.TryGetValue(snoEnum, out var value))
		{
			return string.Empty;
		}
		if (index >= value.Count)
		{
			return string.Empty;
		}
		return value[index];
	}

	internal Strings()
	{
		Language = LoadLanguage();
		using (DataReader dataReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("strings_" + Language + ".bin"))))
		{
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				uint key = dataReader.ReadUInt32();
				dataReader.ReadString();
				int entryCount = dataReader.ReadInt32();
				List<string> stringList = new List<string>();
				Dictionary<uint, string> stringsById = new Dictionary<uint, string>();
				Dictionary<string, string> stringsByEntryCode = new Dictionary<string, string>();
				stringListsByEnum.Add(key, stringList);
				stringsByEnumAndId.Add((StringListSnoEnum)key, stringsById);
				stringsByEnumAndCode.Add((StringListSnoEnum)key, stringsByEntryCode);
				for (int i = 0; i < entryCount; i++)
				{
					uint entryId = dataReader.ReadUInt32();
					string entryCode = string.Intern(dataReader.ReadString());
					string localizedText = string.Intern(dataReader.ReadString());
					stringList.Add(localizedText);
					stringsById.Add(entryId, localizedText);
					stringsByEntryCode.Add(entryCode, localizedText);
					stringsByCode[entryCode] = localizedText;
				}
			}
		}
		if (Language != DefaultLanguage && GameDataCache.HasLanguage(DefaultLanguage))
		{
			byte[] englishBytes = File.ReadAllBytes(GameDataCache.PathOf("strings_enUS.bin"));
			stringsByEnumAndCodeEnglish = new Dictionary<StringListSnoEnum, Dictionary<string, string>>();
			stringsByEnumAndIdEnglish = new Dictionary<StringListSnoEnum, Dictionary<uint, string>>();
			stringsByCodeEnglish = new Dictionary<string, string>();
			using DataReader englishReader = new DataReader(englishBytes);
			while (englishReader.Stream.Position < englishReader.Stream.Length)
			{
				uint englishListKey = englishReader.ReadUInt32();
				englishReader.ReadString();
				int englishEntryCount = englishReader.ReadInt32();
				List<string> englishStringList = new List<string>();
				Dictionary<uint, string> englishStringsById = new Dictionary<uint, string>();
				Dictionary<string, string> englishStringsByEntryCode = new Dictionary<string, string>();
				stringsByEnumAndIdEnglish.Add((StringListSnoEnum)englishListKey, englishStringsById);
				stringsByEnumAndCodeEnglish.Add((StringListSnoEnum)englishListKey, englishStringsByEntryCode);
				for (int j = 0; j < englishEntryCount; j++)
				{
					uint englishEntryId = englishReader.ReadUInt32();
					string englishEntryCode = string.Intern(englishReader.ReadString());
					string englishText = string.Intern(englishReader.ReadString());
					englishStringList.Add(englishText);
					englishStringsById.Add(englishEntryId, englishText);
					englishStringsByEntryCode.Add(englishEntryCode, englishText);
					stringsByCodeEnglish[englishEntryCode] = englishText;
				}
			}
			return;
		}
		stringsByCodeEnglish = stringsByCode;
		stringsByEnumAndIdEnglish = stringsByEnumAndId;
		stringsByEnumAndCodeEnglish = stringsByEnumAndCode;
	}

	public static string LoadLanguage() => GameDataCache.ResolveLanguage(SettingsManager.Current.Language);
}
