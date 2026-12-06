#nullable enable annotations
#nullable disable warnings
using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Text;

namespace RiftAssistant.Engine;

internal class D3Memory
{

	private int lastGameTick;

	private Stopwatch stopwatch = new();

	internal ExpandableContainer ACDContainer;

	internal ExpandableContainer ActorContainer;

	internal ExpandableContainer FastAttribGroupContainer;

	internal Container WorldContainer;

	internal Container SceneContainer;

	internal Allocator AttribAllocator;

	internal Allocator FloatingNumberAllocator;

	public string? CommandLineArgs;

	public bool? isOnPTR;

	public string? ServerGateway;

	private int lastLatencyHead = -1;

	private int lastLatencyTail = -1;

	public static int ObjectManager_SizeOf { get; } = 2976;

	public static int Offset_ObjectManager_RenderTick { get; } = 84;

	public static int Offset_ObjectManager_InGameFlag { get; } = 132;

	public static int Offset_ObjectManager_GameServerAddress { get; } = 196;

	public static int SizeOf_GameState { get; } = 384;

	public static int Offset_GameState_Validation3 { get; } = 28;

	public static int Offset_GameState_LoadingScreenEnabled { get; } = 108;

	public static int Offset_GameState_RiftProgressAccumulated { get; } = 260;

	public static int Offset_GameState_Validation1 { get; } = 280;

	public static int Offset_GameState_Validation2 { get; } = 288;

	public static int Offset_GameState_IsGamePaused { get; } = 348;

	public static int Offset_ObjectManager_Storage { get; } = 1976;

	public static int Offset_Storage_GameDifficulty { get; } = 4;

	public static int Offset_Storage_GameTick { get; } = 288;

	public static int Offset_PlayerDataManager_Elements { get; } = 96;

	public static int Offset_Storage_FastAttrib { get; } = 384;

	public static int Offset_FastAttrib_FastAttribGroups { get; } = 144;

	public static int Offset_Storage_QuestManager { get; } = 440;

	public static int Offset_Storage_WaypointManager { get; } = 528;

	public static int Offset_ObjectManager_Actors { get; } = 2592;

	public static int Offset_ObjectManager_Scenes { get; } = 2720;

	public static int Offset_ObjectManager_UIManager { get; } = 2824;

	public static int Offset_UIManager_SelectedActor1 { get; } = 9912;

	public static int Offset_UIManager_SelectedActor2 { get; } = 3680;

	public static int Offset_ObjectManager_Worlds { get; } = 2840;

	public static int Offset_Player_LocalPlayerIndex { get; } = 0;

	public static int Offset_Player_FloatingNumbers { get; } = 41496;

	public static int FloatingNumberAllocatorOffset { get; } = 32;

	public static int Offset_CircularBuffer_Free { get; } = 41800;

	public static int Offset_CircularBuffer_Head { get; } = 41808;

	public static int Offset_CircularBuffer_Tail { get; } = 41816;

	public static int Offset_CircularBuffer_Used { get; } = 41824;

	public static int Offset_CircularBuffer_Buffer { get; } = 41832;

	public static int Offset_ObjectManager_TimedEvents { get; } = 2936;

	public static int Unused { get; } = 12;

	public long ObjectManagerStorageAddress { get; private set; }

	public long UIManagerAddress { get; private set; }

	public long QuestManagerAddress { get; private set; }

	public long WaypointManagerAddress { get; private set; }

	public bool ObjectManager_GameState_HasValue { get; private set; }

	public bool GameState_Value_IsChallengeRiftGame { get; private set; }

	public int GameState_LoadingScreenEnabled_Value { get; private set; }

	public int GameState_Paused_Value { get; private set; }

	public float GameState_RiftProgressAccumulated_Value { get; private set; }

	public float MaxQuestProgress { get; } = 650f;

	public int CurrentTimedEventStartTick { get; private set; }

	public int CurrentTimedEventEndTick { get; private set; }

	public int CurrentTimedEventEndTickMod { get; private set; }

	public bool IsUiHidden { get; private set; }

	public int RenderTick { get; private set; }

	public int GameTick { get; private set; }

	public int LocalPlayerIndex { get; private set; }

	public GameDifficulty GameDifficulty { get; private set; }

	public BountyAct ActMapCurrentAct { get; private set; }

	public double AverageLatency { get; private set; }

	public double CurrentLatency { get; private set; }

	public uint SelectedActor1_AcdId { get; private set; }

	public uint SelectedActor2_AcdId { get; private set; }

	public D3Memory()
	{
		ACDContainer = new ExpandableContainer(8192, Constants.ACD_SizeOf);
		ActorContainer = new ExpandableContainer(8192, Constants.Actor_SizeOf);
		FastAttribGroupContainer = new ExpandableContainer(8192, Constants.FastAttribGroup_SizeOf);
		WorldContainer = new Container(128);
		SceneContainer = new Container(1024);
		AttribAllocator = new Allocator(8192, "rAttribAllocator");
		FloatingNumberAllocator = new Allocator(8192, "rFloatingNumberAllocator");
	}

	public void Reset()
	{
		CommandLineArgs = null;
		isOnPTR = null;
		ServerGateway = null;
		ObjectManager_GameState_HasValue = false;
		GameState_Value_IsChallengeRiftGame = false;
		GameState_LoadingScreenEnabled_Value = 0;
		GameState_Paused_Value = 0;
		GameState_RiftProgressAccumulated_Value = 0f;
		CurrentTimedEventStartTick = 0;
		CurrentTimedEventEndTick = 0;
		CurrentTimedEventEndTickMod = 0;
		IsUiHidden = false;
		RenderTick = 0;
		GameTick = 1;
		GameDifficulty = GameDifficulty.unknown;
		ObjectManagerStorageAddress = 0;
		UIManagerAddress = 0;
		QuestManagerAddress = 0;
		WaypointManagerAddress = 0;
		SelectedActor1_AcdId = 0;
		SelectedActor2_AcdId = 0;
		lastGameTick = 0;
		lastLatencyHead = -1;
		lastLatencyTail = -1;
		stopwatch.Reset();
	}

	public string ReadGameServerIP()
	{
		string serverAddress = GameWindowManager.ReadString(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_GameServerAddress, 128, Encoding.ASCII, true);
		if (!serverAddress.Contains(":")) {
			return serverAddress;
		}
		return serverAddress.Split(':')[0];
	}

	public void Update()
	{
		int inGameFlag = GameWindowManager.Read<int>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_InGameFlag);
		ObjectManager_GameState_HasValue = inGameFlag == 1 || inGameFlag == 6;
		GameState_Value_IsChallengeRiftGame = inGameFlag == 6;
		IsUiHidden = (GameWindowManager.Read<int>(AddressList.UiIsHiddenFlagAddress, true) & 0x400000) != 0;
		RenderTick = GameWindowManager.Read<int>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_RenderTick);
		if (!isOnPTR.HasValue) {
			CheckIsOnPTR(GameWindowManager.Process);
		}
		if (string.IsNullOrEmpty(ServerGateway)) {
			ReadGameServerIP();
			if (CoreCollector.HeapScanner.RealmAddress != 0L) {
				ServerGateway = GameWindowManager.ReadString(CoreCollector.HeapScanner.RealmAddress + CoreCollector.HeapScanner.Offset_Realm_ServerGateway, 65, Encoding.UTF8, true);
				if (!ServerGateway.Contains(".")) {
					ServerGateway = null;
				} else if (!string.IsNullOrEmpty(ServerGateway)) {
					ServerGateway = ServerGateway.Split('.')[0];
				}
			} else {
				ServerGateway = null;
			}
		}
		if (ObjectManager_GameState_HasValue) {
			GameState_LoadingScreenEnabled_Value = GameWindowManager.Read<int>(CoreCollector.HeapScanner.GameStateAddress + Offset_GameState_LoadingScreenEnabled);
			GameState_Paused_Value = GameWindowManager.Read<int>(CoreCollector.HeapScanner.GameStateAddress + Offset_GameState_IsGamePaused);
			GameState_RiftProgressAccumulated_Value = GameWindowManager.Read<float>(CoreCollector.HeapScanner.GameStateAddress + Offset_GameState_RiftProgressAccumulated);
			if (float.IsNaN(GameState_RiftProgressAccumulated_Value)) {
				GameState_RiftProgressAccumulated_Value = 0f;
			}
			if (GameState_RiftProgressAccumulated_Value > MaxQuestProgress) {
				GameState_RiftProgressAccumulated_Value = MaxQuestProgress;
			}
			long timedEventsAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_TimedEvents);
			long timedEventNode = GameWindowManager.Read<long>(timedEventsAddress);
			int visitedNodeCount = 0;
			while (timedEventNode != 0L && timedEventNode != uint.MaxValue && visitedNodeCount < 1000) {
				if (GameWindowManager.Read<int>(timedEventNode) != 382698) {
					visitedNodeCount++;
					timedEventNode = GameWindowManager.Read<long>(timedEventNode + 16);
					continue;
				}
				CurrentTimedEventStartTick = GameWindowManager.Read<int>(timedEventNode + 4);
				CurrentTimedEventEndTick = GameWindowManager.Read<int>(timedEventNode + 8);
				CurrentTimedEventEndTickMod = GameWindowManager.Read<int>(timedEventNode + 12);
				break;
			}
		}
		ObjectManagerStorageAddress = CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_Storage;
		LocalPlayerIndex = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_Player_LocalPlayerIndex);
		if (ObjectManager_GameState_HasValue) {
			ActMapCurrentAct = (BountyAct)GameWindowManager.Read<int>(AddressList.SelectedActOnMap, true);
			GameDifficulty = (GameDifficulty)GameWindowManager.Read<int>(ObjectManagerStorageAddress + Offset_Storage_GameDifficulty);
			int currentGameTick = GameWindowManager.Read<int>(ObjectManagerStorageAddress + Offset_Storage_GameTick);
			if (GameState_Paused_Value == 0) {
				if (lastGameTick == currentGameTick && stopwatch != null) {
					GameTick = currentGameTick + (int)Math.Floor((double)stopwatch.ElapsedMilliseconds * 60.0 / 1000.0);
				} else {
					stopwatch.Restart();
					GameTick = currentGameTick;
				}
				lastGameTick = currentGameTick;
			} else {
				GameTick = currentGameTick;
				lastGameTick = currentGameTick;
				stopwatch.Restart();
			}
			int bufferFree = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_CircularBuffer_Free);
			int bufferHead = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_CircularBuffer_Head);
			int bufferTail = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_CircularBuffer_Tail);
			int bufferUsed = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_CircularBuffer_Used);
			if (bufferUsed > 0 && (lastLatencyHead != bufferHead || lastLatencyTail != bufferTail)) {
				lastLatencyHead = bufferHead;
				lastLatencyTail = bufferTail;
				AverageLatency = 0.0;
				int bufferIndex = lastLatencyHead;
				int samplesRead = 0;
				while (bufferIndex != lastLatencyTail && samplesRead < 100) {
					samplesRead++;
					int latencySample = GameWindowManager.Read<int>(CoreCollector.HeapScanner.PlayerAddress + Offset_CircularBuffer_Buffer + bufferIndex * 4);
					AverageLatency += latencySample;
					bufferIndex = (bufferIndex + 1) % (bufferUsed + bufferFree);
					if (bufferIndex == bufferTail) {
						CurrentLatency = latencySample;
					}
				}
				AverageLatency = Math.Truncate(AverageLatency / (double)bufferUsed);
			}
			FloatingNumberAllocator.Snapshot(CoreCollector.HeapScanner.PlayerAddress + Offset_Player_FloatingNumbers + FloatingNumberAllocatorOffset);
		} else {
			GameTick = 1;
			GameDifficulty = GameDifficulty.unknown;
		}
		long actorsAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_Actors);
		long worldsAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_Worlds);
		long scenesAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_Scenes);
		long fastAttribAddress = GameWindowManager.Read<long>(ObjectManagerStorageAddress + Offset_Storage_FastAttrib);
		long fastAttribGroupsAddress = GameWindowManager.Read<long>(fastAttribAddress + Offset_FastAttrib_FastAttribGroups);
		AttribAllocator.Snapshot(fastAttribAddress); // Offset_FastAttrib_BucketAllocator1 == 0?
		long acdsAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.AcdManagerAddress + CoreCollector.HeapScanner.AcdManager_ACDs_Offset);
		ACDContainer.Snapshot(acdsAddress);
		ActorContainer.Snapshot(actorsAddress);
		FastAttribGroupContainer.Snapshot(fastAttribGroupsAddress);
		WorldContainer.Snapshot(worldsAddress);
		SceneContainer.Snapshot(scenesAddress);
		UIManagerAddress = GameWindowManager.Read<long>(CoreCollector.HeapScanner.ObjectManagerAddress + Offset_ObjectManager_UIManager);
		QuestManagerAddress = GameWindowManager.Read<long>(ObjectManagerStorageAddress + Offset_Storage_QuestManager);
		WaypointManagerAddress = GameWindowManager.Read<long>(ObjectManagerStorageAddress + Offset_Storage_WaypointManager);
		SelectedActor1_AcdId = GameWindowManager.Read<uint>(UIManagerAddress + Offset_UIManager_SelectedActor1);
		SelectedActor2_AcdId = GameWindowManager.Read<uint>(UIManagerAddress + Offset_UIManager_SelectedActor2);
	}

	private void CheckIsOnPTR(Process? process)
	{
		try {
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(new SelectQuery("SELECT CommandLine FROM Win32_Process WHERE ProcessId = " + process.Id));
			ManagementObject? managementObject = managementObjectSearcher.Get().Cast<ManagementObject>().FirstOrDefault();
			if (managementObject != null) {
				CommandLineArgs = (managementObject.Properties["CommandLine"].Value ?? "").ToString();
				isOnPTR = CommandLineArgs.Contains("OnlineService.PTR=true");
				return;
			}
		} catch (Exception) {
		}
		isOnPTR = null;
		CommandLineArgs = null;
	}
}
