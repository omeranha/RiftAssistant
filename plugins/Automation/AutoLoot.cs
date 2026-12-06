using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Plugins;

[Flags]
public enum LootKinds
{
	None = 0,
	Gear = 1,
	Gems = 2,
	CraftingMaterials = 4,
	Books = 8,
	KeysAndUberItems = 16,
	Potions = 32,
	Gold = 64,
	HealthGlobes = 128,
	PowerGlobes = 256,
	RiftOrbs = 512,
}

public class AutoLoot : BasePlugin, IKeyEventHandler, IBeforeRenderHandler, IItemPickedHandler
{
	private const int InventoryColumns = 10;
	private const long ClickDelayMs = 40;
	private const long BasePickupWaitMs = 1200;
	private const long WaitPerYardMs = 120;
	private const long MaxPickupWaitMs = 6000;

	private enum Step
	{
		Idle,
		Aiming,
		Waiting,
	}

	[PluginSetting("Pick up", Group = "F3 starts looting, F3 again stops it")]
	public LootKinds Kinds { get; set; } = LootKinds.Gear | LootKinds.Gems | LootKinds.CraftingMaterials | LootKinds.Books | LootKinds.KeysAndUberItems;

	[PluginSetting("Skip items the item filter marks as bad")]
	public bool SkipBadItems { get; set; }

	[PluginSetting("Maximum distance (yards)", Min = 5, Max = 200, Step = 5)]
	public int MaxDistance { get; set; } = 60;

	[PluginSetting("Loot when standing still", Group = "Automatic looting")]
	public bool AutoLootWhenStill { get; set; } = true;

	[PluginSetting("Standing still time (ms)", Min = 250, Max = 10000, Step = 250, Group = "Automatic looting")]
	public int StandStillMs { get; set; } = 1500;

	[PluginSetting("No enemies within (yards)", Min = 0, Max = 100, Step = 5, Group = "Automatic looting")]
	public int EnemyRadius { get; set; } = 30;

	private const float StillToleranceYards = 0.5f;

	private readonly HashSet<Item> tried = [];
	private readonly Stopwatch clock = Stopwatch.StartNew();

	private volatile bool toggleRequested;
	private volatile Item pickedItem;
	private Step step;
	private Item target;
	private long stepStarted;
	private long waitLimit;
	private bool inventoryFull;
	private bool automaticRun;
	private long stillSince = -1;
	private float stillX;
	private float stillY;
	private (int X, int Y) originalMouse;

	public AutoLoot()
	{
		Enabled = true;
	}

	public void OnKeyEvent(InputEvent keyEvent)
	{
		if (keyEvent.Is(Vk.F3, true))
			toggleRequested = true;
	}

	void IItemPickedHandler.OnItemPicked(Item item)
	{
		if (item != null)
			pickedItem = item;
	}

	public void BeforeRender()
	{
		if (toggleRequested) {
			toggleRequested = false;
			if (step == Step.Idle) {
				Start();
			} else {
				Stop();
			}
		}

		if (step == Step.Idle) {
			if (AutoLootWhenStill)
				TryAutomaticStart();
			return;
		}

		if (!CanLoot() || (automaticRun && EnemyNearby())) {
			Stop();
			return;
		}

		var elapsed = clock.ElapsedMilliseconds - stepStarted;
		if (step == Step.Aiming) {
			if (elapsed < ClickDelayMs)
				return;

			Assistant.Input.Click(Vk.LBUTTON);
			step = Step.Waiting;
			stepStarted = clock.ElapsedMilliseconds;
		} else if (pickedItem == target || !IsOnFloor(target) || elapsed > waitLimit) {
			SelectNext();
		}
	}

	private void Start()
	{
		if (!CanLoot())
			return;

		tried.Clear();
		automaticRun = false;
		BeginRun();
	}

	// Items an automatic run already tried stay skipped while they lie on the floor, so an item that cannot be picked up is not clicked again every time the hero stands still.
	private void TryAutomaticStart()
	{
		if (!CanLoot()) {
			stillSince = -1;
			return;
		}

		var position = Assistant.Game.LocalPlayer.FloorCoordinate;
		var now = clock.ElapsedMilliseconds;
		if (stillSince < 0 || position.XYDistanceTo(stillX, stillY) > StillToleranceYards) {
			stillX = position.X;
			stillY = position.Y;
			stillSince = now;
			return;
		}

		if (now - stillSince < StandStillMs)
			return;

		stillSince = now;
		if (EnemyNearby())
			return;

		var floor = Assistant.Game.Items.Where(item => item.Location == ItemLocation.Floor).ToHashSet();
		tried.RemoveWhere(item => !floor.Contains(item));
		automaticRun = true;
		BeginRun();
	}

	private void BeginRun()
	{
		var position = Assistant.Input.GetMousePosition();
		originalMouse = (position.X, position.Y);
		inventoryFull = false;
		SelectNext();
	}

	private void Stop()
	{
		if (step != Step.Idle)
			Assistant.Input.SetMousePosition(originalMouse.X, originalMouse.Y);

		step = Step.Idle;
		target = null;
		pickedItem = null;
		automaticRun = false;
		stillSince = -1;
	}

	private bool EnemyNearby()
	{
		if (EnemyRadius <= 0)
			return false;

		var me = Assistant.Game.LocalPlayer.FloorCoordinate;
		return Assistant.Game.AliveMonsters.Any(monster => monster.IsAlive && monster.FloorCoordinate.XYDistanceTo(me) <= EnemyRadius);
	}

	private bool CanLoot()
	{
		var game = Assistant.Game;
		if (!game.IsInGame || game.IsLoading || game.IsPaused)
			return false;

		var me = game.LocalPlayer;
		if (me == null || !me.HasValidActor || me.IsDead)
			return false;

		return !Assistant.Render.ChatOpened.Visible
			&& !Assistant.Render.IsConfirmationDialogVisible()
			&& !Assistant.Render.WorldMapUiElement.Visible
			&& !Assistant.Inventory.InventoryMainUiElement.Visible
			&& !Assistant.Inventory.StashMainUiElement.Visible
			&& !Assistant.SettingsMenu.ShowMenu;
	}

	private void SelectNext()
	{
		target = null;
		pickedItem = null;
		var me = Assistant.Game.LocalPlayer.FloorCoordinate;
		var window = Assistant.Window;
		var hud = Assistant.Render.InGameBottomHudUiElement.Rectangle;
		var minimap = Assistant.Render.MinimapUiElement.Rectangle;
		var candidates = Assistant.Game.Items
			.Where(item => item.Location == ItemLocation.Floor && !tried.Contains(item) && IsWanted(item))
			.Select(item => (Item: item, Distance: item.FloorCoordinate.XYDistanceTo(me)))
			.Where(entry => entry.Distance <= MaxDistance)
			.OrderBy(entry => entry.Distance);

		foreach (var (item, distance) in candidates) {
			var position = item.FloorCoordinate.ToScreenCoordinate();
			if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
				continue;
			if (position.X < 0 || position.X > window.Size.Width || position.Y < 0 || position.Y > window.Size.Height)
				continue;
			if (hud.Contains(position.X, position.Y) || minimap.Contains(position.X, position.Y))
				continue;

			tried.Add(item);
			if (!HasRoom(item)) {
				inventoryFull = true;
				continue;
			}

			target = item;
			waitLimit = Math.Min(MaxPickupWaitMs, BasePickupWaitMs + (long)(distance * WaitPerYardMs));
			Assistant.Input.SetMousePosition(window.Offset.X + (int)Math.Round(position.X), window.Offset.Y + (int)Math.Round(position.Y));
			step = Step.Aiming;
			stepStarted = clock.ElapsedMilliseconds;
			return;
		}

		if (inventoryFull)
			Assistant.Sound.Speak("Inventory full");

		Stop();
	}

	private bool IsOnFloor(Item item)
	{
		return item.Location == ItemLocation.Floor && Assistant.Game.Items.Contains(item);
	}

	private bool IsWanted(Item item)
	{
		if (SkipBadItems && item.KeepDecision == ItemKeepDecision.DefinitelyBad)
			return false;

		return item.SnoItem.Kind switch {
			ItemKind.loot => Kinds.HasFlag(LootKinds.Gear),
			ItemKind.gem => Kinds.HasFlag(LootKinds.Gems),
			ItemKind.craft => Kinds.HasFlag(LootKinds.CraftingMaterials),
			ItemKind.book => Kinds.HasFlag(LootKinds.Books),
			ItemKind.uberstuff => Kinds.HasFlag(LootKinds.KeysAndUberItems),
			ItemKind.potion => Kinds.HasFlag(LootKinds.Potions),
			ItemKind.goldcoin => Kinds.HasFlag(LootKinds.Gold),
			ItemKind.healthglobe => Kinds.HasFlag(LootKinds.HealthGlobes),
			ItemKind.powerglobe => Kinds.HasFlag(LootKinds.PowerGlobes),
			ItemKind.rift_orb => Kinds.HasFlag(LootKinds.RiftOrbs),
			_ => false,
		};
	}

	private bool HasRoom(Item item)
	{
		var info = item.SnoItem;
		if (info.StackSize > 1 || info.Kind is ItemKind.goldcoin or ItemKind.healthglobe or ItemKind.powerglobe or ItemKind.rift_orb)
			return true;

		var rows = Math.Max(1, Assistant.Game.LocalPlayer.InventorySpaceTotal / InventoryColumns);
		var occupied = new bool[InventoryColumns, rows];
		foreach (var owned in Assistant.Inventory.ItemsInInventory) {
			for (var x = owned.InventoryX; x < owned.InventoryX + Math.Max(1, owned.SnoItem.ItemWidth); x++) {
				for (var y = owned.InventoryY; y < owned.InventoryY + Math.Max(1, owned.SnoItem.ItemHeight); y++) {
					if (x >= 0 && x < InventoryColumns && y >= 0 && y < rows)
						occupied[x, y] = true;
				}
			}
		}

		var width = Math.Max(1, info.ItemWidth);
		var height = Math.Max(1, info.ItemHeight);
		for (var x = 0; x + width <= InventoryColumns; x++) {
			for (var y = 0; y + height <= rows; y++) {
				if (Fits(occupied, x, y, width, height))
					return true;
			}
		}

		return false;
	}

	private static bool Fits(bool[,] occupied, int left, int top, int width, int height)
	{
		for (var x = left; x < left + width; x++) {
			for (var y = top; y < top + height; y++) {
				if (occupied[x, y])
					return false;
			}
		}

		return true;
	}
}
