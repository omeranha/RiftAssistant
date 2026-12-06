using System.Collections.Generic;

namespace RiftAssistant.Model;

internal sealed class Classes
{
	public readonly Dictionary<uint, HeroClassDefinition> HeroClassesByIDX = new Dictionary<uint, HeroClassDefinition>();

	public readonly HeroClassDefinition ClassWizard;

	public readonly HeroClassDefinition ClassDemonHunter;

	public readonly HeroClassDefinition ClassBarbarian;

	public readonly HeroClassDefinition ClassWitchDoctor;

	public readonly HeroClassDefinition ClassMonk;

	public readonly HeroClassDefinition ClassCrusader;

	public readonly HeroClassDefinition ClassNecromancer;

	public readonly FollowerClass FollowerTemplar;

	public readonly FollowerClass FollowerScoundrel;

	public readonly FollowerClass FollowerEnchantress;

	private readonly Dictionary<ActorSnoEnum, FollowerClass> followerClassesByActorSnoEnum = new Dictionary<ActorSnoEnum, FollowerClass>();

	private readonly Dictionary<ActorSnoEnum, HeroClassDefinition> heroClassDefinitionsByActorSnoEnum = new Dictionary<ActorSnoEnum, HeroClassDefinition>();

	public HeroClassDefinition? GetHeroClassBySno(ActorSnoEnum sno)
	{
		heroClassDefinitionsByActorSnoEnum.TryGetValue(sno, out var value);
		return value;
	}

	public HeroClassDefinition? GetHeroClassByInternalIndex(uint index)
	{
		HeroClassesByIDX.TryGetValue(index, out var value);
		return value;
	}

	public FollowerClass? GetFollowerClass(ActorSnoEnum sno)
	{
		followerClassesByActorSnoEnum.TryGetValue(sno, out var value);
		return value;
	}

	internal Classes()
	{
		ClassWizard = AddHeroClass(HeroClass.Wizard, "wizard", "Wizard", isRanged: true, ActorSnoEnum._wizard_male, ActorSnoEnum._wizard_female, "arcane", null);
		ClassDemonHunter = AddHeroClass(HeroClass.DemonHunter, "demonhunter", "DemonHunter", isRanged: true, ActorSnoEnum._demonhunter_male, ActorSnoEnum._demonhunter_female, "hatred", "discipline");
		ClassBarbarian = AddHeroClass(HeroClass.Barbarian, "barbarian", "Barbarian", isRanged: false, ActorSnoEnum._barbarian_male, ActorSnoEnum._barbarian_female, "fury", null);
		ClassWitchDoctor = AddHeroClass(HeroClass.WitchDoctor, "witchdoctor", "WitchDoctor", isRanged: true, ActorSnoEnum._witchdoctor_male, ActorSnoEnum._witchdoctor_female, "mana", null);
		ClassMonk = AddHeroClass(HeroClass.Monk, "monk", "Monk", isRanged: false, ActorSnoEnum._monk_male, ActorSnoEnum._monk_female, "spirit", null);
		ClassCrusader = AddHeroClass(HeroClass.Crusader, "crusader", "Crusader", isRanged: false, ActorSnoEnum._x1_crusader_male, ActorSnoEnum._x1_crusader_female, "wrath", null);
		ClassNecromancer = AddHeroClass(HeroClass.Necromancer, "necromancer", "Necromancer", isRanged: true, ActorSnoEnum._p6_necro_male, ActorSnoEnum._p6_necro_female, "essence", null);
		HeroClassesByIDX.Add(0u, ClassDemonHunter);
		HeroClassesByIDX.Add(1u, ClassBarbarian);
		HeroClassesByIDX.Add(2u, ClassWizard);
		HeroClassesByIDX.Add(3u, ClassWitchDoctor);
		HeroClassesByIDX.Add(4u, ClassMonk);
		HeroClassesByIDX.Add(5u, ClassCrusader);
		HeroClassesByIDX.Add(6u, ClassNecromancer);
		FollowerTemplar = AddFollowerClass("templar", "Templar", ActorSnoEnum._hireling_templar, FollowerClassEnum.Templar);
		FollowerScoundrel = AddFollowerClass("scoundrel", "Scoundrel", ActorSnoEnum._hireling_scoundrel, FollowerClassEnum.Scoundrel);
		FollowerEnchantress = AddFollowerClass("enchantress", "Enchantress", ActorSnoEnum._hireling_enchantress, FollowerClassEnum.Enchantress);
	}

	private HeroClassDefinition AddHeroClass(HeroClass heroClass, string code, string fullCode, bool isRanged, ActorSnoEnum maleActorSno, ActorSnoEnum femaleActorSno, string primaryResourceName, string? secondaryResourceName)
	{
		string? stringByCode = SnoData.Strings.GetStringByCode(StringListSnoEnum._bnet_classes, fullCode);
		HeroClassDefinition heroClassDefinition = new HeroClassDefinition(heroClass, code, fullCode, stringByCode, isRanged, maleActorSno, femaleActorSno, primaryResourceName, secondaryResourceName);
		heroClassDefinitionsByActorSnoEnum.Add(maleActorSno, heroClassDefinition);
		heroClassDefinitionsByActorSnoEnum.Add(femaleActorSno, heroClassDefinition);
		return heroClassDefinition;
	}

	private FollowerClass AddFollowerClass(string code, string name, ActorSnoEnum actorSnoEnum, FollowerClassEnum followerClassEnum)
	{
		FollowerClass followerClass = new FollowerClass(code, name, actorSnoEnum, followerClassEnum);
		followerClassesByActorSnoEnum.Add(actorSnoEnum, followerClass);
		return followerClass;
	}
}
