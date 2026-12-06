#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

namespace RiftAssistant.Modules;

internal sealed class ModuleStatTracker : Module
{
	private static readonly TimeSpan CellRefreshInterval = TimeSpan.FromMilliseconds(250);

	private static readonly ColumnDefinition[] AllColumns = [
		new("experience", "/h", c => c.Experience, t => t.GainedExperience, t => t.GainedExperiencePerHourPlay, ValueFormat.LongNumber, ValueFormat.LongNumber, Accent.Experience),
		new("gold pickup", "/h", c => c.GoldPickup, t => t.GainedGold, t => t.GainedGoldPerHour, ValueFormat.LongNumber, ValueFormat.LongNumber),
		new("gold drop", "/h", c => c.GoldDrop, t => t.DropGold, t => t.DropGoldPerHour, ValueFormat.LongNumber, ValueFormat.LongNumber),
		new("all kills", "/h", c => c.KillTotal, t => t.MonsterKill, t => t.MonsterKillPerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("elite kills", "/h", c => c.KillElite, t => t.EliteKill, t => t.EliteKillPerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal, Accent.Elite),
		new("all items", "/h", c => c.DropAll, t => t.DropAll, t => t.DropAllPerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("white", "/h", c => c.DropWhite, t => t.DropWhite, t => t.DropWhitePerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("magic", "/h", c => c.DropMagic, t => t.DropMagic, t => t.DropMagicPerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("rare", "/h", c => c.DropRare, t => t.DropRare, t => t.DropRarePerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("legendary", "/h", c => c.DropLegendary, t => t.DropLegendary, t => t.DropLegendaryPerHour, ValueFormat.NormalNumber, ValueFormat.NormalNumber, Accent.Legendary),
		new("b.shard", "/h", c => c.DropBloodShard, t => t.DropBloodShard, t => t.DropBloodShardPerHour, ValueFormat.NormalNumberNoDecimal, ValueFormat.NormalNumberNoDecimal),
		new("death", "/h", c => c.Death, t => t.Death, t => t.DeathPerHour, ValueFormat.NormalNumber, ValueFormat.NormalNumber),
		new("damage (all)", "/s", c => c.DamageDealtAll, t => t.DamageDealtAll, t => t.DamageDealtAllPerSecond, ValueFormat.LongNumber, ValueFormat.LongNumber),
		new("damage (crit)", "/s", c => c.DamageDealtCrit, t => t.DamageDealtCrit, t => t.DamageDealtCritPerSecond, ValueFormat.LongNumber, ValueFormat.LongNumber),
		new("damage taken", "/s", c => c.DamageTaken, t => t.DamageTaken, t => t.DamageTakenPerSecond, ValueFormat.LongNumber, ValueFormat.LongNumber),
		new("healing", "/s", c => c.Healing, t => t.Healing, t => t.HealingPerSecond, ValueFormat.LongNumber, ValueFormat.LongNumber)
	];

	private readonly RenderBrush panelFill;
	private readonly RenderBrush panelBorder = new(255, 96, 106, 128, 1.5f);
	private readonly RenderBrush headerFill = new(245, 48, 53, 66, 0f);
	private readonly RenderBrush unitFill = new(245, 32, 36, 46, 0f);
	private readonly RenderBrush timeHeaderFill = new(245, 72, 78, 96, 0f);
	private readonly RenderBrush rowFillA = new(235, 20, 23, 29, 0f);
	private readonly RenderBrush rowFillB = new(235, 29, 33, 42, 0f);
	private readonly RenderBrush hoverFill = new(255, 70, 82, 112, 0f);
	private readonly RenderBrush timeFill = new(235, 38, 42, 56, 0f);
	private readonly RenderBrush experienceHeaderFill = new(255, 52, 104, 196, 0f);
	private readonly RenderBrush eliteHeaderFill = new(255, 204, 112, 20, 0f);
	private readonly RenderBrush legendaryHeaderFill = new(255, 176, 84, 44, 0f);
	private readonly RenderBrush experienceFill = new(240, 26, 44, 82, 0f);
	private readonly RenderBrush eliteFill = new(240, 80, 48, 14, 0f);
	private readonly RenderBrush legendaryFill = new(240, 70, 34, 20, 0f);

	private readonly RenderFont headerFont;
	private readonly RenderFont unitFont;
	private readonly RenderFont valueFont;
	private readonly RenderFont dimFont;
	private readonly RenderFont rateFont;
	private readonly RenderFont experienceFont;
	private readonly RenderFont eliteFont;
	private readonly RenderFont legendaryFont;
	private readonly RenderFont titleFont;
	private readonly RenderFont totalTitleFont;
	private readonly RenderFont sessionTitleFont;

	private readonly float maxWidthFraction;
	private readonly ColumnDefinition[] columns;
	private readonly List<StatTracker> trackers = [];
	private readonly List<RowCells> visibleCells = [];
	private readonly List<StatTracker> visibleTrackers = [];
	private readonly Dictionary<StatTracker, RowCells> rows = [];
	private readonly float[] columnWidths;

	private float titleColumnWidth;
	private long lastCellRefresh;
	private int refreshGeneration;
	private float currentColumnX;
	private float currentRowY;
	private float cellPadding;
	private float gap;

	public ModuleStatTracker(StatTrackerSettings settings) : base(settings.Enabled)
	{
		Show = false;
		float textScale = Math.Clamp(settings.TextScale, 50, 250) / 100f;
		maxWidthFraction = Math.Clamp(settings.ScaleWidth, 30, 100) / 100f;
		panelFill = new RenderBrush(Math.Clamp(settings.BackgroundOpacity, 20, 100) * 255 / 100, 8, 10, 14, 0f);

		float body = 8f * textScale;
		headerFont = new RenderFont(255, 255, 255, 255, "Arial", true, false, body, Alignment.Left, false, false);
		unitFont = new RenderFont(255, 178, 184, 200, "Arial", false, false, body * 0.85f, Alignment.Left, false, false);
		valueFont = new RenderFont(255, 226, 230, 238, "Arial", false, false, body, Alignment.Left, false, false);
		dimFont = new RenderFont(255, 108, 114, 128, "Arial", false, false, body, Alignment.Left, false, false);
		rateFont = new RenderFont(255, 255, 255, 255, "Arial", true, false, body, Alignment.Left, false, false);
		experienceFont = new RenderFont(255, 150, 196, 255, "Arial", true, false, body, Alignment.Left, false, false);
		eliteFont = new RenderFont(255, 255, 178, 92, "Arial", true, false, body, Alignment.Left, false, false);
		legendaryFont = new RenderFont(255, 255, 150, 104, "Arial", true, false, body, Alignment.Left, false, false);
		titleFont = new RenderFont(255, 208, 214, 226, "Arial", false, false, body, Alignment.Left, false, false);
		totalTitleFont = new RenderFont(255, 150, 255, 160, "Arial", true, false, body, Alignment.Left, false, false);
		sessionTitleFont = new RenderFont(255, 140, 214, 255, "Arial", true, false, body, Alignment.Left, false, false);

		SetTransparentComponents(panelFill, panelBorder, headerFill, unitFill, timeHeaderFill, rowFillA, rowFillB, hoverFill, timeFill, experienceHeaderFill, eliteHeaderFill, legendaryHeaderFill, experienceFill, eliteFill, legendaryFill, headerFont, unitFont, valueFont, dimFont, rateFont, experienceFont, eliteFont, legendaryFont, titleFont, totalTitleFont, sessionTitleFont);
		columns = [.. Array.FindAll(AllColumns, column => column.IsEnabled(settings.Columns))];
		columnWidths = new float[2 + columns.Length * 2];
	}

	public override void Dispose()
	{
		Overlay.Instance.DisposeRenders(panelFill, panelBorder, headerFill, unitFill, timeHeaderFill, rowFillA, rowFillB, hoverFill, timeFill, experienceHeaderFill, eliteHeaderFill, legendaryHeaderFill, experienceFill, eliteFill, legendaryFill);
		Overlay.Instance.DisposeRenders(headerFont, unitFont, valueFont, dimFont, rateFont, experienceFont, eliteFont, legendaryFont, titleFont, totalTitleFont, sessionTitleFont);
		base.Dispose();
	}

	public void Draw()
	{
		if (CoreCollector.IsLoading) Show = false;

		var lobby = Overlay.Instance.lobbyHeroesModule;
		bool wasShown = Show;
		if (lobby?.trackedHero != null) Show = true;
		bool visible = UpdateVisibility(isParentVisible: true);
		Show = wasShown;
		if (!visible) return;
		if (!CoreCollector.IsGameReady && lobby != null && lobby.trackedHero == null) return;

		CollectTrackers();
		RenderTable();
	}

	internal void RenderTable()
	{
		var target = Overlay.Instance.renderTarget;
		if (target == null) return;

		bool refreshCells = Stopwatch.GetElapsedTime(lastCellRefresh) >= CellRefreshInterval;
		if (refreshCells) {
			lastCellRefresh = Stopwatch.GetTimestamp();
			refreshGeneration++;
		}

		var window = GameWindowManager.Window;
		int windowWidth = window.Size.Width;
		int windowHeight = window.Size.Height;
		gap = 1f;
		cellPadding = Math.Max(4f, windowHeight * 0.005f);
		float verticalPadding = Math.Max(2f, windowHeight * 0.003f);
		float panelPadding = Math.Max(6f, windowHeight * 0.008f);
		float rowHeight = valueFont.GetTextLayout("0").Metrics.Height + verticalPadding * 2;
		float headerHeight = headerFont.GetTextLayout("0").Metrics.Height + verticalPadding * 2;
		float unitHeight = unitFont.GetTextLayout("0").Metrics.Height + verticalPadding * 2;

		CollectCells(trackers, refreshCells);
		if (refreshCells) DropStaleRows();
		MeasureColumns(refreshCells);

		float tableWidth = 0f;
		foreach (float width in columnWidths) tableWidth += width;
		float panelWidth = panelPadding * 2 + titleColumnWidth + tableWidth;
		float scale = Math.Min(1f, windowWidth * maxWidthFraction / panelWidth);
		float top = Math.Max(2f, windowHeight * (CoreCollector.IsGameReady ? 0.021f : 0.098f));
		float availableHeight = (windowHeight - top * 2) / scale;
		int rowCapacity = Math.Max(1, (int)((availableHeight - panelPadding * 2 - headerHeight - unitHeight) / rowHeight));
		SelectRows(rowCapacity);

		float panelHeight = panelPadding * 2 + headerHeight + unitHeight + rowHeight * visibleTrackers.Count;
		float left = (windowWidth - panelWidth * scale) / 2f;
		var previousTransform = target.Transform;
		target.Transform = Matrix3x2.CreateScale(scale) * Matrix3x2.CreateTranslation(left, top);
		try {
			DrawPanel(window, scale, left, top, panelWidth, panelHeight, panelPadding, headerHeight, unitHeight, rowHeight);
		} finally {
			target.Transform = previousTransform;
		}
	}

	private void DrawPanel(Window window, float scale, float left, float top, float panelWidth, float panelHeight, float panelPadding, float headerHeight, float unitHeight, float rowHeight)
	{
		panelFill.DrawRectangle(0, 0, panelWidth, panelHeight);
		panelBorder.DrawRectangle(0.5f, 0.5f, panelWidth - 1f, panelHeight - 1f);

		float tableX = panelPadding + titleColumnWidth;
		currentColumnX = tableX;
		currentRowY = panelPadding;
		DrawCell(0, headerFont, "time", headerHeight, Alignment.Center, 2, timeHeaderFill);
		for (int i = 0; i < columns.Length; i++) {
			var accent = columns[i].Accent;
			DrawCell(2 + i * 2, headerFont, columns[i].Header, headerHeight, Alignment.Center, 2, HeaderFill(accent));
		}

		currentColumnX = tableX;
		currentRowY += headerHeight;
		DrawCell(0, unitFont, "in town", unitHeight, Alignment.Right, 1, unitFill);
		DrawCell(1, unitFont, "play", unitHeight, Alignment.Right, 1, unitFill);
		for (int i = 0; i < columns.Length; i++) {
			DrawCell(2 + i * 2, unitFont, "sum", unitHeight, Alignment.Right, 1, unitFill);
			DrawCell(3 + i * 2, unitFont, columns[i].RateUnit, unitHeight, Alignment.Right, 1, unitFill);
		}

		currentRowY += unitHeight;
		float cursorX = (window.CursorX - left) / scale;
		float cursorY = (window.CursorY - top) / scale;
		for (int row = 0; row < visibleTrackers.Count; row++) {
			var tracker = visibleTrackers[row];
			var cells = visibleCells[row];
			var rowTitleFont = TitleFontOf(tracker.Title);
			var titleLayout = rowTitleFont.GetTextLayout(tracker.Title);
			rowTitleFont.DrawText(titleLayout, tableX - titleLayout.Metrics.Width - cellPadding, currentRowY + (rowHeight - titleLayout.Metrics.Height) / 2f);

			bool hovered = cursorX >= panelPadding && cursorX <= panelWidth - panelPadding && cursorY >= currentRowY && cursorY < currentRowY + rowHeight;
			var rowFill = hovered ? hoverFill : row % 2 == 0 ? rowFillA : rowFillB;

			currentColumnX = tableX;
			string townTime = tracker.SnoArea != null ? "" : tracker.AlwaysRunning ? "-" : cells.TownTime;
			DrawCell(0, IsEmptyValue(townTime) ? dimFont : valueFont, townTime, rowHeight, Alignment.Right, 1, rowFill);
			DrawCell(1, IsEmptyValue(cells.PlayTime) ? dimFont : rateFont, cells.PlayTime, rowHeight, Alignment.Right, 1, hovered ? hoverFill : timeFill);
			for (int i = 0; i < columns.Length; i++) {
				var accent = columns[i].Accent;
				DrawCell(2 + i * 2, IsEmptyValue(cells.Totals[i]) ? dimFont : valueFont, cells.Totals[i], rowHeight, Alignment.Right, 1, rowFill);
				DrawCell(3 + i * 2, IsEmptyValue(cells.Rates[i]) ? dimFont : RateFontOf(accent), cells.Rates[i], rowHeight, Alignment.Right, 1, hovered ? hoverFill : BodyFill(accent) ?? rowFill);
			}

			currentRowY += rowHeight;
		}
	}

	private static bool IsEmptyValue(string text)
	{
		if (string.IsNullOrEmpty(text) || text == "-" || text == "0m 00s") return true;

		foreach (char character in text) {
			if (character != '0' && character != '.') return false;
		}

		return true;
	}

	private RenderFont TitleFontOf(string title)
	{
		if (title is "ACCOUNT TOTAL" or "HERO TOTAL") return totalTitleFont;

		return title.StartsWith("SESSION", StringComparison.Ordinal) || title.StartsWith("RUN", StringComparison.Ordinal) ? sessionTitleFont : titleFont;
	}

	private RenderFont RateFontOf(Accent accent)
	{
		return accent switch {
			Accent.Experience => experienceFont,
			Accent.Elite => eliteFont,
			Accent.Legendary => legendaryFont,
			_ => rateFont
		};
	}

	private RenderBrush HeaderFill(Accent accent)
	{
		return accent switch {
			Accent.Experience => experienceHeaderFill,
			Accent.Elite => eliteHeaderFill,
			Accent.Legendary => legendaryHeaderFill,
			_ => headerFill
		};
	}

	private RenderBrush? BodyFill(Accent accent)
	{
		return accent switch {
			Accent.Experience => experienceFill,
			Accent.Elite => eliteFill,
			Accent.Legendary => legendaryFill,
			_ => null
		};
	}

	private void CollectCells(List<StatTracker> source, bool refresh)
	{
		visibleTrackers.Clear();
		visibleCells.Clear();
		foreach (var tracker in source) {
			visibleTrackers.Add(tracker);
			visibleCells.Add(GetCells(tracker, refresh));
		}
	}

	private void SelectRows(int capacity)
	{
		int overflow = visibleTrackers.Count - capacity;
		for (int i = 0; i < visibleTrackers.Count && overflow > 0; ) {
			if (visibleTrackers[i].SnoArea == null) {
				i++;
				continue;
			}

			visibleTrackers.RemoveAt(i);
			visibleCells.RemoveAt(i);
			overflow--;
		}

		if (visibleTrackers.Count > capacity) {
			visibleTrackers.RemoveRange(capacity, visibleTrackers.Count - capacity);
			visibleCells.RemoveRange(capacity, visibleCells.Count - capacity);
		}
	}

	// Widths only grow while the module lives, so a number gaining a digit does not make the whole table jump back and forth.
	private void MeasureColumns(bool refresh)
	{
		if (!refresh && columnWidths[0] > 0f) return;

		Grow(0, Measure(unitFont, "in town"), visibleCells, cells => cells.TownTime);
		Grow(1, Measure(unitFont, "play"), visibleCells, cells => cells.PlayTime);
		for (int i = 0; i < columns.Length; i++) {
			int index = i;
			Grow(2 + i * 2, Measure(unitFont, "sum"), visibleCells, cells => cells.Totals[index]);
			Grow(3 + i * 2, Measure(unitFont, columns[i].RateUnit), visibleCells, cells => cells.Rates[index]);
			float missing = Measure(headerFont, columns[i].Header) + cellPadding * 2 - columnWidths[2 + i * 2] - columnWidths[3 + i * 2];
			if (missing > 0f) {
				columnWidths[2 + i * 2] += missing / 2f;
				columnWidths[3 + i * 2] += missing / 2f;
			}
		}

		float timeMissing = Measure(headerFont, "time") + cellPadding * 2 - columnWidths[0] - columnWidths[1];
		if (timeMissing > 0f) {
			columnWidths[0] += timeMissing / 2f;
			columnWidths[1] += timeMissing / 2f;
		}

		foreach (var tracker in visibleTrackers) {
			var font = TitleFontOf(tracker.Title);
			titleColumnWidth = Math.Max(titleColumnWidth, Measure(font, tracker.Title) + cellPadding * 2);
		}
	}

	private void Grow(int column, float headerWidth, List<RowCells> source, Func<RowCells, string?> text)
	{
		float width = Math.Max(columnWidths[column], headerWidth + cellPadding * 2);
		foreach (var cells in source) {
			width = Math.Max(width, Measure(valueFont, text(cells)) + cellPadding * 2);
		}

		columnWidths[column] = width;
	}

	private static float Measure(RenderFont font, string? text)
	{
		return string.IsNullOrEmpty(text) ? 0f : font.GetTextLayout(text).Metrics.Width;
	}

	private RowCells GetCells(StatTracker tracker, bool refresh)
	{
		if (!rows.TryGetValue(tracker, out var cells)) {
			cells = new RowCells(columns.Length);
			rows[tracker] = cells;
			refresh = true;
		}

		cells.Generation = refreshGeneration;
		if (refresh) cells.Refresh(tracker, columns);
		return cells;
	}

	private void DropStaleRows()
	{
		List<StatTracker>? stale = null;
		foreach (var pair in rows) {
			if (pair.Value.Generation != refreshGeneration) (stale ??= []).Add(pair.Key);
		}

		if (stale == null) return;

		foreach (var tracker in stale) {
			rows.Remove(tracker);
		}
	}

	private void CollectTrackers()
	{
		trackers.Clear();
		if (CoreCollector.IsGameReady) {
			AddTracker(CoreCollector.AccountTotal);
			AddTracker(CoreCollector.AccountYesterday);
			AddTracker(CoreCollector.AccountToday);
			AddTracker(CoreCollector.CurrentHeroTotal);
			AddTracker(CoreCollector.CurrentHeroYesterday);
			AddTracker(CoreCollector.CurrentHeroToday);
			AddTracker(CoreCollector.Session);
			AddTracker(CoreCollector.SessionAlwaysRunning);
			var run = CoreCollector.RunTracker;
			if (run == null) return;

			AddTracker(run.RunStatTracker);
			foreach (var area in run.VisitedAreas) {
				if (area.SnoArea.IsTown) continue;

				area.AreaStats.Title = area.AreaNameLocalized;
				area.AreaStats.SnoArea = area.SnoArea;
				AddTracker(area.AreaStats);
				if (area.AreaTotalStats == null) continue;

				area.AreaTotalStats.Title = "TOTAL - " + area.AreaNameLocalized;
				area.AreaTotalStats.SnoArea = area.SnoArea;
				AddTracker(area.AreaTotalStats);
			}

			return;
		}

		var lobby = Overlay.Instance.lobbyHeroesModule;
		AddTracker(lobby.currentAccountTotal);
		AddTracker(lobby.currentAccountLastMonth);
		AddTracker(lobby.currentAccountLastWeek);
		AddTracker(lobby.currentAccountYesterday);
		AddTracker(lobby.currentAccountToday);
		AddTracker(CoreCollector.Session);
		AddTracker(CoreCollector.SessionAlwaysRunning);
		AddTracker(lobby.tracker);
		AddTracker(lobby.heroLastMonth);
		AddTracker(lobby.heroLastWeek);
		AddTracker(lobby.heroYesterday);
		AddTracker(lobby.heroToday);
	}

	private void AddTracker(StatTracker? tracker)
	{
		if (tracker != null) trackers.Add(tracker);
	}

	private void DrawCell(int columnIndex, RenderFont font, string? text, float height, Alignment alignment, int columnSpan, RenderBrush fill)
	{
		float width = columnWidths[columnIndex];
		while (--columnSpan > 0) {
			width += columnWidths[++columnIndex];
		}

		fill.DrawRectangle(currentColumnX, currentRowY, width - gap, height - gap);
		if (!string.IsNullOrEmpty(text)) {
			var layout = font.GetTextLayout(text);
			float textX = alignment switch {
				Alignment.Left => currentColumnX + cellPadding,
				Alignment.Right => currentColumnX + width - gap - layout.Metrics.Width - cellPadding,
				_ => currentColumnX + (width - gap - layout.Metrics.Width) * 0.5f
			};
			font.DrawText(layout, textX, currentRowY + (height - gap - layout.Metrics.Height) * 0.5f);
		}

		currentColumnX += width;
	}

	private enum Accent
	{
		None,
		Experience,
		Elite,
		Legendary
	}

	private sealed record ColumnDefinition(
		string Header,
		string RateUnit,
		Func<StatColumns, bool> IsEnabled,
		Func<StatTracker, double> Total,
		Func<StatTracker, double> Rate,
		ValueFormat TotalFormat,
		ValueFormat RateFormat,
		Accent Accent = Accent.None
	);

	private sealed class RowCells(int columnCount)
	{
		public readonly string[] Totals = new string[columnCount];
		public readonly string[] Rates = new string[columnCount];
		public string? TownTime = "";
		public string? PlayTime = "";
		public int Generation;

		public void Refresh(StatTracker tracker, ColumnDefinition[] columns)
		{
			TownTime = tracker.FormatTownTime();
			PlayTime = tracker.FormatPlayTime();
			for (int i = 0; i < columns.Length; i++) {
				Totals[i] = Formatting.ValueToString(columns[i].Total(tracker), columns[i].TotalFormat);
				Rates[i] = Formatting.ValueToString(columns[i].Rate(tracker), columns[i].RateFormat);
			}
		}
	}
}
