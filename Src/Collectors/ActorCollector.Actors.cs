#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;

namespace RiftAssistant.Collectors;

internal partial class ActorCollector
{
	private static void ReadMonsterAffixes(r_ACD acd, Monster monster)
	{
		List<SnoMonsterAffix> affixSnoList = monster.AffixSnoList;
		affixSnoList?.Clear();
		SnoMonsterAffix? monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_0);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_1);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_2);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_3);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_4);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_5);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_6);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		monsterAffix = SnoData.Monsters.GetMonsterAffix(acd.monster_affix_id_7);
		if (monsterAffix != null) {
			(affixSnoList ?? (affixSnoList = new List<SnoMonsterAffix>())).Add(monsterAffix);
		}
		if (affixSnoList != null) {
			affixSnoList.Sort((SnoMonsterAffix snoMonsterAffix, SnoMonsterAffix right) => snoMonsterAffix.NameLocalized.CompareTo(right.NameLocalized));
			monster.AffixSnoList = affixSnoList;
		}
	}

	private Actor? CreateActor(uint acdid, uint annId, SnoActor snoActor, GizmoType gizmoType, uint summonerAcdId)
	{
		if (snoActor.Sno != ActorSnoEnum._a3dun_keep_bridge_switch && snoActor.Sno != ActorSnoEnum._x1_westm_bridge && snoActor.Sno != ActorSnoEnum._a3dun_keep_bridge_switch_b) {
			if (snoActor.Sno == ActorSnoEnum._a3dun_keep_bridge) {
				return null;
			}
			if (snoActor.Sno == ActorSnoEnum._caout_target_dummy) {
				return null;
			}
			if (snoActor.Sno == ActorSnoEnum._trdun_crypt_skeleton_king_throne_parts) {
				return null;
			}
			SkillEffectRule? skillEffectRule = SnoData.Actors.GetSkillEffectRule(snoActor.Sno);
			if (skillEffectRule != null) {
				if ((skillEffectRule.Type == SkillEffectType.fetish || skillEffectRule.Type == SkillEffectType.zombiedog || skillEffectRule.Type == SkillEffectType.gargantuan || skillEffectRule.Type == SkillEffectType.sentry || skillEffectRule.Type == SkillEffectType.hydra) && summonerAcdId != CoreCollector.LocalPlayer.SummonerId) {
					return null;
				}
				if (skillEffectRule.Type == SkillEffectType.blizzard) {
					int runeA = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_a, 30680u);
					int runeB = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_b, 30680u);
					int runeC = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_c, 30680u);
					int runeD = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_d, 30680u);
					int runeE = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_e, 30680u);
					if (runeA == -1 && runeB == -1 && runeC == -1 && runeD == -1 && runeE == -1) {
						return null;
					}
				}
				if (skillEffectRule.Type == SkillEffectType.meteor) {
					int runeA = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_a, 69190u);
					int runeB = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_b, 69190u);
					int runeC = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_c, 69190u);
					int runeD = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_d, 69190u);
					int runeE = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__rune_e, 69190u);
					if (runeA == -1 && runeB == -1 && runeC == -1 && runeD == -1 && runeE == -1) {
						return null;
					}
				}
				return new SkillEffect(acdid, annId, snoActor, skillEffectRule);
			}
			ActorShrineTypeInfo? actorShrineTypeInfo = SnoData.Actors.GetActorShrineTypeInfo(snoActor.Sno);
			if (actorShrineTypeInfo != null) {
				return new Shrine(acdid, annId, actorShrineTypeInfo);
			}
			if (snoActor.Kind == ActorKind.Gold) {
				uint goldAmount = Convert.ToUInt32(CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gold, 1048575u, 0.0));
				return new Actor(acdid, annId, snoActor) {
					Amount = goldAmount
				};
			}
			if (snoActor.Kind == ActorKind.QuestActivate) {
				return new MapObject(acdid, annId, snoActor) {
					SummonerId = CoreCollector.ACDCollector.ReadUIntAttribute(SnoData.Attributes.Map.Attribute__summoner_id, 1048575u, 0u)
				};
			}
			if (snoActor.Kind == ActorKind.HealthGlobe) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.PowerGlobe) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.RiftOrb) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.Stash) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.KanaiCube) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.Waypoint) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind == ActorKind.BookOfCain) {
				return new Actor(acdid, annId, snoActor);
			}
			if (snoActor.Kind != ActorKind.Portal && gizmoType != GizmoType.Portal) {
				if (snoActor.Kind == ActorKind.Chest) {
					return new MapObject(acdid, annId, snoActor);
				}
				if (snoActor.Kind == ActorKind.CursedEvent) {
					return new MapObject(acdid, annId, snoActor);
				}
				if (snoActor.Kind == ActorKind.ChestNormal) {
					return new MapObject(acdid, annId, snoActor);
				}
				if (snoActor.Kind != ActorKind.Obstacle && gizmoType != GizmoType.BreakableDoor && gizmoType != GizmoType.BreakableChest) {
					if (snoActor.Kind == ActorKind.ArmorRack) {
						return new MapObject(acdid, annId, snoActor);
					}
					if (snoActor.Kind == ActorKind.WeaponRack) {
						return new MapObject(acdid, annId, snoActor);
					}
					switch (gizmoType) {
						case GizmoType.Door:
							return new Door(acdid, annId, snoActor);
						case GizmoType.Headstone: {
								uint playerAnnId = CoreCollector.ACDCollector.ReadUIntAttribute(SnoData.Attributes.Map.Attribute__headstone_player_ann, 1048575u, 0u);
								Player? owner = Array.Find(CoreCollector.PlayerCollector.PlayerSlots, (Player player) => player.IsInGame && player.AnnId == playerAnnId);
								return new HeadStone(acdid, annId, snoActor, playerAnnId, owner);
							}
						default:
							if (snoActor.Kind == ActorKind.DeadBody) {
								return new MapObject(acdid, annId, snoActor);
							}
							if (snoActor.Kind == ActorKind.Banner) {
								return new TownBanner(acdid, annId, snoActor);
							}
							if (snoActor.Kind == ActorKind.NoWalk) {
								return new Actor(acdid, annId, snoActor);
							}
							return gizmoType switch {
								GizmoType.Chest => new MapObject(acdid, annId, snoActor),
								GizmoType.LoreChest => new MapObject(acdid, annId, snoActor),
								_ => null,
							};
					}
				}
				return new MonsterObstacle(acdid, annId, snoActor);
			}
			SnoArea? snoArea = null;
			long ptr_portal_info = CoreCollector.ACDCollector.Buffer_ACDs[CoreCollector.ACDCollector.AcdIndexCur].ptr_portal_info;
			uint targetWorldId = 0u;
			if (ptr_portal_info != 0L) {
				targetWorldId = GameWindowManager.Read<uint>(ptr_portal_info);
				uint sno = GameWindowManager.Read<uint>(ptr_portal_info + 8);
				snoArea = SnoData.Areas.GetSnoArea(sno);
			}
			Portal portal = new(acdid, annId, snoActor, snoArea, targetWorldId);
			if (snoArea != null) {
				try {
					OnPortalFound?.Invoke(this, portal);
				} catch (Exception ex) {
					Logger.LogException(ex.ToString());
				}
			}
			return portal;
		}
		return new Door(acdid, annId, snoActor);
	}

	private bool TrackSpecialActor(Actor actor)
	{
		if (actor.SnoActor.Sno == ActorSnoEnum._p1_lr_tieredrift_nephalem) {
			CoreCollector.ACDCollector.ReadAnimation(out var animation, out var _);
			if (animation == AnimSnoEnum._p1_omninpc_female_lr_tieredrift_nephalem_idle_01) {
				IdleUrshi = actor;
			}
		}
		if (actor.SnoActor.Sno == ActorSnoEnum._tyrael_heaven) {
			Tyrael = actor;
		}
		if (actor.SnoActor.Sno == ActorSnoEnum._x1_openworld_lootrunobelisk_b) {
			RiftObelisk = actor;
		}
		if ((actor.SnoActor.Sno == ActorSnoEnum._monsteraffix_arcaneenchanted_petsweep || actor.SnoActor.Sno == ActorSnoEnum._monsteraffix_arcaneenchanted_petsweep_reverse) && CoreCollector.ACDCollector.ReadAnimSno() == AnimSnoEnum._arcaneenchanteddummy_death) {
			return false;
		}
		if (actor is SkillEffect skillEffect) {
			List<SkillEffect>? effects = SkillEffectsByType.GetValueOrDefault(skillEffect.SkillEffectRule.Type);
			if (effects == null) {
				effects = new List<SkillEffect>();
				SkillEffectsByType[skillEffect.SkillEffectRule.Type] = effects;
			}
			effects.Add(skillEffect);
			return true;
		}
		if (actor is Portal portal) {
			PortalsByAnnId[portal.AnnId] = portal;
			portal.ActorAvailable = true;
			portal.ActorLastAvailable.Restart();
			return true;
		}
		if (actor is Shrine shrine) {
			shrine.IsDisabled = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Deleted_On_Server, 1048575u, 0.0) == 1.0 || actor.IsDisabledByScript;
			shrine.IsOperated = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gizmo_State, 1048575u, 0.0) == 1.0;
			CoreCollector.MarkerCollector.UpdateShrineMarker(shrine);
			Shrines.Add(shrine);
			return true;
		}
		if (actor.SnoActor.Kind == ActorKind.CursedEvent) {
			actor.IsOperated = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gizmo_State, 1048575u, 0.0) == 1.0;
			if (actor.IsOperated && actor.SnoActor.Sno == ActorSnoEnum._a1dun_leor_chest_rare_garrach && CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Chest_Open, 1048575u, 0.0) == 1.0) {
				actor.IsOperated = true;
			}
			return true;
		}
		if (actor is MonsterObstacle) {
			if (actor.Hitpoints > 0f) {
				actor.IsDisabled = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Deleted_On_Server, 1048575u, 0.0) == 1.0;
				actor.IsOperated = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gizmo_Has_Been_Operated, 1048575u, 0.0) == 1.0;
				if (!actor.IsDisabled && !actor.IsOperated) {
					return true;
				}
				return false;
			}
			actor.Hitpoints = 0f;
			return false;
		}
		if (actor is Door) {
			actor.IsDisabled = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Deleted_On_Server, 1048575u, 0.0) == 1.0 || actor.IsDisabledByScript || actor.Untargetable;
			actor.IsOperated = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__Gizmo_State, 1048575u, 0) == 1;
			if (actor.SnoActor.Sno == ActorSnoEnum._a1dunleor_interactive_door_locked_a || actor.SnoActor.Sno == ActorSnoEnum._a1dunleor_interactive_door_locked_b || actor.SnoActor.Sno == ActorSnoEnum._caout_stingingwinds_arena_bridge || actor.SnoActor.Sno == ActorSnoEnum._a4dun_spire_sigil_door_fate || actor.SnoActor.Sno == ActorSnoEnum._a1dun_leor_spike_trapdoor || actor.SnoActor.Sno == ActorSnoEnum._catapult_a3dunkeep_warmachines_snow_firing) {
				actor.IsDisabled = true;
			}
			if (!actor.IsDisabled && !actor.IsOperated) {
				Doors.Add(actor as IClickableActor);
			}
			return true;
		}
		if (actor is TownBanner) {
			TownBanner? townBanner = actor as TownBanner;
			TownBanners[townBanner.Index] = townBanner;
			townBanner.Usable = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Banner_Usable, 1048575u, 0.0) == 1.0;
		}
		if (actor is HeadStone) {
			HeadStone? headStone = actor as HeadStone;
			HeadStones.Add(headStone);
			return true;
		}
		if (actor.SnoActor.Kind == ActorKind.QuestActivate) {
			actor.IsDisabled = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Deleted_On_Server, 1048575u, 0.0) == 1.0 || actor.IsDisabledByScript || actor.Untargetable;
			actor.IsOperated = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gizmo_Has_Been_Operated, 1048575u, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Chest_Open, 1048575u, 0.0) == 1.0;
			return true;
		}
		if (actor.IsClickable) {
			actor.IsDisabled = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Deleted_On_Server, 1048575u, 0.0) == 1.0 || actor.IsDisabledByScript;
			actor.IsOperated = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Gizmo_Has_Been_Operated, 1048575u, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Chest_Open, 1048575u, 0.0) == 1.0;
		}
		return true;
	}

	internal static void EnsureSceneContext(Actor player, uint sWorldIDEncrypted, uint sSceneIDEncrypted)
	{
		if (player.WorldId != sWorldIDEncrypted || player.WorldSno == 0 || player.Scene == null || player.Scene.NavMeshId != sSceneIDEncrypted) {
			UpdateSceneContext(player, sWorldIDEncrypted, sSceneIDEncrypted);
		}
	}

	internal static void UpdateSceneContext(Actor player, uint worldId, uint sSceneIDEncrypted)
	{
		player.WorldId = worldId;
		player.WorldSno = CoreCollector.SceneCollector.GetWorldSno(player.WorldId);
		player.SnoWorld = SnoData.Worlds.GetWorld(player.WorldSno);
		player.Scene = CoreCollector.SceneCollector.GetScene(player.WorldId, sSceneIDEncrypted);
	}
}
