#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;


namespace RiftAssistant.Collectors;

internal partial class ActorCollector
{
	private readonly Dictionary<uint, Actor> actorsByAcdId = new Dictionary<uint, Actor>(1000);


	private Stopwatch fullMonsterReadTimer = new();

	public FollowerClass? CurrentFollower;

	public List<Monster> Monsters = new List<Monster>();

	public List<Monster> AliveMonsters = new List<Monster>();

	public List<MonsterPack> MonsterPacks = new List<MonsterPack>();

	internal readonly PerSecCounter MonsterHitpointDecrease = new();

	public List<Actor> AllActors = new List<Actor>(1000);

	public Monster? SelectedMonster1 { get; private set; }

	public Monster? SelectedMonster2 { get; private set; }

	public Actor? SelectedActor { get; private set; }

	public EventHandler OnActorsCollected { get; set; }

	public EventHandler<Monster> onMonsterKilled { get; set; }

	public EventHandler<Portal> OnPortalFound { get; set; }

	public bool[] KeywardenKilledInAct { get; } = new bool[5];

	public int LastKilledKeywardenAct { get; internal set; }

	public int AttackableMonstersOnScreen { get; private set; }

	public bool IsEliteNearby { get; private set; }

	public bool IsEliteOnScreen { get; private set; }

	public MonsterPriority MaxPriorityOnScreen { get; private set; }

	public bool IsGoblinOnScreen { get; private set; }

	public Dictionary<SkillEffectType, List<SkillEffect>> SkillEffectsByType { get; } = new Dictionary<SkillEffectType, List<SkillEffect>>();

	public Dictionary<uint, Portal> PortalsByAnnId { get; } = new Dictionary<uint, Portal>();

	public List<Shrine> Shrines { get; } = new List<Shrine>();

	public List<HeadStone> HeadStones { get; } = new List<HeadStone>();

	public List<IClickableActor> Doors { get; } = new List<IClickableActor>();

	public TownBanner[] TownBanners { get; } = new TownBanner[4];

	public Actor? IdleUrshi { get; private set; }

	public Actor? Tyrael { get; private set; }

	public Actor? RiftObelisk { get; private set; }

	public WorldCoordinate KeywardenCoordinate { get; internal set; }

	public int KeywardenAct { get; internal set; }

	internal r_Actor[] BufferActors { get; private set; }

	internal void ClearActors()
	{
		actorsByAcdId.Clear();
	}

	internal void ClearMonsters()
	{
		Monsters.Clear();
		AliveMonsters.Clear();
	}

	internal void ResetCollections(bool clearPortals)
	{
		AllActors.Clear();
		Monsters.Clear();
		AliveMonsters.Clear();
		foreach (List<SkillEffect> effects in SkillEffectsByType.Values) {
			effects.Clear();
		}
		if (clearPortals) {
			PortalsByAnnId.Clear();
		}
		Shrines.Clear();
		Doors.Clear();
		HeadStones.Clear();
		for (int i = 0; i < TownBanners.Length; i++) {
			TownBanners[i] = null;
		}
		CurrentFollower = null;
		IdleUrshi = null;
		RiftObelisk = null;
		Tyrael = null;
	}

	internal unsafe bool Collect()
	{
		bool readFullMonsterStats = fullMonsterReadTimer.Elapsed.TotalMilliseconds >= 100.0;
		if (readFullMonsterStats) {
			fullMonsterReadTimer.Restart();
		}
		ResetCollections(clearPortals: false);
		AttackableMonstersOnScreen = 0;
		IsEliteNearby = false;
		IsEliteOnScreen = false;
		MaxPriorityOnScreen = MonsterPriority.none;
		IsGoblinOnScreen = false;
		int remainingActors = CoreCollector.D3Memory.ActorContainer.MaxIndex + 1;
		if (BufferActors == null || BufferActors.Length <= CoreCollector.D3Memory.ActorContainer.MaxIndex) {
			BufferActors = new r_Actor[remainingActors];
		}
		int bufferOffset = 0;
		for (int i = 0; i < CoreCollector.D3Memory.ActorContainer.BlockCount; i++) {
			long blockPointer = CoreCollector.D3Memory.ActorContainer.BlockPointers[i];
			int blockActorCount = Math.Min(CoreCollector.D3Memory.ActorContainer.BlocksItemCapacity, remainingActors);
			GameWindowManager.ReadIntoArray(blockPointer, BufferActors, bufferOffset, blockActorCount);
			remainingActors -= blockActorCount;
			bufferOffset += blockActorCount;
		}
		foreach (Portal portal in PortalsByAnnId.Values) {
			portal.ActorAvailable = false;
		}
		SelectedMonster1 = null;
		SelectedMonster2 = null;
		SelectedActor = null;
		double monsterHealthLost = 0.0;
		int missingAcdCount = 0;
		for (int j = 0; j <= CoreCollector.D3Memory.ActorContainer.MaxIndex; j++) {
			fixed (r_Actor* ptr = &BufferActors[j]) {
				uint actorId = ptr->ActorId;
				if (actorId == uint.MaxValue) {
					continue;
				}
				uint acdid = ptr->AcdIdEncrypted;
				if (acdid == uint.MaxValue) {
					Actor? killedActor = actorsByAcdId.GetValueOrDefault(actorId);
					if (killedActor == null || !(killedActor is Monster { CurHealth: > 0.0 } killedMonster)) {
						continue;
					}
					killedMonster.CurHealth = 0.0;
					foreach (StatTracker tracker in CoreCollector.Trackers) {
						tracker.MonsterKill++;
					}
					if (killedMonster.IsElite) {
						foreach (StatTracker tracker in CoreCollector.Trackers) {
							tracker.EliteKill++;
						}
					}
					if (killedMonster.Pack != null) {
						if (killedMonster.Pack is MonsterPack previousPack) {
							previousPack.UnknownMonstersByMaxHealth.Remove(killedMonster.MaxHealth);
							previousPack.AliveMonstersByMaxHealth.Remove(killedMonster.MaxHealth);
							previousPack.KilledMonstersByMaxHealth[killedMonster.MaxHealth] = killedMonster;
						}
					}
					if (CoreCollector.LocalPlayer.SnoArea != null) {
						SnoMonster killedSnoMonster = killedMonster.SnoMonster;
						if (killedSnoMonster != null && killedSnoMonster.Priority == MonsterPriority.keywarden) {
							LastKilledKeywardenAct = CoreCollector.LocalPlayer.SnoArea.Act;
							KeywardenKilledInAct[CoreCollector.LocalPlayer.SnoArea.Act - 1] = true;
						}
					}
					try {
						onMonsterKilled?.Invoke(this, killedMonster);
					} catch (Exception ex) {
						Logger.LogException(ex.ToString());
					}
					continue;
				}
				if (!CoreCollector.ACDCollector.SetIndexFromAcdId(acdid)) {
					missingAcdCount++;
					continue;
				}
				r_ACD acd = CoreCollector.ACDCollector.Buffer_ACDs[CoreCollector.ACDCollector.AcdIndexCur];
				uint actorSnoEncrypted = acd.ActorSnoEncrypted;
				if (actorSnoEncrypted == uint.MaxValue) {
					continue;
				}
				ActorSnoEnum actorSnoEnum = (ActorSnoEnum)actorSnoEncrypted;
				uint annId = acd.AnnId;
				if (annId == uint.MaxValue) {
					continue;
				}
				Actor? actor = actorsByAcdId.GetValueOrDefault(actorId);
				SnoActor? snoActor;
				if (actor == null) {
					snoActor = SnoData.Actors.GetActor(actorSnoEnum);
					if (snoActor == null) {
						continue;
					}
				} else {
					if (actor.AcdId != acdid) {
						actor.SetAcdId(acdid);
					}
					snoActor = actor.SnoActor;
					if (snoActor.Sno != actorSnoEnum) {
						actor = null;
						actorsByAcdId.Remove(actorId);
						snoActor = SnoData.Actors.GetActor(actorSnoEnum);
						if (snoActor == null) {
							continue;
						}
					}
				}
				if (!CoreCollector.ACDCollector.EnsureAttributeMap()) {
					continue;
				}
				if (snoActor.Kind == ActorKind.Follower) {
					if (actorSnoEnum == SnoData.Classes.FollowerEnchantress.ActorSno) {
						CurrentFollower = SnoData.Classes.FollowerEnchantress;
					}
					if (actorSnoEnum == SnoData.Classes.FollowerScoundrel.ActorSno) {
						CurrentFollower = SnoData.Classes.FollowerScoundrel;
					}
					if (actorSnoEnum == SnoData.Classes.FollowerTemplar.ActorSno) {
						CurrentFollower = SnoData.Classes.FollowerTemplar;
					}
				}
				uint sSceneID_Encrypted;
				uint sWorldID_Encrypted;
				if (snoActor.Kind == ActorKind.Player) {
					if (!(Array.Find(CoreCollector.PlayerCollector.PlayerSlots, (Player player0) => player0.AcdId == acdid) is Player player)) {
						continue;
					}
					player.attributeEntries.Clear();
					CoreCollector.ACDCollector.ReadAttributeEntries(player.attributeEntries);
					if (player.AcdId == uint.MaxValue) {
						player.ResetActor();
						break;
					}
					player.AnnId = acd.AnnId;
					player.CoordinateKnown = true;
					CoreCollector.ACDCollector.ReadAnimation(out var animation, out var animationState);
					player.Animation = animation;
					player.AnimationState = animationState;
					player.SnoActor = snoActor;
					player.IsSelected = ptr->IsSelected != uint.MaxValue;
					if (player.IsSelected) {
						SelectedActor = player;
					}
					sSceneID_Encrypted = acd.SSceneID_Encrypted;
					sWorldID_Encrypted = acd.SWorldID_Encrypted;
					if (player.IsMe && player.FloorCoordinate.IsValid && player.WorldId == sWorldID_Encrypted && !player.IsInTown && animationState != AcdAnimationState.Invalid) {
						float walkedYards = player.FloorCoordinate.XYZDistanceTo(ptr->BottomX, ptr->BottomY, ptr->BottomZ);
						if (walkedYards > 0f && walkedYards < 60f) {
							foreach (StatTracker tracker in CoreCollector.Trackers) {
								tracker.WalkYards += walkedYards;
							}
						}
					}
					player.CollisionCoordinate.Set(ptr->CollisionX, ptr->CollisionY, ptr->CollisionZ);
					player.FloorCoordinate.Set(ptr->BottomX, ptr->BottomY, ptr->BottomZ);
					EnsureSceneContext(player, sWorldID_Encrypted, sSceneID_Encrypted);
					player.RadiusScaled = acd.CollisionRadius;
					player.RadiusBottom = ptr->BottomRadius;
					player.UpdateDistances();
					CollectPlayerAttributes(player);
					AllActors.Add(player);
					actorsByAcdId.Remove(actorId);
					continue;
				}
				bool isMonster = false;
				Monster? monster = null;
				SnoMonster? snoMonster = null;
				if (actor == null) {
					snoMonster = SnoData.Monsters.GetMonster(actorSnoEnum);
					if (snoMonster != null) {
						isMonster = snoMonster.Priority != MonsterPriority.none;
					}
				} else if (isMonster = actor is Monster && !(actor is MonsterObstacle)) {
					monster = actor as Monster;
					snoMonster = monster.SnoMonster;
				}
				bool isHostile = true;
				if (isMonster && snoActor.Sno != ActorSnoEnum._x1_adria_boss && snoActor.Sno != ActorSnoEnum._x1_templarnpc_camp_bounty) {
					if (CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__Is_NPC, 1048575u, 0) == 1) {
						isHostile = false;
					}
					if (CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__Pet_Type, 1048575u) > 0) {
						isHostile = false;
					}
					int teamId = CoreCollector.ACDCollector.ReadIntAttribute(SnoData.Attributes.Map.Attribute__TeamID, 1048575u);
					if (teamId == 2 || teamId == 1) {
						isHostile = false;
					}
				}
				if (!isMonster) {
					bool canMove = actor == null || !(actor?.SnoActor.IsStatic ?? false);
					uint summonerAcdId = CoreCollector.ACDCollector.ReadUIntAttribute(SnoData.Attributes.Map.Attribute__summoned_by_acdid, 1048575u, 0u);
					if (actor == null) {
						actor = CreateActor(gizmoType: (GizmoType)acd.GizmoType, acdid: acdid, annId: annId, snoActor: snoActor, summonerAcdId: summonerAcdId) ?? new Actor(acdid, annId, snoActor);
						actor.CreatedAtInGameTick = ptr->CreationTick;
						actorsByAcdId[actorId] = actor;
					}
					actor.GizmoType = (GizmoType)acd.GizmoType;
					actor.SummonerAcdDynamicId = summonerAcdId;
					actor.Untargetable = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Untargetable, 1048575u, 0.0) == 1.0;
					actor.IsDisabledByScript = CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__gizmo_disabled_by_script, 1048575u, 0.0) == 1.0;
					actor.attributeEntries.Clear();
					CoreCollector.ACDCollector.ReadAttributeEntries(actor.attributeEntries);
					if (canMove) {
						actor.CollisionCoordinate.Set(ptr->CollisionX, ptr->CollisionY, ptr->CollisionZ);
						actor.FloorCoordinate.Set(ptr->BottomX, ptr->BottomY, ptr->BottomZ);
						sSceneID_Encrypted = acd.SSceneID_Encrypted;
						sWorldID_Encrypted = acd.SWorldID_Encrypted;
						EnsureSceneContext(actor, sWorldID_Encrypted, sSceneID_Encrypted);
						actor.RadiusScaled = acd.CollisionRadius;
						actor.RadiusBottom = ptr->BottomRadius;
					}
					actor.UpdateDistances();
					actor.Hitpoints = acd.HitPoints;
					actor.IsSelected = ptr->IsSelected != uint.MaxValue;
					if (actor.IsSelected) {
						SelectedActor = actor;
					}
					if (TrackSpecialActor(actor)) {
						AllActors.Add(actor);
					}
					continue;
				}
				bool readFullStats = readFullMonsterStats || monster == null;
				if (monster != null && (monster.IsElite || monster.SnoMonster.Priority >= MonsterPriority.keywarden)) {
					readFullStats = true;
				}
				double maxHealth = (readFullStats ? CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Hitpoints_Max_Total, 1048575u, 0.0) : monster.MaxHealth);
				double currentHealth = (readFullStats ? CoreCollector.ACDCollector.ReadDoubleAttribute(SnoData.Attributes.Map.Attribute__Hitpoints_Cur, 1048575u, 1.0) : monster.CurHealth);
				if (currentHealth < 0.3) {
					if (monster != null && monster.CurHealth > 0.0) {
						monsterHealthLost += monster.CurHealth;
						monster.CurHealth = 0.0;
						foreach (StatTracker tracker in CoreCollector.Trackers) {
							tracker.MonsterKill++;
						}
						if (monster.IsElite) {
							foreach (StatTracker tracker in CoreCollector.Trackers) {
								tracker.EliteKill++;
							}
						}
						if (CoreCollector.LocalPlayer.SnoArea != null) {
							SnoMonster killedSnoMonster = monster.SnoMonster;
							if (killedSnoMonster != null && killedSnoMonster.Priority == MonsterPriority.keywarden) {
									LastKilledKeywardenAct = CoreCollector.LocalPlayer.SnoArea.Act;
								KeywardenKilledInAct[CoreCollector.LocalPlayer.SnoArea.Act - 1] = true;
							}
						}
						try {
							onMonsterKilled?.Invoke(this, monster);
						} catch (Exception ex) {
							Logger.LogException(ex.ToString());
						}
					}
					if (monster != null) {
						Monsters.Add(monster);
					}
					continue;
				}
				ActorRarity actorRarity = (ActorRarity)acd.ActorRarity;
				if (monster == null) {
					monster = new Monster(acdid, annId, snoMonster.SnoActor, snoMonster) {
						SummonerAcdDynamicId = CoreCollector.ACDCollector.ReadUIntAttribute(SnoData.Attributes.Map.Attribute__summoned_by_acdid, 1048575u, 0u)
					};
					actorsByAcdId[actorId] = monster;
				}
				monster.Rarity = actorRarity;
				monster.IsElite = snoMonster.IsUnique || actorRarity != ActorRarity.Normal;
				monster.IsSelected = ptr->IsSelected != uint.MaxValue;
				if (monster.IsSelected) {
					SelectedActor = monster;
				}
				ReadMonsterAffixes(acd, monster);
				monster.attributeEntries.Clear();
				CoreCollector.ACDCollector.ReadAttributeEntries(monster.attributeEntries);
				if (currentHealth < monster.CurHealth) {
					monsterHealthLost += monster.CurHealth - currentHealth;
				}
				monster.MaxHealth = maxHealth;
				monster.CurHealth = currentHealth;
				monster.CollisionCoordinate.Set(ptr->CollisionX, ptr->CollisionY, ptr->CollisionZ);
				monster.FloorCoordinate.Set(ptr->BottomX, ptr->BottomY, ptr->BottomZ);
				sSceneID_Encrypted = acd.SSceneID_Encrypted;
				sWorldID_Encrypted = acd.SWorldID_Encrypted;
				EnsureSceneContext(monster, sWorldID_Encrypted, sSceneID_Encrypted);
				monster.RadiusScaled = acd.CollisionRadius;
				monster.RadiusBottom = ptr->BottomRadius;
				monster.CreatedAtInGameTick = ptr->CreationTick;
				monster.UpdateDistances();
				if (snoMonster.Priority == MonsterPriority.keywarden && CoreCollector.LocalPlayer.SnoArea != null) {
					KeywardenCoordinate = monster.FloorCoordinate;
					KeywardenAct = CoreCollector.LocalPlayer.SnoArea.Act;
				}
				if (acdid == CoreCollector.D3Memory.SelectedActor1_AcdId) {
					SelectedMonster1 = monster;
				}
				if (acdid == CoreCollector.D3Memory.SelectedActor2_AcdId) {
					SelectedMonster2 = monster;
				}
				if (readFullStats) {
					monster.Illusion = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_None, 264185u, 0.0) != 0.0;
					monster.Frozen = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Frozen, 1048575u, 0.0) == 1.0;
					monster.Chilled = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Chilled, 1048575u, 0.0) == 1.0;
					monster.Slow = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Slow, 1048575u, 0.0) == 1.0;
					monster.Stunned = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Stunned, 1048575u, 0.0) == 1.0;
					monster.Untargetable = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Untargetable, 1048575u, 0.0) == 1.0;
					monster.Invulnerable = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Invulnerable, 1048575u, 0.0) == 1.0;
					monster.Burrowed = monster.Untargetable || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Burrowed, 1048575u, 0.0) == 1.0;
					monster.Stealthed = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Stealthed, 1048575u, 0.0) == 1.0;
					monster.Blind = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Blind, 1048575u, 0.0) == 1.0;
					monster.Bleeding = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Bleeding, 1048575u, 0.0) == 1.0;
					monster.Hidden = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Hidden, 1048575u, 0.0) == 1.0;
					monster.Invisible = monster.Burrowed || monster.Stealthed || monster.Hidden;
					monster.Palmed = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_A, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_B, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_C, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_D, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_E, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.Monk_ExplodingPalm.Sno, 0.0) == 1.0;
					monster.Haunted = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_A, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_B, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_C, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_D, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_E, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Haunt.Sno, 0.0) == 1.0;
					monster.MarkedForDeath = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_A, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_B, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_C, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_D, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_E, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.DemonHunter_MarkedForDeath.Sno, 0.0) == 1.0;
					monster.Locust = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_A, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_B, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_C, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_D, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_E, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_0_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_LocustSwarm.Sno, 0.0) == 1.0;
					monster.Piranhas = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_2_Visual_Effect_A, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_3_Visual_Effect_B, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_4_Visual_Effect_C, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_5_Visual_Effect_D, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_6_Visual_Effect_E, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_1_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.WitchDoctor_Piranhas.Sno, 0.0) == 1.0;
					monster.Cursed = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_2_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.Necromancer_Passive_DecrepifyPassiveEffect.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_2_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.Necromancer_Passive_LeechPassiveEffect.Sno, 0.0) == 1.0 || CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_2_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.Necromancer_Passive_FrailtyPassiveEffect.Sno, 0.0) == 1.0;
					monster.Strongarmed = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_2_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.StrongarmBracers.Sno, 0.0) == 1.0;
					monster.Phoenixed = CoreCollector.ACDCollector.ReadDoubleAttribute(CoreCollector.Controller.Sno.Attributes.Power_Buff_4_Visual_Effect_None, CoreCollector.Controller.Sno.SnoPowers.Generic_ItemPassiveUniqueRing733x1.Sno, 0.0) == 1.0;
					monster.DotDpsApplied = CoreCollector.ACDCollector.ReadFloatAttribute(CoreCollector.Controller.Sno.Attributes.DOT_DPS, 1048575u);
					if (monster.SnoMonster.Priority >= MonsterPriority.keywarden || monster.IsElite) {
						CoreCollector.ACDCollector.ReadAnimation(out var animation, out var animationState);
						monster.Animation = animation;
						monster.AnimationState = animationState;
					}
				}
				if (monster.IsElite) {
					IsEliteNearby = true;
				}
				if (monster.IsOnScreen && Math.Abs(CoreCollector.LocalPlayer.FloorCoordinate.Z - monster.FloorCoordinate.Z) <= 16f) {
					if (monster.IsElite) {
						IsEliteOnScreen = true;
					}
					if (monster.SnoMonster.Priority > MaxPriorityOnScreen) {
						MaxPriorityOnScreen = monster.SnoMonster.Priority;
					}
					if (monster.SnoMonster.Priority == MonsterPriority.goblin) {
						IsGoblinOnScreen = true;
					}
				}
				AllActors.Add(monster);
				if (isHostile) {
					Monsters.Add(monster);
					AliveMonsters.Add(monster);
					monster.Attackable = monster.IsOnScreen && !monster.Untargetable && !monster.Invisible;
					if (monster.IsOnScreen && !monster.Untargetable && !monster.Invisible) {
						AttackableMonstersOnScreen++;
					}
				} else {
					monster.Attackable = false;
				}
			}
		}
		if (missingAcdCount > 30) {
			Logger.Info("[ERROR] force heap scan due to problem with actor's acd");
			CoreCollector.HeapScanner.ClearObjectManagerAddr();
			return false;
		}
		foreach (MonsterPack pack in MonsterPacks) {
			foreach (Monster alive in pack.AliveMonstersByMaxHealth.Values) {
				pack.UnknownMonstersByMaxHealth[alive.MaxHealth] = alive;
			}
			pack.AliveMonstersByMaxHealth.Clear();
		}
		Monsters.Sort((Monster monster0, Monster monster1) => -((int)monster0.Rarity).CompareTo((int)monster1.Rarity));
		foreach (Monster member in Monsters) {
			if (member.Pack != null) {
				(member.Pack as MonsterPack)?.UnknownMonstersByMaxHealth.Remove(member.MaxHealth);
				if (member.CurHealth > 0.0) {
					(member.Pack as MonsterPack).AliveMonstersByMaxHealth[member.MaxHealth] = member;
				} else {
					(member.Pack as MonsterPack).KilledMonstersByMaxHealth[member.MaxHealth] = member;
				}
			} else {
				if (member.AffixSnoList == null) {
					continue;
				}
				if (member.Rarity != ActorRarity.Champion && member.Rarity != ActorRarity.Rare) {
					if (member.Rarity != ActorRarity.RareMinion) {
						continue;
					}
					if (member.SummonerAcdDynamicId != 0) {
						continue;
					}
					string minionAffixKey = string.Concat(member.AffixSnoList.Select((SnoMonsterAffix snoMonsterAffix) => snoMonsterAffix.NameLocalized));
					MonsterPack? minionPack = MonsterPacks.Find((MonsterPack monsterPack) => (monsterPack as MonsterPack)?.MinionAffixKey == minionAffixKey && monsterPack.MinionSnoMonster == member.SnoMonster) as MonsterPack;
					if (minionPack == null) {
						foreach (MonsterPack candidate in MonsterPacks) {
							bool hasAllAffixes = true;
							foreach (SnoMonsterAffix affix in member.AffixSnoList) {
								if (!candidate.Affixes.Contains(affix)) {
									hasAllAffixes = false;
									break;
								}
							}
							if (hasAllAffixes && (minionPack == null || candidate.LastActive.ElapsedMilliseconds < minionPack.LastActive.ElapsedMilliseconds)) {
								minionPack = candidate;
								break;
							}
						}
						if (minionPack == null) {
							continue;
						}
						minionPack.MinionAffixKey = minionAffixKey;
						minionPack.MinionSnoMonster = member.SnoMonster;
					}
					minionPack.UnknownMonstersByMaxHealth.Remove(member.MaxHealth);
					if (member.CurHealth > 0.0) {
						minionPack.AliveMonstersByMaxHealth[member.MaxHealth] = member;
					} else {
						minionPack.KilledMonstersByMaxHealth[member.MaxHealth] = member;
					}
					minionPack.LastActive.Restart();
					member.Pack = minionPack;
				} else {
					string leadAffixKey = string.Concat(member.AffixSnoList.Select((SnoMonsterAffix snoMonsterAffix) => snoMonsterAffix.NameLocalized));
					MonsterPack? leadPack = MonsterPacks.Find((MonsterPack monsterPack0) => (monsterPack0 as MonsterPack)?.LeadAffixKey == leadAffixKey && monsterPack0.LeadSnoMonster == member.SnoMonster) as MonsterPack;
					if (leadPack == null) {
						leadPack = new MonsterPack {
							Affixes = member.AffixSnoList.ToList(),
							LeadAffixKey = leadAffixKey,
							IsFullChampionPack = (member.Rarity == ActorRarity.Champion),
							LeadSnoMonster = member.SnoMonster
						};
						MonsterPacks.Add(leadPack);
					}
					leadPack.UnknownMonstersByMaxHealth.Remove(member.MaxHealth);
					if (member.CurHealth > 0.0) {
						leadPack.AliveMonstersByMaxHealth[member.MaxHealth] = member;
					} else {
						leadPack.KilledMonstersByMaxHealth[member.MaxHealth] = member;
					}
					leadPack.LastActive.Restart();
					member.Pack = leadPack;
				}
			}
		}
		for (int index = MonsterPacks.Count - 1; index >= 0; index--) {
			MonsterPack stalePack = MonsterPacks[index] as MonsterPack;
			if (stalePack.LastActive.ElapsedMilliseconds >= 60000 && stalePack.AliveMonstersByMaxHealth.Count <= 0) {
				MonsterPacks.RemoveAt(index);
			}
		}
		MonsterHitpointDecrease.Add(monsterHealthLost);
		foreach (Actor questActor in AllActors.Where((Actor actor0) => actor0.SnoActor.Kind == ActorKind.QuestActivate && actor0.SummonerId != 0)) {
			foreach (Monster alive in AliveMonsters) {
				if (alive.SummonerAcdDynamicId == questActor.SummonerId) {
					(alive as Monster).IsQuestMonster = true;
				}
			}
		}
		try {
			OnActorsCollected?.Invoke(this, EventArgs.Empty);
		} catch (Exception ex) {
			Logger.LogException(ex.ToString());
		}
		return true;
	}
}
