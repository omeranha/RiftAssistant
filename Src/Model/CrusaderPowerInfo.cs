using System;

namespace RiftAssistant.Model;

public class CrusaderPowerInfo
{
	private readonly Player owner;

	public Skill? AkaratsChampion => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 269032);

	public Skill? BlessedHammer => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 266766);

	public Skill? BlessedShield => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 266951);

	public Skill? Bombardment => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 284876);

	public Skill? Condemn => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 266627);

	public Skill? Consecration => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 273941);

	public Skill? CrushingResolve => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 267818);

	public Skill? FallingSword => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 239137);

	public Skill? FistOfTheHeavens => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 239218);

	public Skill? HeavensFury => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 316014);

	public Skill? IronSkin => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 291804);

	public Skill? Judgment => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 267600);

	public Skill? Justice => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 325216);

	public Skill? LawsOfHope => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 342279);

	public Skill? LawsOfJustice => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 342280);

	public Skill? LawsOfValor => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 342281);

	public Skill? Phalanx => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 330729);

	public Skill? Provoke => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 290545);

	public Skill? Punish => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 285903);

	public Skill? ShieldBash => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 353492);

	public Skill? ShieldGlare => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 268530);

	public Skill? Slash => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 289243);

	public Skill? Smite => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 286510);

	public Skill? SteedCharge => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 243853);

	public Skill? SweepAttack => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 239042);

	public SnoPower? Blunt => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 348773);

	public SnoPower? DivineFortress => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 356176);

	public SnoPower? Fanaticism => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 357269);

	public SnoPower? Fervor => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 357218);

	public SnoPower? Finery => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 311629);

	public SnoPower? HeavenlyStrength => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 286177);

	public SnoPower? HoldYourGround => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 302500);

	public SnoPower? HolyCause => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310804);

	public SnoPower? Indestructible => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 309830);

	public SnoPower? Insurmountable => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310640);

	public SnoPower? IronMaiden => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310783);

	public SnoPower? LongArmOfTheLaw => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310678);

	public SnoPower? LordCommander => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 348741);

	public SnoPower? Renewal => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 356173);

	public SnoPower? Righteousness => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 356147);

	public SnoPower? ToweringShield => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 356052);

	public SnoPower? Vigilant => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310626);

	public SnoPower? Wrathful => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 310775);

	internal CrusaderPowerInfo(Player player)
	{
		owner = player;
	}
}
