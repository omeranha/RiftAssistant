using System;
using System.Collections.Generic;

namespace RiftAssistant.Engine;

internal class Container
{
	private readonly r_Container[] buffer = new r_Container[1];

	public readonly short _maxAllowedIndex;

	public short MaxIndex { get; private set; }

	public bool IsValid { get; private set; }

	public long DataAddress { get; private set; }

	public Container(short maxAllowedIndex)
	{
		_maxAllowedIndex = maxAllowedIndex;
	}

	public void Snapshot(long containerAddress)
	{
		buffer[0] = GameWindowManager.Read<r_Container>(containerAddress);
		DataAddress = buffer[0].DataAddress;
		MaxIndex = (short)buffer[0].MaxIndex;
		if (MaxIndex == short.MaxValue)
		{
			MaxIndex = -1;
		}
		if (MaxIndex > _maxAllowedIndex)
		{
			MaxIndex = _maxAllowedIndex;
		}
		int capacity = buffer[0].Capacity;
		if (DataAddress > 0 && capacity > 0)
		{
			IsValid = true;
		}
		else
		{
			IsValid = false;
		}
	}
}

internal class AllocatedBlock<T>(Allocator allocator)
{
	public readonly Allocator Allocator = allocator;

	internal byte[] bitMask = null!;

	public T[] Elements { get; set; } = null!;

	public r_Block Block { get; set; }

	public long StartAddress => Block.ArrayStart;

	public long LastElementAddress => Block.ArrayStart + Block.ElementSize * (Block.ElementCount - 1);

	public int Capacity => Block.ElementCount;

	public bool IsAllocated(int index)
	{
		return ((bitMask[index / 8] >> index % 8) & 1) == 1;
	}
}

internal class AllocationCache<T> where T : unmanaged
{
	private readonly int elementSize;

	public AllocatedBlock<T>[] Blocks = null!;

	public int BlockCount;

	public IEnumerable<T> GetItems()
	{
		for (int i = 0; i < BlockCount; i++)
		{
			AllocatedBlock<T> allocatedBlock = Blocks[i];
			for (int j = 0; j < allocatedBlock.Capacity; j++)
			{
				if (!allocatedBlock.IsAllocated(j))
				{
					yield return allocatedBlock.Elements[j];
				}
			}
		}
	}

	public T? FindElement(long bucketAddress)
	{
		int blockIndex = 0;
		AllocatedBlock<T> allocatedBlock;
		while (true)
		{
			if (blockIndex < BlockCount)
			{
				allocatedBlock = Blocks[blockIndex];
				if (bucketAddress >= allocatedBlock.StartAddress && bucketAddress <= allocatedBlock.LastElementAddress)
				{
					break;
				}
				blockIndex++;
				continue;
			}
			return null;
		}
		return allocatedBlock.Elements[(bucketAddress - allocatedBlock.StartAddress) / elementSize];
	}

	public AllocationCache(int elementSize)
	{
		this.elementSize = elementSize;
	}

	public void Snapshot(Allocator allocator)
	{
		BlockCount = allocator.RawBlocks.Count;
		if (Blocks == null || Blocks.Length != BlockCount)
		{
			Blocks = new AllocatedBlock<T>[BlockCount];
		}
		for (int i = 0; i < BlockCount; i++)
		{
			r_Block rawBlock = allocator.RawBlocks[i];
			int elementCount = rawBlock.ElementCount;
			AllocatedBlock<T> allocatedBlock = Blocks[i] ?? (Blocks[i] = new AllocatedBlock<T>(allocator));
			allocatedBlock.Block = rawBlock;
			if (allocatedBlock.Elements == null || allocatedBlock.Elements.Length < elementCount)
			{
				allocatedBlock.Elements = new T[elementCount];
			}
			if (elementCount > 0)
			{
				GameWindowManager.ReadIntoArray(rawBlock.ArrayStart, allocatedBlock.Elements, 0, elementCount);
				int bitMaskSize = (rawBlock.Limit + 7) / 8;
				if (allocatedBlock.bitMask == null || allocatedBlock.bitMask.Length < bitMaskSize)
				{
					allocatedBlock.bitMask = new byte[bitMaskSize];
				}
				GameWindowManager.ReadIntoArray(rawBlock.PtrFreeSpaceBitmap, allocatedBlock.bitMask, 0, bitMaskSize);
			}
		}
	}
}

internal class Allocator
{
	public string Name;

	public r_Allocator RawAllocator = new r_Allocator();

	public readonly List<r_Block> RawBlocks = new List<r_Block>();

	public readonly int MaxAllowedBlockCount;

	public Allocator(int maxAllowedBlockCount, string name)
	{
		MaxAllowedBlockCount = maxAllowedBlockCount;
		Name = name;
	}

	public void Snapshot(long address)
	{
		RawAllocator = GameWindowManager.Read<r_Allocator>(address);
		RawBlocks.Clear();
		if (RawAllocator.GoodFood != CoreCollector.Magic_600DF00D || RawAllocator.LinkedListCount <= 0 || RawAllocator.LinkedListCount > MaxAllowedBlockCount)
		{
			return;
		}
		r_Block rawBlock = GameWindowManager.Read<r_Block>(RawAllocator.LinkedListFirstNodePtr);
		RawBlocks.Add(rawBlock);
		for (int i = 1; i < RawAllocator.LinkedListCount; i++)
		{
			long nextNodePtr = rawBlock.NextNodePtr;
			if (nextNodePtr != 0L)
			{
				rawBlock = GameWindowManager.Read<r_Block>(nextNodePtr);
				RawBlocks.Add(rawBlock);
				continue;
			}
			break;
		}
	}

	public int GetTotalElementCount()
	{
		int total = 0;
		for (int i = 0; i < RawBlocks.Count; i++)
		{
			total += RawBlocks[i].ElementCount;
		}
		return total;
	}
}

internal class MainBlock
{

	public long DataAddress { get; set; }

	public int Size { get; set; }
}

internal class ExpandableContainer
{
	private readonly r_ExpandableContainer[] buffer = new r_ExpandableContainer[1];

	public readonly short _maxAllowedIndex;

	public short MaxIndex { get; private set; }

	public int ItemSize { get; }

	public bool IsValid { get; private set; }

	public long[] BlockPointers { get; private set; } = new long[0];

	public int BlocksItemCapacity { get; private set; }

	public int BlockCount { get; private set; }

	public ExpandableContainer(short maxAllowedIndex, int itemSize)
	{
		_maxAllowedIndex = maxAllowedIndex;
		ItemSize = itemSize;
	}

	public void Snapshot(long containerAddress)
	{
		buffer[0] = GameWindowManager.Read<r_ExpandableContainer>(containerAddress);
		long allocator_PtrItems = buffer[0]._Allocator_PtrItems;
		MaxIndex = (short)buffer[0].MaxIndex;
		if (MaxIndex == short.MaxValue)
		{
			MaxIndex = -1;
		}
		if (MaxIndex > _maxAllowedIndex)
		{
			MaxIndex = _maxAllowedIndex;
		}
		if (buffer[0]._Allocator_GoodFood == CoreCollector.Magic_600DF00D && MaxIndex >= -2)
		{
			int bits = buffer[0].Bits;
			BlocksItemCapacity = 1 << bits;
			BlockCount = (MaxIndex - 1) / BlocksItemCapacity + 1;
			if (MaxIndex < 0)
			{
				IsValid = false;
				return;
			}
			_ = BlockCount;
			if (BlockPointers.Length != BlockCount)
			{
				BlockPointers = new long[BlockCount];
			}
			BlockPointers = GameWindowManager.ReadArray<long>(allocator_PtrItems, BlockCount);
			IsValid = true;
		}
		else
		{
			MaxIndex = -1;
			IsValid = false;
		}
	}

	public long ElementAt(int fastAttribGroupID)
	{
		try
		{
			return BlockPointers[fastAttribGroupID / BlocksItemCapacity] + ItemSize * (fastAttribGroupID % BlocksItemCapacity);
		}
		catch (Exception)
		{
			throw new Exception("container error: Index=" + fastAttribGroupID + ", MaxItemsInArray=" + BlocksItemCapacity + ", ArrayCount=" + BlockCount);
		}
	}
}
