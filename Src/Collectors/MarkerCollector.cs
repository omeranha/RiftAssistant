#define TRACE
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;


namespace RiftAssistant.Collectors;

internal class MarkerCollector
{
	private readonly Map primaryMarkerMap = new Map(512);

	private readonly Map secondaryMarkerMap = new Map(512);

	private readonly Allocator trickleAllocator = new Allocator(2048, "IconAllocator");

	private readonly AllocationCache<r_MarkerEntry> primaryMarkerEntries = new AllocationCache<r_MarkerEntry>(Constants.MarkerEntry_SizeOf);

	private readonly AllocationCache<r_MarkerEntry> secondaryMarkerEntries = new AllocationCache<r_MarkerEntry>(Constants.MarkerEntry_SizeOf);

	private readonly AllocationCache<r_Trickle> trickleReader = new AllocationCache<r_Trickle>(Constants.Trickle_SizeOf);

	private readonly Dictionary<string, Banner> bannersByKey = new Dictionary<string, Banner>();

	private readonly Dictionary<string, Marker> questMarkersByKey = new Dictionary<string, Marker>();

	private readonly Dictionary<string, Marker> trickleMarkersByKey = new Dictionary<string, Marker>();

	private readonly Dictionary<string, Marker> lootMarkersByKey = new Dictionary<string, Marker>();

	private readonly Dictionary<string, Marker> wellMarkersByKey = new Dictionary<string, Marker>();

	public List<Marker> Markers = new List<Marker>();

	private readonly List<Marker> lootMarkers = new List<Marker>();

	public List<Banner> Banners = new List<Banner>();

	public WorldCoordinate? RiftGuardianMarkerCoordinate;

	private r_MinimapIcon[] minimapIcons = new r_MinimapIcon[256];

	private AreaContainer areaContainer = new AreaContainer();

	internal void Collect()
	{
		ClearMarkers(clearCaches: false);
		if (CoreCollector.HeapScanner.LevelAreaAddress == 0L) {
			Logger.Info("[ERROR] force heap scan due to missing LevelAreaAddress");
			CoreCollector.HeapScanner.ClearObjectManagerAddr();
			return;
		}
		areaContainer = GameWindowManager.Read<AreaContainer>(CoreCollector.HeapScanner.LevelAreaAddress);
		primaryMarkerMap.SetAddress(areaContainer.PrimaryAreaPtr);
		secondaryMarkerMap.SetAddress(areaContainer.SecondaryAreaPtr);
		if (primaryMarkerMap.allocator!.RawAllocator.ElementSize != 88) {
			Logger.Info("[ERROR] marker struct size mismatch: " + primaryMarkerMap.allocator.RawAllocator.ElementSize);
			return;
		}
		if (primaryMarkerMap.allocator.RawAllocator.GoodFood != CoreCollector.Magic_600DF00D) {
			Logger.Info("[ERROR] force heap scan due to invalid MarkerMapA");
			CoreCollector.HeapScanner.ClearObjectManagerAddr();
			return;
		}
		primaryMarkerEntries.Snapshot(primaryMarkerMap.allocator);
		secondaryMarkerEntries.Snapshot(secondaryMarkerMap.allocator!);
		RiftGuardianMarkerCoordinate = null;
		foreach (r_MarkerEntry entry in primaryMarkerEntries.GetItems()) {
			if (entry.uint_0 == uint.MaxValue || entry.Marker.worldPlace.WorldId != CoreCollector.LocalPlayer.WorldId) {
				continue;
			}
			string key = MarkerKey(entry.Marker.worldPlace);
			if (entry.Marker.sno == uint.MaxValue && entry.Marker.ActorSno == uint.MaxValue) {
				continue;
			}
			if (entry.Marker.sno != uint.MaxValue) {
				Quest? quest = CoreCollector.QuestManager.Quests.GetValueOrDefault(entry.Marker.sno);
				if (quest != null && quest.State == QuestState.completed) {
					continue;
				}
			}
			Marker? marker = questMarkersByKey.GetValueOrDefault(key);
			if (marker == null) {
				SnoQuest? snoQuest = ((entry.Marker.sno != uint.MaxValue) ? SnoData.Quests.GetQuest(entry.Marker.sno) : null);
				SnoActor? snoActor = ((entry.Marker.ActorSno != uint.MaxValue) ? SnoData.Actors.GetActor((ActorSnoEnum)entry.Marker.ActorSno) : null);
				marker = new Marker(key, entry.Marker.worldPlace.WorldId, snoQuest, snoActor, Window.CreateWorldCoordinate(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z), entry.Marker.texture.TextureSno, entry.Marker.texture.FrameIndex);
				questMarkersByKey[key] = marker;
			} else {
				marker.FloorCoordinate.Set(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
			}
			Markers.Add(marker);
		}
		foreach (r_MarkerEntry entry in secondaryMarkerEntries.GetItems()) {
			if (entry.uint_0 == uint.MaxValue || entry.Marker.worldPlace.WorldId != CoreCollector.LocalPlayer.WorldId) {
				continue;
			}
			string key = MarkerKey(entry.Marker.worldPlace);
			if (entry.Marker.texture.TextureSno != 275968 && entry.Marker.texture.TextureSno != 404424) {
				if (entry.Marker.texture.TextureSno != 451493 && entry.Marker.texture.TextureSno != 455279 && entry.Marker.texture.TextureSno != 451494 && entry.Marker.texture.TextureSno != 455278 && entry.Marker.texture.TextureSno != 451503 && entry.Marker.texture.TextureSno != 455277 && entry.Marker.texture.TextureSno != 451504 && entry.Marker.texture.TextureSno != 455280 && entry.Marker.texture.TextureSno != 451508 && entry.Marker.texture.TextureSno != 455276 && entry.Marker.texture.TextureSno != 218235 && entry.Marker.texture.TextureSno != 226820) {
					if (entry.Marker.sno == uint.MaxValue && entry.Marker.ActorSno == uint.MaxValue) {
						continue;
					}
					if (entry.Marker.sno != uint.MaxValue) {
						Quest? quest = CoreCollector.QuestManager.Quests.GetValueOrDefault(entry.Marker.sno);
						if (quest != null && quest.State == QuestState.completed) {
							continue;
						}
					}
					Marker? marker = questMarkersByKey.GetValueOrDefault(key);
					if (marker == null) {
						SnoQuest? snoQuest = ((entry.Marker.sno != uint.MaxValue) ? SnoData.Quests.GetQuest(entry.Marker.sno) : null);
						SnoActor? snoActor = ((entry.Marker.ActorSno != uint.MaxValue) ? SnoData.Actors.GetActor((ActorSnoEnum)entry.Marker.ActorSno) : null);
						marker = new Marker(key, entry.Marker.worldPlace.WorldId, snoQuest, snoActor, Window.CreateWorldCoordinate(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z), entry.Marker.texture.TextureSno, entry.Marker.texture.FrameIndex);
						questMarkersByKey[key] = marker;
					} else {
						marker.FloorCoordinate.Set(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
					}
					Markers.Add(marker);
					if (marker.SnoActor == null) {
						continue;
					}
					if (marker.SnoActor.Code.StartsWith("x1_lr_boss", ignoreCase: true, CultureInfo.InvariantCulture)) {
						RiftGuardianMarkerCoordinate = marker.FloorCoordinate;
					} else if (CoreCollector.LocalPlayer.SnoArea != null && (marker.SnoActor.Sno == ActorSnoEnum._dunedervish_b_unique_uber || marker.SnoActor.Sno == ActorSnoEnum._goatmutant_ranged_a_unique_uber || marker.SnoActor.Sno == ActorSnoEnum._morluspellcaster_a_unique_uber || marker.SnoActor.Sno == ActorSnoEnum._terrordemon_a_unique_uber)) {
						if (CoreCollector.ActorCollector.KeywardenCoordinate == null) {
							CoreCollector.ActorCollector.KeywardenCoordinate = Window.CreateWorldCoordinate(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
						} else {
							CoreCollector.ActorCollector.KeywardenCoordinate.Set(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
						}
						CoreCollector.ActorCollector.KeywardenAct = CoreCollector.LocalPlayer.SnoArea.Act;
					}
					continue;
				}
				SnoActor? shrineActor = null;
				bool isPylon = false;
				bool isShrine = false;
				bool? isUsed = null;
				switch (entry.Marker.texture.TextureSno) {
					case 226820u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._shrine_global);
						isShrine = true;
						break;
					case 218235u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._shrine_global);
						isShrine = true;
						break;
					case 451494u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_damage);
						isPylon = true;
						isUsed = false;
						break;
					case 451493u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_invulnerable);
						isPylon = true;
						isUsed = false;
						break;
					case 451504u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_run_speed);
						isPylon = true;
						isUsed = false;
						break;
					case 451503u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_electrified);
						isPylon = true;
						isUsed = false;
						break;
					case 455276u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_infinite_casting);
						isPylon = true;
						isUsed = true;
						break;
					case 455277u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_electrified);
						isPylon = true;
						isUsed = true;
						break;
					case 455278u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_damage);
						isPylon = true;
						isUsed = true;
						break;
					case 455279u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_invulnerable);
						isPylon = true;
						isUsed = true;
						break;
					case 455280u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_run_speed);
						isPylon = true;
						isUsed = true;
						break;
					case 451508u:
						shrineActor = SnoData.Actors.GetActor(ActorSnoEnum._x1_lr_shrine_infinite_casting);
						isPylon = true;
						isUsed = false;
						break;
				}
				Marker? shrineMarker = questMarkersByKey.GetValueOrDefault(key);
				if (shrineMarker == null) {
					shrineMarker = new Marker(key, entry.Marker.worldPlace.WorldId, null, shrineActor, Window.CreateWorldCoordinate(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z), entry.Marker.texture.TextureSno, entry.Marker.texture.FrameIndex);
					questMarkersByKey[key] = shrineMarker;
				} else {
					shrineMarker.FloorCoordinate.Set(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
					shrineMarker.TextureSno = entry.Marker.texture.TextureSno;
					shrineMarker.TextureFrameIndex = entry.Marker.texture.FrameIndex;
				}
				shrineMarker.IsPylon = isPylon;
				shrineMarker.IsShrine = isShrine;
				if (isUsed.HasValue) {
					shrineMarker.IsUsed = isUsed.Value;
				}
				Markers.Add(shrineMarker);
			} else {
				Marker? lootMarker = lootMarkersByKey.GetValueOrDefault(key);
				if (lootMarker == null) {
					lootMarker = new Marker(key, entry.Marker.worldPlace.WorldId, null, null, Window.CreateWorldCoordinate(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z), entry.Marker.texture.TextureSno, entry.Marker.texture.FrameIndex);
					lootMarkersByKey[key] = lootMarker;
				} else {
					lootMarker.FloorCoordinate.Set(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y, entry.Marker.worldPlace.Z);
				}
				lootMarkers.Add(lootMarker);
				float distance = CoreCollector.LocalPlayer.FloorCoordinate.XYDistanceTo(entry.Marker.worldPlace.X, entry.Marker.worldPlace.Y);
				if (CoreCollector.ItemCollector.NearestLootCoordinate == null || CoreCollector.ItemCollector.NearestLootCentralDistance > (double)distance) {
					CoreCollector.ItemCollector.NearestLootCoordinate = lootMarker.FloorCoordinate;
					CoreCollector.ItemCollector.NearestLootCentralDistance = distance;
					CoreCollector.ItemCollector.NearestLootZDistance = CoreCollector.LocalPlayer.FloorCoordinate.ZDiffTo(lootMarker.FloorCoordinate);
				}
			}
		}
		long trickleManager = GameWindowManager.Read<long>(CoreCollector.HeapScanner.TrickleManagerAddress + AddressList.Offset_Trickle_Ptr8);
		long address = GameWindowManager.Read<long>(trickleManager + AddressList.Offset_Trickle_Ptr24);
		trickleAllocator.Snapshot(address);
		if (trickleAllocator.RawAllocator.ElementSize != Constants.Trickle_SizeOf) {
			Trace.WriteLine("icon struct size mismatch!");
			return;
		}
		trickleReader.Snapshot(trickleAllocator);
		foreach (r_Trickle trickle in trickleReader.GetItems()) {
			if (trickle.AnnId == uint.MaxValue) {
				continue;
			}
			if (trickle.WorldPlace.WorldId == CoreCollector.LocalPlayer.WorldId) {
				string key = MarkerKey(trickle.WorldPlace);
				if (trickle.StringListSno == 61539) {
					SnoMonster? monsterByStringId = SnoData.Monsters.GetMonsterByStringId(trickle.StringLabelHandle);
					if (monsterByStringId != null && monsterByStringId.SnoActor.Code.StartsWith("x1_lr_boss", ignoreCase: true, CultureInfo.InvariantCulture)) {
						Marker? guardianMarker = trickleMarkersByKey.GetValueOrDefault(key);
						if (guardianMarker == null) {
							guardianMarker = new Marker(key, trickle.WorldPlace.WorldId, null, monsterByStringId.SnoActor, Window.CreateWorldCoordinate(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z), trickle.ImageTextureFrame.TextureSno, trickle.ImageTextureFrame.FrameIndex);
							trickleMarkersByKey[key] = guardianMarker;
						} else {
							guardianMarker.FloorCoordinate.Set(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z);
						}
						Markers.Add(guardianMarker);
					}
				}
				ActorSnoEnum actorSno = (ActorSnoEnum)trickle.ActorSno;
				if (actorSno == ActorSnoEnum._poolofreflection || actorSno == ActorSnoEnum._healthwell_global || actorSno == ActorSnoEnum._a4_heaven_healthwell_global) {
					Marker? wellMarker = wellMarkersByKey.GetValueOrDefault(key);
					if (wellMarker == null) {
						SnoActor? wellActor = SnoData.Actors.GetActor(actorSno);
						wellMarker = new Marker(key, trickle.WorldPlace.WorldId, null, wellActor, Window.CreateWorldCoordinate(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z), trickle.ImageTextureFrame.TextureSno, trickle.ImageTextureFrame.FrameIndex) {
							IsPoolOfReflection = (actorSno == ActorSnoEnum._poolofreflection),
							IsHealingWell = (actorSno == ActorSnoEnum._healthwell_global || actorSno == ActorSnoEnum._a4_heaven_healthwell_global)
						};
						wellMarkersByKey[key] = wellMarker;
					} else {
						wellMarker.FloorCoordinate.Set(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z);
						wellMarker.TextureSno = trickle.ImageTextureFrame.TextureSno;
						wellMarker.TextureFrameIndex = trickle.ImageTextureFrame.FrameIndex;
					}
					wellMarker.IsUsed = trickle.ImageTextureFrame.TextureSno == 384218;
				}
				if (trickle.ImageTextureFrame.TextureSno == 207630) {
					Marker? iconMarker = trickleMarkersByKey.GetValueOrDefault(key);
					if (iconMarker == null) {
						iconMarker = new Marker(key, trickle.WorldPlace.WorldId, null, null, Window.CreateWorldCoordinate(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z), trickle.ImageTextureFrame.TextureSno, trickle.ImageTextureFrame.FrameIndex);
						trickleMarkersByKey[key] = iconMarker;
					} else {
						iconMarker.FloorCoordinate.Set(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z);
					}
					Markers.Add(iconMarker);
				}
			}
			if (trickle.WorldPlace.WorldId == CoreCollector.LocalPlayer.WorldId && trickle.TrickleFlags == 33) {
				string key = MarkerKey(trickle.WorldPlace);
				Banner? banner = bannersByKey.GetValueOrDefault(key);
				if (banner == null) {
					banner = new Banner(trickle.AnnId, trickle.WorldPlace.WorldId, Window.CreateWorldCoordinate(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z));
					bannersByKey[key] = banner;
				}
				Banners.Add(banner);
			}
		}
		Markers.AddRange(wellMarkersByKey.Values.Where((Marker marker) => marker.WorldId == CoreCollector.LocalPlayer.WorldId));
		if (CoreCollector.UiElements.MinimapUiElement.Visible) {
			long iconsAddress = CoreCollector.UiElements.MinimapUiElement.Address + 3252;
			GameWindowManager.ReadIntoArray(iconsAddress, minimapIcons, 0, minimapIcons.Length);

			int count = CoreCollector.ActorCollector.AliveMonsters.Count;
			for (int iconIndex = 0; iconIndex < minimapIcons.Length; iconIndex++) {
				uint acdId = minimapIcons[iconIndex].AcdId;
				if (acdId == uint.MaxValue) {
					continue;
				}
				for (int monsterIndex = 0; monsterIndex < count; monsterIndex++) {
					Monster monster = CoreCollector.ActorCollector.AliveMonsters[monsterIndex];
					if (monster.AcdId == acdId) {
						(monster as Monster).IsQuestMonster = true;
						break;
					}
				}
			}
		}
		Player[] players = CoreCollector.PlayerCollector.PlayerSlots;
		foreach (Player player in players) {
			if (player.IsInGame && !player.HasValidActor) {
				TrySetPlayerPositionFromTrickle(player as Player);
			}
		}
	}

	private static string MarkerKey(r_WorldPlace place)
	{
		return place.WorldId.ToString("D", CultureInfo.InvariantCulture) + "|" + place.X.ToString("F0", CultureInfo.InvariantCulture) + "|" + place.Y.ToString("F0", CultureInfo.InvariantCulture) + "|" + place.Z.ToString("F0", CultureInfo.InvariantCulture);
	}

	internal void ClearMarkers(bool clearCaches)
	{
		Markers.Clear();
		lootMarkers.Clear();
		Banners.Clear();
		if (clearCaches) {
			lootMarkersByKey.Clear();
			questMarkersByKey.Clear();
			trickleMarkersByKey.Clear();
			bannersByKey.Clear();
			wellMarkersByKey.Clear();
		}
	}

	internal bool TrySetPlayerPositionFromTrickle(Player player)
	{
		foreach (r_Trickle trickle in trickleReader.GetItems()) {
			if (trickle.PlayerIndex == player.Index && trickle.WorldPlace.WorldId == CoreCollector.LocalPlayer.WorldId && trickle.TrickleInfoType == 3) {
				player.CollisionCoordinate.Set(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z);
				player.FloorCoordinate.Set(trickle.WorldPlace.X, trickle.WorldPlace.Y, trickle.WorldPlace.Z);
				ActorCollector.UpdateSceneContext(player, trickle.WorldPlace.WorldId, 0u);
				player.UpdateDistances();
				player.CoordinateKnown = true;
				if (!player.IsMe && player.SnoArea != null && CoreCollector.LocalPlayer.SnoArea != null) {
					player.SnoArea = CoreCollector.LocalPlayer.SnoArea;
				}
			}
		}
		return false;
	}

	internal void UpdateShrineMarker(Shrine shrine)
	{
		foreach (Marker item in questMarkersByKey.Values) {
			if (item.IsShrine && item.FloorCoordinate.XYDistanceTo(shrine.FloorCoordinate) < 5f) {
				item.IsUsed = shrine.IsOperated;
				item.SnoActor = shrine.SnoActor;
				break;
			}
		}
	}
}
