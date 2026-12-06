using System;

namespace RiftAssistant.Model;

public class WitchDoctorPowerInfo
{
	private readonly Player owner;

	public Skill? AcidCloud => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 70455);

	public Skill? BigBadVoodoo => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 117402);

	public Skill? CorpseSpider => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 69866);

	public Skill? FetishArmy => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 72785);

	public Skill? Firebats => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 105963);

	public Skill? Firebomb => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 67567);

	public Skill? Gargantuan => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30624);

	public Skill? GraspOfTheDead => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 69182);

	public Skill? Haunt => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 83602);

	public Skill? Hex => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30631);

	public Skill? Horrify => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 67668);

	public Skill? LocustSwarm => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 69867);

	public Skill? MassConfusion => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 67600);

	public Skill? Piranhas => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 347265);

	public Skill? PlagueOfToads => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 106465);

	public Skill? PoisonDart => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 103181);

	public Skill? Sacrifice => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 102572);

	public Skill? SoulHarvest => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 67616);

	public Skill? SpiritBarrage => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 108506);

	public Skill? SpiritWalk => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 106237);

	public Skill? SummonZombieDog => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 102573);

	public Skill? WallOfDeath => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 134837);

	public Skill? ZombieCharger => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 74003);

	public SnoPower? BadMedicine => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 217826);

	public SnoPower? BloodRitual => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208568);

	public SnoPower? CircleOfLife => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208571);

	public SnoPower? ConfidenceRitual => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 442741);

	public SnoPower? CreepingDeath => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 340908);

	public SnoPower? FetishSycophants => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 218588);

	public SnoPower? FierceLoyalty => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208639);

	public SnoPower? GraveInjustice => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 218191);

	public SnoPower? GruesomeFeast => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208594);

	public SnoPower? JungleFortitude => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 217968);

	public SnoPower? MidnightFeast => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 340909);

	public SnoPower? PierceTheVeil => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208628);

	public SnoPower? RushOfEssence => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208565);

	public SnoPower? SpiritualAttunement => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208569);

	public SnoPower? SpiritVessel => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 218501);

	public SnoPower? SwamplandAttunement => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 340910);

	public SnoPower? TraitZombieDogSpawner => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 109560);

	public SnoPower? TribalRites => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208601);

	public SnoPower? VisionQuest => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 209041);

	public SnoPower? ZombieHandler => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208563);

	internal WitchDoctorPowerInfo(Player player)
	{
		owner = player;
	}
}
