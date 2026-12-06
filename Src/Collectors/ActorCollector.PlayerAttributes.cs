#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Linq;

namespace RiftAssistant.Collectors;

internal partial class ActorCollector
{
	private unsafe void CollectPlayerAttributes(Player player)
	{
		if (CoreCollector.IsLoading) {
			return;
		}
		List<Skill> trackedSkills = player.SkillSlots.Where((Skill cooldownStartSkill) => cooldownStartSkill != null).Concat(new Skill[1] { player.Powers.HealthPotionSkill as Skill }).ToList();
		player.skills.Clear();
		foreach (Skill cooldownStartSkill in trackedSkills) {
			if (cooldownStartSkill.IsOnCooldown) {
				player.skills.Add(cooldownStartSkill);
			}
			cooldownStartSkill.IsOnCooldown = false;
			cooldownStartSkill.CooldownStartTick = 0;
			cooldownStartSkill.CooldownFinishTick = 0;
		}
		foreach (Buff value in player.powerSno2buff.Values) {
			(value as Buff).Active = false;
		}
		player.ParagonPointsAvailableTotal = 0;
		Array.Clear(player.ParagonPointsAvailable, 0, player.ParagonPointsAvailable.Length);
		player.CorpseResurrectionCharges = 0;
		player.CorpseResurrectionDisabled = false;
		player.ResetStats();
		float critBonusUncapped = 0f;
		float critBonusCapped = 0f;
		float damageBonusMin = 0f;
		float damageDelta = 0f;
		long paragonExpNextHigh = 0L;
		long? paragonExpNextLow = null;
		uint restExperienceHigh = 0u;
		uint restExperienceLow = 0u;
		bool hasDamageShield = false;
		float experienceBonusScalar = 0f;
		bool buffCreated = false;
		int deathCount = 0;
		player.SkillOverrideActive = false;
		bool paragonLevelRead = false;
		int count = player.attributeEntries.Count;
		for (int entryIndex = 0; entryIndex < count; entryIndex++) {
			r_AttributeEntry entry = player.attributeEntries[entryIndex];
			try {
				int attributeIndex = (int)(entry.Id & 0xFFF);
				if (attributeIndex <= 0 || attributeIndex >= SnoData.Attributes.ByIndex.Count) {
					continue;
				}
				uint modifier = entry.Id >> 12;
				AcdAttribute acdAttribute = SnoData.Attributes.ByIndex[attributeIndex];
				int rawValue = entry.quantity;
				float value = ((acdAttribute.ValueType == AttributeValueType._float) ? (*(float*)(&rawValue)) : ((float)rawValue));
				if (float.IsNaN(value)) {
					value = 0f;
				}
				switch (acdAttribute.Code) {
					case "Buff_Icon_End_Tick9":
						SetBuffTimeLeft(player, modifier, rawValue, 9, ref buffCreated);
						break;
					case "Gold_PickUp_Radius":
						player.Stats.PickupRange = (float)Math.Floor(5.5f + value);
						break;
					case "Buff_Icon_End_Tick8":
						SetBuffTimeLeft(player, modifier, rawValue, 8, ref buffCreated);
						break;
					case "Strength_Total":
						player.Stats.Strength = (float)Math.Floor(value);
						break;
					case "Damage_Dealt_Percent_Bonus":
						player.Offense.ElementalDamageBonus[modifier] = value;
						if (value > player.Offense.HighestElementalDamageBonus) {
							player.Offense.HighestElementalDamageBonus = value;
						}
						break;
					case "Health_Globe_Bonus_Health":
						player.Defense.GlobeBonusHealth = (float)Math.Round(value, 0);
						break;
					case "Alt_Experience_Next_Hi":
						paragonExpNextHigh = (uint)rawValue;
						break;
					case "Rest_Experience_Lo":
						restExperienceLow = (uint)rawValue;
						break;
					case "Highest_Hero_Solo_Rift_Level":
						player.HighestHeroSoloRiftLevel = rawValue;
						break;
					case "Gold_Find_Total":
						player.Stats.GoldFind = (float)Math.Round(value * 100f, 0);
						break;
					case "Skill_Override_Active":
						player.SkillOverrideActive = rawValue == 1;
						break;
					case "Damage_Percent_Reduction_From_Elites":
						player.Defense.DRElite = value;
						break;
					case "Buff_Icon_Count30":
						SetBuffIconCount(player, modifier, rawValue, 30, ref buffCreated);
						break;
					case "Buff_Icon_Count31":
						SetBuffIconCount(player, modifier, rawValue, 31, ref buffCreated);
						break;
					case "Highest_Solo_Rift_Level":
						player.HighestSoloRiftLevel = rawValue;
						break;
					case "Buff_Icon_Count19":
						SetBuffIconCount(player, modifier, rawValue, 19, ref buffCreated);
						break;
					case "Looping_Animation_Start_Time":
						player.LoopingAnimationStartTick = rawValue;
						break;
					case "Armor_Total":
						player.Defense.Armor = (float)Math.Floor(value);
						break;
					case "Resource_Cost_Reduction_Percent_Total":
						player.ResourceCostReductionTotal[modifier] = value;
						break;
					case "Buff_Icon_Count18":
						SetBuffIconCount(player, modifier, rawValue, 18, ref buffCreated);
						break;
					case "Resistance_Total":
						switch (modifier) {
							case 0u:
								player.Defense.ResPhysical = value;
								break;
							case 1u:
								player.Defense.ResFire = value;
								break;
							case 2u:
								player.Defense.ResLightning = value;
								break;
							case 3u:
								player.Defense.ResCold = value;
								break;
							case 4u:
								player.Defense.ResPoison = value;
								break;
							case 5u:
								player.Defense.ResArcane = value;
								break;
						}
						if (modifier <= 5 && (player.Defense.ResLowest == 0f || value < player.Defense.ResLowest)) {
							player.Defense.ResLowest = value;
						}
						break;
					case "Paragon_Bonus":
						player.ParagonBonuses[modifier] = rawValue;
						break;
					case "CrowdControl_Reduction":
						player.Defense.CCReduction = (float)Math.Round(value * 100f, 0);
						break;
					case "Damage_Bonus_Min":
						damageBonusMin = value;
						break;
					case "Buff_Icon_Count12":
						SetBuffIconCount(player, modifier, rawValue, 12, ref buffCreated);
						break;
					case "Buff_Icon_Count13":
						SetBuffIconCount(player, modifier, rawValue, 13, ref buffCreated);
						break;
					case "Dexterity_Total":
						player.Stats.Dexterity = (float)Math.Floor(value);
						break;
					case "Hitpoints_On_Kill":
						player.Defense.LifeOnKill = (float)Math.Floor(value);
						break;
					case "Buff_Icon_Count11":
						SetBuffIconCount(player, modifier, rawValue, 11, ref buffCreated);
						break;
					case "Buff_Icon_Count28":
						SetBuffIconCount(player, modifier, rawValue, 28, ref buffCreated);
						break;
					case "Buff_Icon_Count26":
						SetBuffIconCount(player, modifier, rawValue, 26, ref buffCreated);
						break;
					case "Buff_Icon_Count10":
						SetBuffIconCount(player, modifier, rawValue, 10, ref buffCreated);
						break;
					case "Buff_Icon_Count29":
						SetBuffIconCount(player, modifier, rawValue, 29, ref buffCreated);
						break;
					case "Buff_Icon_Count16":
						SetBuffIconCount(player, modifier, rawValue, 16, ref buffCreated);
						break;
					case "Buff_Icon_Count27":
						SetBuffIconCount(player, modifier, rawValue, 27, ref buffCreated);
						break;
					case "Buff_Icon_Count17":
						SetBuffIconCount(player, modifier, rawValue, 17, ref buffCreated);
						break;
					case "Buff_Icon_Count25":
						SetBuffIconCount(player, modifier, rawValue, 25, ref buffCreated);
						break;
					case "Buff_Icon_Count15":
						SetBuffIconCount(player, modifier, rawValue, 15, ref buffCreated);
						break;
					case "Buff_Icon_Count24":
						SetBuffIconCount(player, modifier, rawValue, 24, ref buffCreated);
						break;
					case "Buff_Icon_Count22":
						SetBuffIconCount(player, modifier, rawValue, 22, ref buffCreated);
						break;
					case "Buff_Icon_Count14":
						SetBuffIconCount(player, modifier, rawValue, 14, ref buffCreated);
						break;
					case "Experience_Bonus_No_Penalty":
						player.Stats.ExpOnKillNoPenalty = (float)Math.Round(value, 0);
						break;
					case "Buff_Icon_Count21":
						SetBuffIconCount(player, modifier, rawValue, 21, ref buffCreated);
						break;
					case "Buff_Icon_Count20":
						SetBuffIconCount(player, modifier, rawValue, 20, ref buffCreated);
						break;
					case "Buff_Icon_Count23":
						SetBuffIconCount(player, modifier, rawValue, 23, ref buffCreated);
						break;
					case "Vitality_Total":
						player.Stats.Vitality = (float)Math.Floor(value);
						break;
					case "Hitpoints_Max_Total":
						if (value >= 0f && player.Defense.HealthMax != value) {
							player.Defense.HealthMax = value;
						}
						break;
					case "Hitpoints_Cur":
						if (value >= 0f) {
							player.Defense.HealthCur = value;
						}
						break;
					case "Damage_Percent_Bonus_Vs_Elites":
						player.Offense.BonusToElitesBase = value;
						break;
					case "DualWield_Hand_Next":
						player.Offense.MainHandIsActive = rawValue == 1;
						break;
					case "Level":
						player.CurrentLevelNormal = (uint)rawValue;
						break;
					case "Damage_Weapon_Delta_Total_MainHand":
						if (modifier == 0) {
							player.Offense.WeaponDamageAddPhysicalMainHand = value;
						} else {
							player.Offense.WeaponDamageAddElementalMainHand += value;
						}
						break;
					case "Crit_Damage_Percent":
						player.Offense.CritDamage += (float)Math.Round(value * 100f, 0);
						break;
					case "In_Combat":
						player.InCombat = rawValue == 1;
						break;
					case "Death_Count":
						deathCount = rawValue;
						break;
					case "Hitpoints_Max_Percent_Bonus_Item":
						player.Defense.LifeBonus = (float)Math.Round(value * 100f, 0);
						break;

					case "Alt_Level":
						player.CurrentLevelParagon = (uint)rawValue;
						paragonLevelRead = true;
						break;

					case "Power_Cooldown_Start":
						if (rawValue > 0) {
							SnoPower? cooldownStartPower = SnoData.Powers.GetBySno(modifier);

							if (cooldownStartPower != null && player.Powers.GetUsedSkill(cooldownStartPower) is Skill cooldownStartSkill) {
								cooldownStartSkill.CooldownStartTick = rawValue;
							}
						}
						break;

					case "Looping_Animation_End_Time":
						player.LoopingAnimationEndTick = rawValue;
						break;

					case "Corpse_Resurrection_Charges":
						player.CorpseResurrectionCharges = rawValue;
						break;

					case "Power_Damage_Percent_Bonus":
						player.PowerDamageBonus[modifier] = value;
						break;

					case "Attacks_Per_Second_Percent_Subtotal":
						player.Offense.AttackSpeedPercent = value - 1f;
						break;

					case "Resource_Cost_Reduction_Percent_All":
						player.Stats.ResourceCostReduction = value;
						break;

					case "Buff_Icon_Start_Tick19":
						SetBuffTimeElapsed(player, modifier, rawValue, 19, ref buffCreated);
						break;

					case "Damage_Percent_All_From_Skills":
						player.Offense.WeaponDamageIncreasedBySkills = value;
						break;

					case "Buff_Icon_Start_Tick18":
						SetBuffTimeElapsed(player, modifier, rawValue, 18, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick10":
						SetBuffTimeElapsed(player, modifier, rawValue, 10, ref buffCreated);
						break;

					case "Damage_Percent_Reduction_From_Ranged":
						player.Defense.DRRanged = value;
						break;

					case "Summoner_ID":
						player.SummonerId = (uint)rawValue;
						break;

					case "Damage_Min":
						player.Offense.DamageMin = value;
						break;

					case "Movement_Scalar_Uncapped_Bonus":
						player.Stats.MoveSpeedBonus = (float)Math.Round((value - 1f) * 100f, 1);
						break;

					case "Buff_Icon_Start_Tick11":
						SetBuffTimeElapsed(player, modifier, rawValue, 11, ref buffCreated);
						break;

					case "Buff_Icon_Count8":
						SetBuffIconCount(player, modifier, rawValue, 8, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick13":
						SetBuffTimeElapsed(player, modifier, rawValue, 13, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick12":
						SetBuffTimeElapsed(player, modifier, rawValue, 12, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick15":
						SetBuffTimeElapsed(player, modifier, rawValue, 15, ref buffCreated);
						break;

					case "Buff_Icon_Count9":
						SetBuffIconCount(player, modifier, rawValue, 9, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick14":
						SetBuffTimeElapsed(player, modifier, rawValue, 14, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick16":
						SetBuffTimeElapsed(player, modifier, rawValue, 16, ref buffCreated);
						break;

					case "Attacks_Per_Second_Item_Total_OffHand":
						player.Offense.WeaponSpeedOffHand = value;
						break;

					case "Skill_Override":
						if (modifier <= 5) {
							Skill overriddenSkill = player.SkillSlots[modifier];

							if (overriddenSkill != null) {
								overriddenSkill.OverrideSnoPower = ((rawValue != -1)
									? SnoData.Powers.GetBySno((uint)rawValue)
									: null);
							}
						}
						break;

					case "Buff_Icon_Count0":
						SetBuffIconCount(player, modifier, rawValue, 0, ref buffCreated);
						break;
					case "Resource_Regen_Total":
						value = (float)Math.Round(value, 2);
						switch (modifier) {
							case 0u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWitchDoctor) {
									player.Stats.ResourceRegMana = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 1u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWizard) {
									player.Stats.ResourceRegArcane = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 2u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassBarbarian) {
									player.Stats.ResourceRegFury = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 3u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassMonk) {
									player.Stats.ResourceRegSpirit = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 5u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceRegHatred = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 6u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceRegDiscipline = value;
									player.Stats.ResourceRegSec = value;
								}
								break;
							case 7u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassCrusader) {
									player.Stats.ResourceRegWrath = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 8u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassNecromancer) {
									player.Stats.ResourceRegEssence = value;
									player.Stats.ResourceRegPri = value;
								}
								break;
							case 4u:
								break;
						}
						break;
					case "Buff_Icon_Start_Tick17":
						SetBuffTimeElapsed(player, modifier, rawValue, 17, ref buffCreated);
						break;

					case "Buff_Icon_Count2":
						SetBuffIconCount(player, modifier, rawValue, 2, ref buffCreated);
						break;

					case "Skill_From_Item":
						if (rawValue == 1) {
							SnoPower? itemSkillPower = SnoData.Powers.GetBySno(modifier);

							if (itemSkillPower != null) {
								player.UsedPassives.Add(itemSkillPower);
							}
						}
						break;

					case "Buff_Icon_Count1":
						SetBuffIconCount(player, modifier, rawValue, 1, ref buffCreated);
						break;

					case "Buff_Icon_Count5":
						SetBuffIconCount(player, modifier, rawValue, 5, ref buffCreated);
						break;

					case "Buff_Icon_Count4":
						SetBuffIconCount(player, modifier, rawValue, 4, ref buffCreated);
						break;

					case "Buff_Icon_Count3":
						SetBuffIconCount(player, modifier, rawValue, 3, ref buffCreated);
						break;

					case "Rest_Experience_Bonus_Percent":
						player.BonusPoolPercent = value * 100f;
						break;

					case "Buff_Icon_Count7":
						SetBuffIconCount(player, modifier, rawValue, 7, ref buffCreated);
						break;

					case "Buff_Icon_Count6":
						SetBuffIconCount(player, modifier, rawValue, 6, ref buffCreated);
						break;

					case "Crit_Percent_Bonus_Capped":
						critBonusCapped = value;
						break;

					case "Experience_Next_Lo":
						break;

					case "Paragon_Bonus_Points_Available":
						if (modifier < 4) {
							player.ParagonPointsAvailable[modifier] = rawValue;
							player.ParagonPointsAvailableTotal += rawValue;
						}
						break;

					case "Buff_Icon_Start_Tick9":
						SetBuffTimeElapsed(player, modifier, rawValue, 9, ref buffCreated);
						break;

					case "Stunned":
						player.Powers.Stunned = rawValue == 1;
						break;

					case "Damage_Weapon_Min_Total_MainHand":
						if (modifier == 0) {
							player.Offense.WeaponDamageMinPhysicalMainHand += value;
						} else {
							player.Offense.WeaponDamageMinElementalMainHand += value;
						}
						break;

					case "Damage_Percent_Reduction_From_Type":
						if (modifier <= 5) {
							player.Defense.DamageReductionFromType[modifier] = value;
						}
						break;

					case "Frozen":
						player.Powers.Frozen = rawValue == 1;
						break;

					case "Buff_Icon_Start_Tick8":
						SetBuffTimeElapsed(player, modifier, rawValue, 8, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick3":
						SetBuffTimeElapsed(player, modifier, rawValue, 3, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick0":
						SetBuffTimeElapsed(player, modifier, rawValue, 0, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick1":
						SetBuffTimeElapsed(player, modifier, rawValue, 1, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick5":
						SetBuffTimeElapsed(player, modifier, rawValue, 5, ref buffCreated);
						break;

					case "Movement_Scalar_Total":
						player.Stats.MoveSpeed = (float)Math.Round((value - 1f) * 100f, 1);
						break;

					case "Buff_Icon_Start_Tick2":
						SetBuffTimeElapsed(player, modifier, rawValue, 2, ref buffCreated);
						break;

					case "Experience_Next_Hi":
						break;

					case "Buff_Icon_Start_Tick4":
						SetBuffTimeElapsed(player, modifier, rawValue, 4, ref buffCreated);
						break;

					case "Thorns_Fixed":
						player.Defense.Thorns = (float)Math.Round(value, 0);
						break;

					case "Buff_Icon_Start_Tick6":
						SetBuffTimeElapsed(player, modifier, rawValue, 6, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick7":
						SetBuffTimeElapsed(player, modifier, rawValue, 7, ref buffCreated);
						break;

					case "Crit_Percent_Bonus_Uncapped":
						critBonusUncapped = value;
						break;

					case "Level_Cap":
						player.CurrentLevelNormalCap = (uint)rawValue;
						break;

					case "Damage_Shield":
						hasDamageShield = rawValue == 1;
						break;
					case "Resource_Cur":
						switch (modifier) {
							case 0u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWitchDoctor) {
									player.Stats.ResourceCurMana = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 1u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWizard) {
									player.Stats.ResourceCurArcane = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 2u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassBarbarian) {
									player.Stats.ResourceCurFury = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 3u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassMonk) {
									player.Stats.ResourceCurSpirit = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 5u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceCurHatred = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 6u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceCurDiscipline = value;
									player.Stats.ResourceCurSec = value;
								}
								break;
							case 7u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassCrusader) {
									player.Stats.ResourceCurWrath = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 8u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassNecromancer) {
									player.Stats.ResourceCurEssence = value;
									player.Stats.ResourceCurPri = value;
								}
								break;
							case 4u:
								break;
						}
						break;
					case "Buff_Icon_End_Tick22":
						SetBuffTimeLeft(player, modifier, rawValue, 22, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick21":
						SetBuffTimeLeft(player, modifier, rawValue, 21, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick20":
						SetBuffTimeLeft(player, modifier, rawValue, 20, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick24":
						SetBuffTimeLeft(player, modifier, rawValue, 24, ref buffCreated);
						break;

					case "Damage_Percent_Reduction_From_Melee":
						player.Defense.DRMelee = value;
						break;

					case "Buff_Icon_End_Tick23":
						SetBuffTimeLeft(player, modifier, rawValue, 23, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick26":
						SetBuffTimeLeft(player, modifier, rawValue, 26, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick31":
						SetBuffTimeLeft(player, modifier, rawValue, 31, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick25":
						SetBuffTimeLeft(player, modifier, rawValue, 25, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick27":
						SetBuffTimeLeft(player, modifier, rawValue, 27, ref buffCreated);
						break;

					case "Magic_Find_Total":
						player.Stats.MagicFind = (float)Math.Round(value * 100f, 0);
						break;

					case "Buff_Icon_End_Tick30":
						SetBuffTimeLeft(player, modifier, rawValue, 30, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick19":
						SetBuffTimeLeft(player, modifier, rawValue, 19, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick29":
						SetBuffTimeLeft(player, modifier, rawValue, 29, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick28":
						SetBuffTimeLeft(player, modifier, rawValue, 28, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick18":
						SetBuffTimeLeft(player, modifier, rawValue, 18, ref buffCreated);
						break;

					case "Damage_Type_Cost_Reduction_Percent":
						player.DamageTypeCostReduction[modifier] = value;
						break;

					case "Backpack_Slots":
						player.InventorySpaceTotal = rawValue;
						break;

					case "Participating_In_Tiered_Loot_Run":
						player.InGreaterRift = rawValue == 1;
						break;

					case "Damage_Weapon_Min_Total_OffHand":
						if (modifier == 0) {
							player.Offense.WeaponDamageMinPhysicalOffHand += value;
						} else {
							player.Offense.WeaponDamageMinElementalOffHand += value;
						}
						break;

					case "Experience_Bonus":
						player.Stats.ExpOnKill = (float)Math.Round(value, 0);
						break;

					case "Crit_Percent_Base":
						player.Offense.CritBase = value;
						break;

					case "Buff_Icon_End_Tick11":
						SetBuffTimeLeft(player, modifier, rawValue, 11, ref buffCreated);
						break;

					case "Damage_Weapon_Delta_Total_OffHand":
						if (modifier == 0) {
							player.Offense.WeaponDamageAddPhysicalOffHand = value;
						} else {
							player.Offense.WeaponDamageAddElementalOffHand += value;
						}
						break;

					case "Buff_Icon_End_Tick13":
						SetBuffTimeLeft(player, modifier, rawValue, 13, ref buffCreated);
						break;

					case "Experience_Bonus_Percent_Total":
						player.Stats.ExperiencePercentBonus = value;
						break;

					case "Buff_Icon_End_Tick10":
						SetBuffTimeLeft(player, modifier, rawValue, 10, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick14":
						SetBuffTimeLeft(player, modifier, rawValue, 14, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick15":
						SetBuffTimeLeft(player, modifier, rawValue, 15, ref buffCreated);
						break;

					case "Buff_Icon_End_Tick12":
						SetBuffTimeLeft(player, modifier, rawValue, 12, ref buffCreated);
						break;

					case "Damage_Shield_Amount":
						player.Defense.CurShield = value;
						break;

					case "Attacks_Per_Second_Item_Total_MainHand":
						player.Offense.WeaponSpeedMainHand = value;
						break;

					case "Buff_Icon_End_Tick17":
						SetBuffTimeLeft(player, modifier, rawValue, 17, ref buffCreated);
						break;

					case "Shared_Stash_Slots":
						player.SharedStashSlots = rawValue;
						break;

					case "Skill_Charges":
						player.SkillCharges[modifier] = rawValue;
						break;

					case "Buff_Icon_End_Tick16":
						SetBuffTimeLeft(player, modifier, rawValue, 16, ref buffCreated);
						break;

					case "Hitpoints_On_Hit":
						player.Defense.LifeOnHit = (float)Math.Floor(value);
						break;

					case "Power_Cooldown_Reduction_Percent_All":
						if (modifier == 1048575) {
							player.Stats.CooldownReduction = value;
						} else {
							player.PowerCooldownReductionPercent[modifier] = rawValue;
						}
						break;

					case "Damage_Delta":
						damageDelta = value;
						break;

					case "Buff_Icon_Start_Tick20":
						SetBuffTimeElapsed(player, modifier, rawValue, 20, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick21":
						SetBuffTimeElapsed(player, modifier, rawValue, 21, ref buffCreated);
						break;

					case "Experience_Bonus_Percent_Super_Scalar_Total":
						experienceBonusScalar = value;
						break;

					case "Buff_Icon_Start_Tick23":
						SetBuffTimeElapsed(player, modifier, rawValue, 23, ref buffCreated);
						break;

					case "In_Tiered_Loot_Run_Level":
						player.InGreaterRiftRank = (uint)(rawValue + 1);
						break;

					case "Intelligence_Total":
						player.Stats.Intelligence = (float)Math.Floor(value);
						break;

					case "Buff_Icon_Start_Tick25":
						SetBuffTimeElapsed(player, modifier, rawValue, 25, ref buffCreated);
						break;

					case "Damage_Reduction_Total":
						player.Defense.DamageReduction = (float)Math.Round(value * 100f, 0);
						break;

					case "Buff_Icon_Start_Tick22":
						SetBuffTimeElapsed(player, modifier, rawValue, 22, ref buffCreated);
						break;

					case "IsRooted":
						player.Powers.Rooted = rawValue == 1;
						break;

					case "Buff_Icon_Start_Tick27":
						SetBuffTimeElapsed(player, modifier, rawValue, 27, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick24":
						SetBuffTimeElapsed(player, modifier, rawValue, 24, ref buffCreated);
						break;

					case "Class_Damage_Reduction_Percent":
						player.Defense.DRClass = value;
						break;

					case "Buff_Icon_Start_Tick29":
						SetBuffTimeElapsed(player, modifier, rawValue, 29, ref buffCreated);
						break;

					case "Buff_Icon_Start_Tick26":
						SetBuffTimeElapsed(player, modifier, rawValue, 26, ref buffCreated);
						break;

					case "Corpse_Resurrection_Disabled":
						player.CorpseResurrectionDisabled = rawValue == 1;
						break;

					case "Hitpoints_Regen_Per_Second_Total":
						player.Defense.LifeRegen = value;
						break;

					case "Buff_Icon_Start_Tick28":
						SetBuffTimeElapsed(player, modifier, rawValue, 28, ref buffCreated);
						break;

					case "Rest_Experience_Hi":
						restExperienceHigh = (uint)rawValue;
						break;

					case "Power_Resource_Reduction":
						player.PowerResourceReduction[modifier] = rawValue;
						break;

					case "Splash_Damage_Effect_Percent":
						player.Offense.AreaDamageBonus = (float)Math.Round(value * 100f, 1);
						break;

					case "Power_Cooldown":
						if (rawValue > 0) {
							SnoPower? cooldownPower = SnoData.Powers.GetBySno(modifier);

							if (cooldownPower != null && player.Powers.GetUsedSkill(cooldownPower) is Skill cooldownSkill) {
								cooldownSkill.CooldownFinishTick = rawValue;
							}
						}
						break;
					case "Resource_Max_Total":
						switch (modifier) {
							case 0u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWitchDoctor) {
									player.Stats.ResourceMaxMana = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 1u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassWizard) {
									player.Stats.ResourceMaxArcane = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 2u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassBarbarian) {
									player.Stats.ResourceMaxFury = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 3u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassMonk) {
									player.Stats.ResourceMaxSpirit = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 5u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceMaxHatred = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 6u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
									player.Stats.ResourceMaxDiscipline = value;
									player.Stats.ResourceMaxSec = value;
								}
								break;
							case 7u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassCrusader) {
									player.Stats.ResourceMaxWrath = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 8u:
								if (player.HeroClassDefinition == SnoData.Classes.ClassNecromancer) {
									player.Stats.ResourceMaxEssence = value;
									player.Stats.ResourceMaxPri = value;
								}
								break;
							case 4u:
								break;
						}
						break;
					case "Alt_Experience_Next_Lo":
						paragonExpNextLow = (uint)rawValue;
						break;
					case "Buff_Icon_Start_Tick31":
						SetBuffTimeElapsed(player, modifier, rawValue, 31, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick2":
						SetBuffTimeLeft(player, modifier, rawValue, 2, ref buffCreated);
						break;
					case "Buff_Icon_Start_Tick30":
						SetBuffTimeElapsed(player, modifier, rawValue, 30, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick1":
						SetBuffTimeLeft(player, modifier, rawValue, 1, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick0":
						SetBuffTimeLeft(player, modifier, rawValue, 0, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick3":
						SetBuffTimeLeft(player, modifier, rawValue, 3, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick7":
						SetBuffTimeLeft(player, modifier, rawValue, 7, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick6":
						SetBuffTimeLeft(player, modifier, rawValue, 6, ref buffCreated);
						break;
					case "Item_Power_Passive":
						player.ItemPassivePowers[modifier] = value;
						break;
					case "Attacks_Per_Second_Bonus":
						player.Offense.AttackSpeedBonus = value;
						break;
					case "Buff_Icon_End_Tick5":
						SetBuffTimeLeft(player, modifier, rawValue, 5, ref buffCreated);
						break;
					case "Buff_Icon_End_Tick4":
						SetBuffTimeLeft(player, modifier, rawValue, 4, ref buffCreated);
						break;
				}
			} catch {
			}
		}
		if (!hasDamageShield) {
			player.Defense.CurShield = 0f;
		}
		if (!player.SkillOverrideActive) {
			Skill[] skillSlots = player.SkillSlots;
			foreach (Skill slotSkill in skillSlots) {
				if (slotSkill != null) {
					slotSkill.OverrideSnoPower = null;
				}
			}
		}
		if (player.HeroClassDefinition == SnoData.Classes.ClassBarbarian || player.HeroClassDefinition == SnoData.Classes.ClassCrusader) {
			player.Stats.MainStat = player.Stats.Strength;
		}
		if (player.HeroClassDefinition == SnoData.Classes.ClassMonk || player.HeroClassDefinition == SnoData.Classes.ClassDemonHunter) {
			player.Stats.MainStat = player.Stats.Dexterity;
		}
		if (player.HeroClassDefinition == SnoData.Classes.ClassWitchDoctor || player.HeroClassDefinition == SnoData.Classes.ClassWizard || player.HeroClassDefinition == SnoData.Classes.ClassNecromancer) {
			player.Stats.MainStat = player.Stats.Intelligence;
		}
		if (player.Powers.BuffIsActive(Core.Controller.Sno.SnoPowers.WitchDoctor_Passive_PierceTheVeil.Sno)) {
			player.Stats.ResourceCostReduction = 1f - 1.3f * (1f - player.Stats.ResourceCostReduction);
		}
		if (player.Powers.BuffIsActive(Core.Controller.Sno.SnoPowers.WitchDoctor_Passive_BloodRitual.Sno)) {
			player.Stats.ResourceCostReduction = 1f - 0.8f * (1f - player.Stats.ResourceCostReduction);
		}
		Buff? buff = player.Powers.GetBuff(Core.Controller.Sno.SnoPowers.Necromancer_Devour.Sno);
		if (buff != null && buff.Active && buff != null && buff.IconCounts[2] > 0) {
			player.Stats.ResourceCostReduction = 1f - (1f - (float)buff.IconCounts[2] * 0.02f) * (1f - player.Stats.ResourceCostReduction);
		}
		if (player.Powers.BuffIsActive(Core.Controller.Sno.SnoPowers.Necromancer_LandOfTheDead.Sno, 3)) {
			player.Stats.ResourceCostReduction = 1f;
		}
		if (player.Defense.HealthCur == 0f && !player.IsDead) {
			player.LastDied.Restart();
		}
		player.IsDead = player.Defense.HealthCur == 0f;
		if (player.IsDead) {
			CoreCollector.PlayerCollector.AnyPlayerDead = true;
			if (!player.IsMe) {
				CoreCollector.PlayerCollector.OtherPlayerDead = true;
			}
		}
		if (deathCount != player.DeathCount) {
			if (player.Defense.HealthCur <= 0f && deathCount > player.DeathCount && player.IsMe) {
				deathCount++;
				foreach (StatTracker tracker in CoreCollector.Trackers) {
					tracker.Death++;
				}
			}
			player.DeathCount = deathCount;
		}
		player.Defense.HealthPct = ((!(player.Defense.HealthMax > 0f) || player.Defense.HealthCur <= 0f) ? 0f : (player.Defense.HealthCur / player.Defense.HealthMax * 100f));
		player.Offense.DamageMax = player.Offense.DamageMin + damageDelta;
		player.Offense.DamageMin += damageBonusMin;
		player.Stats.ResourcePctArcane = ((!(player.Stats.ResourceMaxArcane > 0f) || player.Stats.ResourceCurArcane <= 0f) ? 0f : (player.Stats.ResourceCurArcane / player.Stats.ResourceMaxArcane * 100f));
		player.Stats.ResourcePctSpirit = ((!(player.Stats.ResourceMaxSpirit > 0f) || player.Stats.ResourceCurSpirit <= 0f) ? 0f : (player.Stats.ResourceCurSpirit / player.Stats.ResourceMaxSpirit * 100f));
		player.Stats.ResourcePctDiscipline = ((!(player.Stats.ResourceMaxDiscipline > 0f) || player.Stats.ResourceCurDiscipline <= 0f) ? 0f : (player.Stats.ResourceCurDiscipline / player.Stats.ResourceMaxDiscipline * 100f));
		player.Stats.ResourcePctFury = ((!(player.Stats.ResourceMaxFury > 0f) || player.Stats.ResourceCurFury <= 0f) ? 0f : (player.Stats.ResourceCurFury / player.Stats.ResourceMaxFury * 100f));
		player.Stats.ResourcePctHatred = ((!(player.Stats.ResourceMaxHatred > 0f) || player.Stats.ResourceCurHatred <= 0f) ? 0f : (player.Stats.ResourceCurHatred / player.Stats.ResourceMaxHatred * 100f));
		player.Stats.ResourcePctMana = ((!(player.Stats.ResourceMaxMana > 0f) || player.Stats.ResourceCurMana <= 0f) ? 0f : (player.Stats.ResourceCurMana / player.Stats.ResourceMaxMana * 100f));
		player.Stats.ResourcePctWrath = ((!(player.Stats.ResourceMaxWrath > 0f) || player.Stats.ResourceCurWrath <= 0f) ? 0f : (player.Stats.ResourceCurWrath / player.Stats.ResourceMaxWrath * 100f));
		player.Stats.ResourcePctEssence = ((!(player.Stats.ResourceMaxEssence > 0f) || player.Stats.ResourceCurEssence <= 0f) ? 0f : (player.Stats.ResourceCurEssence / player.Stats.ResourceMaxEssence * 100f));
		player.Stats.ResourcePctPri = ((!(player.Stats.ResourceMaxPri > 0f) || player.Stats.ResourceCurPri <= 0f) ? 0f : (player.Stats.ResourceCurPri / player.Stats.ResourceMaxPri * 100f));
		player.Stats.ResourcePctSec = ((!(player.Stats.ResourceMaxSec > 0f) || player.Stats.ResourceCurSec <= 0f) ? 0f : (player.Stats.ResourceCurSec / player.Stats.ResourceMaxSec * 100f));
		player.Offense.CriticalHitChance = (player.Offense.CritBase + critBonusUncapped + critBonusCapped) * 100f;
		if (player.Offense.WeaponDamageMinPhysicalOffHand == 0f && player.Offense.WeaponDamageMinElementalOffHand == 0f) {
			player.Offense.WeaponSpeedOffHand = 0f;
		}
		player.Offense.AttackSpeedMainHand = (player.Offense.WeaponSpeedMainHand + player.Offense.AttackSpeedBonus) * (1f + player.Offense.AttackSpeedPercent);
		if (player.Offense.WeaponSpeedOffHand > 0f) {
			player.Offense.AttackSpeedOffHand = (player.Offense.WeaponSpeedOffHand + player.Offense.AttackSpeedBonus) * (1f + player.Offense.AttackSpeedPercent);
			player.Offense.AttackSpeed = (player.Offense.MainHandIsActive ? player.Offense.AttackSpeedMainHand : player.Offense.AttackSpeedOffHand);
		} else {
			player.Offense.AttackSpeed = player.Offense.AttackSpeedMainHand;
		}
		bool hasTaskerAndTheo = player.Powers.BuffIsActive(Core.Controller.Sno.SnoPowers.TaskerandTheo.Sno);
		player.Offense.AttackSpeedPets = (hasTaskerAndTheo ? (player.Offense.AttackSpeed * (1f + player.ItemPassivePowers.GetValueOrDefault(318731u))) : player.Offense.AttackSpeed);
		player.Defense.ResAverage = (player.Defense.ResPhysical + player.Defense.ResFire + player.Defense.ResLightning + player.Defense.ResCold + player.Defense.ResPoison + player.Defense.ResArcane) / 6f;
		player.Defense.AverageDamageReductionFromType = 0f;
		for (int typeIndex = 0; typeIndex < player.Defense.DamageReductionFromType.Length; typeIndex++) {
			player.Defense.AverageDamageReductionFromType += player.Defense.DamageReductionFromType[typeIndex];
		}
		player.Defense.AverageDamageReductionFromType /= player.Defense.DamageReductionFromType.Length;
		float currentLevelNormal = player.CurrentLevelNormal;
		player.Defense.drArmor = ((player.Defense.Armor > 0f) ? (player.Defense.Armor / (player.Defense.Armor + currentLevelNormal * 50f)) : 0f);
		player.Defense.drResist = ((player.Defense.ResAverage > 0f) ? (player.Defense.ResAverage / (player.Defense.ResAverage + currentLevelNormal * 5f)) : 0f);
		float damageTakenFactor = (1f - player.Defense.drArmor) * (1f - player.Defense.drResist) * (1f - player.Defense.DRClass) * (1f - player.Defense.DRElite);
		if (player.Defense.AverageDamageReductionFromType > 0f) {
			damageTakenFactor *= 1f - player.Defense.AverageDamageReductionFromType;
		}
		if (player.UsedPassives.Any((SnoPower snoPower) => snoPower.Sno == 217968)) {
			damageTakenFactor *= 0.85f;
		}
		Skill? epiphany = player.Powers.UsedMonkPowers.Epiphany;
		if (epiphany != null && epiphany.BuffIsActive && epiphany.Rune == 0) {
			damageTakenFactor *= 0.5f;
		}
		Buff? shrineBuff = player.Powers.GetBuff(Core.Controller.Sno.SnoPowers.Generic_ShrineDesecratedBlessed.Sno);
		if (shrineBuff != null && shrineBuff.Active) {
			damageTakenFactor *= 0.75f;
		}
		shrineBuff = player.Powers.GetBuff(Core.Controller.Sno.SnoPowers.Generic_ShrinePowerBlessed.Sno);
		if (shrineBuff != null && shrineBuff.Active) {
			damageTakenFactor *= 0.75f;
		}
		shrineBuff = player.Powers.GetBuff(Core.Controller.Sno.SnoPowers.SpiritGuards.Sno);
		if (shrineBuff != null && shrineBuff.IconCounts[1] >= 1) {
			damageTakenFactor *= 0.6f;
		}
		shrineBuff = player.Powers.GetBuff(Core.Controller.Sno.SnoPowers.Barbarian_IgnorePain.Sno);
		if (shrineBuff != null && shrineBuff.Active) {
			damageTakenFactor *= 0.5f;
		}
		shrineBuff = player.Powers.GetBuff("P4_ItemPassive_Unique_Ring_014");
		if (shrineBuff != null && shrineBuff.Active) {
			int ancientCount = 0;
			foreach (Item equipped in CoreCollector.ItemCollector.Items.Values) {
				if (equipped.Location >= ItemLocation.Head && equipped.Location <= ItemLocation.Neck && equipped.AncientRank > 0) {
					ancientCount++;
				}
			}
			if (ancientCount > 0) {
				float ancientBonus = ancientCount;
				player.Offense.PlainDamageBonuses.Add((shrineBuff.SnoPower, ancientBonus));
			}
		}
		Skill? callOfTheAncients = CoreCollector.LocalPlayer.Powers.UsedBarbarianPowers.CallOfTheAncients;
		if (callOfTheAncients != null && callOfTheAncients.BuffIsActive && callOfTheAncients.Rune == 4) {
			damageTakenFactor *= 0.5f;
		}
		player.Defense.drCombined = 1f - damageTakenFactor;
		float effectiveHealth = ((player.Defense.drCombined != 1f) ? (player.Defense.HealthMax / (1f - player.Defense.drCombined)) : 0f);
		player.Defense.EhpCur = ((player.Defense.drCombined != 1f) ? (player.Defense.HealthCur / (1f - player.Defense.drCombined)) : 0f);
		if (player.Defense.EhpMax != effectiveHealth) {
			player.Defense.EhpMax = effectiveHealth;
		}
		player.Stats.ExperiencePercentBonus *= 100f;
		if (experienceBonusScalar > 0f) {
			player.Stats.ExperiencePercentBonus *= experienceBonusScalar;
		}
		if (player.CurrentLevelParagon + 1 >= SnoData.Experience.ParagonTableTotal.Length) {
			player.CurrentLevelParagon = 0u;
		}
		player.HasHeroLevel = player.CurrentLevelNormal != 0;
		if (CoreCollector.LocalPlayer.SnoArea != null && paragonLevelRead && player.HasHeroLevel) {
			bool resetParagonExperience = player.CurrentLevelNormal != player.CurrentLevelNormalCap || paragonExpNextHigh == uint.MaxValue || !paragonExpNextLow.HasValue || (paragonExpNextHigh <= 0 && !(paragonExpNextLow > 0L));
			if (resetParagonExperience) {
				player.ParagonExpAtLevelStart = 0L;
				player.ParagonExpToNextLevel = 0L;
				player.ParagonExpInThisLevel = 0L;
				player.ParagonTotalExpPrevious = 0L;
				player.ParagonTotalExp = 0L;
				player.ParagonTotalExpDebounced.ForceSet(0L);
				player.CurrentLevelParagonDouble = 0.0;
			} else {
				long paragonExpAtLevelStart = SnoData.Experience.ParagonTableTotal[player.CurrentLevelParagon];
				long paragonExpForLevel = SnoData.Experience.ParagonExpLevel[player.CurrentLevelParagon + 1];
				long paragonExpToNextLevel = (paragonExpNextHigh << 32) + paragonExpNextLow.Value;
				long paragonExpInLevel = paragonExpForLevel - paragonExpToNextLevel;
				long paragonTotalExp = paragonExpAtLevelStart + paragonExpInLevel;
				if (paragonExpInLevel >= 0 && paragonExpForLevel >= 0) {
					player.ParagonTotalExpDebounced.Value = paragonTotalExp;
					if (player.ParagonTotalExpDebounced.Value == paragonTotalExp && player.ParagonTotalExp != paragonTotalExp) {
						player.ParagonExpAtLevelStart = paragonExpAtLevelStart;
						player.ParagonExpToNextLevel = paragonExpForLevel;
						player.ParagonExpInThisLevel = paragonExpInLevel;
						player.ParagonTotalExp = paragonTotalExp;
						player.CurrentLevelParagonDouble = (double)player.CurrentLevelParagon + ((paragonExpForLevel > 0) ? ((double)paragonExpInLevel / (double)paragonExpForLevel) : 0.0);
					}
				}
			}
		}
		player.BonusPoolRemaining = (long)(((ulong)restExperienceHigh << 32) + restExperienceLow);
		foreach (Skill slotSkill in trackedSkills) {
			slotSkill.IsOnCooldown = slotSkill.CooldownStartTick > 0 && slotSkill.CooldownStartTick <= CoreCollector.D3Memory.GameTick && slotSkill.CooldownFinishTick > CoreCollector.D3Memory.GameTick;
			if (slotSkill.IsOnCooldown && !player.skills.Contains(slotSkill) && slotSkill.CurrentSnoPower != null) {
				try {
					CoreCollector.OnCooldown?.Invoke(player, slotSkill);
				} catch (Exception ex) {
					Logger.LogException(ex.ToString());
				}
			}
		}
		for (int skillIndex = 0; skillIndex < player.skills.Count; skillIndex++) {
			Skill playerSkill = player.skills[skillIndex];
			if (!playerSkill.IsOnCooldown && playerSkill.CurrentSnoPower != null) {
				try {
					CoreCollector.OnTrueCooldown?.Invoke(player, playerSkill);
				} catch (Exception ex) {
					Logger.LogException(ex.ToString());
				}
			}
		}
		float mainHandPhysicalAverage = player.Offense.WeaponDamageMinPhysicalMainHand + player.Offense.WeaponDamageAddPhysicalMainHand / 2f;
		float mainHandElementalAverage = player.Offense.WeaponDamageMinElementalMainHand + player.Offense.WeaponDamageAddElementalMainHand / 2f;
		player.Offense.WeaponBaseDamageMinAmainHand = player.Offense.WeaponDamageMinPhysicalMainHand + player.Offense.WeaponDamageMinElementalMainHand;
		player.Offense.WeaponBaseDamageMaxAmainHand = player.Offense.WeaponDamageMinPhysicalMainHand + player.Offense.WeaponDamageAddPhysicalMainHand + player.Offense.WeaponDamageMinElementalMainHand + player.Offense.WeaponDamageAddElementalMainHand;
		player.Offense.WeaponBaseDamageMinBmainHand = player.Offense.WeaponDamageMinPhysicalMainHand + player.Offense.DamageMin + player.Offense.WeaponDamageMinElementalMainHand;
		player.Offense.WeaponBaseDamageMaxBmainHand = player.Offense.WeaponDamageMinPhysicalMainHand + player.Offense.WeaponDamageAddPhysicalMainHand + player.Offense.DamageMax + player.Offense.WeaponDamageMinElementalMainHand + player.Offense.WeaponDamageAddElementalMainHand;
		float offHandPhysicalAverage = player.Offense.WeaponDamageMinPhysicalOffHand + player.Offense.WeaponDamageAddPhysicalOffHand / 2f;
		float offHandElementalAverage = player.Offense.WeaponDamageMinElementalOffHand + player.Offense.WeaponDamageAddElementalOffHand / 2f;
		player.Offense.WeaponBaseDamageMinAoffHand = player.Offense.WeaponDamageMinPhysicalOffHand + player.Offense.WeaponDamageMinElementalOffHand;
		player.Offense.WeaponBaseDamageMaxAoffHand = player.Offense.WeaponDamageMinPhysicalOffHand + player.Offense.WeaponDamageAddPhysicalOffHand + player.Offense.WeaponDamageMinElementalOffHand + player.Offense.WeaponDamageAddElementalOffHand;
		player.Offense.WeaponBaseDamageMinBoffHand = player.Offense.WeaponDamageMinPhysicalOffHand + player.Offense.DamageMin + player.Offense.WeaponDamageMinElementalOffHand;
		player.Offense.WeaponBaseDamageMaxBoffHand = player.Offense.WeaponDamageMinPhysicalOffHand + player.Offense.WeaponDamageAddPhysicalOffHand + player.Offense.DamageMax + player.Offense.WeaponDamageMinElementalOffHand + player.Offense.WeaponDamageAddElementalOffHand;
		float mainHandDamage = (mainHandPhysicalAverage + (player.Offense.DamageMin + player.Offense.DamageMax) / 2f + mainHandElementalAverage) * (1f + player.Offense.CriticalHitChance / 100f * player.Offense.CritDamage / 100f) * (1f + player.Stats.MainStat / 100f) * (1f + player.Offense.WeaponDamageIncreasedBySkills);
		player.Offense.WeaponDamageMainHand = (float)Math.Round(mainHandDamage, 2, MidpointRounding.ToEven);
		player.Offense.SheetDpsMainHand = mainHandDamage * player.Offense.AttackSpeedMainHand;
		if (player.Offense.AttackSpeedOffHand > 0f) {
			float offHandDamage = (offHandPhysicalAverage + (player.Offense.DamageMin + player.Offense.DamageMax) / 2f + offHandElementalAverage) * (1f + player.Offense.CriticalHitChance / 100f * player.Offense.CritDamage / 100f) * (1f + player.Stats.MainStat / 100f) * (1f + player.Offense.WeaponDamageIncreasedBySkills);
			player.Offense.WeaponDamageSecondHand = (float)Math.Round(offHandDamage, 2, MidpointRounding.ToEven);
			player.Offense.SheetDpsOffHand = offHandDamage * player.Offense.AttackSpeedOffHand;
			player.Offense.SheetDps = (mainHandDamage + offHandDamage) / 2f * (player.Offense.AttackSpeedMainHand + player.Offense.AttackSpeedOffHand) / 2f;
		} else {
			player.Offense.SheetDps = player.Offense.SheetDpsMainHand;
		}
		player.LifePerSecondWithLifeOnHit = player.Defense.LifeOnHit * player.Offense.AttackSpeed + player.Defense.LifeRegen;
	}

	internal static void SetBuffIconCount(Player player, uint sno, int iconCounts, int iconIndex, ref bool buffCreated)
	{
		Buff? buff = player.Powers.GetBuff(sno) as Buff;
		if (buff == null) {
			SnoPower? power = SnoData.Powers.GetBySno(sno);
			if (power == null) {
				return;
			}
			buff = new Buff(player, power);
			player.powerSno2buff.Add(sno, buff);
			player.buffsByKey[power.Code] = buff;
			buffCreated = true;
		}
		buff.IconCounts[iconIndex] = iconCounts;
		if (iconCounts > 0) {
			buff.Active = true;
			buff.FirstActive.Start();
			buff.LastActive.Restart();
		}
	}

	internal static void SetBuffTimeElapsed(Player player, uint sno, int startTick, int iconIndex, ref bool buffCreated)
	{
		double seconds = ((startTick > 0) ? ((double)(CoreCollector.D3Memory.GameTick - startTick) / 60.0) : 0.0);
		Buff? buff = player.Powers.GetBuff(sno);
		if (buff == null) {
			SnoPower? power = SnoData.Powers.GetBySno(sno);
			if (power == null) {
				return;
			}
			buff = new Buff(player, power);
			player.powerSno2buff.Add(sno, buff);
			player.buffsByKey[power.Code] = buff;
			buffCreated = true;
		}
		buff.TimeElapsedSeconds[iconIndex] = seconds;
	}

	internal static void SetBuffTimeLeft(Player player, uint sno, int endTick, int iconIndex, ref bool buffCreated)
	{
		double seconds = ((endTick > 0) ? ((double)(endTick - CoreCollector.D3Memory.GameTick) / 60.0) : 0.0);
		Buff? buff = player.Powers.GetBuff(sno);
		if (buff == null) {
			SnoPower? power = SnoData.Powers.GetBySno(sno);
			if (power == null) {
				return;
			}
			buff = new Buff(player, power);
			player.powerSno2buff.Add(sno, buff);
			player.buffsByKey[power.Code] = buff;
			buffCreated = true;
		}
		buff.TimeLeftSeconds[iconIndex] = seconds;
	}
}
