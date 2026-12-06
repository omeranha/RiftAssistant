using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RiftAssistant.Engine;

internal class HeapScanner
{
	internal LocalHeapCache localHeapCache = null!;

	private readonly Dictionary<string, Func<bool>> blockValidateFuncs = [];

	private const int MaxIncompleteScans = 20;

	private const long LobbyRetryMilliseconds = 5000;

	private r_PlayerData playerData;

	private int incompleteScans;

	private long nextLobbyScan;

	private bool battleNetClientMissingLogged;

	private bool realmMissingLogged;

	public long ObjectManagerAddress { get; private set; }

	public long AcdManagerAddress { get; private set; }

	public long AcdManager_ACDs_Offset { get; private set; }

	public long PlayerDataManagerAddress { get; private set; }

	public long PlayerAddress { get; private set; }

	public long LevelAreaAddress { get; private set; }

	public long TrickleManagerAddress { get; private set; }

	public long BattleNetClientAddress { get; private set; }

	public long GameStateAddress { get; private set; }

	public long RealmAddress { get; private set; }

	public int Offset_Realm_ServerGateway { get; } = 32;

	public uint CryptoKey_Actor_AcdId { get; private set; }

	public uint CryptoKey_ACD_ActorSNO { get; private set; }

	public uint CryptoKey_ACD_SSceneID { get; private set; }

	public uint CryptoKey_ACD_SWorldID { get; private set; }

	public uint CryptoKey_PlayerData_AreaSno { get; private set; }

	public uint CryptoKey_PlayerData_ActorId { get; private set; }

	public uint CryptoKey_PlayerData_AcdId { get; private set; }

	public uint UInt32_7 { get; private set; }

	public uint CryptoKey_PlayerData_HostAreaSno { get; private set; }

	internal HeapScanner()
	{
	}

	public void ClearObjectManagerAddr()
	{
		ObjectManagerAddress = 0L;
	}

	public void Reset()
	{
		incompleteScans = 0;
		nextLobbyScan = 0;
		blockValidateFuncs.Clear();
		ObjectManagerAddress = 0L;
		AcdManagerAddress = 0L;
		AcdManager_ACDs_Offset = 0L;
		PlayerDataManagerAddress = 0L;
		PlayerAddress = 0L;
		LevelAreaAddress = 0L;
		TrickleManagerAddress = 0L;
		BattleNetClientAddress = 0L;
		GameStateAddress = 0L;
		RealmAddress = 0L;
	}

	public uint DetermineCryptoKey_ActorACDID(IEnumerable<uint> actorIds, IEnumerable<uint> collection)
	{
		Dictionary<uint, bool> keyCandidates = new Dictionary<uint, bool>();
		List<uint> actorIdList = actorIds.ToList();
		HashSet<uint> hashSet = new HashSet<uint>(collection);
		foreach (uint actorId in actorIds) {
			foreach (uint acdId in hashSet) {
				uint candidateKey = actorId ^ acdId;
				if (!keyCandidates.ContainsKey(candidateKey)) {
					bool value = CrossReferenceActorsWithACDs(actorIdList, hashSet, candidateKey);
					keyCandidates.Add(candidateKey, value);
				} else if (keyCandidates[candidateKey] && !CrossReferenceActorsWithACDs(actorIdList, hashSet, candidateKey)) {
					keyCandidates[candidateKey] = false;
				}
			}
		}
		return keyCandidates.FirstOrDefault((KeyValuePair<uint, bool> candidate) => candidate.Value).Key;
	}

	private static bool CrossReferenceActorsWithACDs(List<uint> actorIds, HashSet<uint> hashSet, uint key)
	{
		foreach (uint actorId in actorIds) {
			uint decodedId = actorId ^ key;
			if (decodedId != uint.MaxValue && decodedId != 0 && !hashSet.Contains(decodedId)) {
				return false;
			}
		}
		return true;
	}

	public bool IsScanRequired()
	{
		int failedBlockCount = 0;
		foreach (var blockValidateFunc in blockValidateFuncs) {
			if (!blockValidateFunc.Value()) {
				failedBlockCount++;
			}
		}
		return failedBlockCount > 0 || HasMissingStructures();
	}

	private bool HasInGameStructures => AcdManagerAddress != 0 && PlayerAddress != 0 && PlayerDataManagerAddress != 0 && LevelAreaAddress != 0;

	// A scan made on the login screen or in the lobby cannot find what only exists later, and no block check would fail to ask for another one.
	public bool HasMissingStructures()
	{
		if (ObjectManagerAddress == 0) return false;

		if (GameWindowManager.Read<int>(ObjectManagerAddress + D3Memory.Offset_ObjectManager_InGameFlag) != 0) {
			return !HasInGameStructures && incompleteScans < MaxIncompleteScans;
		}

		incompleteScans = 0;
		return BattleNetClientAddress == 0 && Environment.TickCount64 >= nextLobbyScan;
	}

	public void Scan()
	{
		if (GameWindowManager.Window.Handle == IntPtr.Zero) return;

		localHeapCache ??= new LocalHeapCache();
		localHeapCache.Init(AddressList.PtrMemoryManager);
		blockValidateFuncs.Clear();

		if (!ScanObjectManager()) return;

		int inGameFlag = GameWindowManager.Read<int>(ObjectManagerAddress + D3Memory.Offset_ObjectManager_InGameFlag);
		bool inGame = inGameFlag != 0;
		if (inGame) {
			ScanLevelArea();
		} else {
			LevelAreaAddress = 0L;
		}
		long acdContainerAddress = FindContainerByItemSize(localHeapCache, "acd", Constants.ACD_SizeOf);
		ScanACDManager(acdContainerAddress);
		ScanPlayer();
		ScanPlayerDataManager();
		ScanTrickleManager();
		ScanBattleNetClient();
		ScanGameState();
		ScanRealm();
		localHeapCache.ClearSmallBlocksCache();
		TrackMissingStructures(inGame);
	}

	private void TrackMissingStructures(bool inGame)
	{
		nextLobbyScan = Environment.TickCount64 + LobbyRetryMilliseconds;
		if (!inGame) {
			incompleteScans = 0;
		} else if (HasInGameStructures) {
			incompleteScans = 0;
		} else {
			incompleteScans++;
			Logger.Info($"[heap scanner] in-game structures missing, scan {incompleteScans} of {MaxIncompleteScans}: acd={AcdManagerAddress != 0} player={PlayerAddress != 0} playerData={PlayerDataManagerAddress != 0} levelArea={LevelAreaAddress != 0}");
		}

		if (BattleNetClientAddress == 0 && !battleNetClientMissingLogged) {
			battleNetClientMissingLogged = true;
			Logger.Info("[heap scanner] Battle.net client not found yet, looking again every 5 seconds");
		} else if (BattleNetClientAddress != 0 && battleNetClientMissingLogged) {
			battleNetClientMissingLogged = false;
			Logger.Info("[heap scanner] Battle.net client found");
		}
	}

	private void ScanRealm()
	{
		int size = AlignedSize(448, 32);
		long foundAddress = localHeapCache.GetSmallBlocksWithSize_OrPlus0x20(size).Where(IsRealmAddress).FirstOrDefault();
		if (foundAddress != 0) {
			if (foundAddress != RealmAddress) {
				RealmAddress = foundAddress;
			}
			realmMissingLogged = false;
			int blockSize = localHeapCache.GetSizeOfBlock(RealmAddress);
			blockValidateFuncs["RealmAddress"] = () => IsRealmAddress(RealmAddress) && localHeapCache.VerifyBlock(RealmAddress, blockSize);
			return;
		}
		RealmAddress = 0L;
		if (!realmMissingLogged) {
			realmMissingLogged = true;
			Logger.Info("[ERROR] can't find realm.");
		}
	}

	private bool IsRealmAddress(long realmAddress)
	{
		string serverGateway = GameWindowManager.ReadString(realmAddress + Offset_Realm_ServerGateway, 128, Encoding.UTF8, true);
		if (!string.IsNullOrEmpty(serverGateway)) {
			return serverGateway.Contains("actual.battle.net");
		}
		return false;
	}

	private void ScanACDManager(long acdContainerAddress)
	{
		IEnumerable<long> mainBlocksWithSize = localHeapCache.GetMainBlocksWithSize(24800);
		long foundAddress = 0L;
		int acdsOffset = 0;
		foreach (long blockAddress in mainBlocksWithSize) {
			if (TryFindAcdBlockOffset(blockAddress, acdContainerAddress, out acdsOffset)) {
				foundAddress = blockAddress;
				break;
			}
		}
		if (foundAddress != 0L) {
			if (foundAddress != AcdManagerAddress) {
				AcdManagerAddress = foundAddress;
			}
			AcdManager_ACDs_Offset = acdsOffset;
			int sizeOfBlock = localHeapCache.GetSizeOfBlock(AcdManagerAddress);
			blockValidateFuncs["AcdManagerAddress"] = () => localHeapCache.VerifyBlock(AcdManagerAddress, sizeOfBlock);
			return;
		}
		AcdManagerAddress = 0L;

	}

	private void ScanPlayerDataManager()
	{
		int alignedSize = AlignedSize(8 * Constants.PlayerData_SizeOf + D3Memory.Offset_PlayerDataManager_Elements, 32);
		int localPlayerIndex = GameWindowManager.Read<int>(PlayerAddress + D3Memory.Offset_Player_LocalPlayerIndex);
		IEnumerable<long> mainBlocksWithSize = localHeapCache.GetMainBlocksWithSize(alignedSize);
		long foundAddress = mainBlocksWithSize.Where(delegate (long candidateAddress) {
			if (localHeapCache.ReadUInt32(candidateAddress, 40L) != CoreCollector.Magic_600DF00D) {
				return false;
			}
			long playerDataAddress = candidateAddress + D3Memory.Offset_PlayerDataManager_Elements + Constants.PlayerData_SizeOf * localPlayerIndex;
			playerData = GameWindowManager.Read<r_PlayerData>(playerDataAddress, size: Constants.PlayerData_SizeOf);
			return (playerData.UsedKanaiItemSno1 == uint.MaxValue || SnoData.Items.SnoExits(playerData.UsedKanaiItemSno1)) && (playerData.UsedKanaiItemSno2 == uint.MaxValue || SnoData.Items.SnoExits(playerData.UsedKanaiItemSno2)) && (playerData.UsedKanaiItemSno3 == uint.MaxValue || SnoData.Items.SnoExits(playerData.UsedKanaiItemSno3));
		}).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != PlayerDataManagerAddress) {
				PlayerDataManagerAddress = foundAddress;
			}
			int sizeOfBlock = localHeapCache.GetSizeOfBlock(PlayerDataManagerAddress);
			blockValidateFuncs["PlayerDataManagerAddress"] = () => localHeapCache.ReadUInt32(PlayerDataManagerAddress, 40L) == CoreCollector.Magic_600DF00D && localHeapCache.VerifyBlock(PlayerDataManagerAddress, sizeOfBlock);
			return;
		}
		PlayerDataManagerAddress = 0L;
	}

	private void ScanPlayer()
	{
		int alignedSize = AlignedSize(41952, 32);
		long foundAddress = localHeapCache.GetMainBlocksWithSize(alignedSize).Where(HasFloatingNumberAllocator).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != PlayerAddress) {
				PlayerAddress = foundAddress;
			}
			int sizeOfBlock = localHeapCache.GetSizeOfBlock(PlayerAddress);
			blockValidateFuncs["PlayerAddress"] = () => HasFloatingNumberAllocator(PlayerAddress) && localHeapCache.VerifyBlock(PlayerAddress, sizeOfBlock);
			return;
		}
		PlayerAddress = 0L;
	}

	private bool HasFloatingNumberAllocator(long playerAddress)
	{
		long allocatorAddress = playerAddress + D3Memory.Offset_Player_FloatingNumbers + D3Memory.FloatingNumberAllocatorOffset;
		return localHeapCache.ReadUInt32(allocatorAddress, 40L) == CoreCollector.Magic_600DF00D;
	}

	private bool ScanObjectManager()
	{
		int objectManagerSize = AlignedSize(D3Memory.ObjectManager_SizeOf, 32);
		int alignedSize = AlignedSize(304, 32);
		IEnumerable<long> mainBlocksWithSize = localHeapCache.GetMainBlocksWithSize(objectManagerSize);
		long foundAddress = mainBlocksWithSize.Where(delegate (long candidateAddress) {
			long worldsAddress = localHeapCache.ReadInt64(candidateAddress, D3Memory.Offset_ObjectManager_Worlds);
			int worldsBlockSize = localHeapCache.GetSizeOfBlock(worldsAddress);
			if (worldsBlockSize == 0 || !localHeapCache.IsBlockSizeEqual_OrPlus0x20(worldsBlockSize, alignedSize)) {
				return false;
			}
			int worldCount = localHeapCache.ReadInt32(worldsAddress, 256L);
			if (worldCount <= 0)
			{
				return false;
			}
			long worldItemsAddress = localHeapCache.ReadInt64(worldsAddress, 288L);
			int worldItemsBlockSize = localHeapCache.GetSizeOfBlock(worldItemsAddress);
			return worldItemsBlockSize != 0 && localHeapCache.IsBlockSizeEqual_OrPlus0x20(worldItemsBlockSize, 152 * worldCount);
		}).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != ObjectManagerAddress) {
				ObjectManagerAddress = foundAddress;
			}
			int objectManagerBlockSize = localHeapCache.GetSizeOfBlock(ObjectManagerAddress);
			blockValidateFuncs["ObjectManagerAddress"] = () => localHeapCache.VerifyBlock(ObjectManagerAddress, objectManagerBlockSize);
			return true;
		}
		ObjectManagerAddress = 0L;
		return false;
	}

	private void ScanGameState()
	{
		int alignedSize = AlignedSize(D3Memory.SizeOf_GameState, 32);
		long moduleBase = GameWindowManager.MainModuleHandle.ToInt64();
		long foundAddress = (from candidate in localHeapCache.GetSmallBlocksWithSize_OrPlus0x20(alignedSize)
					where IsValidGameState(candidate, moduleBase)
					select candidate).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != GameStateAddress) {
				GameStateAddress = foundAddress;
			}
			blockValidateFuncs["GameStateAddress"] = () => IsValidGameState(GameStateAddress, moduleBase);
			return;
		}
		GameStateAddress = 0L;
	}

	internal bool IsValidGameState(long gameStateAddress, long moduleBase)
	{
		long validation1 = localHeapCache.ReadInt64(gameStateAddress, D3Memory.Offset_GameState_Validation1);
		long validation2 = localHeapCache.ReadInt64(gameStateAddress, D3Memory.Offset_GameState_Validation2);
		if (validation1 <= moduleBase || validation2 <= moduleBase) {
			return false;
		}
		if (validation1 != validation2 - 40) {
			return false;
		}
		if (localHeapCache.ReadInt32(gameStateAddress, D3Memory.Offset_GameState_Validation3) != 0)
		{
			return false;
		}
		int loadingScreenEnabled = GameWindowManager.Read<int>(gameStateAddress + D3Memory.Offset_GameState_LoadingScreenEnabled);
		if (loadingScreenEnabled != 0 && loadingScreenEnabled != 1) {
			return false;
		}
		int isGamePaused = GameWindowManager.Read<int>(gameStateAddress + D3Memory.Offset_GameState_IsGamePaused);
		if (isGamePaused != 0) {
			return isGamePaused == 1;
		}
		return true;
	}

	private void ScanBattleNetClient()
	{
		int alignedSize = AlignedSize(3648, 32);
		long foundAddress = localHeapCache.GetMainBlocksWithSize(alignedSize).Concat(localHeapCache.GetMainBlocksWithSize(alignedSize + 32)).Where(delegate (long candidateAddress) {
			long firstBlockAddress = localHeapCache.ReadInt64(candidateAddress, 312L);
			int firstBlockSize = localHeapCache.GetSizeOfBlock(firstBlockAddress);
			if (firstBlockSize != 0 && localHeapCache.IsBlockSizeEqual_OrPlus0x20(firstBlockSize, 832)) {
				long secondBlockAddress = localHeapCache.ReadInt64(candidateAddress, 320L);
				int secondBlockSize = localHeapCache.GetSizeOfBlock(secondBlockAddress);
				if (secondBlockSize != 0 && localHeapCache.IsBlockSizeEqual_OrPlus0x20(secondBlockSize, 384)) {
					int num4 = GameWindowManager.Read<int>(firstBlockAddress + 88);
					int num5 = GameWindowManager.Read<int>(firstBlockAddress + 104);
					if (num5 >= 0 && num4 >= 0 && num5 <= num4) {
						return true;
					}
				}
			}
			return false;
		})
			.FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != BattleNetClientAddress) {
				BattleNetClientAddress = foundAddress;
			}
			int clientBlockSize = localHeapCache.GetSizeOfBlock(BattleNetClientAddress);
			blockValidateFuncs["BattleNetClientAddress"] = () => localHeapCache.VerifyBlock(BattleNetClientAddress, clientBlockSize);
			return;
		}
		BattleNetClientAddress = 0L;
	}

	private void ScanLevelArea()
	{
		int alignedSize = AlignedSize(2432, 32);
		IEnumerable<long> mainBlocksWithSize = localHeapCache.GetMainBlocksWithSize(alignedSize);
		AreaContainer areaContainer = new();
		long foundAddress = mainBlocksWithSize.Where(delegate (long candidateAddress) {
			areaContainer = GameWindowManager.Read<AreaContainer>(candidateAddress);
			if (localHeapCache.GetSizeOfBlock(areaContainer.PrimaryAreaPtr) == 0) {
				return false;
			}
			if (localHeapCache.GetSizeOfBlock(areaContainer.SecondaryAreaPtr) == 0) {
				return false;
			}
			long primaryAreaDataAddress = GameWindowManager.Read<long>(areaContainer.PrimaryAreaPtr + 8);
			if (GameWindowManager.Read<uint>(primaryAreaDataAddress + 40) != CoreCollector.Magic_600DF00D) {
				return false;
			}
			long secondaryAreaDataAddress = GameWindowManager.Read<long>(areaContainer.SecondaryAreaPtr + 8);
			return GameWindowManager.Read<uint>(secondaryAreaDataAddress + 40) == CoreCollector.Magic_600DF00D;
		}).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != LevelAreaAddress) {
				LevelAreaAddress = foundAddress;
			}
			int sizeOfBlock = localHeapCache.GetSizeOfBlock(LevelAreaAddress);
			blockValidateFuncs["LevelAreaAddress"] = () => localHeapCache.VerifyBlock(LevelAreaAddress, sizeOfBlock);
		} else {
			LevelAreaAddress = 0L;
		}
	}

	private void ScanTrickleManager()
	{
		int managerSize = AlignedSize(16, 32);
		int alignedSize = AlignedSize(48, 32);
		long foundAddress = localHeapCache.GetSmallBlocksWithSize_OrPlus0x20(managerSize).Where(delegate (long candidateAddress) {
			long blockAddress = localHeapCache.ReadInt64(candidateAddress, AddressList.Offset_Trickle_Block0);
			int sizeOfBlock = localHeapCache.GetSizeOfBlock(blockAddress);
			if (sizeOfBlock != 0 && localHeapCache.IsBlockSizeEqual_OrPlus0x20(sizeOfBlock, alignedSize) && localHeapCache.ReadUInt32(blockAddress, 40L) == CoreCollector.Magic_600DF00D) {
				long linkedAddress = localHeapCache.ReadInt64(candidateAddress, AddressList.Offset_Trickle_Ptr8);
				if (localHeapCache.GetSizeOfBlock(linkedAddress) != 0) {
					blockAddress = localHeapCache.ReadInt64(linkedAddress, AddressList.Offset_Trickle_Ptr24);
					sizeOfBlock = localHeapCache.GetSizeOfBlock(blockAddress);
					if (sizeOfBlock != 0 && localHeapCache.IsBlockSizeEqual_OrPlus0x20(sizeOfBlock, alignedSize) && localHeapCache.ReadUInt32(blockAddress, 40L) == CoreCollector.Magic_600DF00D) {
						return true;
					}
				}
			}
			return false;
		}).FirstOrDefault();
		if (foundAddress != 0L) {
			if (foundAddress != TrickleManagerAddress) {
				TrickleManagerAddress = foundAddress;
			}
			int managerBlockSize = localHeapCache.GetSizeOfBlock(TrickleManagerAddress);
			blockValidateFuncs["TrickleManagerAddress"] = () => localHeapCache.VerifyBlock(TrickleManagerAddress, managerBlockSize);
			return;
		}
		TrickleManagerAddress = 0L;
	}

	private long FindContainerByItemSize(LocalHeapCache heapCache, string containerName, int itemSize)
	{
		var candidates = heapCache.GetSmallBlocksWithSize_OrPlus0x20(AlignedSize(364, 64));
		int candidateCount = 0;

		foreach (long address in candidates) {
			candidateCount++;
			if (heapCache.ReadUInt32(address, 328L) != CoreCollector.Magic_600DF00D) continue;

			int itemCount = heapCache.ReadInt32(address, 256L);
			if (itemCount <= 0) continue;

			long blockTable = heapCache.ReadInt64(address, 288L);
			long firstBlock = heapCache.ReadInt64(blockTable, 0L);
			int actualSize = heapCache.GetSizeOfBlock(firstBlock) * heapCache.ReadInt32(address, 296L);

			if (heapCache.IsBlockSizeEqual_OrPlus0x20(actualSize, itemSize * itemCount)) return address;
		}

		Logger.Info("[ERROR] '" + containerName + "' container candidate count: " + candidateCount + ", struct size: " + itemSize);
		throw new Exception("can't find '" + containerName + "' container");
	}
	public static int AlignedSize(int size, int alignment)
	{
		return (size + (alignment - 1)) / alignment * alignment;
	}

	public bool TryFindAcdBlockOffset(long blockAddress, long acdContainerAddress, out int acdsOffset)
	{
		int pointerIndex = Array.IndexOf(localHeapCache.ReadBlockPointers(blockAddress, localHeapCache.GetSizeOfBlock(blockAddress)), acdContainerAddress);
		if (pointerIndex != -1) {
			acdsOffset = pointerIndex * 8;
			return true;
		}
		acdsOffset = 0;
		return false;
	}

}
