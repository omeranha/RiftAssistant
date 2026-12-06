using System;

namespace RiftAssistant.Modules;

internal class ModulePortraitPlayerStats : Module
{
	private readonly bool showInfo;

	private readonly bool ehp;

	private readonly bool showRealDPS;

	private readonly bool showRunDPS;

	private readonly bool showTotalDPS;

	private readonly RenderFont renderFont = new(255, 255, 255, 255, "Arial", false, false, 7f, Alignment.Center, true, false);

	private readonly RenderBrush infoTextBackgroundBrush;

	private readonly RenderBrush ehpFillBrush;

	private readonly RenderBrush ehpBarBackgroundBrush;

	private readonly RenderBrush statsTableBackgroundBrush = new RenderBrush(192, 0, 0, 0, 0f);

	public ModulePortraitPlayerStats(Settings settings) : base(true)
	{
		Show = settings.Overlay.PortraitPlayerStats.Enabled;
		showRealDPS = settings.Overlay.PortraitPlayerStats.ShowRealDPS;
		showRunDPS = settings.Overlay.PortraitPlayerStats.ShowRunDPS;
		showTotalDPS = settings.Overlay.PortraitPlayerStats.ShowTotalDPS;
		showInfo = settings.Overlay.PortraitPlayerStats.ShowInfo;
		infoTextBackgroundBrush = new RenderBrush(255, 0, 0, 0, 0f);
		ehp = settings.Overlay.PortraitPlayerStats.EHP;
		ehpFillBrush = new RenderBrush(160, 0, 170, 0, 0f);
		ehpBarBackgroundBrush = new RenderBrush(160, 100, 100, 100, 0f);
		SetTransparentComponents(infoTextBackgroundBrush, statsTableBackgroundBrush, ehpBarBackgroundBrush, ehpFillBrush, renderFont);
	}

	public void Update()
	{
		bool isVisible = Core.Controller.Game.LocalPlayer.SnoArea != null && Overlay.Instance.ActiveMapMode != MapMode.Map && !CoreCollector.D3Memory.IsUiHidden;
		if (Overlay.Instance.ActiveMapMode == MapMode.WaypointMap || Overlay.Instance.ActiveMapMode == MapMode.ActMap) {
			isVisible = false;
		}
		if (!UpdateVisibility(isVisible)) {
			return;
		}
		int otherPlayerCount = 0;
		UiElement uiElement = CoreCollector.UiElements.PartyPortraitFrames[0];
		if ((float)GameWindowManager.Window.CursorX >= uiElement.rectangle.Left && (float)GameWindowManager.Window.CursorX <= uiElement.rectangle.Right && (float)GameWindowManager.Window.CursorY >= uiElement.rectangle.Top && (float)GameWindowManager.Window.CursorY <= uiElement.rectangle.Bottom) {
			DrawStats();
		}
		float ehpMax = 0f;
		foreach (Player player in CoreCollector.PlayerCollector.PlayersInGame) {
			_ = player.Damage.CurrentDps;
			if (player.HasValidActor && player.Defense.EhpMax > ehpMax) {
				ehpMax = player.Defense.EhpMax;
			}
		}
		_ = GameWindowManager.Window.Size.Height / 400;
		foreach (Player portraitPlayer in CoreCollector.PlayerCollector.PlayersInGame) {
			if (!portraitPlayer.IsMe) {
				otherPlayerCount++;
			}
			int portraitIndex = ((!portraitPlayer.IsMe) ? otherPlayerCount : 0);
			UiElement portraitElement = CoreCollector.UiElements.PartyPortraitFrames[portraitIndex];
			if (ehp && CoreCollector.PlayerCollector.NumberOfPlayersInGame > 1) {
				float ehpBarWidth = portraitElement.rectangle.Width * 0.05f;
				float ehpBarHeight = portraitElement.rectangle.Height * 0.73f;
				float left = portraitElement.rectangle.Left;
				float ehpBarTop = portraitElement.rectangle.Top + portraitElement.rectangle.Height * 0.1f;
				left -= ehpBarWidth + 2f;
				left -= ehpBarWidth + 2f;
				if (ehp && portraitPlayer.HasValidActor) {
					ehpBarBackgroundBrush.DrawRectangle(left, ehpBarTop, ehpBarWidth, ehpBarHeight);
					float ehpFillHeight = ehpBarHeight / ehpMax * portraitPlayer.Defense.EhpMax;
					ehpFillBrush.DrawRectangle(left, ehpBarTop + ehpBarHeight - ehpFillHeight, ehpBarWidth, ehpFillHeight);
				}
			}
			if ((showTotalDPS || showRunDPS || showRealDPS) && portraitPlayer.IsMe) {
				float dpsRight = portraitElement.rectangle.Right - portraitElement.rectangle.Width * 0.18f;
				float dpsY = portraitElement.rectangle.Top + portraitElement.rectangle.Height * 0.72f;
				double currentDps = portraitPlayer.Damage.CurrentDps;
				double runDps = portraitPlayer.Damage.RunDps;
				TextLayout textLayout = renderFont.GetTextLayout(Formatting.ValueToString(portraitPlayer.Damage.TotalDamage, ValueFormat.LongNumber));
				dpsY -= textLayout.Metrics.Height;
				if (showTotalDPS) {
					renderFont.DrawText(textLayout, dpsRight - (float)Math.Floor(textLayout.Metrics.Width), dpsY);
				}
				textLayout = renderFont.GetTextLayout(Formatting.ValueToString(runDps, ValueFormat.LongNumber));
				dpsY -= textLayout.Metrics.Height;
				if (showRunDPS) {
					renderFont.DrawText(textLayout, dpsRight - (float)Math.Floor(textLayout.Metrics.Width), dpsY);
				}
				textLayout = renderFont.GetTextLayout(Formatting.ValueToString(currentDps, ValueFormat.LongNumber));
				dpsY -= textLayout.Metrics.Height;
				if (showRealDPS) {
					renderFont.DrawText(textLayout, dpsRight - (float)Math.Floor(textLayout.Metrics.Width), dpsY);
				}
			}
			if (portraitIndex == 0 && (float)GameWindowManager.Window.CursorX >= portraitElement.rectangle.Left && (float)GameWindowManager.Window.CursorX <= portraitElement.rectangle.Right && (float)GameWindowManager.Window.CursorY >= portraitElement.rectangle.Top && (float)GameWindowManager.Window.CursorY <= portraitElement.rectangle.Bottom) {
				DrawStats();
			}
			if (!showInfo) {
				continue;
			}
			string? infoText = null;
			if (!portraitPlayer.HasValidActor) {
				if (portraitPlayer.SnoArea != Core.Controller.Game.LocalPlayer.SnoArea) {
					if (portraitPlayer.SnoArea != null) {
						infoText = "[" + portraitPlayer.SnoArea.NameLocalized + "]";
					}
				} else if (!portraitPlayer.CoordinateKnown) {
					infoText = "too far";
				}
			} else {
				if (portraitPlayer.Powers.BuffIsActive(191590u)) {
					infoText = "returning to town";
				} else if (portraitPlayer.Powers.BuffIsActive(293981u)) {
					infoText = "using Book of Cain";
				}
			}
			if (portraitPlayer.IsDeadSafeCheck) {
				infoText = "dead";
				if (portraitPlayer.SnoArea != null && portraitPlayer.SnoArea != Core.Controller.Game.LocalPlayer.SnoArea) {
					infoText = infoText + " [" + portraitPlayer.SnoArea.NameLocalized + "]";
				}
			}
			if (infoText != null) {
				TextLayout infoLayout = renderFont.GetTextLayout(infoText);
				float infoX = portraitElement.rectangle.Right + 2f + 1f;
				float infoY = portraitElement.rectangle.Top + portraitElement.rectangle.Height * 0.71f;
				infoTextBackgroundBrush.DrawRectangle(infoX - 3f, infoY - 2f, infoLayout.Metrics.Width + 6f, infoLayout.Metrics.Height + 5f);
				renderFont.DrawText(infoLayout, infoX, infoY);
			}
		}
	}

	private void DrawStats()
	{
		TextLayout[,] cellLayouts = new TextLayout[CoreCollector.PlayerCollector.NumberOfPlayersInGame + 1, 11];
		cellLayouts[0, 0] = renderFont.GetTextLayout("player");
		cellLayouts[0, 1] = renderFont.GetTextLayout("EHP");
		cellLayouts[0, 2] = renderFont.GetTextLayout("sheet DPS");
		cellLayouts[0, 3] = renderFont.GetTextLayout("elem. DPS");
		cellLayouts[0, 4] = renderFont.GetTextLayout("elite DPS");
		cellLayouts[0, 5] = renderFont.GetTextLayout("max DPS");
		cellLayouts[0, 6] = renderFont.GetTextLayout("run DPS");
		cellLayouts[0, 7] = renderFont.GetTextLayout("total DMG");
		cellLayouts[0, 8] = renderFont.GetTextLayout("CDR");
		cellLayouts[0, 9] = renderFont.GetTextLayout("RCR");
		cellLayouts[0, 10] = renderFont.GetTextLayout("Area");
		int otherPlayerCount = 0;
		foreach (Player player in CoreCollector.PlayerCollector.PlayersInGame) {
			if (!player.IsMe) {
				otherPlayerCount++;
			}
			int rowIndex = ((!player.IsMe) ? otherPlayerCount : 0);
			double runDps = player.Damage.RunDps;
			double maximumDps = player.Damage.MaximumDps;
			cellLayouts[rowIndex + 1, 0] = renderFont.GetTextLayout(player.BattleTagAbovePortrait);
			cellLayouts[rowIndex + 1, 1] = renderFont.GetTextLayout(player.HasValidActor ? Formatting.ValueToString(player.Defense.EhpMax, ValueFormat.LongNumber) : "?");
			cellLayouts[rowIndex + 1, 2] = renderFont.GetTextLayout(player.HasValidActor ? Formatting.ValueToString(player.Offense.SheetDps, ValueFormat.LongNumber) : "?");
			cellLayouts[rowIndex + 1, 3] = renderFont.GetTextLayout(player.HasValidActor ? Formatting.ValueToString(player.Offense.SheetDps * (1f + player.Offense.HighestElementalDamageBonus), ValueFormat.LongNumber) : "?");
			cellLayouts[rowIndex + 1, 4] = renderFont.GetTextLayout(player.HasValidActor ? Formatting.ValueToString(player.Offense.SheetDps * (1f + player.Offense.HighestElementalDamageBonus) * (1f + player.Offense.BonusToElitesBase), ValueFormat.LongNumber) : "?");
			cellLayouts[rowIndex + 1, 5] = renderFont.GetTextLayout(player.IsMe ? Formatting.ValueToString(maximumDps, ValueFormat.LongNumber) : "n/a");
			cellLayouts[rowIndex + 1, 6] = renderFont.GetTextLayout(player.IsMe ? Formatting.ValueToString(runDps, ValueFormat.LongNumber) : "n/a");
			cellLayouts[rowIndex + 1, 7] = renderFont.GetTextLayout(player.IsMe ? Formatting.ValueToString(player.Damage.TotalDamage, ValueFormat.LongNumber) : "n/a");
			cellLayouts[rowIndex + 1, 8] = renderFont.GetTextLayout(Formatting.ValueToString(player.Stats.CooldownReduction * 100f, ValueFormat.NormalNumberNoDecimal) + "%");
			cellLayouts[rowIndex + 1, 9] = renderFont.GetTextLayout(Formatting.ValueToString(player.Stats.ResourceCostReduction * 100f, ValueFormat.NormalNumberNoDecimal) + "%");
			cellLayouts[rowIndex + 1, 10] = renderFont.GetTextLayout(Formatting.ValueToString(player.Offense.AreaDamageBonus, ValueFormat.NormalNumberNoDecimal) + "%");
		}
		float padding = (float)GameWindowManager.Window.Size.Height * 0.01f;
		float rowPadding = (float)GameWindowManager.Window.Size.Height * 0.01f;
		float rowHeight = renderFont.GetTextLayout("Q").Metrics.Height + rowPadding;
		float tableWidth = padding;
		float tableHeight = rowHeight * (float)cellLayouts.GetLength(0);
		for (int i = 0; i < cellLayouts.GetLength(1); i++) {
			float measuredColumnWidth = 0f;
			for (int j = 0; j < cellLayouts.GetLength(0); j++) {
				TextLayout measuredLayout = cellLayouts[j, i];
				if (measuredLayout != null) {
					float measuredCellWidth = measuredLayout.Metrics.Width + padding;
					if (measuredCellWidth > measuredColumnWidth) {
						measuredColumnWidth = measuredCellWidth;
					}
				}
			}
			tableWidth += measuredColumnWidth;
		}
		float tableX = ((float)GameWindowManager.Window.Size.Width - tableWidth) / 2f;
		float tableY = (float)GameWindowManager.Window.Size.Height * 0.03f;
		float columnX = tableX;
		float y = tableY;
		statsTableBackgroundBrush.DrawRectangle(columnX, y, tableWidth, tableHeight);
		columnX += padding;
		for (int k = 0; k < cellLayouts.GetLength(1); k++) {
			float columnWidth = 0f;
			for (int l = 0; l < cellLayouts.GetLength(0); l++) {
				TextLayout columnCellLayout = cellLayouts[l, k];
				if (columnCellLayout != null) {
					float columnCellWidth = columnCellLayout.Metrics.Width + padding;
					if (columnCellWidth > columnWidth) {
						columnWidth = columnCellWidth;
					}
				}
			}
			y = tableY;
			for (int m = 0; m < cellLayouts.GetLength(0); m++) {
				TextLayout cellLayout = cellLayouts[m, k];
				if (cellLayout != null) {
					float cellWidth = cellLayout.Metrics.Width + padding;
					renderFont.DrawText(cellLayout, columnX + columnWidth - cellWidth, y + (rowHeight - cellLayout.Metrics.Height) / 2f);
					y += rowHeight;
				}
			}
			columnX += columnWidth;
		}
	}

	public new virtual void Dispose()
	{
		Overlay.Instance.DisposeRenders(renderFont, infoTextBackgroundBrush, statsTableBackgroundBrush, renderFont, ehpBarBackgroundBrush, ehpFillBrush);
		base.Dispose();
	}
}
