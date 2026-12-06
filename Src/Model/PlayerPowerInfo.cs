using System.Collections.Generic;
using System.Linq;

namespace RiftAssistant.Model;

public class PlayerPowerInfo
{
	private readonly Player owner;

	private Skill healthPotionSkill = null!;

	public Skill HealthPotionSkill => healthPotionSkill ?? (healthPotionSkill = new Skill(owner, SnoData.Powers.GetBySno(30211u), byte.MaxValue, ActionKey.Heal));

	public IEnumerable<Skill> CurrentSkills => owner.SkillSlots.Where((Skill skill) => skill?.CurrentSnoPower != null);

	public IEnumerable<Skill> UsedSkills => owner.SkillSlots.Where((Skill skill) => skill != null);

	public IEnumerable<SnoPower> UsedPassives => owner.UsedPassives;

	public Skill[] SkillSlots => owner.SkillSlots;

	public SnoPower[] PassiveSlots => owner.PassiveSnoPowers;

	public bool SkillOverrideActive => owner.SkillOverrideActive;

	public IEnumerable<Buff> AllBuffs => owner.powerSno2buff.Values;

	public bool Frozen { get; set; }

	public bool Rooted { get; set; }

	public bool Stunned { get; set; }

	public bool CantMove
	{
		get
		{
			if (!Frozen && !Rooted)
			{
				return Stunned;
			}
			return true;
		}
	}

	public BarbarianPowerInfo UsedBarbarianPowers { get; }

	public CrusaderPowerInfo UsedCrusaderPowers { get; }

	public DemonHunterPowerInfo UsedDemonHunterPowers { get; }

	public MonkPowerInfo UsedMonkPowers { get; }

	public NecromancerPowerInfo UsedNecromancerPowers { get; }

	public WitchDoctorPowerInfo UsedWitchDoctorPowers { get; }

	public WizardPowerInfo UsedWizardPowers { get; }

	public LegendaryPowerInfo UsedLegendaryPowers { get; }

	public LegendaryGemInfo UsedLegendaryGems { get; }

	public PlayerPowerInfo(Player player)
	{
		owner = player;
		UsedBarbarianPowers = new BarbarianPowerInfo(player);
		UsedCrusaderPowers = new CrusaderPowerInfo(player);
		UsedDemonHunterPowers = new DemonHunterPowerInfo(player);
		UsedMonkPowers = new MonkPowerInfo(player);
		UsedNecromancerPowers = new NecromancerPowerInfo(player);
		UsedWitchDoctorPowers = new WitchDoctorPowerInfo(player);
		UsedWizardPowers = new WizardPowerInfo(player);
		UsedLegendaryPowers = new LegendaryPowerInfo(player);
		UsedLegendaryGems = new LegendaryGemInfo(player);
	}

	public Skill? GetUsedSkill(SnoPower snoPower)
	{
		if (snoPower == null)
		{
			return null;
		}
		if (snoPower == HealthPotionSkill.SnoPower)
		{
			return HealthPotionSkill;
		}
		Skill[] skillSlots = owner.SkillSlots;
		int slotIndex = 0;
		Skill skill;
		while (true)
		{
			if (slotIndex < skillSlots.Length)
			{
				skill = skillSlots[slotIndex];
				if (skill != null && skill.CurrentSnoPower == snoPower)
				{
					break;
				}
				slotIndex++;
				continue;
			}
			return null;
		}
		return skill;
	}

	public Buff? GetBuff(string code)
	{
		owner.buffsByKey.TryGetValue(code, out var value);
		return value;
	}

	public Buff? GetBuff(uint sno)
	{
		owner.powerSno2buff.TryGetValue(sno, out var value);
		return value;
	}

	public bool BuffIsActive(uint sno)
	{
		if (!owner.powerSno2buff.TryGetValue(sno, out var value))
		{
			return false;
		}
		return value.Active;
	}

	public bool BuffIsActive(uint sno, int iconIndex)
	{
		if (!owner.powerSno2buff.TryGetValue(sno, out var value))
		{
			return false;
		}
		if (value.Active && (iconIndex == -1 || value.IconCounts[iconIndex] >= 1))
		{
			return true;
		}
		return false;
	}
}
