using System;

namespace RiftAssistant.Model;

public class NecromancerPowerInfo
{
	private readonly Player owner;

	public Skill? ArmyOfTheDead => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 460358);

	public Skill? BloodRush => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 454090);

	public Skill? BoneArmor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 466857);

	public Skill? BoneSpear => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 451490);

	public Skill? BoneSpikes => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462147);

	public Skill? BoneSpirit => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 464896);

	public Skill? CommandGolem => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 451537);

	public Skill? CommandSkeletons => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 453801);

	public Skill? CorpseExplosion => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 454174);

	public Skill? CorpseLance => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 461650);

	public Skill? DeathNova => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462243);

	public Skill? Decrepify => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 451491);

	public Skill? Devour => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 460757);

	public Skill? Frailty => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 460870);

	public Skill? GrimScythe => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462198);

	public Skill? LandOfTheDead => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 465839);

	public Skill? Leech => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462255);

	public Skill? Revive => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462239);

	public Skill? Simulacrum => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 465350);

	public Skill? SiphonBlood => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 453563);

	public Skill? SkeletalMage => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 462089);

	public SnoPower? AberrantAnimator => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472949);

	public SnoPower? BloodForBlood => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465821);

	public SnoPower? BloodIsPower => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465037);

	public SnoPower? BonePrison => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472965);

	public SnoPower? CommanderOfTheRisenDead => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472962);

	public SnoPower? DarkReaping => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 470812);

	public SnoPower? DecrepifyPassiveEffect => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 471738);

	public SnoPower? DrawLife => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465264);

	public SnoPower? EternalTorment => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472795);

	public SnoPower? ExtendedServitude => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 464994);

	public SnoPower? FinalService => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465952);

	public SnoPower? FrailtyPassiveEffect => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 471845);

	public SnoPower? FueledByDeath => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465917);

	public SnoPower? GrislyTribute => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 473019);

	public SnoPower? LeechPassiveEffect => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 471869);

	public SnoPower? LifeFromDeath => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 465703);

	public SnoPower? OverwhelmingEssence => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 470764);

	public SnoPower? RathmasShield => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472910);

	public SnoPower? RigorMortis => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 466415);

	public SnoPower? Serration => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472905);

	public SnoPower? SpreadingMalediction => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 472220);

	public SnoPower? StandAlone => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 470725);

	public SnoPower? SwiftHarvesting => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 470805);

	internal NecromancerPowerInfo(Player player)
	{
		owner = player;
	}
}
