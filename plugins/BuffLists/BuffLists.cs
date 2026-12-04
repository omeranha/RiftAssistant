using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Plugins.Default;

public enum BuffZoneKind
{
	TopBar,
	PlayerRow,
	PlayerColumn,
	MinimapLeft,
	MinimapRight,
	MinimapAlert,
}

public sealed class BuffSourceSetting
{
	public uint PowerSno { get; set; }
	public int IconIndex { get; set; } = -1;
}

public sealed class BuffRuleSetting
{
	public uint PowerSno { get; set; }
	public int IconIndex { get; set; } = -1;
	public List<BuffSourceSetting> Alternates { get; set; } = [];
	public bool ShowStacks { get; set; }
	public bool ShowTimeLeft { get; set; } = true;
	public bool Large { get; set; }
}

public sealed class BuffZoneSetting
{
	public bool Enabled { get; set; } = true;
	public int SizePercent { get; set; } = 75;
	public int OpacityPercent { get; set; } = 75;
	public bool ShowTimeNumbers { get; set; }
	public bool ShowTooltips { get; set; }
	public int PositionA { get; set; }
	public int PositionB { get; set; }
	public List<BuffRuleSetting> Rules { get; set; } = [];
}

public sealed class BuffListsSettings
{
	public Dictionary<string, BuffZoneSetting> Zones { get; set; } = [];
	public bool ConventionEnabled { get; set; } = true;
	public int ConventionSizePercent { get; set; } = 55;
}

public class BuffLists : BasePlugin, IInGameTopPainter, IMenuOption
{
	private const string StorageKey = "config";
	private const string ConventionName = "Convention";
	private const float LargeIconMultiplier = 1.25f;
	private const int ConventionPowerSno = 430674;

	private sealed record ZoneDefinition(string Name, BuffZoneKind Kind, int OpacityPercent, bool ShowTimeNumbers, bool ShowTooltips, int PositionA, int PositionB, Func<List<BuffRuleSetting>> DefaultRules);

	private sealed record BuffChoice(uint PowerSno, int IconIndex);

	private sealed class ZoneRuntime(ZoneDefinition definition, BuffPainter painter, BuffRuleCalculator calculator)
	{
		public ZoneDefinition Definition { get; } = definition;
		public BuffPainter Painter { get; } = painter;
		public BuffRuleCalculator Calculator { get; } = calculator;
		public volatile BuffRule[] Rules = [];
	}

	private static readonly ZoneDefinition[] Definitions = [
		new("Top left", BuffZoneKind.TopBar, 75, false, false, 250, 1, NoRules),
		new("Top right", BuffZoneKind.TopBar, 75, false, false, 750, 1, NoRules),
		new("Player top", BuffZoneKind.PlayerRow, 75, false, false, -200, 0, NoRules),
		new("Player bottom", BuffZoneKind.PlayerRow, 75, false, false, 40, 0, PlayerBottomRules),
		new("Player left", BuffZoneKind.PlayerColumn, 75, false, false, -140, 875, NoRules),
		new("Player right", BuffZoneKind.PlayerColumn, 75, false, false, 140, 875, NoRules),
		new("Minimap left", BuffZoneKind.MinimapLeft, 50, true, true, 0, 0, MinimapLeftRules),
		new("Minimap right", BuffZoneKind.MinimapRight, 50, true, true, 0, 0, MinimapRightRules),
		new("Minimap alert", BuffZoneKind.MinimapAlert, 100, false, false, 0, 0, MinimapAlertRules),
	];

	private readonly Dictionary<string, ZoneRuntime> runtimes = [];
	private BuffListsSettings settings = new();
	private IPluginSettings store;
	private string selectedZone = Definitions[0].Name;
	private List<PickerItem> catalog;

	private IBrush alertBorderBrush;
	private IBrush alertFillBrush;
	private BuffPainter conventionPainter;
	private BuffRuleCalculator conventionCalculator;

	public string Name => "Buff lists";

	public BuffLists()
	{
		Enabled = true;
	}

	public override void Load(Controller assistant)
	{
		base.Load(assistant);

		store = Assistant.GetPluginSettings(this);
		settings = ReadSettings();
		alertBorderBrush = Assistant.Render.CreateBrush(50, 255, 0, 0, -2);
		alertFillBrush = Assistant.Render.CreateBrush(25, 255, 0, 0, 0);

		runtimes.Clear();
		foreach (var definition in Definitions) {
			runtimes[definition.Name] = CreateRuntime(definition);
			ApplyRules(definition.Name);
		}

		conventionPainter = new BuffPainter(Assistant, true) {
			Opacity = 1.0f,
			TimeLeftFont = Assistant.Render.CreateFont("Arial", 8, 255, 255, 255, 255, true, false, 255, 0, 0, 0, true),
		};
		conventionCalculator = new BuffRuleCalculator(Assistant);
		for (var iconIndex = 1; iconIndex <= 7; iconIndex++) {
			conventionCalculator.Rules.Add(new BuffRule(ConventionPowerSno) { IconIndex = iconIndex, MinimumIconCount = 0, DisableName = true });
		}

		Assistant.SettingsMenu.AddOption(this);
	}

	public void PaintTopInGame(ClipState clipState)
	{
		if (clipState != ClipState.BeforeClip)
			return;

		if (!Assistant.Render.UiHidden) {
			PaintAlert();
			foreach (var definition in Definitions) {
				if (definition.Kind != BuffZoneKind.MinimapAlert && settings.Zones.TryGetValue(definition.Name, out var zone) && zone.Enabled)
					PaintZone(runtimes[definition.Name], zone);
			}
		}

		if (settings.ConventionEnabled)
			PaintConvention();
	}

	public IReadOnlyList<IUIComponent> GetComponents()
	{
		var rows = new List<IUIComponent> {
			MenuRows.Choice("Show", () => selectedZone, name => {
				selectedZone = name;
				Assistant.SettingsMenu.Refresh();
			}, [.. Definitions.Select(definition => definition.Name), ConventionName]),
		};

		if (selectedZone == ConventionName) {
			rows.Add(MenuRows.Hint("Elemental damage bonus next to each party portrait (Convention of Elements ring)."));
			rows.Add(MenuRows.Toggle("Enabled", () => settings.ConventionEnabled, value => Edit(() => settings.ConventionEnabled = value)));
			rows.Add(MenuRows.Number("Icon size (%)", () => settings.ConventionSizePercent, value => Edit(() => settings.ConventionSizePercent = value), 20, 300, 5));
			return rows;
		}

		var definition = Definitions.First(candidate => candidate.Name == selectedZone);
		var zone = settings.Zones[definition.Name];
		rows.Add(MenuRows.Toggle("Enabled", () => zone.Enabled, value => Edit(() => zone.Enabled = value)));
		if (definition.Kind == BuffZoneKind.MinimapAlert) {
			rows.Add(MenuRows.Hint("The minimap turns red while any of these is active."));
		} else {
			AddStyleRows(rows, definition, zone);
		}

		rows.Add(MenuRows.Heading($"Buffs and debuffs ({zone.Rules.Count})"));
		if (zone.Rules.Count == 0)
			rows.Add(MenuRows.Hint("Nothing is shown here. Add a buff below."));

		foreach (var rule in zone.Rules.ToArray()) {
			rows.Add(CreateEntry(definition, zone, rule));
		}

		rows.Add(MenuRows.Button("Add a buff or debuff...", () => OpenPicker(definition, zone)));
		rows.Add(MenuRows.Button("Reset this list to the defaults", () => {
			settings.Zones[definition.Name] = CreateDefaultZone(definition);
			Edit(() => ApplyRules(definition.Name));
			Assistant.SettingsMenu.Refresh();
			Assistant.SettingsMenu.Refresh();
		}));
		return rows;
	}

	private static List<BuffRuleSetting> NoRules() => [];

	private static List<BuffRuleSetting> PlayerBottomRules() => [
		new() { PowerSno = 403471, ShowStacks = true },
		new() { PowerSno = 359583, IconIndex = 1 },
		new() { PowerSno = 359583, IconIndex = 2 },
		new() { PowerSno = 484289, ShowStacks = true },
	];

	private static List<BuffRuleSetting> MinimapLeftRules() => [.. new uint[] { 263029, 403404, 278269, 30477, 278271, 30479, 278270, 30478, 278268, 30476, 266258, 266254, 262935, 266271, 260349, 260348 }.Select(sno => new BuffRuleSetting { PowerSno = sno })];

	private static List<BuffRuleSetting> MinimapRightRules() => [.. new uint[] { 156484, 208474, 359580, 324770, 218501, 309830, 217819 }.Select(sno => new BuffRuleSetting { PowerSno = sno, IconIndex = 1, Large = true })];

	private static List<BuffRuleSetting> MinimapAlertRules() => [.. MinimapRightRules(), new BuffRuleSetting { PowerSno = 465952, IconIndex = 1, Large = true }];

	private BuffZoneSetting CreateDefaultZone(ZoneDefinition definition)
	{
		var zone = new BuffZoneSetting {
			SizePercent = 75,
			OpacityPercent = definition.OpacityPercent,
			ShowTimeNumbers = definition.ShowTimeNumbers,
			ShowTooltips = definition.ShowTooltips,
			PositionA = definition.PositionA,
			PositionB = definition.PositionB,
			Rules = definition.DefaultRules(),
		};
		MergeDuplicateRules(zone.Rules);
		return zone;
	}

	private BuffListsSettings ReadSettings()
	{
		BuffListsSettings loaded = null;
		var json = store.GetString(StorageKey, "");
		if (!string.IsNullOrEmpty(json)) {
			try {
				loaded = JsonSerializer.Deserialize<BuffListsSettings>(json);
			} catch (JsonException ex) {
				Logger.LogException($"[BuffLists] the saved lists could not be read, the defaults are used: {ex.Message}");
			}
		}

		loaded ??= new BuffListsSettings();
		loaded.Zones ??= [];
		foreach (var definition in Definitions) {
			if (!loaded.Zones.TryGetValue(definition.Name, out var zone) || zone == null) {
				loaded.Zones[definition.Name] = CreateDefaultZone(definition);
			} else {
				zone.Rules ??= [];
				MergeDuplicateRules(zone.Rules);
			}
		}

		return loaded;
	}

	private void Save()
	{
		store.Set(StorageKey, JsonSerializer.Serialize(settings));
	}

	private void Edit(Action change)
	{
		change();
		Save();
	}

	private ZoneRuntime CreateRuntime(ZoneDefinition definition)
	{
		var painter = new BuffPainter(Assistant, true) {
			TimeLeftFont = Assistant.Render.CreateFont("Arial", 7, 255, 255, 255, 255, false, false, 255, 0, 0, 0, true),
			StackFont = Assistant.Render.CreateFont("Arial", 6, 255, 255, 255, 255, false, false, 255, 0, 0, 0, true),
		};
		if (definition.Kind is BuffZoneKind.MinimapLeft or BuffZoneKind.MinimapRight)
			painter.TimeLeftFont = Assistant.Render.CreateFont("Arial", 5, 160, 255, 255, 255, true, false, 160, 0, 0, 0, true);

		return new ZoneRuntime(definition, painter, new BuffRuleCalculator(Assistant));
	}

	private void ApplyRules(string zoneName)
	{
		runtimes[zoneName].Rules = [.. settings.Zones[zoneName].Rules.SelectMany(rule => Sources(rule).Select(source => new BuffRule(source.PowerSno) {
			IconIndex = source.IconIndex >= 0 ? source.IconIndex : null,
			MinimumIconCount = 1,
			ShowStacks = rule.ShowStacks,
			ShowTimeLeft = rule.ShowTimeLeft,
			IconSizeMultiplier = rule.Large ? LargeIconMultiplier : 1f,
		}))];
	}

	private static IEnumerable<BuffSourceSetting> Sources(BuffRuleSetting rule)
	{
		yield return new BuffSourceSetting { PowerSno = rule.PowerSno, IconIndex = rule.IconIndex };
		foreach (var alternate in rule.Alternates)
			yield return alternate;
	}

	private void MergeDuplicateRules(List<BuffRuleSetting> rules)
	{
		var firstByKey = new Dictionary<(string, uint, bool, bool, bool, bool), BuffRuleSetting>();
		foreach (var rule in rules.ToArray()) {
			rule.Alternates ??= [];
			var (title, textureId, harmful) = Describe(rule);
			var key = (title, textureId, harmful, rule.ShowStacks, rule.ShowTimeLeft, rule.Large);
			if (!firstByKey.TryGetValue(key, out var first)) {
				firstByKey[key] = rule;
				continue;
			}

			foreach (var source in Sources(rule)) {
				if (!Sources(first).Any(known => known.PowerSno == source.PowerSno && known.IconIndex == source.IconIndex))
					first.Alternates.Add(source);
			}

			rules.Remove(rule);
		}
	}

	private void PaintAlert()
	{
		if (!settings.Zones.TryGetValue("Minimap alert", out var zone) || !zone.Enabled)
			return;

		var runtime = runtimes["Minimap alert"];
		runtime.Calculator.CalculatePaintInfo(Assistant.Game.LocalPlayer, runtime.Rules);
		if (runtime.Calculator.PaintInfoList.Count == 0)
			return;

		var minimap = Assistant.Render.MinimapUiElement.Rectangle;
		alertFillBrush.DrawRectangleGridFit(minimap.X, minimap.Y, minimap.Width, minimap.Height);
		alertBorderBrush.DrawRectangleGridFit(minimap.X, minimap.Y, minimap.Width, minimap.Height);
	}

	private void PaintZone(ZoneRuntime runtime, BuffZoneSetting zone)
	{
		var calculator = runtime.Calculator;
		var painter = runtime.Painter;
		calculator.SizeMultiplier = zone.SizePercent / 100f;
		painter.Opacity = zone.OpacityPercent / 100f;
		painter.ShowTimeLeftNumbers = zone.ShowTimeNumbers;
		painter.ShowTooltips = zone.ShowTooltips;

		calculator.CalculatePaintInfo(Assistant.Game.LocalPlayer, runtime.Rules);
		var list = calculator.PaintInfoList;
		if (list.Count == 0)
			return;

		var width = Assistant.Window.Size.Width;
		var height = Assistant.Window.Size.Height;
		var size = calculator.StandardIconSize;
		var spacing = calculator.StandardIconSpacing;
		switch (runtime.Definition.Kind) {
			case BuffZoneKind.TopBar: {
				var barWidth = width * 0.5f;
				painter.PaintHorizontalCenter(list, (width * zone.PositionA / 1000f) - (barWidth / 2), height * zone.PositionB / 1000f, barWidth, size, spacing);
				break;
			}
			case BuffZoneKind.PlayerRow:
				painter.PaintHorizontalCenter(list, 0, (height * 0.5f) + (height * zone.PositionA / 1000f), width, size, spacing);
				break;
			case BuffZoneKind.PlayerColumn:
				painter.PaintVerticalCenter(list, (width * 0.5f) + (height * zone.PositionA / 1000f) - (size / 2), 0, height * zone.PositionB / 1000f, size, spacing);
				break;
			case BuffZoneKind.MinimapLeft: {
				var minimap = Assistant.Render.MinimapUiElement.Rectangle;
				painter.PaintVerticalCenter(list, minimap.Left - (size / 2), minimap.Top, minimap.Height, size, spacing);
				break;
			}
			case BuffZoneKind.MinimapRight: {
				var minimap = Assistant.Render.MinimapUiElement.Rectangle;
				painter.PaintVerticalCenter(list, minimap.Right - (size / 2), minimap.Top, minimap.Height, size, spacing);
				break;
			}
		}
	}

	private IEnumerable<BuffRule> GetConventionRules(HeroClass heroClass)
	{
		for (var i = 1; i <= 7; i++) {
			switch (heroClass) {
				case HeroClass.Barbarian:
					if (i == 1 || i == 4 || i == 7)
						continue;
					break;
				case HeroClass.Crusader:
					if (i == 1 || i == 2 || i == 7)
						continue;
					break;
				case HeroClass.DemonHunter:
					if (i == 1 || i == 4 || i == 7)
						continue;
					break;
				case HeroClass.Monk:
					if (i == 1 || i == 7)
						continue;
					break;
				case HeroClass.Necromancer:
					if (i == 1 || i == 3 || i == 4 || i == 5)
						continue;
					break;
				case HeroClass.WitchDoctor:
					if (i == 1 || i == 4 || i == 5)
						continue;
					break;
				case HeroClass.Wizard:
					if (i == 4 || i == 6 || i == 7)
						continue;
					break;
			}

			yield return conventionCalculator.Rules[i - 1];
		}
	}

	private void PaintConvention()
	{
		conventionCalculator.SizeMultiplier = settings.ConventionSizePercent / 100f;
		foreach (var player in Assistant.Game.Players) {
			if (!player.HasValidActor)
				continue;

			var buff = player.Powers.GetBuff(ConventionPowerSno);
			if ((buff == null) || (buff.IconCounts[0] <= 0))
				continue;

			conventionCalculator.CalculatePaintInfo(player, GetConventionRules(player.HeroClassDefinition.HeroClass));

			var list = conventionCalculator.PaintInfoList;
			if (list.Count == 0)
				return;
			if (!list.Any(info => info.TimeLeft > 0))
				return;

			var highestElementalBonus = player.Offense.HighestElementalDamageBonus;

			for (var i = 0; i < list.Count; i++) {
				var info = list[0];
				if (info.TimeLeft <= 0) {
					list.RemoveAt(0);
					list.Add(info);
				} else {
					break;
				}
			}

			for (var orderIndex = 0; orderIndex < list.Count; orderIndex++) {
				var info = list[orderIndex];
				var best = false;
				switch (info.Rule.IconIndex) {
					case 1:
						best = player.Offense.BonusToArcane == highestElementalBonus;
						break;
					case 2:
						best = player.Offense.BonusToCold == highestElementalBonus;
						break;
					case 3:
						best = player.Offense.BonusToFire == highestElementalBonus;
						break;
					case 4:
						best = player.Offense.BonusToHoly == highestElementalBonus;
						break;
					case 5:
						best = player.Offense.BonusToLightning == highestElementalBonus;
						break;
					case 6:
						best = player.Offense.BonusToPhysical == highestElementalBonus;
						break;
					case 7:
						best = player.Offense.BonusToPoison == highestElementalBonus;
						break;
				}

				if (best)
					info.Size *= 1.35f;
				if (best && orderIndex > 0) {
					info.TimeLeft = ((orderIndex - 1) * 4) + list[0].TimeLeft;
				} else {
					info.TimeLeftNumbersOverride = false;
				}
			}

			var portraitRect = player.PortraitUiElement.Rectangle;
			conventionPainter.PaintHorizontal(list, portraitRect.Right, portraitRect.Top + (portraitRect.Height * 0.51f), conventionCalculator.StandardIconSize, 0);
		}
	}

	private void AddStyleRows(List<IUIComponent> rows, ZoneDefinition definition, BuffZoneSetting zone)
	{
		rows.Add(MenuRows.Number("Icon size (%)", () => zone.SizePercent, value => Edit(() => zone.SizePercent = value), 20, 300, 5));
		rows.Add(MenuRows.Number("Opacity (%)", () => zone.OpacityPercent, value => Edit(() => zone.OpacityPercent = value), 10, 100, 5));
		rows.Add(MenuRows.Toggle("Time left numbers", () => zone.ShowTimeNumbers, value => Edit(() => zone.ShowTimeNumbers = value)));
		rows.Add(MenuRows.Toggle("Tooltips on hover", () => zone.ShowTooltips, value => Edit(() => zone.ShowTooltips = value)));
		switch (definition.Kind) {
			case BuffZoneKind.TopBar:
				rows.Add(MenuRows.Number("Horizontal position (‰ of width)", () => zone.PositionA, value => Edit(() => zone.PositionA = value), 0, 1000, 10));
				rows.Add(MenuRows.Number("Vertical position (‰ of height)", () => zone.PositionB, value => Edit(() => zone.PositionB = value), 0, 1000, 5));
				break;
			case BuffZoneKind.PlayerRow:
				rows.Add(MenuRows.Number("Vertical offset (‰ of height)", () => zone.PositionA, value => Edit(() => zone.PositionA = value), -500, 500, 5));
				break;
			case BuffZoneKind.PlayerColumn:
				rows.Add(MenuRows.Number("Horizontal offset (‰ of height)", () => zone.PositionA, value => Edit(() => zone.PositionA = value), -1000, 1000, 5));
				rows.Add(MenuRows.Number("Column height (‰ of height)", () => zone.PositionB, value => Edit(() => zone.PositionB = value), 100, 1000, 25));
				break;
		}
	}

	private IUIComponent CreateEntry(ZoneDefinition definition, BuffZoneSetting zone, BuffRuleSetting rule)
	{
		var (title, textureId, harmful) = Describe(rule);
		var chips = new List<MenuChip> {
			new("Stacks", () => rule.ShowStacks, value => Edit(() => {
				rule.ShowStacks = value;
				ApplyRules(definition.Name);
			})),
			new("Time", () => rule.ShowTimeLeft, value => Edit(() => {
				rule.ShowTimeLeft = value;
				ApplyRules(definition.Name);
			})),
			new("Large", () => rule.Large, value => Edit(() => {
				rule.Large = value;
				ApplyRules(definition.Name);
			})),
		};

		return MenuRows.Entry(title, textureId, harmful, chips, () => {
			Edit(() => {
				zone.Rules.Remove(rule);
				ApplyRules(definition.Name);
			});
			Assistant.SettingsMenu.Refresh();
		});
	}

	private (string Title, uint TextureId, bool Harmful) Describe(BuffRuleSetting rule)
	{
		var power = Assistant.Sno.GetSnoPower(rule.PowerSno);
		if (power == null)
			return ($"Unknown buff {rule.PowerSno}", 0, false);

		var index = rule.IconIndex;
		if (index < 0 || index >= power.Icons.Length || !power.Icons[index].Exists)
			index = Array.FindIndex(power.Icons, icon => icon.Exists);

		if (index < 0)
			return (power.NameLocalized ?? power.Code, power.NormalIconTextureId, false);

		var found = power.Icons[index];
		var title = string.IsNullOrEmpty(found.TitleLocalized) ? power.NameLocalized ?? power.Code : found.TitleLocalized;
		return (title, found.TextureId != 0 ? found.TextureId : power.NormalIconTextureId, found.Harmful);
	}

	private void OpenPicker(ZoneDefinition definition, BuffZoneSetting zone)
	{
		catalog ??= BuildCatalog();
		Assistant.SettingsMenu.ShowPicker($"Add to {definition.Name.ToLowerInvariant()}", catalog, item => {
			var choices = (BuffChoice[])item.Tag;
			if (zone.Rules.Any(rule => Sources(rule).Any(source => choices.Any(choice => choice.PowerSno == source.PowerSno && choice.IconIndex == source.IconIndex))))
				return;

			Edit(() => {
				zone.Rules.Add(new BuffRuleSetting {
					PowerSno = choices[0].PowerSno,
					IconIndex = choices[0].IconIndex,
					Alternates = [.. choices.Skip(1).Select(choice => new BuffSourceSetting { PowerSno = choice.PowerSno, IconIndex = choice.IconIndex })],
				});
				ApplyRules(definition.Name);
			});
			Assistant.SettingsMenu.Refresh();
		});
	}

	private List<PickerItem> BuildCatalog()
	{
		var entries = new List<(string Label, string PowerName, uint TextureId, bool Harmful, BuffChoice Choice)>();
		foreach (var power in Assistant.Sno.AllSnoPower) {
			for (var index = 0; index < power.Icons.Length; index++) {
				var icon = power.Icons[index];
				var textureId = icon.TextureId != 0 ? icon.TextureId : power.NormalIconTextureId;
				if (!icon.Exists || textureId == 0 || string.IsNullOrEmpty(icon.TitleLocalized))
					continue;

				entries.Add((icon.TitleLocalized, power.NameLocalized ?? power.Code, textureId, icon.Harmful, new BuffChoice(power.Sno, index)));
			}
		}

		var items = new List<PickerItem>();
		foreach (var group in entries.GroupBy(entry => (entry.Label, entry.TextureId, entry.Harmful))) {
			var first = group.First();
			var detail = group.Count() == 1 ? first.PowerName : $"{group.Count()} variants";
			items.Add(new PickerItem(first.Label, detail, first.TextureId, first.Harmful ? "Debuffs" : "Buffs", first.Harmful, group.Select(entry => entry.Choice).ToArray()));
		}

		return [.. items.OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)];
	}
}
