#nullable enable annotations
#nullable disable warnings
#define TRACE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Model;

internal sealed class Items
{
	private readonly Dictionary<uint, SnoItem> all = new Dictionary<uint, SnoItem>(3000);

	private readonly Dictionary<uint, SnoItemType> snoItemTypesByKey = new Dictionary<uint, SnoItemType>(200);

	private readonly Dictionary<string, SnoItemType> snoItemTypesByCode = new Dictionary<string, SnoItemType>(200);

	private readonly Dictionary<uint, SnoItemAffix> snoItemAffixesByKey = new Dictionary<uint, SnoItemAffix>(6000);

	private readonly Dictionary<uint, SnoItemAffixGroup> snoItemAffixGroupsByKey = new Dictionary<uint, SnoItemAffixGroup>(500);

	public IEnumerable<SnoItem> All => all.Values;

	public SnoItem? GetBySno(uint sno)
	{
		all.TryGetValue(sno, out var value);
		return value;
	}

	public SnoItemType? GetSnoItemType(uint sno)
	{
		snoItemTypesByKey.TryGetValue(sno, out var value);
		return value;
	}

	public SnoItemAffix? GetSnoItemAffix(uint sno)
	{
		snoItemAffixesByKey.TryGetValue(sno, out var value);
		return value;
	}

	public SnoItemAffixGroup? GetSnoItemAffixGroup(uint sno)
	{
		snoItemAffixGroupsByKey.TryGetValue(sno, out var value);
		return value;
	}

	public bool SnoExits(uint sno)
	{
		return all.ContainsKey(sno);
	}

	internal Items()
	{
		using (DataReader dataReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("gamebalance_item_types.bin"))))
		{
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				uint typeId = dataReader.ReadUInt32();
				string typeCode = dataReader.ReadString();
				string? stringByCode = SnoData.Strings.GetStringByCode(StringListSnoEnum._itemtypenames, typeCode);
				string? stringByCodeEnglish = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._itemtypenames, typeCode);
				uint parentTypeId = dataReader.ReadUInt32();
				SnoItemType? parentType = ((parentTypeId == 0) ? null : GetSnoItemType(parentTypeId));
				SnoItemType value = new SnoItemType(typeId, typeCode, stringByCode, stringByCodeEnglish, parentType);
				snoItemTypesByKey.Add(typeId, value);
				snoItemTypesByCode.Add(typeCode, value);
			}
		}
		using (DataReader affixReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("gamebalance_item_affixes.bin"))))
		{
			while (affixReader.Stream.Position < affixReader.Stream.Length)
			{
				uint affixId = affixReader.ReadUInt32();
				string code = string.Intern(affixReader.ReadString());
				string? affixNameLocalized = SnoData.Strings.GetStringByCode(StringListSnoEnum._affixes, code);
				string? affixNameEnglish = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._affixes, code);
				uint baseAffixId = affixReader.ReadUInt32();
				uint affixGroup1Sno = affixReader.ReadUInt32();
				uint affixGroup2Sno = affixReader.ReadUInt32();
				SnoItemAffixGroup? firstAffixGroup = null;
				SnoItemAffixGroup? secondAffixGroup = null;
				if (affixGroup1Sno != 0)
				{
					firstAffixGroup = GetSnoItemAffixGroup(affixGroup1Sno);
					if (firstAffixGroup == null)
					{
						firstAffixGroup = new SnoItemAffixGroup(affixGroup1Sno);
						snoItemAffixGroupsByKey.Add(affixGroup1Sno, firstAffixGroup);
					}
				}
				if (affixGroup2Sno != 0)
				{
					secondAffixGroup = GetSnoItemAffixGroup(affixGroup2Sno);
					if (secondAffixGroup == null)
					{
						secondAffixGroup = new SnoItemAffixGroup(affixGroup2Sno);
						snoItemAffixGroupsByKey.Add(affixGroup2Sno, secondAffixGroup);
					}
				}
				HeroClass heroClass = (HeroClass)affixReader.ReadUInt32();
				bool isMinor = affixReader.ReadBoolean();
				SnoItemAffix snoItemAffix = new SnoItemAffix(affixId, affixNameLocalized, affixNameEnglish, baseAffixId, firstAffixGroup, secondAffixGroup, heroClass, isMinor);
				snoItemAffixesByKey.Add(affixId, snoItemAffix);
				firstAffixGroup?.AddAffix(snoItemAffix);
				secondAffixGroup?.AddAffix(snoItemAffix);
				byte affixModCount = affixReader.ReadByte();
				SnoItemMod[] affixMods = new SnoItemMod[affixModCount];
				for (int i = 0; i < affixModCount; i++)
				{
					AcdAttribute attribute = SnoData.Attributes.ByIndex[affixReader.ReadPackedInt32()];
					uint modifier = affixReader.ReadUInt32();
					float minValue = affixReader.ReadSingle();
					float maxValue = affixReader.ReadSingle();
					affixMods[i] = new SnoItemMod(attribute, modifier, minValue, maxValue, snoItemAffix);
				}
				SnoItemMod[] mods = affixMods;
				snoItemAffix.Mods = mods;
			}
		}
		string[] lines = SnoResourceHelper.GetItems().Split('\n');
		int lineIndex = 0;
		while (lineIndex < lines.Length)
		{
			string line = lines[lineIndex];
			lineIndex++;
			if (line.StartsWith(" //", ignoreCase: false, CultureInfo.InvariantCulture))
			{
				line = line.Replace(" // ", "");
			}
			int commentIndex = line.IndexOf(";");
			if (commentIndex >= 0)
			{
				if (commentIndex == 0)
				{
					continue;
				}
				line = line.Substring(0, commentIndex);
			}
			if (string.IsNullOrEmpty(line))
			{
				continue;
			}
			if (line.EndsWith("\r"))
			{
				line = line.Substring(0, line.Length - 1);
			}
			string[] columns = line.Split('\t');
			uint itemSno = uint.Parse(columns[0], CultureInfo.InvariantCulture);
			ActorSnoEnum actorSnoEnum = (ActorSnoEnum)uint.Parse(columns[1], CultureInfo.InvariantCulture);
			int itemLevel = int.Parse(columns[2], CultureInfo.InvariantCulture);
			snoItemTypesByCode.TryGetValue(columns[3], out var snoItemType);
			uint baseItemSno = uint.Parse(columns[4], CultureInfo.InvariantCulture);
			uint setItemBonusesSno = uint.Parse(columns[5], CultureInfo.InvariantCulture);
			uint prefixStringSno = uint.Parse(columns[6], CultureInfo.InvariantCulture);
			uint suffixStringSno = uint.Parse(columns[7], CultureInfo.InvariantCulture);
			int stackSize = int.Parse(columns[8], CultureInfo.InvariantCulture);
			int goldPrice = int.Parse(columns[9], CultureInfo.InvariantCulture);
			int unsocketPrice = int.Parse(columns[10], CultureInfo.InvariantCulture);
			int requiredLevel = int.Parse(columns[11], CultureInfo.InvariantCulture);
			int itemWidth = int.Parse(columns[13], CultureInfo.InvariantCulture);
			int itemHeight = int.Parse(columns[14], CultureInfo.InvariantCulture);
			string itemCode = columns[15];
			string nameLocalized = SnoData.Strings.GetStringByCode(StringListSnoEnum._items, itemCode) ?? itemCode;
			if (nameLocalized.Contains("’"))
			{
				nameLocalized = nameLocalized.Replace("’", "'");
			}
			string nameEnglish = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._items, itemCode) ?? itemCode;
			string mainGroupCode = columns[17].ToLower(CultureInfo.InvariantCulture);
			ItemLocation usedLocation1 = ((columns[18] != "-" && columns[18] != "") ? ((ItemLocation)Enum.Parse(typeof(ItemLocation), columns[18], ignoreCase: true)) : ItemLocation.Floor);
			ItemLocation usedLocation2 = ((columns[19] != "-" && columns[19] != "") ? ((ItemLocation)Enum.Parse(typeof(ItemLocation), columns[19], ignoreCase: true)) : ItemLocation.Floor);
			string[] groupCodes = columns[20].ToLower(CultureInfo.InvariantCulture).Split('|');
			if (groupCodes != null && groupCodes.Length > 1)
			{
				Array.Sort(groupCodes);
			}
			int affixGroupCount = int.Parse(columns[21], CultureInfo.InvariantCulture);
			int modCount = int.Parse(columns[22], CultureInfo.InvariantCulture);
			int dropWeight = int.Parse(columns[23], CultureInfo.InvariantCulture);
			int dropSmartDemonHunter = int.Parse(columns[24], CultureInfo.InvariantCulture);
			int dropSmartBarbarian = int.Parse(columns[25], CultureInfo.InvariantCulture);
			int dropSmartWizard = int.Parse(columns[26], CultureInfo.InvariantCulture);
			int dropSmartWitchDoctor = int.Parse(columns[27], CultureInfo.InvariantCulture);
			int dropSmartMonk = int.Parse(columns[28], CultureInfo.InvariantCulture);
			int dropSmartCrusader = int.Parse(columns[29], CultureInfo.InvariantCulture);
			ItemCraftQuality craftQuality = (ItemCraftQuality)Enum.Parse(typeof(ItemCraftQuality), columns[30], ignoreCase: true);
			SnoActor? snoActor = SnoData.Actors.GetActor(actorSnoEnum);
			if (snoActor == null)
			{
				snoActor = new SnoActor(actorSnoEnum, ActorType.Invalid, ActorKind.None, isStatic: false, "dummyactor-" + itemCode, "dummyactor-" + itemCode, "dummyactor-" + itemCode);
				SnoData.Actors.snoActorsByActorSnoEnum.Add(actorSnoEnum, snoActor);
			}
			SnoItem snoItem = new SnoItem(itemSno, baseItemSno, setItemBonusesSno, snoActor, prefixStringSno, suffixStringSno, itemLevel, snoItemType, stackSize, goldPrice, unsocketPrice, requiredLevel, itemWidth, itemHeight, itemCode, nameLocalized, nameEnglish, mainGroupCode, groupCodes, usedLocation1, usedLocation2, dropWeight, dropSmartDemonHunter, dropSmartBarbarian, dropSmartWizard, dropSmartWitchDoctor, dropSmartMonk, dropSmartCrusader, craftQuality);
			all.Add(snoItem.Sno, snoItem);
			if (affixGroupCount > 0)
			{
				SnoItemAffixGroupLink[] affixGroups = new SnoItemAffixGroupLink[affixGroupCount];
				snoItem.AffixGroups = affixGroups;
				for (int j = 0; j < affixGroupCount; j++)
				{
					line = lines[lineIndex];
					lineIndex++;
					if (line.EndsWith("\r"))
					{
						line = line.Substring(0, line.Length - 1);
					}
					columns = line.Split('\t');
					uint sno = uint.Parse(columns[1], CultureInfo.InvariantCulture);
					SnoItemAffixGroup? linkedAffixGroup = GetSnoItemAffixGroup(sno);
					int groupLevel = int.Parse(columns[2], CultureInfo.InvariantCulture);
					int groupFlag = int.Parse(columns[3], CultureInfo.InvariantCulture);
					snoItem.AffixGroups[j] = new SnoItemAffixGroupLink(linkedAffixGroup, groupLevel, groupFlag);
				}
			}
			if (modCount <= 0)
			{
				continue;
			}
			SnoItemMod[] mods = new SnoItemMod[modCount];
			snoItem.Mods = mods;
			for (int k = 0; k < modCount; k++)
			{
				line = lines[lineIndex];
				lineIndex++;
				if (line.EndsWith("\r"))
				{
					line = line.Substring(0, line.Length - 1);
				}
				columns = line.Split('\t');
				string modCode = columns[1];
				AcdAttribute? attributeByCode = SnoData.Attributes.GetAttributeByCode(modCode);
				uint modModifier = uint.Parse(columns[2], CultureInfo.InvariantCulture);
				float modMin = float.Parse(columns[3], CultureInfo.InvariantCulture);
				float modMax = float.Parse(columns[4], CultureInfo.InvariantCulture);
				snoItem.Mods[k] = new SnoItemMod(attributeByCode, modModifier, modMin, modMax, null);
			}
		}
		lines = SnoResourceHelper.GetKanaiItems().Split('\n');
		lineIndex = 0;
		while (lineIndex < lines.Length)
		{
			string kanaiItemName = lines[lineIndex].Trim();
			lineIndex++;
			if (string.IsNullOrWhiteSpace(kanaiItemName))
			{
				continue;
			}
			if (kanaiItemName.EndsWith("\r"))
			{
				kanaiItemName = kanaiItemName.Substring(0, kanaiItemName.Length - 1);
			}
			if (string.IsNullOrWhiteSpace(kanaiItemName) || kanaiItemName.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture))
			{
				continue;
			}
			bool isKnownItem = false;
			foreach (SnoItem kanaiCandidate in all.Values)
			{
				if (kanaiCandidate.NameEnglish.Equals(kanaiItemName, StringComparison.InvariantCultureIgnoreCase))
				{
					_ = (kanaiCandidate as SnoItem).CanKanaiCube;
					(kanaiCandidate as SnoItem).CanKanaiCube = true;
					isKnownItem = true;
				}
			}
			if (!isKnownItem)
			{
				Trace.WriteLine("unknown item for kanai db: " + kanaiItemName);
			}
		}
		using DataReader socketedEffectReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("gamebalance_item_socketed_effects.bin")));
		while (socketedEffectReader.Stream.Position < socketedEffectReader.Stream.Length)
		{
			uint socketedItemSno = socketedEffectReader.ReadUInt32();
			uint itemTypeSno = socketedEffectReader.ReadUInt32();
			int effectModCount = socketedEffectReader.ReadPackedInt32();
			SnoItem? bySno = GetBySno(socketedItemSno);
			if (bySno.SocketedEffects == null)
			{
				bySno.SocketedEffects = new List<SnoSocketedEffect>();
			}
			SnoItemMod[] effectMods = new SnoItemMod[effectModCount];
			for (int l = 0; l < effectModCount; l++)
			{
				int index = socketedEffectReader.ReadPackedInt32();
				AcdAttribute byIndex = SnoData.Attributes.ByIndex[index];
				uint effectModModifier = socketedEffectReader.ReadUInt32();
				float effectModMin = socketedEffectReader.ReadSingle();
				float effectModMax = socketedEffectReader.ReadSingle();
				effectMods[l] = new SnoItemMod(byIndex, effectModModifier, effectModMin, effectModMax, null);
			}
			SnoSocketedEffect socketedEffect = new SnoSocketedEffect(GetSnoItemType(itemTypeSno), effectMods);
			bySno.SocketedEffects.Add(socketedEffect);
		}
	}
}
