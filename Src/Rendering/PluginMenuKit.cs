using System;
using System.Collections.Generic;
using System.Linq;
using RectangleF = System.Drawing.RectangleF;

namespace RiftAssistant.Rendering;

public sealed record PickerItem(string Label, string Detail, uint TextureId, string Group, bool Highlight, object? Tag = null);

public sealed record MenuChip(string Label, Func<bool> Get, Action<bool> Set);

public static class MenuRows
{
	public static IUIComponent Heading(string text) => new MenuHeading(text);

	public static IUIComponent Hint(string text) => new MenuHint(text);

	public static IUIComponent Toggle(string label, Func<bool> get, Action<bool> set) => new SettingToggleRow(label, get, set);

	public static IUIComponent Number(string label, Func<int> get, Action<int> set, int min, int max, int step) => new SettingStepperRow(label, get, set, min, max, step);

	public static IUIComponent Choice(string label, Func<string> get, Action<string> set, IReadOnlyList<string> choices) => new SettingChoiceRow(label, get, set, () => choices);

	public static IUIComponent Button(string label, Action click) => new MenuActionButton(() => label, click);

	public static IUIComponent Entry(string title, uint textureId, bool highlight, IReadOnlyList<MenuChip> chips, Action? remove) => new MenuEntryRow(title, textureId, highlight, chips, remove);

	public static IUIComponent Text(string label, Func<string> get, Action<string> set) => new SettingTextRow(label, get, set);

	public static IUIComponent Chips(IReadOnlyList<MenuChip> chips) => new MenuChipRow(chips);

	public static IUIComponent Dropdown(string text, uint textureId, Action click) => new MenuDropdownRow(text, textureId, click);
}

internal static class MenuIcon
{
	public static void Draw(uint textureId, float x, float y, float size, bool highlight)
	{
		var frame = new RectangleF(x, y, size, size);
		MenuStyle.FillOf(MenuColor.Black, 200).DrawRectangle(frame);
		MenuStyle.OutlineOf(highlight ? MenuColor.Negative : MenuColor.Gray).DrawRectangle(frame);

		var texture = textureId == 0 ? null : TextureManager.GetTextureById(textureId);
		if (texture == null || texture.Width <= 0 || texture.Height <= 0) return;

		float inner = size - 2;
		float scale = Math.Min(inner / texture.Width, inner / texture.Height);
		float width = texture.Width * scale;
		float height = texture.Height * scale;
		texture.Draw(x + (size - width) / 2f, y + (size - height) / 2f, width, height);
	}
}

internal sealed class MenuEntryRow(string title, uint textureId, bool highlight, IReadOnlyList<MenuChip> chips, Action? remove) : MenuRow(28)
{
	private const float IconSize = 22f;
	private const float ChipWidth = 48f;
	private const float RemoveWidth = 22f;

	protected override void DrawRow(float x, float y)
	{
		DrawBackground(x, y);
		MenuIcon.Draw(textureId, x + 4, y + (Bounds.Height - IconSize) / 2f, IconSize, highlight);
		float titleLeft = x + IconSize + 12;
		MenuStyle.DrawText(MenuStyle.FontOf(highlight ? MenuColor.Negative : MenuColor.White), title, titleLeft, y, Bounds.Height, TitleRight() - titleLeft);
		for (int i = 0; i < chips.Count; i++) {
			MenuStyle.DrawColoredBox(ChipSlot(i), chips[i].Label, MenuColor.Positive, chips[i].Get());
		}

		if (remove != null) MenuStyle.DrawColoredBox(RemoveSlot(), "x", MenuColor.Negative, false);
	}

	public override bool HandleInput(int mouseX, int mouseY, bool isMouseClicked)
	{
		if (!isMouseClicked) return false;

		if (remove != null && Contains(RemoveSlot(), mouseX, mouseY)) {
			remove();
			return true;
		}

		for (int i = 0; i < chips.Count; i++) {
			if (!Contains(ChipSlot(i), mouseX, mouseY)) continue;

			chips[i].Set(!chips[i].Get());
			return true;
		}

		return false;
	}

	private float TitleRight()
	{
		return MenuX + Bounds.Left + Bounds.Width - (remove != null ? RemoveWidth + 6 : 4) - chips.Count * (ChipWidth + 3) - 4;
	}

	private RectangleF ChipSlot(int index)
	{
		float right = Bounds.Width - (remove != null ? RemoveWidth + 6 : 4);
		return Slot(right - (chips.Count - index) * (ChipWidth + 3), ChipWidth, 4);
	}

	private RectangleF RemoveSlot() => Slot(Bounds.Width - RemoveWidth - 4, RemoveWidth, 4);
}

internal sealed class MenuChipRow(IReadOnlyList<MenuChip> chips) : MenuRow(24)
{
	private const float Gap = 3f;

	protected override void DrawRow(float x, float y)
	{
		for (int i = 0; i < chips.Count; i++) {
			MenuStyle.DrawColoredBox(ChipSlot(i), chips[i].Label, MenuColor.Positive, chips[i].Get());
		}
	}

	public override bool HandleInput(int mouseX, int mouseY, bool isMouseClicked)
	{
		if (!isMouseClicked) return false;

		for (int i = 0; i < chips.Count; i++) {
			if (!Contains(ChipSlot(i), mouseX, mouseY)) continue;

			chips[i].Set(!chips[i].Get());
			return true;
		}

		return false;
	}

	private RectangleF ChipSlot(int index)
	{
		float width = (Bounds.Width - (chips.Count - 1) * Gap) / chips.Count;
		return Slot(index * (width + Gap), width, 1);
	}
}

internal sealed class MenuDropdownRow(string text, uint textureId, Action click) : MenuRow(30)
{
	private const float IconSize = 24f;

	protected override void DrawRow(float x, float y)
	{
		DrawBackground(x, y);
		MenuIcon.Draw(textureId, x + 4, y + (Bounds.Height - IconSize) / 2f, IconSize, false);
		float textLeft = x + IconSize + 14;
		MenuStyle.DrawText(MenuStyle.FontOf(MenuColor.White, bold: true), text, textLeft, y, Bounds.Height, Bounds.Width - IconSize - 40);
		MenuStyle.DrawTextRight(MenuStyle.FontOf(MenuColor.Muted, bold: true), "v", x + Bounds.Width - 10, y, Bounds.Height);
	}

	public override bool HandleInput(int mouseX, int mouseY, bool isMouseClicked)
	{
		if (!isMouseClicked) return false;

		click();
		return true;
	}
}

internal sealed class PickerRow(PickerItem item, Action<PickerItem> click) : MenuRow(28)
{
	private const float IconSize = 22f;
	private const float DetailWidth = 110f;

	protected override void DrawRow(float x, float y)
	{
		DrawBackground(x, y);
		MenuIcon.Draw(item.TextureId, x + 4, y + (Bounds.Height - IconSize) / 2f, IconSize, item.Highlight);
		float titleLeft = x + IconSize + 12;
		MenuStyle.DrawText(MenuStyle.FontOf(item.Highlight ? MenuColor.Negative : MenuColor.White), item.Label, titleLeft, y, Bounds.Height, Bounds.Width - IconSize - DetailWidth - 28);
		if (item.Detail.Length > 0) {
			var font = MenuStyle.FontOf(MenuColor.Muted, small: true);
			string detail = MenuStyle.Fit(font, item.Detail, DetailWidth);
			MenuStyle.DrawTextRight(font, detail, x + Bounds.Width - 8, y, Bounds.Height);
		}
	}

	public override bool HandleInput(int mouseX, int mouseY, bool isMouseClicked)
	{
		if (!isMouseClicked) return false;

		click(item);
		return true;
	}
}

internal sealed class PickerWindow : MenuWindow
{
	private const string AllGroups = "All";

	private readonly MenuSearchBox searchBox;

	private volatile PickerItem[] items = [];
	private volatile string[] groups = [AllGroups];
	private Action<PickerItem>? picked;
	private string title = "Select";
	private string query = "";
	private int groupTab;
	private int matchCount;

	public PickerWindow() : base(360, 0, 0, 400)
	{
		searchBox = new MenuSearchBox("Search", () => query, value => {
			query = value;
			ScrollToTop();
		});
	}

	protected override string Title => title;

	protected override string Subtitle => $"{matchCount}/{items.Length}";

	public void Show(string pickerTitle, IReadOnlyList<PickerItem> pickerItems, Action<PickerItem> onPicked)
	{
		title = pickerTitle;
		items = [.. pickerItems];
		groups = [AllGroups, .. pickerItems.Select(item => item.Group).Where(group => group.Length > 0).Distinct()];
		picked = onPicked;
		query = "";
		groupTab = 0;
		Visible = true;
		ScrollToTop();
		searchBox.StartEditing();
	}

	protected override void BuildPinned(List<IUIComponent> rows)
	{
		rows.Add(searchBox);
		if (groups.Length > 2) {
			rows.Add(new MenuTabRow(groups, () => groupTab, index => {
				groupTab = index;
				ScrollToTop();
			}));
		}
	}

	protected override void BuildContent(List<IUIComponent> rows)
	{
		var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		string group = groupTab < groups.Length ? groups[groupTab] : AllGroups;
		matchCount = 0;
		foreach (var item in items) {
			if (group != AllGroups && item.Group != group) continue;
			if (!words.All(word => item.Label.Contains(word, StringComparison.OrdinalIgnoreCase) || item.Detail.Contains(word, StringComparison.OrdinalIgnoreCase))) continue;

			matchCount++;
			rows.Add(new PickerRow(item, Choose));
		}

		if (matchCount == 0) rows.Add(new MenuHint("Nothing matches."));
	}

	private void Choose(PickerItem item)
	{
		var callback = picked;
		Visible = false;
		callback?.Invoke(item);
	}
}
