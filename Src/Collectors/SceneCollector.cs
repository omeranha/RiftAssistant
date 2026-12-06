using System.Collections.Generic;
using System.Globalization;
using System.Linq;


namespace RiftAssistant.Collectors;

internal class SceneCollector
{
	private readonly Dictionary<uint, Dictionary<uint, Scene>> scenesByWorld = new Dictionary<uint, Dictionary<uint, Scene>>();

	private readonly Dictionary<uint, uint> worldSnoByWorldId = new Dictionary<uint, uint>();

	public List<SceneHint> SceneHints = new List<SceneHint>();

	private readonly Allocator allocator = new Allocator(8192, "SceneRevealInfoAllocator");

	private readonly AllocationCache<r_SceneRevealInfo> revealInfoCache = new AllocationCache<r_SceneRevealInfo>(88);

	internal r_Scene[] Buffer_Scenes { get; private set; } = null!;

	internal r_World[] Buffer_Worlds { get; private set; } = null!;

	public IEnumerable<Scene> GetScenes(uint worldId)
	{
		if (scenesByWorld.TryGetValue(worldId, out var worldScenes))
		{
			return worldScenes.Values;
		}
		return Enumerable.Empty<Scene>();
	}

	public Scene? GetScene(uint worldId, uint sceneId)
	{
		if (scenesByWorld.TryGetValue(worldId, out var worldScenes) && worldScenes.TryGetValue(sceneId, out var scene))
		{
			return scene;
		}
		return null;
	}

	public uint GetWorldSno(uint worldId)
	{
		if (worldSnoByWorldId.TryGetValue(worldId, out var worldSno))
		{
			return worldSno;
		}
		return 0u;
	}

	internal bool Collect()
	{
		int count = CoreCollector.D3Memory.SceneContainer.MaxIndex + 1;
		if (Buffer_Scenes == null || Buffer_Scenes.Length != count)
		{
			Buffer_Scenes = new r_Scene[count];
		}
		if (count > 0)
		{
			GameWindowManager.ReadIntoArray(CoreCollector.D3Memory.SceneContainer.DataAddress, Buffer_Scenes, 0, count);

		}
		count = CoreCollector.D3Memory.WorldContainer.MaxIndex + 1;
		if (Buffer_Worlds == null || Buffer_Worlds.Length != count)
		{
			Buffer_Worlds = new r_World[count];
		}
		if (count > 0)
		{
			GameWindowManager.ReadIntoArray(CoreCollector.D3Memory.WorldContainer.DataAddress, Buffer_Worlds, 0, count);
		}
		for (int i = 0; i < Buffer_Worlds.Length; i++)
		{
			uint sWorldID = Buffer_Worlds[i].SWorldID;
			if (sWorldID != uint.MaxValue)
			{
				worldSnoByWorldId[sWorldID] = Buffer_Worlds[i].WorldSno;
			}
		}
		for (int j = 0; j < Buffer_Scenes.Length; j++)
		{
			r_Scene raw = Buffer_Scenes[j];
			if (raw.Id == uint.MaxValue || raw.LevelAreaSNO == uint.MaxValue)
			{
				continue;
			}
			SnoArea? snoArea = SnoData.Areas.GetSnoArea(raw.LevelAreaSNO);
			if (snoArea == null)
			{
				continue;
			}
			if (scenesByWorld.TryGetValue(raw.SWorldID, out var worldScenes) && worldScenes != null)
			{
				if (worldScenes.TryGetValue(raw.SSceneID, out var existing) && existing != null)
				{
					if (existing.PosX == raw.mesh_min_x && existing.PosY == raw.mesh_min_y && existing.SnoScene.Sno == raw.SceneSno && existing.Z == raw.mesh_max_z)
					{
						if (existing.SnoArea == null)
						{
							worldScenes.Remove(raw.SSceneID);
							existing = null;
						}
					}
					else
					{
						worldScenes.Remove(raw.SSceneID);
						existing = null;
					}
				}
				if (existing != null)
				{
					continue;
				}
			}
			else
			{
				worldScenes = new Dictionary<uint, Scene>();
				scenesByWorld.Add(raw.SWorldID, worldScenes);
			}
			SnoScene? snoScene = SnoData.Scenes.GetScene(raw.SceneSno);
			if (snoScene != null)
			{
				uint sceneWorldSno = GetWorldSno(raw.SWorldID);
				Scene created = new Scene(snoScene, snoArea, sceneWorldSno, raw.SSceneID, raw.Id, raw.mesh_min_x, raw.mesh_min_y, raw.mesh_max_x, raw.mesh_max_y, raw.mesh_max_z);
				worldScenes.Add(raw.SSceneID, created);
			}
		}
		if (CoreCollector.HeapScanner.LevelAreaAddress != 0L)
		{
			long address = CoreCollector.HeapScanner.LevelAreaAddress + 32 + 32;
			allocator.Snapshot(address);
			if (allocator.RawAllocator.ElementSize == 88)
			{
				revealInfoCache.Snapshot(allocator);
				foreach (r_SceneRevealInfo revealInfo in revealInfoCache.GetItems())
				{
					if (revealInfo.sSceneID == uint.MaxValue || revealInfo.uint_3 == uint.MaxValue)
					{
						continue;
					}
					if (scenesByWorld.TryGetValue(revealInfo.WorldId, out var revealWorldScenes) && revealWorldScenes != null)
					{
						if (revealWorldScenes.TryGetValue(revealInfo.sSceneID, out var revealedScene) && revealedScene != null && (revealedScene.PosX != revealInfo.meshMinX || revealedScene.PosY != revealInfo.meshMinY || revealedScene.SnoScene.Sno != revealInfo.sno))
						{
							revealWorldScenes.Remove(revealInfo.sSceneID);
							revealedScene = null;
						}
						if (revealedScene != null)
						{
							continue;
						}
					}
					else
					{
						revealWorldScenes = new Dictionary<uint, Scene>();
						scenesByWorld.Add(revealInfo.WorldId, revealWorldScenes);
					}
					SnoScene? revealSnoScene = SnoData.Scenes.GetScene(revealInfo.sno);
					if (revealSnoScene != null)
					{
						uint worldSno = GetWorldSno(revealInfo.WorldId);
						Scene revealCreated = new Scene(revealSnoScene, null, worldSno, revealInfo.sSceneID, 0u, revealInfo.meshMinX, revealInfo.meshMinY, revealInfo.meshMaxX, revealInfo.meshMaxY, 0f);
						revealWorldScenes.Add(revealInfo.sSceneID, revealCreated);
					}
				}
			}
		}
		return true;
	}

	public void Clear()
	{
		scenesByWorld.Clear();
		worldSnoByWorldId.Clear();
	}

	internal void GenerateSceneHints()
	{
		SceneHints.Clear();
		if (CoreCollector.LocalPlayer?.SnoArea == null || CoreCollector.LocalPlayer.SnoArea.Code.StartsWith("x1_lr_level_", ignoreCase: false, CultureInfo.InvariantCulture))
		{
			return;
		}
		foreach (Scene scene in GetScenes(CoreCollector.LocalPlayer.WorldId))
		{
			if (scene.SnoScene.Hint == null)
			{
				continue;
			}
			bool coveredByPortal = false;
			foreach (Portal portal in CoreCollector.ActorCollector.PortalsByAnnId.Values)
			{
				if (portal.Scene != null && (portal.Scene.SnoScene == scene.SnoScene || (portal.Scene.PosX <= scene.PosX && portal.Scene.PosY <= scene.PosY && portal.Scene.W >= scene.W && portal.Scene.H >= scene.H)))
				{
					coveredByPortal = true;
					break;
				}
			}
			if (!coveredByPortal)
			{
				float centerX = scene.PosX + scene.W / 2f;
				float centerY = scene.PosY + scene.H / 2f;
				if (scene.SnoScene.Hint.FloorCoordinate == null)
				{
					(scene.SnoScene.Hint as SceneHint).FloorCoordinate = Window.CreateWorldCoordinate(centerX, centerY, 0f);
				}
				else
				{
					scene.SnoScene.Hint.FloorCoordinate.Set(centerX, centerY, 0f);
				}
				SceneHints.Add(scene.SnoScene.Hint);
			}
		}
	}
}
