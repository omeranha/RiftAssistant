using System.Globalization;

namespace Plugins;

public class InventoryBloodShard : BasePlugin, IInGameTopPainter
{
	public IFont RedFont { get; set; }
	public IFont YellowFont { get; set; }
	public IFont GreenFont { get; set; }
	public bool ShowRemaining { get; set; }

	private const uint BloodShardSno = 2603730171;
	private const uint InventoryWindowTextureId = 745199439;
	private const int InventoryIconWidth = 42;
	private const int InventoryIconHeight = 60;

	private SnoItem _bloodShardItem;
	private IBrush _backgroundBrush;
	private Texture _inventoryIconTexture;

	public InventoryBloodShard()
	{
		Enabled = true;
	}

	public override void Load(Controller assistant)
	{
		base.Load(assistant);

		_bloodShardItem = Assistant.Inventory.GetSnoItem(BloodShardSno);
		_backgroundBrush = Assistant.Render.CreateBrush(220, 0, 0, 0, 0);

		// The bag emblem has no texture of its own; this is its region inside the inventory window atlas entry.
		_inventoryIconTexture = Assistant.Texture.GetTexture(InventoryWindowTextureId)?.Crop(272, 50, InventoryIconWidth, InventoryIconHeight);

		RedFont = Assistant.Render.CreateFont("Arial", 8, 255, 255, 100, 100, true, false, 255, 0, 0, 0, true);
		YellowFont = Assistant.Render.CreateFont("Arial", 7, 255, 200, 205, 50, true, false, false);
		GreenFont = Assistant.Render.CreateFont("Arial", 7, 255, 100, 130, 100, false, false, false);
	}

	public void PaintTopInGame(ClipState clipState)
	{
		if (Assistant.Render.UiHidden)
			return;
		if (clipState != ClipState.BeforeClip)
			return;
		if ((Assistant.Game.MapMode == MapMode.WaypointMap) || (Assistant.Game.MapMode == MapMode.ActMap) || (Assistant.Game.MapMode == MapMode.Map))
			return;

		var player = Assistant.Game.LocalPlayer;
		var uiRect = Assistant.Render.InGameBottomHudUiElement.Rectangle;

		var usedSpace = Assistant.Game.InventorySpaceUsed;
		var totalSpace = player.InventorySpaceTotal;
		var freeSpace = totalSpace - usedSpace;
		var inventoryFont = freeSpace < 2 ? RedFont : freeSpace < 20 ? YellowFont : GreenFont;
		var inventoryText = usedSpace.ToString("D", CultureInfo.InvariantCulture) + "/" + totalSpace.ToString("D", CultureInfo.InvariantCulture);

		var remaining = 500 + (player.HighestSoloRiftLevel * 10) - player.Materials.BloodShard;
		var shardFont = remaining < 100 ? RedFont : remaining < 200 ? YellowFont : GreenFont;
		var shardText = (ShowRemaining ? remaining : player.Materials.BloodShard).ToString("D", CultureInfo.InvariantCulture);

		var inventoryLayout = inventoryFont.GetTextLayout(inventoryText);
		var shardLayout = shardFont.GetTextLayout(shardText);

		var height = uiRect.Height * 0.12f;
		var iconSize = height * 0.85f;
		var inventoryIconWidth = iconSize * InventoryIconWidth / InventoryIconHeight;
		var gap = iconSize * 0.3f;
		var padding = iconSize * 0.4f;

		var inventoryWidth = inventoryIconWidth + gap + inventoryLayout.Metrics.Width;
		var shardWidth = iconSize + gap + shardLayout.Metrics.Width;
		var width = padding + inventoryWidth + (gap * 2) + shardWidth + padding;

		var left = uiRect.Left + (uiRect.Width * 0.6735f) - (width / 2);
		var top = uiRect.Top + (uiRect.Height * 0.88f);
		var iconY = top + ((height - iconSize) / 2);

		_backgroundBrush.DrawRectangle(left, top, width, height);

		var inventoryX = left + padding;
		_inventoryIconTexture?.Draw(inventoryX, iconY, inventoryIconWidth, iconSize, 1);
		inventoryFont.DrawText(inventoryLayout, inventoryX + inventoryIconWidth + gap, top + ((height - inventoryLayout.Metrics.Height) / 2));

		var shardX = inventoryX + inventoryWidth + (gap * 2);
		Assistant.Texture.GetItemTexture(_bloodShardItem)?.Draw(shardX, iconY, iconSize, iconSize, 1);
		shardFont.DrawText(shardLayout, shardX + iconSize + gap, top + ((height - shardLayout.Metrics.Height) / 2));

		if (Assistant.Window.CursorInsideRect(inventoryX, top, inventoryWidth, height))
			Assistant.Render.SetHint("used / total inventory space");
		else if (Assistant.Window.CursorInsideRect(shardX, top, shardWidth, height))
			Assistant.Render.SetHint(ShowRemaining ? "amount of blood shards remaining" : "amount of blood shards");
	}
}
