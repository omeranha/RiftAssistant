#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;


namespace RiftAssistant.Collectors;

internal class PlayerCollector
{
	public Stopwatch battleTagRefreshTimer = new();

	private Stopwatch armoryRefreshTimer = new();

	public Player[] PlayerSlots { get; } = new Player[4];

	public IEnumerable<Player> PlayersInGame => PlayerSlots.Where((Player player) => player.IsInGame && player.SnoArea != null && player.BattleTagAbovePortrait != null && player.HeroClassDefinition != null);

	public int NumberOfPlayersInGame { get; private set; }

	public bool AnyPlayerDead { get; set; }

	public bool OtherPlayerDead { get; set; }

	public PlayerCollector()
	{
		for (int i = 0; i < PlayerSlots.Length; i++) {
			PlayerSlots[i] = new Player(i);
		}
	}

	internal void ResetPlayers()
	{
		NumberOfPlayersInGame = 0;
		Player[] players = PlayerSlots;
		for (int i = 0; i < players.Length; i++) {
			Player player = (Player)players[i];
			player.ParagonTotalExpPrevious = 0L;
			player.ParagonTotalExp = 0L;
			player.ParagonTotalExpDebounced.ForceSet(0L);
			player.ResetHero();
		}
	}

	internal unsafe bool Collect(bool force_collect_armory)
	{
		AnyPlayerDead = false;
		OtherPlayerDead = false;
		bool refreshArmory;
		if (refreshArmory = force_collect_armory || armoryRefreshTimer.ElapsedMilliseconds >= 333) {
			armoryRefreshTimer.Restart();
		}
		try {
			CoreCollector.LocalPlayer = PlayerSlots[CoreCollector.D3Memory.LocalPlayerIndex] as Player;
			int otherPlayerCount = 0;
			NumberOfPlayersInGame = 0;
			bool refreshBattleTags;
			if (refreshBattleTags = battleTagRefreshTimer.ElapsedMilliseconds >= 1000) {
				battleTagRefreshTimer.Restart();
			}
			for (int slot = 0; slot < PlayerSlots.Length; slot++) {
				Player player = PlayerSlots[slot] as Player;
				long playerDataAddress = CoreCollector.HeapScanner.PlayerDataManagerAddress + D3Memory.Offset_PlayerDataManager_Elements + slot * Constants.PlayerData_SizeOf;
				bool isInGame = player.IsInGame;
				uint previousHeroId = player.HeroId;
				player.RawPlayerData = GameWindowManager.Read<r_PlayerData>(playerDataAddress, size: Constants.PlayerData_SizeOf);
				player.CoordinateKnown = false;
				if (player.IsInGame) {
					player.Defense.HealthPct = player.RawPlayerData.LifePercentage * 100f;
					if (player.RawPlayerData.LifePercentage == 0f && !player.IsDead) {
						player.LastDied.Restart();
					}
					player.IsDead = player.RawPlayerData.LifePercentage == 0f;
					if (player.IsDead) {
						CoreCollector.PlayerCollector.AnyPlayerDead = true;
						if (!player.IsMe) {
							CoreCollector.PlayerCollector.OtherPlayerDead = true;
						}
					}
					if (player.Materials.Gold > 1) {
						if (player.Materials.Gold >= player.Gold) {
							long goldGained = player.Materials.Gold - player.Gold;
							if (goldGained > 0 && goldGained < 100000000 && player.Gold > 0) {
								foreach (StatTracker tracker in CoreCollector.Trackers) {
									tracker.GainedGold += goldGained;
								}
							}
						}
						player.Gold = player.Materials.Gold;
					}
					NumberOfPlayersInGame++;
					if (!player.IsMe) {
						otherPlayerCount++;
					}
					player.PortraitIndex = ((!player.IsMe) ? otherPlayerCount : 0);
					if (string.IsNullOrEmpty(player.BattleTagAbovePortrait) || refreshBattleTags) {
						UiElement temporary = CoreCollector.UiElements.CreateTemporary("Root.NormalLayer.portraits.stack.party_stack.portrait_" + player.PortraitIndex.ToString("D", CultureInfo.InvariantCulture) + ".text");
						player.BattleTagAbovePortrait = temporary.ReadText(Encoding.UTF8, removeColors: true);
						string? battleTagAbovePortrait = player.BattleTagAbovePortrait;
						if (battleTagAbovePortrait != null && battleTagAbovePortrait.Contains("\n")) {
							player.BattleTagAbovePortrait = player.BattleTagAbovePortrait.Substring(player.BattleTagAbovePortrait.IndexOf("\n") + 1);
						}
						player.HasBattleTag = true;
					}
					if (!isInGame && player.IsMe) {
						CoreCollector.FloatingNumberManager.Clear(player);
					}
					for (ActionKey actionKey = ActionKey.LeftSkill; actionKey <= ActionKey.Skill4; actionKey++) {
						Skill skill = player.SkillSlots[(int)actionKey];
						SnoPower? snoPower = skill?.SnoPower;
						uint powerSno = 0u;
						int rune = 0;
						switch (actionKey) {
							case ActionKey.LeftSkill:
								powerSno = player.RawPlayerData.activeSkillSavedData.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData.Rune;
								break;
							case ActionKey.RightSkill:
								powerSno = player.RawPlayerData.activeSkillSavedData1.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData1.Rune;
								break;
							case ActionKey.Skill1:
								powerSno = player.RawPlayerData.activeSkillSavedData2.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData2.Rune;
								break;
							case ActionKey.Skill2:
								powerSno = player.RawPlayerData.activeSkillSavedData3.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData3.Rune;
								break;
							case ActionKey.Skill3:
								powerSno = player.RawPlayerData.activeSkillSavedData4.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData4.Rune;
								break;
							case ActionKey.Skill4:
								powerSno = player.RawPlayerData.activeSkillSavedData5.PowerSno;
								rune = player.RawPlayerData.activeSkillSavedData5.Rune;
								break;
						}
						if (rune == -1) {
							rune = 255;
						}
						if (snoPower == null || snoPower.Sno != powerSno || skill.Rune != rune) {
							snoPower = SnoData.Powers.GetBySno(powerSno);
							player.SkillSlots[(int)actionKey] = ((snoPower == null) ? null : new Skill(player, snoPower, (byte)rune, actionKey));
						}
					}
					player.UsedPassives.Clear();
					fixed (r_PlayerData* pData = &player.RawPlayerData) {
						uint* passiveSnos = pData->PassiveSnos;
						for (int i = 0; i < 4; i++) {
							uint sno = passiveSnos[i];
							SnoPower? passive = SnoData.Powers.GetBySno(sno);
							if (player.PassiveSnoPowers[i] != passive) {
								player.PassiveSnoPowers[i] = passive;
							}
							if (passive != null) {
								player.UsedPassives.Add(passive);
							}
						}
					}
					if (refreshArmory) {
						fixed (r_PlayerData* armoryData = &player.RawPlayerData) {
							(player.ArmorySets[0] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet.NameBytes, 52);
							(player.ArmorySets[1] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet1.NameBytes, 52);
							(player.ArmorySets[2] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet2.NameBytes, 52);
							(player.ArmorySets[3] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet3.NameBytes, 52);
							(player.ArmorySets[4] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet4.NameBytes, 52);
							(player.ArmorySets[5] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet5.NameBytes, 52);
							(player.ArmorySets[6] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet6.NameBytes, 52);
							(player.ArmorySets[7] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet7.NameBytes, 52);
							(player.ArmorySets[8] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet8.NameBytes, 52);
							(player.ArmorySets[9] as PlayerArmorySet).Name = DecodeString(armoryData->armorySet9.NameBytes, 52);
						}
						(player.ArmorySets[0] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet;
						(player.ArmorySets[1] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet1;
						(player.ArmorySets[2] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet2;
						(player.ArmorySets[3] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet3;
						(player.ArmorySets[4] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet4;
						(player.ArmorySets[5] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet5;
						(player.ArmorySets[6] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet6;
						(player.ArmorySets[7] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet7;
						(player.ArmorySets[8] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet8;
						(player.ArmorySets[9] as PlayerArmorySet).ArmorySet = player.RawPlayerData.armorySet9;
						for (int j = 0; j < 10; j++) {
							PlayerArmorySet playerArmorySet = player.ArmorySets[j] as PlayerArmorySet;
							playerArmorySet.itemAnnIds.Clear();
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem1.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem2.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem3.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem4.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem5.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem6.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem7.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem8.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem9.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem10.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem11.ItemAnnId);
							playerArmorySet.AddItemAnnId(playerArmorySet.ArmorySet.armoryItem12.ItemAnnId);
						}
					}
					uint currentHeroId = player.RawPlayerData.HeroId;
					if (currentHeroId != 0 && currentHeroId != uint.MaxValue) {
						if (previousHeroId != currentHeroId) {
							player.HeroId = currentHeroId;
							Hero? hero = (player.Hero = (player.IsMe ? CoreCollector.HeroCollector.GetHero(currentHeroId) : null));
							if (hero != null) {
								player.HeroName = hero.Name;
								player.Season = hero.Season;
								player.HeroIsHardcore = hero.Hardcore;
								player.HeroIsMale = hero.IsMale;
								player.Seasonal = hero.Seasonal;
							} else {
								fixed (r_PlayerData* nameData = &player.RawPlayerData) {
									player.HeroName = new string(nameData->HeroNameBytes) ?? "";
								}
								player.Season = 0;
								player.HeroIsHardcore = false;
								player.HeroIsMale = true;
							}
							if (string.IsNullOrEmpty(player.HeroName)) {
								if (!player.IsMe) {
									player.ResetHero();
									continue;
								}
								return false;
							}
						}
						HeroClassDefinition? heroClassByInternalIndex = SnoData.Classes.GetHeroClassByInternalIndex(player.RawPlayerData.HeroClass);
						if (heroClassByInternalIndex != null) {
							player.HeroClassDefinition = heroClassByInternalIndex;
							Custom.SetSnoAreaForPlayer(player);
							if (player.SnoArea == null && player.IsMe) {
								return false;
							}
							uint acdIdEncrypted = player.RawPlayerData.AcdIdEncrypted;
							uint actorIdEncrypted = player.RawPlayerData.ActorIdEncrypted;
							player.SetAcdId(acdIdEncrypted);
							player.ActorId = actorIdEncrypted;
							if (!player.HasValidActor) {
								player.ResetActor();
								if (player.IsMe) {
									return false;
								}
							} else {
								uint usedKanaiItemSno = player.RawPlayerData.UsedKanaiItemSno1;
								if (player.CubeSnoItem1 == null || player.CubeSnoItem1.Sno != usedKanaiItemSno) {
									player.CubeSnoItem1 = ((usedKanaiItemSno == uint.MaxValue) ? null : SnoData.Items.GetBySno(usedKanaiItemSno));
								}
								usedKanaiItemSno = player.RawPlayerData.UsedKanaiItemSno2;
								if (player.CubeSnoItem2 == null || player.CubeSnoItem2.Sno != usedKanaiItemSno) {
									player.CubeSnoItem2 = ((usedKanaiItemSno == uint.MaxValue) ? null : SnoData.Items.GetBySno(usedKanaiItemSno));
								}
								usedKanaiItemSno = player.RawPlayerData.UsedKanaiItemSno3;
								if (player.CubeSnoItem3 == null || player.CubeSnoItem3.Sno != usedKanaiItemSno) {
									player.CubeSnoItem3 = ((usedKanaiItemSno == uint.MaxValue) ? null : SnoData.Items.GetBySno(usedKanaiItemSno));
								}
								usedKanaiItemSno = player.RawPlayerData.UsedKanaiItemSno4;
								if (player.CubeSnoItem4 == null || player.CubeSnoItem4.Sno != usedKanaiItemSno) {
									player.CubeSnoItem4 = ((usedKanaiItemSno == uint.MaxValue) ? null : SnoData.Items.GetBySno(usedKanaiItemSno));
								}
								ulong cubeChecksum = 0uL;
								fixed (r_PlayerData* cubeData = &player.RawPlayerData) {
									uint* cubedSnos = cubeData->CubedItemSnos;
									for (int k = 0; k < 512; k++) {
										uint cubedSno = cubedSnos[k];
										cubeChecksum += cubedSno;
									}
								}
								if (cubeChecksum != player.CubedItemsChecksum) {
									player.CubedItemsChecksum = cubeChecksum;
									player.cubedItems.Clear();
									player.snoItemsByKey.Clear();
									fixed (r_PlayerData* cubeItemData = &player.RawPlayerData) {
										uint* cubedSnos = cubeItemData->CubedItemSnos;
										for (int l = 0; l < 512; l++) {
											uint cubedSno = cubedSnos[l];
											if (cubedSno != uint.MaxValue) {
												SnoItem? cubedItem = SnoData.Items.GetBySno(cubedSno);
												if (cubedItem != null) {
													player.cubedItems.Add(cubedItem);
													player.snoItemsByKey[cubedItem.NameLocalized] = cubedItem;
												}
											}
										}
									}
								}
								if (player.ParagonTotalExp > 0 && player.HasHeroLevel && player.HasValidActor && player.FloorCoordinate.IsValid && player.HasBattleTag && CoreCollector.RunTracker != null && player.SnoArea != null) {
									if (player.ParagonTotalExpPrevious > 0 && player.ParagonTotalExpPrevious < player.ParagonTotalExp) {
										long gainedExperience = player.ParagonTotalExp - player.ParagonTotalExpPrevious;
										if (gainedExperience != 0L && player.IsMe) {
											foreach (StatTracker tracker in CoreCollector.Trackers) {
												tracker.GainedExperience += gainedExperience;
											}
										}
									}
									player.ParagonTotalExpPrevious = player.ParagonTotalExp;
								}
							}
						} else {
							if (player.IsMe) {
								return false;
							}
							player.ResetHero();
						}
					} else {
						if (player.IsMe) {
							return false;
						}
						player.ResetHero();
					}
				} else {
					if (player.IsMe) {
						CoreCollector.FloatingNumberManager.Clear(player);
						return false;
					}
					player.ResetHero();
				}
			}
			return true;
		} catch (Exception ex) {
			Logger.LogException(ex.ToString());
		}
		return false;
	}

	private unsafe string DecodeString(sbyte* buffer, int length)
	{
		string decoded = new string(buffer, 0, length, Encoding.UTF8);
		int terminator = decoded.IndexOf('\0');
		if (terminator != -1) {
			return decoded.Remove(terminator).Trim();
		}
		return decoded;
	}
}
