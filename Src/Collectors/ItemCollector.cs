#nullable enable annotations
#nullable disable warnings
#define TRACE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;


namespace RiftAssistant.Collectors;

internal class ItemCollector
{
	public readonly Dictionary<uint, Item> Items = [];

	internal Func<Item, ItemKeepDecision, ItemKeepDecision> KeepDecisionFilter { get; set; }

	internal ItemKeepDecision DecideKeep(Item item)
	{
		var decision = ItemFilter.Evaluate(item);
		return KeepDecisionFilter?.Invoke(item, decision) ?? decision;
	}

	public readonly List<Item> ItemsInStash = new List<Item>();

	public readonly List<Item> FloorItems = new List<Item>();

	public WorldCoordinate? NearestLootCoordinate;

	public Item? NearestLegendary;

	public double NearestLootCentralDistance;

	public double NearestLootZDistance;

	public readonly List<Item> ItemsInInventory = new List<Item>();

	public Item? InfernalMachineOnFloor;

	public Item? DemonOrganOnFloor;

	public readonly List<Item> MerchantItems = new List<Item>();

	public int InventorySpaceUsed;

	public bool HasPotionInInventory;

	public int[] StashTabUsedSpace = new int[20];

	private readonly Dictionary<uint, Item> itemsByAnnId = new Dictionary<uint, Item>(1000);

	private readonly List<Item> rereadItems = new List<Item>();

	private readonly List<Item> socketChangedItems = new List<Item>();

	private readonly Dictionary<uint, Item> changedItems = new Dictionary<uint, Item>();

	private Stopwatch refreshTimer = new();

	private static readonly List<r_AttributeEntry> attributeEntries = new List<r_AttributeEntry>();

	public EventHandler<Item> OnItemIdentified { get; set; }

	public EventHandler<ItemLocationChanged> OnItemLocationChanged { get; set; }

	public EventHandler<ItemLocationChanged> OnItemPicked { get; set; }

	public EventHandler<LootGenerated> OnLootGenerated {  get; set; }

	internal void ClearItems(bool forgetKnownItems)
	{
		if (forgetKnownItems) {
			itemsByAnnId.Clear();
		}
		Items.Clear();
		InfernalMachineOnFloor = null;
		DemonOrganOnFloor = null;
		ItemsInStash.Clear();
		FloorItems.Clear();
		NearestLootCoordinate = null;
		NearestLegendary = null;
		NearestLootCentralDistance = 0.0;
		NearestLootZDistance = 0.0;
		ItemsInInventory.Clear();
		MerchantItems.Clear();
		InventorySpaceUsed = 0;
		Array.Clear(StashTabUsedSpace, 0, StashTabUsedSpace.Length);
	}

	internal void Collect()
	{
		ClearItems(forgetKnownItems: false);
		bool refreshStats = false;
		if (refreshTimer.ElapsedMilliseconds >= 1000) {
			refreshStats = true;
			refreshTimer.Restart();
		}
		rereadItems.Clear();
		socketChangedItems.Clear();
		changedItems.Clear();
		HasPotionInInventory = false;
		for (int i = 0; i <= CoreCollector.D3Memory.ACDContainer.MaxIndex; i++) {
			CoreCollector.ACDCollector.SetIndex(i);
			r_ACD acd = CoreCollector.ACDCollector.Buffer_ACDs[CoreCollector.ACDCollector.AcdIndexCur];
			uint annId = acd.AnnId;
			if (acd.GameBalanceType != 2 || acd.ActorRarity != -1) {
				continue;
			}
			uint acdId = acd.AcdId;
			if (acdId == uint.MaxValue) {
				continue;
			}
			ItemLocation itemLocation = (ItemLocation)acd.ItemLocation;
			if (itemLocation == ItemLocation.MerchantBuyback || itemLocation >= ItemLocation.VendorToken || (itemLocation == ItemLocation.Floor && acd.SWorldID_Encrypted == 0)) {
				continue;
			}
			Item? item = itemsByAnnId.GetValueOrDefault(annId);
			SnoItem? snoItem = ((item == null) ? SnoData.Items.GetBySno(acd.GBID) : item.SnoItem);
			if (snoItem == null || (itemLocation == ItemLocation.Floor && acd.PositionX == 0f && double.IsNaN(acd.PositionY))) {
				continue;
			}
			bool known = item != null;
			if (snoItem.Kind == ItemKind.potion && itemLocation == ItemLocation.Inventory) {
				HasPotionInInventory = true;
			}
			bool decideKeep = false;
			bool unidentified = acd.Unidentified == 1;
			if (item != null && item.Unidentified && !unidentified) {
				decideKeep = true;
				if (acd.affix_list_ptr == 0L) {
					continue;
				}
				if (!CoreCollector.ACDCollector.EnsureAttributeMap() || !ReadItem(acd, item, snoItem, reread: true)) {
					continue;
				}
				rereadItems.Add(item);
			}
			if (item == null) {
				decideKeep = true;
				item = new Item(acdId, annId, snoItem) {
					Unidentified = unidentified
				};
				rereadItems.Add(item);
				if (!CoreCollector.ACDCollector.EnsureAttributeMap() || !ReadItem(acd, item, snoItem, reread: false)) {
					continue;
				}
			} else {
				if (item.AcdId != acdId) {
					item.SetAcdId(acdId);
				}
				if (refreshStats && ((item.Location >= ItemLocation.Inventory && item.Location <= ItemLocation.Neck) || (CoreCollector.ActorCollector.IdleUrshi != null && item.SnoItem.MainGroupCode == "gems_unique"))) {
					if (!CoreCollector.ACDCollector.EnsureAttributeMap() || !ReadItem(acd, item, snoItem, reread: true)) {
						continue;
					}
					rereadItems.Add(item);
				}
			}
			bool wasUnidentified = known && item.Unidentified;
			ItemLocation previousLocation = (known ? item.Location : ItemLocation.Inventory);
			item.Location = itemLocation;
			if (itemLocation == ItemLocation.Inventory) {
				item.SeenInInventory = true;
			}
			if (item.Quality == ItemQuality.Legendary && item.SnoItem.MainGroupCode == "gems_unique" && !unidentified) {
				unidentified = item.GetStatInt("unidentified") == 1;
			}
			item.Unidentified = unidentified;
			if (known && (itemLocation != previousLocation || unidentified != wasUnidentified)) {
				changedItems[item.AcdId] = item;
			}
			if (decideKeep) {
				item.KeepDecision = DecideKeep(item);
			}
			if (itemLocation == ItemLocation.Floor) {
				item.InventoryX = -1;
				item.InventoryY = -1;
				item.SetPosition(acd.PositionX, acd.PositionY, acd.PositionZ);
				uint sSceneID_Encrypted = acd.SSceneID_Encrypted;
				uint sWorldID_Encrypted = acd.SWorldID_Encrypted;
				ActorCollector.EnsureSceneContext(item, sWorldID_Encrypted, sSceneID_Encrypted);
				if (sWorldID_Encrypted == 0) {
					continue;
				}
				if (item.SnoItem != null && (item.SnoItem.Sno == 483403932 || item.SnoItem.Sno == 3087229753u || item.SnoItem.Sno == 2050794135 || item.SnoItem.Sno == 113551449)) {
					InfernalMachineOnFloor = item;
				}
				if (item.SnoItem != null && (item.SnoItem.Sno == 1102953247 || item.SnoItem.Sno == 2029265596 || item.SnoItem.Sno == 2670343450u || item.SnoItem.Sno == 3336787100u)) {
					DemonOrganOnFloor = item;
				}
			} else {
				if (known && (item.InventoryX != acd.ItemSlotX || item.InventoryY != acd.ItemSlotY)) {
					changedItems[item.AcdId] = item;
				}
				item.InventoryX = acd.ItemSlotX;
				item.InventoryY = acd.ItemSlotY;
			}
			uint previousSocketHostAcdId = item.SocketHostAcdId;
			item.SocketHostAcdId = acd.SocketHostAcdId;
			if (known && previousSocketHostAcdId != item.SocketHostAcdId) {
				Items.TryGetValue(previousSocketHostAcdId, out var previousHost);
				if (previousHost != null && !socketChangedItems.Contains(previousHost)) {
					socketChangedItems.Add(previousHost as Item);
				}
				Items.TryGetValue(item.SocketHostAcdId, out var newHost);
				if (newHost != null && !socketChangedItems.Contains(newHost)) {
					socketChangedItems.Add(newHost as Item);
				}
			}
			Items[acdId] = item;
			if (itemLocation == ItemLocation.Inventory) {
				InventorySpaceUsed += item.SnoItem.ItemWidth * item.SnoItem.ItemHeight;
			}
			if (snoItem.Kind == ItemKind.loot || snoItem.Kind == ItemKind.uberstuff || snoItem.Kind == ItemKind.gem || snoItem.Kind == ItemKind.craft || snoItem.Kind == ItemKind.healthglobe || snoItem.Kind == ItemKind.powerglobe || snoItem.Kind == ItemKind.rift_orb || snoItem.Kind == ItemKind.potion || snoItem.Kind == ItemKind.book) {
				switch (itemLocation) {
					case ItemLocation.Inventory:
						ItemsInInventory.Add(item);
						break;
					case ItemLocation.Stash: {
							ItemsInStash.Add(item);
							int tabIndex = item.InventoryY / 10;
							if (tabIndex < StashTabUsedSpace.Length) {
								StashTabUsedSpace[tabIndex] += item.SnoItem.ItemWidth * item.SnoItem.ItemHeight;
							}
							break;
						}
					case ItemLocation.Floor:
						FloorItems.Add(item);
						break;
					case ItemLocation.MerchantAvaibleItemsForPurchase:
					case ItemLocation.Merchant:
						MerchantItems.Add(item);
						break;
				}
			}
			if (itemLocation == ItemLocation.Floor && !(item.CentralXyDistanceToMe < 200.0)) {
				continue;
			}
			if (known) {
				if (wasUnidentified && !unidentified && itemLocation == ItemLocation.Inventory) {
					OnItemIdentified?.Invoke(this, item);
				}
				if (previousLocation == itemLocation) {
					continue;
				}
				if (previousLocation == ItemLocation.Floor && itemLocation == ItemLocation.Inventory) {
					item.PickedUp = true;
					try {
						OnItemPicked?.Invoke(this, new ItemLocationChanged {
							Item = item
						});
					} catch (Exception ex) {
						Logger.LogException(ex.ToString());
					}
					continue;
				}
				try {
					OnItemLocationChanged?.Invoke(this, new ItemLocationChanged {
						Item = item,
						From = previousLocation,
						To = itemLocation
					});
				} catch (Exception ex) {
					Logger.LogException(ex.ToString());
				}
				continue;
			}
			itemsByAnnId[annId] = item;
			if (itemLocation == ItemLocation.Inventory && CoreCollector.IsInTown && CoreCollector.UiElements.ShopDialogMainPagePanel.Visible) {
				string? goldText = CoreCollector.UiElements.GoldText.ReadText();
				if (goldText != null && goldText.Contains("{icon:x1_shard}")) {
					int pickedUpTime = item.GetStatInt("picked_up_time", -1);
					if (pickedUpTime > -1 && pickedUpTime > CoreCollector.D3Memory.GameTick - 240) {
						item.IsGambled = true;
						try {
							OnLootGenerated?.Invoke(this, new LootGenerated {
								item = item,
								gambled = true
							});
						} catch (Exception ex) {
							Logger.LogException(ex.ToString());
						}
					}
				}
			}
			if (itemLocation == ItemLocation.Floor && !CoreCollector.IsInTown && (item.Unidentified || (int)item.Quality < 9)) {
				try {
					OnLootGenerated?.Invoke(this, new LootGenerated {
						item = item,
						gambled = false
					});
				} catch (Exception ex) {
					Logger.LogException(ex.ToString());
				}
			}
		}
		foreach (Item legendary in FloorItems.Where(candidate => candidate.Quality == ItemQuality.Legendary && candidate.SnoItem.Sno != 2603730171u)) {
			if (NearestLootCoordinate == null || legendary.CentralXyDistanceToMe < NearestLootCentralDistance) {
				NearestLootCoordinate = legendary.FloorCoordinate;
				NearestLootCentralDistance = legendary.CentralXyDistanceToMe;
				NearestLootZDistance = legendary.ZDistanceToMeAbsolute;
				NearestLegendary = legendary;
			}
		}
		foreach (Item reread in rereadItems.Concat(socketChangedItems)) {
			changedItems[reread.AcdId] = reread;
		}
		if (changedItems.Count > 0) {
			foreach (Item changed in changedItems.Values) {
				changed.UpdateUniqueId();
			}
		}
		foreach (Item owned in Items.Values) {
			if (owned.Location != ItemLocation.Floor && owned.Location != ItemLocation.Merchant && owned.Location != ItemLocation.MerchantAvaibleItemsForPurchase && owned.Location != ItemLocation.MerchantBuyback && !owned.HasUniqueId) {
				owned.UpdateUniqueId();
			}
		}
	}

	private bool ReadItem(r_ACD acd, Item item, SnoItem snoItem, bool reread)
	{
		if (!ReadItemStats(item, snoItem)) {
			Logger.LogException("can't read item stats");
			return false;
		}
		ReadItemAffixes(item, reread);
		if ((int)item.Quality >= 6 && (int)item.Quality <= 8) {
			if (acd.rare_item_stringlist_id != uint.MaxValue && (item.RareName == null || reread)) {
				string? prefix = null;
				string? suffix = null;
				if (acd.rare_item_prefix_or_suffix == 0) {
					prefix = SnoData.Strings.GetStringByIndex(acd.rare_item_stringlist_id, acd.rare_item_stringlist_index);
					if (snoItem.SuffixStringSno != 0) {
						suffix = SnoData.Strings.GetStringByIndex(snoItem.SuffixStringSno, acd.rare_item_otherlist_index);
					}
				} else {
					suffix = SnoData.Strings.GetStringByIndex(acd.rare_item_stringlist_id, acd.rare_item_stringlist_index);
					if (snoItem.PrefixStringSno != 0) {
						prefix = SnoData.Strings.GetStringByIndex(snoItem.PrefixStringSno, acd.rare_item_otherlist_index);
					}
				}
				item.RareName = (prefix + " " + suffix).Trim();
			}
		} else if ((int)item.Quality >= 3 && (int)item.Quality <= 5 && item.Affixes != null && (item.RareName == null || reread)) {
			if (item.Affixes.Length == 1) {
				SnoItemAffix? affix = item.Affixes[0];
				if (affix.BaseAffixId != uint.MaxValue) {
					affix = SnoData.Items.GetSnoItemAffix(affix.BaseAffixId);
				}
				if (affix != null && affix.NameLocalized != null) {
					item.RareName = (affix.NameEnglish.StartsWith("of", ignoreCase: false, CultureInfo.InvariantCulture) ? (snoItem.NameLocalized + " " + affix.NameLocalized) : (affix.NameLocalized + " " + snoItem.NameLocalized));
				} else {
					Trace.WriteLine("???");
				}
			}
			if (item.Affixes.Length == 2) {
				SnoItemAffix? firstAffix = item.Affixes[0];
				if (firstAffix.BaseAffixId != uint.MaxValue) {
					firstAffix = SnoData.Items.GetSnoItemAffix(firstAffix.BaseAffixId);
				}
				SnoItemAffix? secondAffix = item.Affixes[1];
				if (secondAffix.BaseAffixId != uint.MaxValue) {
					secondAffix = SnoData.Items.GetSnoItemAffix(secondAffix.BaseAffixId);
				}
				if (firstAffix != null && secondAffix != null && firstAffix.NameLocalized != null && secondAffix.NameLocalized != null) {
					item.RareName = (secondAffix.NameEnglish.StartsWith("of", ignoreCase: false, CultureInfo.InvariantCulture) ? (firstAffix.NameLocalized + " " + snoItem.NameLocalized + " " + secondAffix.NameLocalized) : (secondAffix.NameLocalized + " " + snoItem.NameLocalized + " " + firstAffix.NameLocalized));
				} else {
					Trace.WriteLine("???");
				}
			}
			if (item.Affixes.Length == 0 || item.Affixes.Length > 2) {
				Trace.WriteLine("???");
			}
		}
		return true;
	}

	private bool ReadItemStats(Item item, SnoItem snoItem)
	{
		if (item == null) {
			return false;
		}
		item.StatsByCode.Clear();
		item.AddStat(new ItemStat("name", snoItem.NameLocalized));
		item.AddStat(new ItemStat("ilvl", snoItem.Level, snoItem.Level));
		double damageLow = -1.0;
		double damageHigh = -1.0;
		double attacksPerSecond = -1.0;
		double offhandDamageLow = -1.0;
		double offhandDamageAdd = -1.0;
		double vitality = -1.0;
		double mainStat = -1.0;
		double allResist = -1.0;
		double anyResist = -1.0;
		double armor = -1.0;
		item.Quantity = -1L;
		attributeEntries.Clear();
		if (!CoreCollector.ACDCollector.ReadAttributeEntries(attributeEntries)) {
			return false;
		}
		for (int i = 0; i < attributeEntries.Count; i++) {
			r_AttributeEntry entry = attributeEntries[i];
			int attributeIndex = (int)(entry.Id & 0xFFF);
			if (attributeIndex <= 0 || attributeIndex >= SnoData.Attributes.ByIndex.Count) {
				continue;
			}
			AcdAttribute acdAttribute = SnoData.Attributes.ByIndex[attributeIndex];
			if (acdAttribute == null) {
				Logger.LogException("itemstats read error, unknown attribute id: " + attributeIndex);
				continue;
			}
			uint modifier = entry.Id >> 12;
			bool processed = false;
			foreach (AttributeProcessor processor in acdAttribute.Processors.Where((AttributeProcessor attributeProcessor) => attributeProcessor.Modifier == uint.MaxValue || attributeProcessor.Modifier == modifier)) {
				processed = true;
				double value = ((acdAttribute.ValueType == AttributeValueType._int) ? ((double)entry.quantity) : ((double)entry.FloatValue));
				double clamped = Math.Min(2147483647.0, Math.Max(-2147483648.0, value));
				item.AddStat(new ItemStat(acdAttribute, modifier, clamped, entry.quantity));
				if (acdAttribute.ValueType == AttributeValueType._int) {
					int processedInt = processor.ProcessInt(entry.quantity);
					value = Math.Min(int.MaxValue, Math.Max(int.MinValue, processedInt));
					item.AddStat(new ItemStat(processor, value, processedInt));
				} else {
					double processedDouble = processor.ProcessDouble(entry.FloatValue);
					value = Math.Min(2147483647.0, Math.Max(-2147483648.0, processedDouble));
					item.AddStat(new ItemStat(processor, value, 0));
				}
				string code = processor.Code;
				switch (code) {
					case "dmg_hi":
						damageHigh = value;
						break;
					case "anyres":
						anyResist = value;
						break;
					case "e_armor":
						armor = value;
						break;
					case "dmg_lo":
						damageLow = value;
						break;
					case "quantity_lo":
						item.Quantity = entry.quantity;
						break;
					case "offh_dmg_add":
						offhandDamageAdd = value;
						break;
					case "offh_dmg_lo":
						offhandDamageLow = value;
						break;
					case "allres":
						allResist = value;
						break;
					case "vita":
						vitality = value;
						break;
					case "as_weap":
						attacksPerSecond = value;
						break;
					case "int":
					case "str":
					case "dex":
						if (mainStat == -1.0 || value > mainStat) {
							mainStat = value;
						}
						break;
				}
			}
			if (!processed) {
				if (acdAttribute.ValueType == AttributeValueType._int) {
					item.AddStat(new ItemStat(acdAttribute, modifier, entry.quantity, entry.quantity));
				} else {
					float clampedFloat = Math.Min(2.1474836E+09f, Math.Max(-2.1474836E+09f, entry.FloatValue));
					item.AddStat(new ItemStat(acdAttribute, modifier, clampedFloat));
				}
				switch (acdAttribute.Code) {
					case "EnchantedAffixCount":
						item.EnchantedAffixCounter = entry.quantity;
						break;
					case "EnchantedAffixNew":
						item.EnchantedAffixNew = (uint)entry.quantity;
						break;
					case "EnchantedAffixOld":
						item.EnchantedAffixOriginal = (uint)entry.quantity;
						break;
				}
			}
		}
		if (damageLow > 0.0 && damageHigh > 0.0 && attacksPerSecond > -1.0) {
			double dps = Math.Round((damageLow + damageHigh) * attacksPerSecond / 2.0, MidpointRounding.AwayFromZero);
			item.AddStat(new ItemStat("dps", dps));
		}
		if (offhandDamageLow > -1.0 || offhandDamageAdd > -1.0) {
			double offhandDps = Math.Round(((offhandDamageLow == -1.0) ? 0.0 : offhandDamageLow) + ((offhandDamageAdd == -1.0) ? 0.0 : offhandDamageAdd) / 2.0, MidpointRounding.AwayFromZero);
			item.AddStat(new ItemStat("dps", offhandDps));
		}
		if (mainStat > 0.0) {
			item.AddStat(new ItemStat("main_stat", mainStat));
			item.AddStat(new ItemStat("main_stat_vita", mainStat + Math.Max(0.0, vitality)));
		}
		if (allResist > 0.0 || armor > 0.0) {
			double resistWithArmor = 0.0;
			if (allResist > 0.0) {
				resistWithArmor += allResist;
			}
			if (armor > 0.0) {
				resistWithArmor += (double)Convert.ToInt32(Math.Round(armor / 10.0, MidpointRounding.AwayFromZero));
			}
			item.AddStat(new ItemStat("allres_armor", resistWithArmor));
		}
		if (allResist > 0.0 || armor > 0.0 || anyResist > 0.0) {
			double resistWithAnyResist = 0.0;
			if (allResist > 0.0) {
				resistWithAnyResist += allResist;
			}
			if (armor > 0.0) {
				resistWithAnyResist += (double)Convert.ToInt32(Math.Round(armor / 10.0, MidpointRounding.AwayFromZero));
			}
			if (anyResist > 0.0) {
				resistWithAnyResist += anyResist;
			}
			item.AddStat(new ItemStat("allres_anyres", resistWithAnyResist));
		}
		item.Seed = item.GetStatInt("seed");
		item.Quality = (ItemQuality)item.GetStatInt("quality");
		return true;
	}

	private void ReadItemAffixes(Item item, bool reread)
	{
		if (item.Unidentified && !reread) {
			return;
		}
		List<SnoItemAffix>? affixes = null;
		for (long affixListPtr = CoreCollector.ACDCollector.Buffer_ACDs[CoreCollector.ACDCollector.AcdIndexCur].affix_list_ptr; affixListPtr != 0L; affixListPtr = GameWindowManager.Read<long>(affixListPtr + IntPtr.Size * 2)) {
			uint affixId = GameWindowManager.Read<uint>(affixListPtr);
			if (item.EnchantedAffixOriginal != 0 && item.EnchantedAffixOriginal == affixId) {
				affixId = item.EnchantedAffixNew;
			}
			SnoItemAffix? affix = SnoData.Items.GetSnoItemAffix(affixId);
			if (affix != null) {
				(affixes ?? (affixes = new List<SnoItemAffix>())).Add(affix);
			}
		}
		item.Affixes = affixes?.ToArray();
	}

}
