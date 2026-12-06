using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Plugins;

[Flags]
public enum CastSlots
{
	None = 0,
	LeftSkill = 1,
	RightSkill = 2,
	Skill1 = 4,
	Skill2 = 8,
	Skill3 = 16,
	Skill4 = 32
}

internal sealed class TriggerItem
{
	public uint Sno { get; set; }
	public string Name { get; set; } = "";
	public uint TextureId { get; set; }
}

internal sealed class CastProfile
{
	public string Name { get; set; } = "Default";
	public CastSlots Slots { get; set; } = CastSlots.Skill1 | CastSlots.Skill2 | CastSlots.Skill3 | CastSlots.Skill4;
	public TriggerItem Item { get; set; }
}

internal sealed class ClassProfiles
{
	public int ActiveIndex { get; set; }
	public List<CastProfile> Profiles { get; set; } = [];

	public CastProfile Active()
	{
		if (Profiles.Count == 0) Profiles.Add(new CastProfile());
		ActiveIndex = Math.Clamp(ActiveIndex, 0, Profiles.Count - 1);
		return Profiles[ActiveIndex];
	}
}

internal sealed class AutoCastSettings
{
	public Dictionary<string, ClassProfiles> Classes { get; set; } = [];
	public bool WaitForActiveBuffs { get; set; } = true;
}

// F2 toggles the casting outside greater rifts, where it is always on. Each class has named profiles and the active profile of the class the hero plays is used.
internal sealed class AutoCastSkills : BasePlugin, IBeforeRenderHandler, IKeyEventHandler, IMenuOption, INewAreaHandler, IItemLocationChangedHandler
{
	private const string StorageKey = "Profiles";
	private const int EquipmentCheckAttempts = 5;
	private const long EquipmentCheckRetryMilliseconds = 1000;
	private const long WaypointMapGraceMilliseconds = 1000;
	private const long RiftCheckMilliseconds = 250;
	private const double BuffRefreshSeconds = 0.5;
	private const float ResourceTolerance = 0.5f;

	private static readonly HeroClass[] Classes = [HeroClass.Barbarian, HeroClass.Crusader, HeroClass.DemonHunter, HeroClass.Monk, HeroClass.Necromancer, HeroClass.WitchDoctor, HeroClass.Wizard];

	private static readonly (CastSlots Flag, ActionKey Key, string Label)[] Slots = [
		(CastSlots.Skill1, ActionKey.Skill1, "1"),
		(CastSlots.Skill2, ActionKey.Skill2, "2"),
		(CastSlots.Skill3, ActionKey.Skill3, "3"),
		(CastSlots.Skill4, ActionKey.Skill4, "4"),
		(CastSlots.LeftSkill, ActionKey.LeftSkill, "Left"),
		(CastSlots.RightSkill, ActionKey.RightSkill, "Right")
	];

	private IPluginSettings store;
	private AutoCastSettings settings;
	private HeroClass? menuClass;
	private bool autoCastEnabled;
	private bool equipmentCheckPending;
	private int equipmentCheckAttemptsLeft;
	private long nextEquipmentCheckAt;
	private long waypointMapClosedAt;
	private bool riftCompleted;
	private long nextRiftCheckAt;

	public AutoCastSkills()
	{
		Enabled = true;
	}

	public string Name => "Auto Cast Skills";

	public override void Load(Controller assistant)
	{
		base.Load(assistant);
		store = assistant.GetPluginSettings(this);
		settings = ReadSettings();
		RequestEquipmentCheck();
		assistant.SettingsMenu.AddOption(this);
	}

	public void OnKeyEvent(InputEvent keyEvent)
	{
		if (keyEvent.Is(Vk.F2, true)) {
			autoCastEnabled = !autoCastEnabled;
		}
	}

	public void OnNewArea(bool newGame, SnoArea area)
	{
		riftCompleted = false;
		RequestEquipmentCheck();
	}

	public void OnItemLocationChanged(Item item, ItemLocation from, ItemLocation to)
	{
		if (IsEquipmentSlot(from) || IsEquipmentSlot(to)) RequestEquipmentCheck();
	}

	public void BeforeRender()
	{
		if (!Assistant.Game.IsInGame || Assistant.Game.IsLoading) return;

		var me = Assistant.Game.LocalPlayer;
		if (me == null || !me.HasValidActor || me.HeroClassDefinition == null) return;

		if (equipmentCheckPending) CheckEquipment(me.HeroClassDefinition.HeroClass);

		if (Assistant.Render.WorldMapUiElement.Visible) waypointMapClosedAt = Environment.TickCount64;

		if (Assistant.Game.SpecialArea == SpecialArea.GreaterRift && UpdateRiftCompleted()) return;

		if (!autoCastEnabled && Assistant.Game.SpecialArea != SpecialArea.GreaterRift) return;

		if (!Assistant.Window.IsForeground || Assistant.Game.IsPaused || Assistant.Render.ChatOpened.Visible || Assistant.Game.IsInTown) return;

		// The teleport animation starts a moment after the waypoint map closes, and a skill pressed in that gap cancels the teleport.
		if (Environment.TickCount64 - waypointMapClosedAt < WaypointMapGraceMilliseconds) return;

		if (me.IsDead || CancelsAnimation(me.AnimationState) || IsChannelingInteraction(me)) return;

		var profile = ProfilesOf(me.HeroClassDefinition.HeroClass).Active().Slots;
		if (profile == CastSlots.None) return;

		var skillSlots = me.Powers?.SkillSlots;
		if (skillSlots == null) return;

		foreach (var (flag, key, _) in Slots) {
			if ((profile & flag) == 0) continue;

			var slotIndex = (int)key;
			if ((uint)slotIndex >= (uint)skillSlots.Length) continue;

			var skill = skillSlots[slotIndex];
			if (skill == null || skill.CurrentSnoPower == null || skill.IsOnCooldown) continue;
			if (settings.WaitForActiveBuffs && BuffStillRunning(skill)) continue;
			if (!HasEnoughResource(me, skill)) continue;

			Assistant.Input.PressKey(skill.Keybind);
		}
	}

	public IReadOnlyList<IUIComponent> GetComponents()
	{
		var heroClass = ShownClass();
		var classProfiles = ProfilesOf(heroClass);
		var profile = classProfiles.Active();
		var rows = new List<IUIComponent> {
			MenuRows.Heading("Class"),
			MenuRows.Dropdown(ClassName(heroClass), PortraitTextureId(heroClass), OpenClassPicker),
			MenuRows.Heading("Profile"),
			MenuRows.Choice("Active profile", () => classProfiles.Active().Name, name => SelectProfile(classProfiles, name), [.. classProfiles.Profiles.Select(candidate => candidate.Name)]),
			MenuRows.Text("Name", () => profile.Name, name => RenameProfile(classProfiles, profile, name)),
			MenuRows.Heading("Skills to cast"),
			MenuRows.Chips([.. Slots.Select(slot => new MenuChip(slot.Label, () => (profile.Slots & slot.Flag) != 0, on => Edit(() => profile.Slots = on ? profile.Slots | slot.Flag : profile.Slots & ~slot.Flag)))]),
			MenuRows.Heading("Select automatically"),
			MenuRows.Hint("This profile is selected when this item is equipped."),
		};

		if (profile.Item != null) rows.Add(MenuRows.Entry(profile.Item.Name, profile.Item.TextureId, false, [], () => ClearTriggerItem(profile)));
		rows.Add(MenuRows.Button("Pick from equipped items...", () => OpenItemPicker(profile)));
		rows.Add(MenuRows.Heading("All classes"));
		rows.Add(MenuRows.Toggle("Wait while a skill's buff is active", () => settings.WaitForActiveBuffs, on => Edit(() => settings.WaitForActiveBuffs = on)));
		rows.Add(MenuRows.Hint("Skills such as Shadow Power are cast again shortly before they run out."));
		rows.Add(MenuRows.Heading("Manage"));
		rows.Add(MenuRows.Button("New profile", () => AddProfile(classProfiles)));
		if (classProfiles.Profiles.Count > 1) rows.Add(MenuRows.Button("Delete this profile", () => DeleteProfile(classProfiles, profile)));
		return rows;
	}

	// Urshi only appears once the rift guardian is dead, and the rift stays completed after she leaves, until the hero changes area.
	private bool UpdateRiftCompleted()
	{
		if (riftCompleted) return true;

		long now = Environment.TickCount64;
		if (now < nextRiftCheckAt) return false;

		nextRiftCheckAt = now + RiftCheckMilliseconds;
		if (!Array.Exists(Assistant.Game.Actors, actor => actor.SnoActor?.Sno == ActorSnoEnum._p1_lr_tieredrift_nephalem)) return false;

		riftCompleted = true;
		autoCastEnabled = false;
		return true;
	}

	private static bool CancelsAnimation(AcdAnimationState state)
	{
		return state is AcdAnimationState.CastingPortal or AcdAnimationState.Gizmo or AcdAnimationState.Spawn or AcdAnimationState.Transform or AcdAnimationState.Cutscene or AcdAnimationState.FloatConversation;
	}

	// Interactions that need the hero to stand still (bounty objects, event gizmos) show a progress bar timed by these attributes, while the animation state stays an ordinary one.
	private bool IsChannelingInteraction(Player me)
	{
		int tick = Assistant.Game.CurrentGameTick;
		return me.LoopingAnimationStartTick > 0 && me.LoopingAnimationStartTick <= tick && me.LoopingAnimationEndTick > tick;
	}

	// Generators (no cost, no cooldown) are left out because their buffs are stacks that only keep going while the skill is spammed, as with Frenzy.
	// A buff without a timer lasts until cancelled (armors, Shadow Power with Shadow's Mantle), so recasting it is wasted or turns it off.
	// Skills with a cooldown and the Monk mantras keep a permanent passive buff but are still recast for their active effect.
	private static bool BuffStillRunning(Skill skill)
	{
		if (skill.SnoPower == null || (!HasCost(skill) && !HasCooldown(skill))) return false;

		var buff = skill.Buff;
		if (buff == null || !buff.Active) return false;

		double longest = 0;
		foreach (double left in buff.TimeLeftSeconds) {
			if (left > longest) longest = left;
		}

		if (longest > BuffRefreshSeconds) return true;

		return longest <= 0 && !HasCooldown(skill) && !IsMantra(skill.SnoPower);
	}

	private static bool IsMantra(SnoPower power)
	{
		return power.Code?.Contains("Mantra", StringComparison.OrdinalIgnoreCase) == true;
	}

	// A positive cost is paid with the primary resource and a negative one with the secondary (Discipline); -1 means the skill has no cost.
	private static bool HasCost(Skill skill)
	{
		float cost = skill.ResourceCost;
		return cost != 0 && cost != -1;
	}

	private static bool HasEnoughResource(Player me, Skill skill)
	{
		if (skill.SnoPower == null || !HasCost(skill)) return true;

		float needed = skill.GetResourceRequirement();
		if (needed <= 0) return true;

		float? current = skill.ResourceCost > 0 ? PrimaryResource(me) : me.HeroClassDefinition.HeroClass == HeroClass.DemonHunter ? me.Stats.ResourceCurDiscipline : null;
		return current == null || current.Value + ResourceTolerance >= needed;
	}

	private static float? PrimaryResource(Player me)
	{
		var stats = me.Stats;
		return me.HeroClassDefinition.HeroClass switch {
			HeroClass.Barbarian => stats.ResourceCurFury,
			HeroClass.Crusader => stats.ResourceCurWrath,
			HeroClass.DemonHunter => stats.ResourceCurHatred,
			HeroClass.Monk => stats.ResourceCurSpirit,
			HeroClass.Necromancer => stats.ResourceCurEssence,
			HeroClass.WitchDoctor => stats.ResourceCurMana,
			HeroClass.Wizard => stats.ResourceCurArcane,
			_ => null
		};
	}

	private static bool HasCooldown(Skill skill)
	{
		var cooldowns = skill.SnoPower.BaseCoolDownByRune;
		if (cooldowns == null) return false;

		int index = skill.Rune != byte.MaxValue ? skill.Rune + 1 : 0;
		return index < cooldowns.Length && cooldowns[index] > 0;
	}

	private static bool IsEquipmentSlot(ItemLocation location)
	{
		return location >= ItemLocation.Head && location <= ItemLocation.Neck;
	}

	private static string ClassName(HeroClass heroClass)
	{
		return heroClass == HeroClass.DemonHunter ? "Demon Hunter" : heroClass == HeroClass.WitchDoctor ? "Witch Doctor" : heroClass.ToString();
	}

	// Texture ids are the hash of the texture name, the same one the lobby screen uses for the hero portraits.
	private static uint PortraitTextureId(HeroClass heroClass)
	{
		string code = heroClass.ToString().ToLowerInvariant();
		string name = "Portrait_" + char.ToUpperInvariant(code[0]) + code[1..] + "_Male";
		uint hash = 0;
		foreach (char letter in name) {
			hash = unchecked(hash * 33 + (byte)letter);
		}

		return hash;
	}

	private static uint ItemTextureId(SnoItem item, HeroClass heroClass)
	{
		var map = item.SnoActor?.TextureMap;
		if (map == null) return 0;

		int index = (int)heroClass * 2 + 1;
		if (index < map.Length && map[index] != 0) return map[index];

		return map.FirstOrDefault(id => id != 0);
	}

	private HeroClass ShownClass()
	{
		return menuClass ?? Assistant.Game.LocalPlayer?.HeroClassDefinition?.HeroClass ?? HeroClass.Barbarian;
	}

	private ClassProfiles ProfilesOf(HeroClass heroClass)
	{
		if (!settings.Classes.TryGetValue(heroClass.ToString(), out var classProfiles) || classProfiles == null) {
			classProfiles = new ClassProfiles();
			settings.Classes[heroClass.ToString()] = classProfiles;
		}

		return classProfiles;
	}

	private AutoCastSettings ReadSettings()
	{
		AutoCastSettings loaded = null;
		var json = store.GetString(StorageKey, "");
		if (!string.IsNullOrEmpty(json)) {
			try {
				loaded = JsonSerializer.Deserialize<AutoCastSettings>(json);
			} catch (JsonException ex) {
				Logger.LogException($"[AutoCastSkills] the saved profiles could not be read, the defaults are used: {ex.Message}");
			}
		}

		loaded ??= new AutoCastSettings();
		loaded.Classes ??= [];
		return loaded;
	}

	private void Edit(Action change)
	{
		change();
		store.Set(StorageKey, JsonSerializer.Serialize(settings));
	}

	private void RequestEquipmentCheck()
	{
		equipmentCheckPending = true;
		equipmentCheckAttemptsLeft = EquipmentCheckAttempts;
		nextEquipmentCheckAt = 0;
	}

	// The item list can still be empty right after entering a game, so a check that finds no equipped items is retried a few times.
	private void CheckEquipment(HeroClass heroClass)
	{
		long now = Environment.TickCount64;
		if (now < nextEquipmentCheckAt) return;

		nextEquipmentCheckAt = now + EquipmentCheckRetryMilliseconds;
		if (SelectProfileByEquipment(heroClass) || --equipmentCheckAttemptsLeft <= 0) equipmentCheckPending = false;
	}

	private bool SelectProfileByEquipment(HeroClass heroClass)
	{
		var classProfiles = ProfilesOf(heroClass);
		if (classProfiles.Profiles.All(candidate => candidate.Item == null)) return true;

		var equipped = EquippedItems().Select(item => item.SnoItem.Sno).ToHashSet();
		if (equipped.Count == 0) return false;

		var active = classProfiles.Active();
		if (active.Item != null && equipped.Contains(active.Item.Sno)) return true;

		int match = classProfiles.Profiles.FindIndex(candidate => candidate.Item != null && equipped.Contains(candidate.Item.Sno));
		if (match < 0) return true;

		Edit(() => classProfiles.ActiveIndex = match);
		if (Assistant.SettingsMenu.ShowMenu) Assistant.SettingsMenu.Refresh();
		return true;
	}

	private IEnumerable<Item> EquippedItems()
	{
		return Assistant.Game.Items.Where(item => IsEquipmentSlot(item.Location) && item.SnoItem != null);
	}

	private void SelectProfile(ClassProfiles classProfiles, string name)
	{
		int index = classProfiles.Profiles.FindIndex(candidate => candidate.Name == name);
		if (index < 0) return;

		Edit(() => classProfiles.ActiveIndex = index);
		Assistant.SettingsMenu.Refresh();
	}

	private void RenameProfile(ClassProfiles classProfiles, CastProfile profile, string name)
	{
		if (name.Length == 0) return;

		Edit(() => profile.Name = UniqueName(classProfiles, profile, name));
		Assistant.SettingsMenu.Refresh();
	}

	private void AddProfile(ClassProfiles classProfiles)
	{
		var created = new CastProfile();
		created.Name = UniqueName(classProfiles, created, $"Profile {classProfiles.Profiles.Count + 1}");
		Edit(() => {
			classProfiles.Profiles.Add(created);
			classProfiles.ActiveIndex = classProfiles.Profiles.Count - 1;
		});
		Assistant.SettingsMenu.Refresh();
	}

	private void DeleteProfile(ClassProfiles classProfiles, CastProfile profile)
	{
		Edit(() => classProfiles.Profiles.Remove(profile));
		Assistant.SettingsMenu.Refresh();
	}

	private void ClearTriggerItem(CastProfile profile)
	{
		Edit(() => profile.Item = null);
		Assistant.SettingsMenu.Refresh();
	}

	private static string UniqueName(ClassProfiles classProfiles, CastProfile profile, string wanted)
	{
		string name = wanted;
		for (int suffix = 2; classProfiles.Profiles.Any(candidate => candidate != profile && candidate.Name == name); suffix++) {
			name = $"{wanted} ({suffix})";
		}

		return name;
	}

	private void OpenClassPicker()
	{
		var playing = Assistant.Game.LocalPlayer?.HeroClassDefinition?.HeroClass;
		var items = Classes.Select(heroClass => new PickerItem(ClassName(heroClass), heroClass == playing ? "playing" : "", PortraitTextureId(heroClass), "", false, heroClass)).ToList();
		Assistant.SettingsMenu.ShowPicker("Select class", items, item => {
			menuClass = (HeroClass)item.Tag;
			Assistant.SettingsMenu.Refresh();
		});
	}

	private void OpenItemPicker(CastProfile profile)
	{
		var heroClass = Assistant.Game.LocalPlayer?.HeroClassDefinition?.HeroClass ?? HeroClass.Barbarian;
		var items = EquippedItems().GroupBy(item => item.SnoItem.Sno).Select(group => group.First()).Select(item => {
			var trigger = new TriggerItem { Sno = item.SnoItem.Sno, Name = item.SnoItem.NameLocalized, TextureId = ItemTextureId(item.SnoItem, heroClass) };
			return new PickerItem(trigger.Name, item.Location.ToString(), trigger.TextureId, "", false, trigger);
		}).ToList();
		Assistant.SettingsMenu.ShowPicker("Select equipped item", items, picked => {
			Edit(() => profile.Item = (TriggerItem)picked.Tag);
			RequestEquipmentCheck();
			Assistant.SettingsMenu.Refresh();
		});
	}
}
