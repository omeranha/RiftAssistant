using System;

namespace RiftAssistant.Model;

public class WizardPowerInfo
{
	private readonly Player owner;

	public Skill? ArcaneOrb => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30668);

	public Skill? ArcaneTorrent => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 134456);

	public Skill? Archon => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 134872);

	public Skill? ArchonArcaneBlast => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 167355);

	public Skill? ArchonArcaneBlastCold => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392883);

	public Skill? ArchonArcaneBlastFire => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392884);

	public Skill? ArchonArcaneBlastLightning => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392885);

	public Skill? ArchonArcaneStrike => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 135166);

	public Skill? ArchonArcaneStrikeCold => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392886);

	public Skill? ArchonArcaneStrikeFire => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392887);

	public Skill? ArchonArcaneStrikeLightning => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392888);

	public Skill? ArchonCancel => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 166616);

	public Skill? ArchonDisintegrationWave => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 135238);

	public Skill? ArchonDisintegrationWaveCold => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392889);

	public Skill? ArchonDisintegrationWaveFire => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392890);

	public Skill? ArchonDisintegrationWaveLightning => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 392891);

	public Skill? ArchonSlowTime => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 135663);

	public Skill? ArchonTeleport => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 167648);

	public Skill? BlackHole => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 243141);

	public Skill? Blizzard => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30680);

	public Skill? DiamondSkin => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 75599);

	public Skill? Disintegrate => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 91549);

	public Skill? Electrocute => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 1765);

	public Skill? EnergyArmor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 86991);

	public Skill? EnergyTwister => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 77113);

	public Skill? ExplosiveBlast => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 87525);

	public Skill? Familiar => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 99120);

	public Skill? FrostNova => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30718);

	public Skill? Hydra => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30725);

	public Skill? IceArmor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 73223);

	public Skill? MagicMissile => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30744);

	public Skill? MagicWeapon => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 76108);

	public Skill? Meteor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 69190);

	public Skill? MirrorImage => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 98027);

	public Skill? RayOfFrost => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 93395);

	public Skill? ShockPulse => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30783);

	public Skill? SlowTime => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 1769);

	public Skill? SpectralBlade => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 71548);

	public Skill? StormArmor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 74499);

	public Skill? Teleport => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 168344);

	public Skill? WaveOfForce => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 30796);

	public SnoPower? ArcaneDynamo => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208823);

	public SnoPower? AstralPresence => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208472);

	public SnoPower? Audacity => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 341540);

	public SnoPower? Blur => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208468);

	public SnoPower? ColdBlooded => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 226301);

	public SnoPower? Conflagration => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 218044);

	public SnoPower? Dominance => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 341344);

	public SnoPower? ElementalExposure => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 342326);

	public SnoPower? Evocation => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208473);

	public SnoPower? GalvanizingWard => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208541);

	public SnoPower? GlassCannon => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208471);

	public SnoPower? Illusionist => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208547);

	public SnoPower? Paralysis => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 226348);

	public SnoPower? PowerHungry => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208478);

	public SnoPower? Prodigy => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208493);

	public SnoPower? TemporalFlux => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208477);

	public SnoPower? UnstableAnomaly => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 208474);

	public SnoPower? UnwaveringWill => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 298038);

	internal WizardPowerInfo(Player player)
	{
		owner = player;
	}
}
