using System;
using System.Collections.Generic;
using System.Linq;

namespace RiftAssistant.Engine;

internal class LocalHeapCache
{
	// Helper structures
	private struct BlockEntry
	{
		public long Address;
		public int Size;
	}

	private class SmallBlockGroup
	{
		public int Size;
		public long[] Entries = null!;
		public int Count;
	}

	private r_MemoryManager memoryManager = new();
	private r_LocalHeap localHeap = new();
	
	// Use arrays instead of dictionaries to reduce overhead
	private BlockEntry[] blockEntries = new BlockEntry[1000000]; // Pre-allocated array
	private int blockEntriesCount = 0;
	
	private long smallblocksnode_address;
	private int smallblocksnode_size;
	private long[]? smallblocksnode_data;
	
	// Use arrays for small blocks by size instead of Dictionary<List<long>>
	private SmallBlockGroup[] smallBlocksBySize = new SmallBlockGroup[100]; // Pre-allocated
	private int smallBlocksBySizeCount = 0;

	private MainBlock[] mainBlocks = new MainBlock[30000];
	private int mainBlocksCount = 0;

	public int MainBlocksCount => mainBlocksCount;
	public int SmallBlocksCount => smallBlocksBySize.Take(smallBlocksBySizeCount).Sum(g => g.Count);

	public void ClearSmallBlocksCache()
	{
		smallblocksnode_data = null;
	}

	public void Init(long ptrMemoryManager)
	{
		// Reset arrays instead of clearing dictionaries
		blockEntriesCount = 0;
		mainBlocksCount = 0;
		smallBlocksBySizeCount = 0;
		
		long address = GameWindowManager.Read<long>(ptrMemoryManager, true);
		memoryManager = GameWindowManager.Read<r_MemoryManager>(address);
		if (memoryManager.IsInitialized != 1)
		{
			throw new Exception("validation failed: memory manager");
		}
		
		localHeap = GameWindowManager.Read<r_LocalHeap>(memoryManager.PtrLocalHeap);
		if (localHeap.FirstNodeAddress + localHeap.TotalSize != localHeap.LastNodeAddress)
		{
			throw new Exception("validation failed: local heap");
		}
		
		long firstNodeAddress = localHeap.FirstNodeAddress;
		int nodeIndex = 0;
		int nodeSize;
		
		for (; firstNodeAddress <= localHeap.LastNodeAddress; firstNodeAddress += 32 + nodeSize)
		{
			uint nodeHeader = GameWindowManager.Read<uint>(firstNodeAddress + 24);
			nodeSize = (int)(nodeHeader >> 1);
			
			if ((nodeHeader & 1) == 1)
			{
				long nodeDataAddress = firstNodeAddress + 32;
				
				if (nodeIndex == 0)
				{
					smallblocksnode_address = nodeDataAddress;
					smallblocksnode_size = nodeSize;
					smallblocksnode_data = new long[nodeSize / 8];
					GameWindowManager.ReadIntoArray<long>(nodeDataAddress, smallblocksnode_data, 0, nodeSize / 8);
					
					int smallBlockSize;
					for (long smallNodeOffset = 0L; smallNodeOffset < nodeSize; smallNodeOffset += 32 + smallBlockSize)
					{
						int smallBlockHeader = (int)smallblocksnode_data[(int)((smallNodeOffset + 24) / 8)];
						smallBlockSize = smallBlockHeader >>> 1;
						
						if ((smallBlockHeader & 1) == 1)
						{
							long smallBlockAddress = nodeDataAddress + smallNodeOffset + 32;
							
							// Find or create group for this size
							int groupIndex = FindOrCreateSmallBlockGroup(smallBlockSize);
							SmallBlockGroup group = smallBlocksBySize[groupIndex];
							
							// Ensure capacity
							if (group.Entries.Length <= group.Count)
							{
								Array.Resize(ref group.Entries, Math.Max(group.Count + 1, group.Entries.Length * 2));
							}
							
							group.Entries[group.Count] = smallBlockAddress;
							group.Count++;
							
							// Add to block entries
							if (blockEntries.Length <= blockEntriesCount)
							{
								Array.Resize(ref blockEntries, Math.Max(blockEntriesCount + 1, blockEntries.Length * 2));
							}
							blockEntries[blockEntriesCount++] = new BlockEntry { Address = smallBlockAddress, Size = smallBlockSize };
						}
					}
				}
				else
				{
					// Add main block
					if (mainBlocks.Length <= mainBlocksCount)
					{
						Array.Resize(ref mainBlocks, Math.Max(mainBlocksCount + 1, mainBlocks.Length * 2));
					}
					
					MainBlock mainBlock = new MainBlock
					{
						DataAddress = nodeDataAddress,
						Size = nodeSize
					};
					mainBlocks[mainBlocksCount++] = mainBlock;
					
					// Add to block entries
					if (blockEntries.Length <= blockEntriesCount)
					{
						Array.Resize(ref blockEntries, Math.Max(blockEntriesCount + 1, blockEntries.Length * 2));
					}
					blockEntries[blockEntriesCount++] = new BlockEntry { Address = nodeDataAddress, Size = nodeSize };
				}
			}
			nodeIndex++;
		}

		SortBlockEntries();
	}

	private int FindOrCreateSmallBlockGroup(int size)
	{
		// Linear search for existing group
		for (int i = 0; i < smallBlocksBySizeCount; i++)
		{
			if (smallBlocksBySize[i].Size == size)
			{
				return i;
			}
		}
		
		// Create new group
		if (smallBlocksBySizeCount >= smallBlocksBySize.Length)
		{
			Array.Resize(ref smallBlocksBySize, Math.Max(smallBlocksBySizeCount + 1, smallBlocksBySize.Length * 2));
		}
		
		int newIndex = smallBlocksBySizeCount++;
		smallBlocksBySize[newIndex] = new SmallBlockGroup { Size = size, Entries = new long[8], Count = 0 };
		return newIndex;
	}

	public IEnumerable<long> GetSmallBlocksWithSize(int size)
	{
		for (int i = 0; i < smallBlocksBySizeCount; i++)
		{
			if (smallBlocksBySize[i].Size == size)
			{
				var group = smallBlocksBySize[i];
				for (int j = 0; j < group.Count; j++)
				{
					yield return group.Entries[j];
				}
				yield break;
			}
		}
		yield break;
	}

	public IEnumerable<long> GetSmallBlocksWithSize_OrPlus0x20(int alignedSize)
	{
		foreach (long addr in GetSmallBlocksWithSize(alignedSize))
		{
			yield return addr;
		}
		
		foreach (long addr in GetSmallBlocksWithSize(alignedSize + 32))
		{
			yield return addr;
		}
	}

	public IEnumerable<long> GetMainBlocksWithSize(int size)
	{
		for (int i = 0; i < mainBlocksCount; i++)
		{
			MainBlock block = mainBlocks[i];
			if (block.Size == size || block.Size == size + 32)
			{
				yield return block.DataAddress;
			}
		}
	}

	public int GetSizeOfBlock(long realmAddress)
	{
		int low = 0;
		int high = blockEntriesCount;
		while (low < high)
		{
			int middle = low + (high - low) / 2;
			if (blockEntries[middle].Address < realmAddress)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}

		return low < blockEntriesCount && blockEntries[low].Address == realmAddress ? blockEntries[low].Size : 0;
	}

	// The scans look up hundreds of thousands of addresses, so the entries must be ordered for the binary search in GetSizeOfBlock.
	private void SortBlockEntries()
	{
		for (int i = 1; i < blockEntriesCount; i++)
		{
			if (blockEntries[i - 1].Address <= blockEntries[i].Address) continue;

			Array.Sort(blockEntries, 0, blockEntriesCount, Comparer<BlockEntry>.Create((first, second) => first.Address.CompareTo(second.Address)));
			return;
		}
	}

	public int ReadInt32(long address, long offset)
	{
		if (smallblocksnode_data != null && address >= smallblocksnode_address && address <= smallblocksnode_address + smallblocksnode_size)
		{
			long nodeOffset = address - smallblocksnode_address + offset;
			if (nodeOffset % 8 == 0L)
			{
				return (int)smallblocksnode_data[nodeOffset / 8];
			}
		}
		return GameWindowManager.Read<int>(address + offset);
	}

	public uint ReadUInt32(long playerDataManagerAddress, long offset)
	{
		if (smallblocksnode_data != null && playerDataManagerAddress >= smallblocksnode_address && playerDataManagerAddress <= smallblocksnode_address + smallblocksnode_size)
		{
			long nodeOffset = playerDataManagerAddress - smallblocksnode_address + offset;
			if (nodeOffset % 8 == 0L)
			{
				return (uint)smallblocksnode_data[nodeOffset / 8];
			}
		}
		return GameWindowManager.Read<uint>(playerDataManagerAddress + offset);
	}

	public long ReadInt64(long gameStateAddress, long offset)
	{
		if (smallblocksnode_data != null && gameStateAddress >= smallblocksnode_address && gameStateAddress <= smallblocksnode_address + smallblocksnode_size)
		{
			long nodeOffset = gameStateAddress - smallblocksnode_address + offset;
			if (nodeOffset % 8 == 0L)
			{
				return smallblocksnode_data[nodeOffset / 8];
			}
		}
		return GameWindowManager.Read<long>(gameStateAddress + offset);
	}

	public long[] ReadBlockPointers(long address, int size)
	{
		return GameWindowManager.ReadArray<long>(address, size / sizeof(long));
	}

	public byte[] ReadToByteArray(long address, int size, int offset = 0)
	{
		if (smallblocksnode_data != null && address >= smallblocksnode_address && address <= smallblocksnode_address + smallblocksnode_size)
		{
			byte[] array = new byte[size];
			long nodeOffset = address - smallblocksnode_address + offset;
			if (offset % 8 == 0)
			{
				Buffer.BlockCopy(smallblocksnode_data, (int)nodeOffset, array, 0, array.Length);
				return array;
			}
		}
		return GameWindowManager.ReadBytes(address + offset, size);
	}

	public bool IsBlockSizeEqual_OrPlus0x20(int sizeOfBlock, int expectedSize)
	{
		if (sizeOfBlock != expectedSize)
		{
			return sizeOfBlock == expectedSize + 32;
		}
		return true;
	}

	public bool VerifyBlock(long realmAddress, int blockSize)
	{
		uint header = GameWindowManager.Read<uint>(realmAddress - 8);
		if (blockSize == (int)(header >> 1))
		{
			return (header & 1) == 1;
		}
		return false;
	}
}