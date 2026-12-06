#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Model;

internal sealed class Powers
{

	private readonly Dictionary<uint, SnoPower> snoPowersByKey = [];

	private readonly Dictionary<string, SnoPower> all = [];

	private readonly Dictionary<ulong, (int, uint)>[] tagValuesByRune =
	[
		[],
		[],
		[],
		[],
		[]
	];

	private readonly Dictionary<ulong, int>[] tagFormulasByRune =
	[
		[],
		[],
		[],
		[],
		[]
	];

	private readonly List<float[]> formulaTables = [];

	private static readonly int[] iconIndexes = new int[6];

	private readonly int startIndex = "TAG_POWER_BUFF_".Length;

	public byte[] FormulaData { get; }

	public IEnumerable<SnoPower> All => all.Values;

	public SnoPower? GetBySno(uint sno)
	{
		snoPowersByKey.TryGetValue(sno, out var value);
		return value;
	}

	public SnoPower? GetByCode(string code)
	{
		all.TryGetValue(code, out var value);
		return value;
	}

	public (int, uint)? GetTagValue(int index, ulong key)
	{
		if (tagValuesByRune[index].TryGetValue(key, out var value)) {
			return value;
		}
		return null;
	}

	public int? GetTagFormula(int index, ulong key)
	{
		if (tagFormulasByRune[index].TryGetValue(key, out var value))
		{
			return value;
		}
		return null;
	}

	public float[] GetFormulaTable(int index)
	{
		return formulaTables[index];
	}

	public void ClearFormulaTable()
	{
		formulaTables.Clear();
	}

	public int FormulaTableCount()
	{
		return formulaTables.Count;
	}

	public void AddFormulaTable(float[] table)
	{
		formulaTables.Add(table);
	}

	internal Powers()
	{
		FormulaData = File.ReadAllBytes(GameDataCache.PathOf("power_formula_data.bin"));
		using (MemoryStream formulaStream = new(File.ReadAllBytes(GameDataCache.PathOf("gamebalance_power_formulas.bin"))))
		{
			DataReader dataReader = new(formulaStream);
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				dataReader.ReadString();
				int formulaLength = dataReader.ReadPackedInt32();
				float[] formula = new float[formulaLength];
				for (int i = 0; i < formulaLength; i++)
				{
					formula[i] = dataReader.ReadSingle();
				}
				formulaTables.Add(formula);
			}
		}
		List<SnoPower> synergyPowers = [];
		using (DataReader powersReader = new(File.ReadAllBytes(GameDataCache.PathOf("powers.bin"))))
		{
			while (powersReader.Stream.Position < powersReader.Stream.Length)
			{
				uint powerSno = powersReader.ReadUInt32();
				string powerCode = powersReader.ReadString();
				string? powerName = SnoData.Strings.GetStringByCode(StringListSnoEnum._powers, powerCode + "_name");
				if (string.IsNullOrEmpty(powerName))
				{
					powerName = null;
				}
				string? powerCategory = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._powers, powerCode + "_name");
				if (string.IsNullOrEmpty(powerCategory))
				{
				 powerCategory = null;
				}
				SnoPower snoPower = Create(powerCode, powerName, powerCategory, powerSno);
				for (int j = 0; j < 32; j++)
				{
					string buffTooltipCode = powerCode + "_" + j.ToString("D", CultureInfo.InvariantCulture);
					string? stringByCode = SnoData.Strings.GetStringByCode(StringListSnoEnum._bufftooltips, buffTooltipCode);
					if (!string.IsNullOrEmpty(stringByCode))
					{
						stringByCode = SnoData.ReplaceNewlines(stringByCode);
						if (!string.IsNullOrEmpty(stringByCode))
						{
							snoPower.Icons[j].Exists = true;
							snoPower.Icons[j].TitleLocalized = stringByCode;
							snoPower.Icons[j].DescriptionLocalized = SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCode(StringListSnoEnum._bufftooltips, buffTooltipCode + "_desc"));
						}
					}
				}
				bool registerTags = true;
				for (int k = 0; k < 5; k++)
				{
					int tagCount = powersReader.ReadPackedInt32();
					for (int l = 0; l < tagCount; l++)
					{
						int tagType = powersReader.ReadByte();
						uint tagKey = powersReader.ReadUInt32();
						if (tagType != 4)
						{
							uint tagValue = powersReader.ReadUInt32();
							if (registerTags)
							{
								tagValuesByRune[k].Add(((ulong)powerSno << 32) + tagKey, (tagType, tagValue));
							}
							if (tagKey == 329472)
							{
								snoPower.NormalIconTextureId = tagValue;
							}
							if (tagKey >= 270592 && tagKey <= 270641 && tagValue != 0)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].TextureId = tagValue;
							}
							if (tagKey >= 271616 && tagKey <= 271665)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].IsHidden = tagValue == 0;
							}
							if (tagKey >= 270848 && tagKey <= 270897)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].Harmful = tagValue == 1;
							}
							if (tagKey >= 271104 && tagKey <= 271153)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].ShowDuration = tagValue == 1;
							}
							if (tagKey >= 271360 && tagKey <= 271409)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].UserCanCancel = tagValue == 1;
							}
							if (tagKey >= 271872 && tagKey <= 271921)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].MergesTooltip = tagValue == 1;
							}
							if (tagKey >= 272128 && tagKey <= 272177)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].MergesTooltipIndex = tagValue;
							}
							if (tagKey >= 272640 && tagKey <= 272671)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].ShowActiveOnSkillButton = tagValue == 1;
							}
							if (tagKey >= 274432 && tagKey <= 274463)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].ShowInBuffHolder = tagValue == 1;
							}
							if (tagKey >= 274688 && tagKey <= 274719)
							{
								snoPower.Icons[GetNumberFromTag(tagKey)].ShowDurationOnSkillButton = tagValue == 1;
							}
							if (tagKey >= 721264 && tagKey <= 721269 && snoPower.ElementalDamageTypesByRune != null)
							{
								snoPower.ElementalDamageTypesByRune[tagKey - 721264] = (int)tagValue;
							}
							if (tagKey == 327764)
							{
								snoPower.sno = tagValue;
								synergyPowers.Add(snoPower);
							}
						}
						else
						{
							int value = powersReader.ReadPackedInt32();
							if (registerTags)
							{
								tagFormulasByRune[k].Add(((ulong)powerSno << 32) + tagKey, value);
							}
						}
					}
				}
			}
		}
		foreach (SnoPower power in synergyPowers)
		{
			power.SynergyPower = GetBySno(power.sno);
		}
		string[] statLines = SnoResourceHelper.GetPowerStats().Split('\n');
		int lineIndex = 0;
		while (lineIndex < statLines.Length)
		{
			string statLine = statLines[lineIndex];
			lineIndex++;
			if (!statLine.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) && !string.IsNullOrEmpty(statLine))
			{
				string[] statColumns = statLine.Split('\t');
				SnoPower? statPower = GetBySno(uint.Parse(statColumns[0]));
				if (statPower != null)
				{
					int runeIndex = int.Parse(statColumns[1]);
					(statPower as SnoPower).HasKnownRunesValues = true;
					statPower.WeaponDamageMultipliersByRune[runeIndex] = int.Parse(statColumns[2]);
					statPower.DotSecondsByRune[runeIndex] = int.Parse(statColumns[3]);
					statPower.ResourceCostsByRune[runeIndex] = int.Parse(statColumns[4]);
					statPower.ResourceCostTypeByRune[runeIndex] = Enum.Parse<PowerResourceCostType>(statColumns[5], ignoreCase: true);
					statPower.BaseCoolDownByRune[runeIndex] = double.Parse(statColumns[6], CultureInfo.InvariantCulture);
				}
			}
		}
		statLines = SnoResourceHelper.GetPowerRuneIconOverrides().Split('\n');
		lineIndex = 0;
		while (lineIndex < statLines.Length)
		{
			string overrideLine = statLines[lineIndex];
			lineIndex++;
			if (!overrideLine.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) && !string.IsNullOrEmpty(overrideLine))
			{
				string[] overrideColumns = overrideLine.Split('\t');
				SnoPower? overridePower = GetBySno(uint.Parse(overrideColumns[0]));
				int overrideRuneIndex = int.Parse(overrideColumns[1]);
				overridePower.IconIndexes[overrideRuneIndex] = int.Parse(overrideColumns[2]);
			}
		}
	}

	private int GetNumberFromTag(uint key)
	{
		if (!SnoData.GeneralTagMapEntries.TryGetValue(key, out var value))
			throw new KeyNotFoundException($"Key {key} not found.");

		int endIndex = value.IndexOf('_', startIndex);
		if (endIndex < 0)
			throw new FormatException($"Invalid format: {value}");

		var slice = value[startIndex..endIndex];

		if (!int.TryParse(slice, out var result))
			throw new FormatException($"Invalid number: {slice}");

		return result;
	}

	private SnoPower Create(string code, string? name, string? category, uint snoId)
	{
		string? localizedDesc =
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCode(code + "_simple_desc")) ??
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCode(code + "_desc")) ??
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCode(code));

		string? englishDesc =
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCodeEnglish(code + "_simple_desc")) ??
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCodeEnglish(code + "_desc")) ??
			SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCodeEnglish(code));

		var power = new SnoPower(snoId, code, name, category, localizedDesc, englishDesc);
		snoPowersByKey[snoId] = power;
		all[code] = power;

		var runeLetters = new[] { "A", "B", "C", "D", "E" };
		var localizedRunes = new string[5];
		var englishRunes = new string[5];
		bool hasAnyRune = false;
		for (int i = 0; i < runeLetters.Length; i++) {
			string key = $"NameRune_{runeLetters[i]}#{code}";
			localizedRunes[i] = SnoData.ReplaceNewlines(SnoData.Strings.GetStringByCode(key));
			englishRunes[i] = SnoData.Strings.GetStringByCodeEnglish(key);

			if (!string.IsNullOrEmpty(localizedRunes[i])) hasAnyRune = true;
		}

		if (!hasAnyRune) {
			power.IconIndexes = iconIndexes;
			return power;
		}

		power.RuneNamesLocalized = localizedRunes;
		power.RuneNamesEnglish = englishRunes;
		power.IconIndexes = new int[6];
		power.ElementalDamageTypesByRune = new int[6];
		power.WeaponDamageMultipliersByRune = new int[6];
		power.DotSecondsByRune = new float[6];
		power.ResourceCostsByRune = new int[6];
		power.ResourceCostTypeByRune = new PowerResourceCostType[6];
		power.BaseCoolDownByRune = new double[6];
		for (int i = 0; i < 6; i++) {
			power.ElementalDamageTypesByRune[i] = -1;
			power.WeaponDamageMultipliersByRune[i] = -1;
			power.DotSecondsByRune[i] = -1f;
			power.ResourceCostsByRune[i] = -1;
			power.BaseCoolDownByRune[i] = -1.0;
		}

		switch (snoId) {
			case 135238:
				for (int i = 0; i < 6; i++) {
					power.ElementalDamageTypesByRune[i] = 5;
					power.WeaponDamageMultipliersByRune[i] = 779;
				}
				break;

			case 167355:
				for (int i = 0; i < 6; i++) {
					power.ElementalDamageTypesByRune[i] = 5;
					power.WeaponDamageMultipliersByRune[i] = 604;
				}
				break;

			case 135166:
				for (int i = 0; i < 6; i++) {
					power.ElementalDamageTypesByRune[i] = 5;
					power.WeaponDamageMultipliersByRune[i] = 790;
				}
				break;
		}
		return power;
	}
}
