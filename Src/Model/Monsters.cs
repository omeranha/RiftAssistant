#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Model;

internal sealed class Monsters
{

	private readonly Dictionary<uint, SnoMonsterAffix> snoMonsterAffixesByKey = new Dictionary<uint, SnoMonsterAffix>(100);

	private readonly Dictionary<ActorSnoEnum, SnoMonster> snoMonstersByActorSnoEnum = new Dictionary<ActorSnoEnum, SnoMonster>(3000);

	private readonly Dictionary<uint, SnoMonster> snoMonstersByKey = new Dictionary<uint, SnoMonster>(3000);

	public SnoMonster SnoMonsterObstacle { get; }

	public SnoMonster? GetMonster(ActorSnoEnum sno)
	{
		snoMonstersByActorSnoEnum.TryGetValue(sno, out var value);
		return value;
	}

	public SnoMonsterAffix? GetMonsterAffix(uint sno)
	{
		snoMonsterAffixesByKey.TryGetValue(sno, out var value);
		return value;
	}

	public SnoMonster? GetMonsterByStringId(uint stringId)
	{
		snoMonstersByKey.TryGetValue(stringId, out var value);
		return value;
	}

	internal Monsters()
	{
		byte[] fileBytes = File.ReadAllBytes(GameDataCache.PathOf("gamebalance_monster_affixes.bin"));
		HashSet<uint> hashSet = new HashSet<uint> { 484610u, 484627u, 484628u, 484629u, 484630u, 484631u, 484632u };
		using (DataReader dataReader = new DataReader(fileBytes))
		{
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				uint affixId = dataReader.ReadUInt32();
				string code = dataReader.ReadString();
				string? stringByCode = SnoData.Strings.GetStringByCode(StringListSnoEnum._monsteraffixnames, code);
				string? stringByCodeEnglish = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._monsteraffixnames, code);
				if (Enum.IsDefined(typeof(MonsterAffix), affixId))
				{
					snoMonsterAffixesByKey.Add(affixId, new SnoMonsterAffix(affixId, (MonsterAffix)affixId, stringByCode, stringByCodeEnglish));
				}
			}
		}
		string[] lines = SnoResourceHelper.GetMonsters().Split('\n');
		foreach (string line in lines)
		{
			if (!line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) && !string.IsNullOrEmpty(line))
			{
				string[] columns = line.Split('\t');
				ActorSnoEnum actorSnoEnum = (ActorSnoEnum)uint.Parse(columns[0], CultureInfo.InvariantCulture);
				uint monsterSno = uint.Parse(columns[1], CultureInfo.InvariantCulture);
				uint nameStringId = uint.Parse(columns[2], CultureInfo.InvariantCulture);
				string monsterCode = columns[3];
				MonsterPriority monsterPriority = (MonsterPriority)Enum.Parse(typeof(MonsterPriority), columns[4], ignoreCase: true);
				float riftProgression = float.Parse(columns[5], CultureInfo.InvariantCulture);
				string? stringById = SnoData.Strings.GetStringById(StringListSnoEnum._monsters, nameStringId);
				string? stringByIdEnglish = SnoData.Strings.GetStringByIdEnglish(StringListSnoEnum._monsters, nameStringId);
				if (nameStringId == 0 && hashSet.Contains(monsterSno))
				{
					stringById = SnoData.Strings.GetStringById(StringListSnoEnum._monsters, 3553387842u);
					stringByIdEnglish = SnoData.Strings.GetStringByIdEnglish(StringListSnoEnum._monsters, 3553387842u);
				}
				SnoActor? snoActor = SnoData.Actors.GetActor(actorSnoEnum);
				if (snoActor == null)
				{
					snoActor = new SnoActor(actorSnoEnum, ActorType.Invalid, ActorKind.None, isStatic: false, "dummyactor-" + monsterCode, "dummyactor-" + monsterCode, "dummyactor-" + monsterCode);
					SnoData.Actors.snoActorsByActorSnoEnum.Add(actorSnoEnum, snoActor);
				}
				bool isUnique = monsterCode.IndexOf("unique", StringComparison.InvariantCultureIgnoreCase) > -1 || monsterPriority == MonsterPriority.boss || monsterPriority == MonsterPriority.keywarden;
				SnoMonster value = new SnoMonster(snoActor, monsterSno, monsterCode, stringById, stringByIdEnglish, monsterPriority, isUnique, riftProgression);
				snoMonstersByActorSnoEnum.Add(actorSnoEnum, value);
				snoMonstersByKey[nameStringId] = value;
			}
		}
		SnoActor obstacleActor = new SnoActor((ActorSnoEnum)0u, ActorType.Invalid, ActorKind.None, isStatic: false, "dummyactor-monster-obstacle", "dummyactor-monster-obstacle", "dummyactor-monster-obstacle");
		SnoMonsterObstacle = new SnoMonster(obstacleActor, 0u, "obstacle", "obstacle", "obstacle", MonsterPriority.low, isUnique: false, 0f);
	}
}
