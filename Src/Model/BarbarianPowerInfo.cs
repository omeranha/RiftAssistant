using System;

namespace RiftAssistant.Model;

public class BarbarianPowerInfo
{
	private readonly Player owner;

	public Skill? AncientSpear => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 377453);

	public Skill? Avalanche => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 353447);

	public Skill? Bash => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79242);

	public Skill? BattleRage => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79076);

	public Skill? CallOfTheAncients => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 80049);

	public Skill? Cleave => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 80263);

	public Skill? Earthquake => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 98878);

	public Skill? Frenzy => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 78548);

	public Skill? FuriousCharge => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 97435);

	public Skill? GroundStomp => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79446);

	public Skill? HammerOfTheAncients => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 80028);

	public Skill? IgnorePain => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79528);

	public Skill? Leap => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 93409);

	public Skill? Overpower => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 159169);

	public Skill? Rend => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 70472);

	public Skill? Revenge => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 109342);

	public Skill? SeismicSlam => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 86989);

	public Skill? Sprint => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 78551);

	public Skill? ThreateningShout => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79077);

	public Skill? WarCry => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 375483);

	public Skill? WeaponThrow => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 377452);

	public Skill? Whirlwind => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 96296);

	public Skill? WrathOfTheBerserker => Array.Find(owner.SkillSlots, (Skill skill) => skill != null && skill.CurrentSnoPower?.Sno == 79607);

	public SnoPower? Animosity => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205228);

	public SnoPower? BerserkerRage => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205187);

	public SnoPower? Bloodthirst => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205217);

	public SnoPower? BoonOfBulKathos => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 204603);

	public SnoPower? Brawler => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205133);

	public SnoPower? EarthenMight => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 361661);

	public SnoPower? InspiringPresence => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205546);

	public SnoPower? Juggernaut => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205707);

	public SnoPower? NervesOfSteel => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 217819);

	public SnoPower? NoEscape => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 204725);

	public SnoPower? PoundOfFlesh => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205205);

	public SnoPower? Rampage => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 296572);

	public SnoPower? Relentless => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205398);

	public SnoPower? Ruthless => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205175);

	public SnoPower? Superstition => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205491);

	public SnoPower? SwordAndBoard => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 340877);

	public SnoPower? ToughAsNails => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205848);

	public SnoPower? Unforgiving => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 205300);

	public SnoPower? WeaponsMaster => owner.UsedPassives.Find((SnoPower snoPower) => snoPower.Sno == 206147);

	internal BarbarianPowerInfo(Player player)
	{
		owner = player;
	}
}
