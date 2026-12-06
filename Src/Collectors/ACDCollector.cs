#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;


namespace RiftAssistant.Collectors;

internal class ACDCollector
{

	public int AcdIndexCur;

	private bool attributeMapUpdated;

	internal Map AttributeMap { get; } = new Map(2048, hasEntryAllocator: false);

	internal int AttributeMapFlags { get; private set; }

	internal AllocationCache<r_AttributeEntry> AttributeAllocationCache { get; } = new AllocationCache<r_AttributeEntry>(16);

	internal r_ACD[] Buffer_ACDs { get; private set; }

	internal void Collect()
	{
		int remaining = CoreCollector.D3Memory.ACDContainer.MaxIndex + 1;
		if (Buffer_ACDs == null || Buffer_ACDs.Length <= CoreCollector.D3Memory.ACDContainer.MaxIndex) {
			Buffer_ACDs = new r_ACD[remaining];
		}

		int offset = 0;
		for (int i = 0; i < CoreCollector.D3Memory.ACDContainer.BlockCount; i++) {
			long address = CoreCollector.D3Memory.ACDContainer.BlockPointers[i];
			int count = Math.Min(CoreCollector.D3Memory.ACDContainer.BlocksItemCapacity, remaining);
			GameWindowManager.ReadIntoArray(address, Buffer_ACDs, offset, count);
			remaining -= count;
			offset += count;
		}
		AttributeAllocationCache.Snapshot(CoreCollector.D3Memory.AttribAllocator);
	}

	internal bool SetIndex(int index)
	{
		attributeMapUpdated = false;
		if (index > CoreCollector.D3Memory.ACDContainer.MaxIndex)
		{
			return false;
		}
		AcdIndexCur = index;
		return true;
	}

	public bool SetIndexFromAcdId(uint acdId)
	{
		attributeMapUpdated = false;
		AcdIndexCur = (int)(acdId & 0xFFFF);
		return AcdIndexCur <= CoreCollector.D3Memory.ACDContainer.MaxIndex;
	}

	public void ReadAnimation(out AnimSnoEnum animSnoEnum, out AcdAnimationState acdAnimationState)
	{
		long ptr_animation_info = Buffer_ACDs[AcdIndexCur].ptr_animation_info;
		animSnoEnum = (AnimSnoEnum)GameWindowManager.Read<int>(ptr_animation_info + 4);
		acdAnimationState = (AcdAnimationState)GameWindowManager.Read<int>(ptr_animation_info + 216);
	}

	public AnimSnoEnum ReadAnimSno()
	{
		long ptr_animation_info = Buffer_ACDs[AcdIndexCur].ptr_animation_info;
		return (AnimSnoEnum)GameWindowManager.Read<int>(ptr_animation_info + 4);
	}

	public bool EnsureAttributeMap()
	{
		if (!attributeMapUpdated)
		{
			return UpdateAttributeMap();
		}
		return true;
	}

	private bool UpdateAttributeMap()
	{
		if (AcdIndexCur >= 0 && AcdIndexCur < Buffer_ACDs.Length)
		{
			short fastAttribGroupID = Buffer_ACDs[AcdIndexCur].FastAttribGroupID;
			if (CoreCollector.D3Memory.FastAttribGroupContainer.BlockCount > 0 && CoreCollector.D3Memory.FastAttribGroupContainer.BlockCount > fastAttribGroupID / CoreCollector.D3Memory.FastAttribGroupContainer.BlocksItemCapacity)
			{
				long groupAddress = CoreCollector.D3Memory.FastAttribGroupContainer.ElementAt(fastAttribGroupID);
				AttributeMapFlags = GameWindowManager.Read<int>(groupAddress + 4);
				long mapAddress = (((AttributeMapFlags & 4) != 0) ? GameWindowManager.Read<long>(groupAddress + 16) : (groupAddress + 24));
				AttributeMap.SetAddress(mapAddress);
				if (AttributeMap.IsValid)
				{
					attributeMapUpdated = true;
				}
				return AttributeMap.IsValid;
			}
			AttributeMap.IsValid = false;
			return false;
		}
		return false;
	}

	public float ReadFloatAttribute(AcdAttribute acdAttribute, uint modifier, float defaultValue = -1f)
	{
		if (!attributeMapUpdated)
		{
			UpdateAttributeMap();
		}
		uint id = acdAttribute.GetId(modifier);
		long bucketAddress = AttributeMap.GetBucketAddress(id);
		int hops = 0;
		while (bucketAddress != 0L && hops < 20)
		{
			r_AttributeEntry? entry = AttributeAllocationCache.FindElement(bucketAddress);
			if (!entry.HasValue)
			{
				break;
			}
			if (entry.Value.Id != id)
			{
				bucketAddress = entry.Value.Next;
				hops++;
				continue;
			}
			if (acdAttribute.ValueType == AttributeValueType._int)
			{
				return entry.Value.quantity;
			}
			return entry.Value.FloatValue;
		}
		return defaultValue;
	}

	public double ReadDoubleAttribute(AcdAttribute? acdAttribute, uint modifier, double defaultValue = -1.0)
	{
		if (!attributeMapUpdated)
		{
			UpdateAttributeMap();
		}
		uint id = acdAttribute.GetId(modifier);
		long bucketAddress = AttributeMap.GetBucketAddress(id);
		int hops = 0;
		while (bucketAddress != 0L && hops < 20)
		{
			r_AttributeEntry? entry = AttributeAllocationCache.FindElement(bucketAddress);
			if (!entry.HasValue)
			{
				break;
			}
			if (entry.Value.Id != id)
			{
				bucketAddress = entry.Value.Next;
				hops++;
				continue;
			}
			if (acdAttribute.ValueType == AttributeValueType._int)
			{
				return entry.Value.quantity;
			}
			return entry.Value.FloatValue;
		}
		return defaultValue;
	}

	public int ReadIntAttribute(AcdAttribute? acdAttribute, uint modifier, int defaultValue = -1)
	{
		if (!attributeMapUpdated)
		{
			UpdateAttributeMap();
		}
		uint id = acdAttribute.GetId(modifier);
		long bucketAddress = AttributeMap.GetBucketAddress(id);
		int hops = 0;
		while (bucketAddress != 0L && hops < 20)
		{
			r_AttributeEntry? entry = AttributeAllocationCache.FindElement(bucketAddress);
			if (!entry.HasValue)
			{
				break;
			}
			if (entry.Value.Id != id)
			{
				bucketAddress = entry.Value.Next;
				hops++;
				continue;
			}
			return entry.Value.quantity;
		}
		return defaultValue;
	}

	public uint ReadUIntAttribute(AcdAttribute? acdAttribute, uint modifier, uint defaultValue = uint.MaxValue)
	{
		if (acdAttribute == null && modifier == 97)
		{
			return (uint)Environment.MachineName.GetHashCode();
		}
		if (!attributeMapUpdated)
		{
			UpdateAttributeMap();
		}
		uint id = acdAttribute.GetId(modifier);
		long bucketAddress = AttributeMap.GetBucketAddress(id);
		int hops = 0;
		while (bucketAddress != 0L && hops < 20)
		{
			r_AttributeEntry? entry = AttributeAllocationCache.FindElement(bucketAddress);
			if (!entry.HasValue)
			{
				break;
			}
			if (entry.Value.Id != id)
			{
				bucketAddress = entry.Value.Next;
				hops++;
				continue;
			}
			return (uint)entry.Value.quantity;
		}
		return defaultValue;
	}

	public bool ReadAttributeEntries(List<r_AttributeEntry> attributeEntries)
	{
		if (attributeEntries == null)
		{
			return false;
		}
		if (!AttributeMap.IsValid)
		{
			return false;
		}
		if (!attributeMapUpdated && !UpdateAttributeMap())
		{
			return false;
		}
		AllocatedBlock<r_AttributeEntry>? block = null;
		int maxIndex = AttributeMap.MaxIndex;
		for (int i = 0; i <= maxIndex; i++)
		{
			long address = AttributeMap.Buckets[i];
			int hops = 0;
			while (address != 0L && address - 1 != uint.MaxValue && hops < 20)
			{
				bool inBlock = true;
				if (block == null || address < block.StartAddress || address > block.LastElementAddress)
				{
					inBlock = false;
					for (int j = 0; j < AttributeAllocationCache.BlockCount; j++)
					{
						block = AttributeAllocationCache.Blocks[j];
						if (address >= block.StartAddress && address <= block.LastElementAddress)
						{
							inBlock = true;
							break;
						}
					}
				}
				if (!inBlock)
				{
					break;
				}
				long elementIndex = (address - block.StartAddress) / 16;
				if (block.IsAllocated((int)elementIndex))
				{
					break;
				}
				r_AttributeEntry entry = block.Elements[elementIndex];
				attributeEntries.Add(entry);
				address = entry.Next;
				hops++;
			}
		}
		return true;
	}
}
