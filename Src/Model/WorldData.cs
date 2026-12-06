#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Model;

internal sealed class Areas
{

	private readonly Dictionary<uint, SnoArea> allAreas = new Dictionary<uint, SnoArea>(500);

	public SnoAct[] AllActs { get; } = new SnoAct[5];

	public IEnumerable<SnoArea> AllAreas => allAreas.Values;

	public SnoArea? GetSnoArea(uint sno)
	{
		allAreas.TryGetValue(sno, out var value);
		return value;
	}

	internal Areas()
	{
		using (DataReader dataReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("acts.bin"))))
		{
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				uint actSno = dataReader.ReadUInt32();
				int actNumber = dataReader.ReadPackedInt32();
				int waypointCount = dataReader.ReadPackedInt32();
				SnoAct snoAct = new SnoAct(actSno, actNumber);
				AllActs[actNumber - 1] = snoAct;
				for (int i = 0; i < waypointCount; i++)
				{
					uint waypointWorldSno = dataReader.ReadUInt32();
					uint waypointAreaSno = dataReader.ReadUInt32();
					snoAct.Waypoints.Add(new SnoActWaypoint(waypointWorldSno, waypointAreaSno));
				}
			}
		}
		string[] lines = SnoResourceHelper.GetLevelAreas().Split('\n');
		foreach (string line in lines)
		{
			if (line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) || string.IsNullOrEmpty(line))
			{
				continue;
			}
			string[] columns = line.Split('\t');
			uint areaSno = uint.Parse(columns[0], CultureInfo.InvariantCulture);
			int act = int.Parse(columns[1]);
			string areaCode = columns[2];
			string? nameLocalized = SnoData.Strings.GetStringByCode(StringListSnoEnum._levelareanames, areaCode);
			string? nameEnglish = SnoData.Strings.GetStringByCodeEnglish(StringListSnoEnum._levelareanames, areaCode);
			if (nameLocalized != null)
			{
				if (areaCode == "A4_dun_Hell_Portal_01" || areaCode == "A4_dun_Hell_Portal_02")
				{
					nameLocalized = SnoData.Strings.GetStringByCode(areaCode + "_OpenWorld");
					nameEnglish = SnoData.Strings.GetStringByCodeEnglish(areaCode + "_OpenWorld");
				}
				if (areaCode.StartsWith("X1_LR_Level_"))
				{
					nameLocalized = areaCode.Replace("X1_LR_Level_", "Rift Level ");
					nameEnglish = areaCode.Replace("X1_LR_Level_", "Rift Level ");
				}
			}
			AreaType areaType = (AreaType)Enum.Parse(typeof(AreaType), columns[3], ignoreCase: true);
			bool isRandom = columns[4] == "true";
			string areaGroupInWorld = columns[5];
			bool isTown = columns[6] == "true";
			uint hostAreaSno = uint.Parse(columns[7], CultureInfo.InvariantCulture);
			SnoArea value = new SnoArea(areaSno, areaCode.ToLower(CultureInfo.InvariantCulture), act, nameLocalized, nameEnglish, areaType, isRandom, areaGroupInWorld, isTown, hostAreaSno);
			allAreas.Add(areaSno, value);
		}
	}
}

internal static class Custom
{
	internal sealed class UnknownSnoArea : SnoArea
	{
		private readonly uint _id;

		internal UnknownSnoArea(uint id = uint.MaxValue) : base(id, string.Empty, 0, "!! Missing area name !!", "!! Missing area name !!", AreaType.Normal, false, string.Empty, false, 0)
		{
			_id = id;
		}

		public override bool Equals(object obj) => obj is UnknownSnoArea other && _id == other._id;

		public override int GetHashCode() => _id.GetHashCode();
	}

	internal static readonly SnoArea dummy_snoarea_unknown;

	internal static uint GetAreaSno(Player player)
	{
		uint areaSnoEncrypted = player.RawPlayerData.AreaSnoEncrypted;
		if (areaSnoEncrypted == uint.MaxValue && player.IsMe)
		{
			long levelAreaAddress = CoreCollector.HeapScanner.LevelAreaAddress;
			if (levelAreaAddress != 0L)
			{
				areaSnoEncrypted = GameWindowManager.Read<uint>(levelAreaAddress + Constants.LevelArea_AreaSno_Offset);
			}
		}
		return areaSnoEncrypted;
	}

	internal unsafe static void SetSnoAreaForPlayer(Player player)
	{
		uint areaSnoEncrypted = player.RawPlayerData.AreaSnoEncrypted;
		if (areaSnoEncrypted != uint.MaxValue)
		{
			player.SnoArea = SnoData.Areas.GetSnoArea(areaSnoEncrypted);
			return;
		}
		if (player.IsMe)
		{
			long levelAreaAddress = CoreCollector.HeapScanner.LevelAreaAddress;
			if (levelAreaAddress != 0L)
			{
				areaSnoEncrypted = GameWindowManager.Read<uint>(levelAreaAddress + Constants.LevelArea_AreaSno_Offset);
			}
			player.SnoArea = SnoData.Areas.GetSnoArea(areaSnoEncrypted);
			return;
		}
		fixed (r_PlayerData* rawPlayerData = &player.RawPlayerData)
		{
			byte* ptr = (byte*)rawPlayerData;
			ptr += Constants.PlayerData_HostAreaSno_Offset;
			areaSnoEncrypted = *(uint*)ptr;
		}
		if (SnoData.Areas.GetSnoArea(areaSnoEncrypted) != null)
		{
			player.SnoArea = dummy_snoarea_unknown;
		}
		else
		{
			player.SnoArea = null;
		}
	}

	static Custom()
	{
		dummy_snoarea_unknown = new UnknownSnoArea();
	}
}

internal class Map
{
	public readonly int maxIndex;

	private long bucketsAddress;

	internal long[] Buckets;

	private int mask;

	public bool IsValid;

	private r_Map[] maps = new r_Map[1];

	public readonly Allocator allocator;

	public long Address { get; private set; }

	public int MaxIndex { get; private set; }

	public Map(int maxEntries, bool hasEntryAllocator = true)
	{
		maxIndex = maxEntries;
		if (hasEntryAllocator)
		{
			allocator = new Allocator(maxEntries, "EntryAllocator");
		}
	}

	public void SetAddress(long primaryAreaPtr)
	{
		Address = primaryAreaPtr;
		IsValid = primaryAreaPtr != 0;
		bucketsAddress = primaryAreaPtr + 28;
		if (IsValid)
		{
			maps[0] = GameWindowManager.Read<r_Map>(primaryAreaPtr);
			MaxIndex = maps[0].MaxIndex;
			mask = maps[0].Mask;
			if (MaxIndex < -1 || MaxIndex > maxIndex)
			{
				MaxIndex = maxIndex;
			}
		}
		else
		{
			MaxIndex = -1;
		}
		if (allocator != null)
		{
			allocator.Snapshot(maps[0].PtrBucketAllocator);
			return;
		}
		if (Buckets == null || Buckets.Length < MaxIndex + 1 || MaxIndex == 0)
		{
			Buckets = new long[MaxIndex + 1];
		}
		if (MaxIndex > -1)
		{
			Buckets = GameWindowManager.ReadArray<long>(bucketsAddress, MaxIndex + 1);
		}
	}

	public long GetBucketAddress(uint id)
	{
		uint hash = id ^ (id >> 12);
		int bucket = (int)(mask & hash);
		if (Buckets != null && bucket > 0 && bucket <= MaxIndex)
		{
			return Buckets[bucket];
		}
		return GameWindowManager.Read<long>(bucketsAddress + bucket * 8);
	}
}

public class Quest(SnoQuest quest)
{
	private readonly Stopwatch stopwatch = new();

	public SnoQuest SnoQuest { get; set; } = quest;

	public int CreatedOn { get; set; }

	public uint QuestStepId { get; set; }

	public SnoQuestStep? QuestStep { get; set; }

	public QuestState State { get; set; }

	public Stopwatch CompletedOn { get; } = new Stopwatch();

	public Stopwatch StartedOn { get; } = new Stopwatch();

	public float Progress { get; set; }

	public int Counter { get; set; }

	public override string ToString()
	{
		return SnoQuest.NameLocalized + " (" + SnoQuest.Type.ToString() + ")" + ((QuestStep != null) ? (", step#" + QuestStep.Id) : null) + ", " + State;
	}

	public bool IsFinished(uint stepId)
	{
		bool stepDone = false;
		if (stepId != uint.MaxValue) {
			if (QuestStep != null && QuestStep.Id != stepId) {
				stepDone = true;
			}
		} else if (State == QuestState.completed) {
			stepDone = true;
		}
		if (stepDone) {
			stopwatch.Start();
			if (stopwatch.ElapsedMilliseconds > 2000) {
				return true;
			}
		}
		return false;
	}
}

public class Scene
{
	public SnoScene SnoScene { get; set; }

	public SnoArea? SnoArea { get; set; }

	public uint WorldSno { get; set; }

	public uint NavMeshId { get; set; }

	public uint SceneId { get; set; }

	public float PosX { get; set; }

	public float PosY { get; set; }

	public float MaxX { get; set; }

	public float MaxY { get; set; }

	public float W { get; set; }

	public float H { get; set; }

	public float Z { get; set; }

	public string CalculatedPosId { get; set; }

	public uint UInt32_0 { get; set; }

	public Scene(SnoScene snoScene, SnoArea? snoArea, uint worldSno, uint sSceneID, uint sceneId, float meshMinX, float meshMinY, float meshMaxX, float meshMaxY, float meshMaxZ)
	{
		SnoScene = snoScene;
		SnoArea = snoArea;
		WorldSno = worldSno;
		NavMeshId = sSceneID;
		SceneId = sceneId;
		PosX = meshMinX;
		PosY = meshMinY;
		MaxX = meshMaxX;
		MaxY = meshMaxY;
		Z = meshMaxZ;
		W = MaxX - PosX;
		H = MaxY - PosY;
		CalculatedPosId = PosX.ToString(CultureInfo.InvariantCulture) + PosY.ToString(CultureInfo.InvariantCulture);
	}
}

internal sealed class Scenes
{
	private readonly Dictionary<uint, SnoScene> allScenes = new Dictionary<uint, SnoScene>(3000);

	public IEnumerable<SnoScene> AllScenes => allScenes.Values;

	public SnoScene? GetScene(uint sno)
	{
		allScenes.TryGetValue(sno, out var value);
		return value;
	}

	internal Scenes()
	{
		using (DataReader dataReader = new DataReader(File.ReadAllBytes(GameDataCache.PathOf("scene.bin"))))
		{
			while (dataReader.Stream.Position < dataReader.Stream.Length)
			{
				uint sceneSno = dataReader.ReadUInt32();
				int navCellBinPosition = (int)dataReader.ReadPackedInt64();
				int navCellSavedCount = dataReader.ReadPackedInt32();
				int navSquareW = dataReader.ReadPackedInt32();
				int navSquareH = dataReader.ReadPackedInt32();
				int navSquareSavedCount = dataReader.ReadPackedInt32();
				int navSquareBinPosition = (int)dataReader.ReadPackedInt64();
				string sceneCode = dataReader.ReadString();
				SnoScene value = new SnoScene(sceneSno, navCellBinPosition, navCellSavedCount, navSquareW, navSquareH, navSquareSavedCount, navSquareBinPosition, sceneCode);
				allScenes.Add(sceneSno, value);
			}
		}
		string[] lines = SnoResourceHelper.GetSceneHints().Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i];
			if (!line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) && !string.IsNullOrEmpty(line))
			{
				if (line.EndsWith("\r"))
				{
					line = line.Substring(0, line.Length - 1);
				}
				string[] columns = line.Split('\t');
				uint sno = uint.Parse(columns[0], CultureInfo.InvariantCulture);
				string hintText = columns[1];
				SnoScene? scene = GetScene(sno);
				if (scene != null)
				{
					(scene as SnoScene).Hint = new SceneHint(hintText);
				}
			}
		}
	}
}

internal sealed class Worlds
{
	private readonly Dictionary<uint, SnoWorld> snoWorldsByKey = new Dictionary<uint, SnoWorld>(500);

	public SnoWorld? GetWorld(uint sno)
	{
		snoWorldsByKey.TryGetValue(sno, out var value);
		return value;
	}

	internal Worlds()
	{
		string[] lines = SnoResourceHelper.GetWorlds().Split('\n');
		int lineIndex = 0;
		while (lineIndex < lines.Length)
		{
			string line = lines[lineIndex];
			lineIndex++;
			if (line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) || string.IsNullOrEmpty(line))
			{
				continue;
			}
			string[] columns = line.Split('\t');
			uint worldSno = uint.Parse(columns[0], CultureInfo.InvariantCulture);
			SnoWorld snoWorld = new SnoWorld(worldSno);
			snoWorldsByKey.Add(worldSno, snoWorld);
			for (int i = 1; i < columns.Length; i++)
			{
				uint sno = uint.Parse(columns[i], CultureInfo.InvariantCulture);
				SnoArea? snoArea = SnoData.Areas.GetSnoArea(sno);
				snoWorld.SnoAreas.Add(snoArea);
				(snoArea as SnoArea).SnoWorld = snoWorld;
			}
			line = lines[lineIndex];
			lineIndex++;
			int sceneInfoCount = int.Parse(line, CultureInfo.InvariantCulture);
			for (int j = 0; j < sceneInfoCount; j++)
			{
				line = lines[lineIndex];
				lineIndex++;
				if (line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture))
				{
					line = lines[lineIndex];
					lineIndex++;
				}
				columns = line.Split('\t');
				float posX = float.Parse(columns[0], CultureInfo.InvariantCulture);
				float posY = float.Parse(columns[1], CultureInfo.InvariantCulture);
				float maxX = float.Parse(columns[2], CultureInfo.InvariantCulture);
				float maxY = float.Parse(columns[3], CultureInfo.InvariantCulture);
				uint sceneAreaSno = uint.Parse(columns[4], CultureInfo.InvariantCulture);
				SnoArea? sceneArea = SnoData.Areas.GetSnoArea(sceneAreaSno);
				if (columns.Length == 6)
				{
					uint sceneSno = uint.Parse(columns[5], CultureInfo.InvariantCulture);
					SnoScene? scene = SnoData.Scenes.GetScene(sceneSno);
					SnoWorldSceneInfoStatic sceneInfo = new SnoWorldSceneInfoStatic(posX, posY, maxX, maxY, sceneArea, scene);
					snoWorld.SceneInfos.Add(sceneInfo);
					continue;
				}
				SnoWorldSceneInfoRandom snoWorldSceneInfoRandom = new SnoWorldSceneInfoRandom(posX, posY, maxX, maxY, sceneArea);
				snoWorld.SceneInfos.Add(snoWorldSceneInfoRandom);
				for (int k = 5; k < columns.Length; k++)
				{
					uint candidateSceneSno = uint.Parse(columns[k], CultureInfo.InvariantCulture);
					SnoScene? candidateScene = SnoData.Scenes.GetScene(candidateSceneSno);
					snoWorldSceneInfoRandom.SnoScenes.Add(candidateScene);
				}
			}
		}
	}
}
