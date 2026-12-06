#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using RectangleF = System.Drawing.RectangleF;

namespace RiftAssistant.Modules;

internal class ModulePlayerInfo : Module
{
	private readonly Dictionary<string, Vector2[]> pointCache = [];

	private readonly Dictionary<string, PathGeometry> geometryCache = [];

	private readonly RenderBrush healthFill = new(255, 255, 50, 50, 5);

	private readonly RenderBrush barBackground = new(128, 32, 32, 32, 5);

	private readonly RenderBrush arcaneFill = new(200, 100, 0, 205, 5);

	private readonly RenderBrush disciplineFill = new(200, 0, 0, 255, 5);

	private readonly RenderBrush hatredFill = new(200, 255, 0, 0, 5);

	private readonly RenderBrush furyFill = new(200, 255, 170, 0, 5);

	private readonly RenderBrush manaFill = new(200, 0, 0, 255, 5);

	private readonly RenderBrush spiritFill = new(200, 255, 255, 200, 5);

	private readonly RenderBrush essenceFill = new(200, 175, 238, 238, 5);

	private readonly RenderBrush wrathFill = new(200, 255, 255, 225, 5);

	private readonly RenderBrush cooldownFill = new(255, 160, 80, 44, 5);

	private bool showHealthBar;

	private bool showResourcesBar;

	private bool showCooldowns;

	private bool showSkillIcons;

	private bool fadeSkillIcons;

	public ModulePlayerInfo(Settings settings) : base(true)
	{
		showHealthBar = settings.Overlay.ShowHealthBar;
		showResourcesBar = settings.Overlay.ShowResourcesBar;
		showCooldowns = settings.Overlay.SkillCooldowns.Enabled;
		showSkillIcons = settings.Overlay.SkillCooldowns.ShowSkillIcon;
		fadeSkillIcons = settings.Overlay.SkillCooldowns.EnableFade;
		SetTransparentComponents(healthFill, arcaneFill, disciplineFill, hatredFill, furyFill, manaFill, spiritFill, barBackground, cooldownFill);
	}

	public override void Dispose()
	{
		Overlay.Instance.DisposeRenders(barBackground, arcaneFill, disciplineFill, hatredFill, furyFill, manaFill, spiritFill, healthFill, cooldownFill);
		pointCache.Clear();
		foreach (PathGeometry geometry in geometryCache.Values) {
			geometry.Dispose();
		}
		geometryCache.Clear();
		base.Dispose();
	}

	public void Draw(Player localPlayer)
	{
		bool notInMapMode = Overlay.Instance.ActiveMapMode != MapMode.Map;
		if (!UpdateVisibility(notInMapMode)) {
			return;
		}
		float radiusScale = 1f;
		if (showHealthBar) {
			DrawArcBar(localPlayer, localPlayer.RadiusScaled * 1.4f * radiusScale + 0.6f, 100, 180f, 0f, reversed: false, healthFill, barBackground, localPlayer.Defense.HealthMax, localPlayer.Defense.HealthCur);
		}
		if (showCooldowns) {
			int iconSize = Convert.ToInt32(Math.Round(2f / 75f * (float)GameWindowManager.Window.Size.Height));
			for (int i = 0; i < 6; i++) {
				int slotIndex = ((i <= 3) ? (i + 2) : (i - 4));
				Skill playerSkill = localPlayer.Powers.SkillSlots[slotIndex];
				if (playerSkill == null || !playerSkill.IsOnCooldown) {
					continue;
				}
				float cooldownDuration = (float)(playerSkill.CooldownFinishTick - playerSkill.CooldownStartTick) / 60f;
				float cooldownRemaining = (float)(playerSkill.CooldownFinishTick - CoreCollector.D3Memory.GameTick) / 60f;
				float arcRadius = localPlayer.RadiusScaled * radiusScale + 2.3f;
				int arcSweepDegrees = 20;
				float arcRotation = (float)(-77 + i * 30) / 360f;
				if (playerSkill.SnoPower.NormalIconTextureId == 0) {
					continue;
				}
				Texture? texture = TextureManager.GetTextureById(playerSkill.SnoPower.NormalIconTextureId);
				if (showSkillIcons && texture != null) {
					float iconOffsetX = arcRadius * (float)Math.Cos((double)((float)(arcSweepDegrees / 100 * ((i >= 3) ? 100 : 0) - 135 + (360 - arcSweepDegrees) / 2) + 360f * arcRotation) * Math.PI / 180.0);
					float iconOffsetY = arcRadius * (float)Math.Sin((double)((float)(arcSweepDegrees / 100 * ((i >= 3) ? 100 : 0) - 135 + (360 - arcSweepDegrees) / 2) + 360f * arcRotation) * Math.PI / 180.0);
					GameWindowManager.Window.WorldToScreenCoordinate(localPlayer.FloorCoordinate.X + iconOffsetX, localPlayer.FloorCoordinate.Y + iconOffsetY, localPlayer.FloorCoordinate.Z, out var screenX, out var screenY);
					RectangleF rectangle = new RectangleF((i < 3) ? (screenX - (float)iconSize) : screenX, screenY, iconSize, iconSize);
					float iconOpacityFactor = 1f;
					if (fadeSkillIcons) {
						iconOpacityFactor = 1f - 0.85f / cooldownDuration * cooldownRemaining;
					}
					texture.Draw(rectangle, opacity * iconOpacityFactor);
					BuffFrame.Draw(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height, false, opacity * iconOpacityFactor);
				}
				DrawArcBar(localPlayer, arcRadius, 100, arcSweepDegrees, arcRotation, reversed: false, cooldownFill, barBackground, cooldownDuration, cooldownRemaining);
			}
		}
		if (showResourcesBar) {
			float resourceRadius = localPlayer.RadiusScaled * radiusScale + 0.6f;
			if (localPlayer?.HeroClassDefinition == null) return;

			switch (localPlayer.HeroClassDefinition.HeroClass) {
				case HeroClass.DemonHunter:
					DrawArcBar(localPlayer, resourceRadius, 50, 90f, -11f / 72f, reversed: false, hatredFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					DrawArcBar(localPlayer, resourceRadius, 50, 90f, 11f / 72f, reversed: true, disciplineFill, barBackground, localPlayer.Stats.ResourceMaxSec, localPlayer.Stats.ResourceCurSec);
					break;
				case HeroClass.Barbarian:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, furyFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
				case HeroClass.Wizard:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, arcaneFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
				case HeroClass.WitchDoctor:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, manaFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
				case HeroClass.Monk:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, spiritFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
				case HeroClass.Crusader:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, wrathFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
				case HeroClass.Necromancer:
					DrawArcBar(localPlayer, resourceRadius, 100, 180f, 0f, reversed: false, essenceFill, barBackground, localPlayer.Stats.ResourceMaxPri, localPlayer.Stats.ResourceCurPri);
					break;
			}
		}
	}

	private PathGeometry GetArcGeometry(Player player, float radius, int segmentCount, float sweepDegrees, float rotation, bool reversed, int filledSegments, bool drawRemainder)
	{
		string geometryKey = radius.ToString(CultureInfo.InvariantCulture) + "_" + segmentCount.ToString(CultureInfo.InvariantCulture) + "_" + sweepDegrees.ToString(CultureInfo.InvariantCulture) + "_" + rotation.ToString(CultureInfo.InvariantCulture) + "_" + reversed.ToString(CultureInfo.InvariantCulture) + "_" + filledSegments.ToString(CultureInfo.InvariantCulture) + "\t" + drawRemainder.ToString(CultureInfo.InvariantCulture);
		geometryCache.TryGetValue(geometryKey, out var geometry);
		if (geometry != null) {
			return geometry;
		}
		string pointsKey = radius.ToString(CultureInfo.InvariantCulture) + "_" + segmentCount.ToString(CultureInfo.InvariantCulture) + "_" + sweepDegrees.ToString(CultureInfo.InvariantCulture) + "_" + rotation.ToString(CultureInfo.InvariantCulture);
		pointCache.TryGetValue(pointsKey, out var arcPoints);
		if (arcPoints == null) {
			arcPoints = new Vector2[segmentCount + 1];
			for (int i = 0; i <= segmentCount; i++) {
				float offsetX = radius * (float)Math.Cos((double)(sweepDegrees / (float)segmentCount * (float)i - 135f + (360f - sweepDegrees) / 2f + 360f * rotation) * Math.PI / 180.0);
				float offsetY = radius * (float)Math.Sin((double)(sweepDegrees / (float)segmentCount * (float)i - 135f + (360f - sweepDegrees) / 2f + 360f * rotation) * Math.PI / 180.0);
				GameWindowManager.Window.WorldToScreenCoordinate(player.FloorCoordinate.X + offsetX, player.FloorCoordinate.Y + offsetY, player.FloorCoordinate.Z, out var screenX, out var screenY);
				arcPoints[i] = new Vector2(screenX, screenY);
			}
			pointCache[pointsKey] = arcPoints;
		}
		PathGeometry pathGeometry = new PathGeometry();
		using (GeometrySink geometrySink = pathGeometry.Open()) {
			if (drawRemainder) {
				for (int j = filledSegments; j <= segmentCount; j++) {
					int pointIndex = ((!reversed) ? j : (segmentCount - j));
					Vector2 vector = arcPoints[pointIndex];
					if (j > filledSegments) {
						geometrySink.AddLine(vector);
					} else {
						geometrySink.BeginFigure(vector, FigureBegin.Hollow);
					}
				}
			} else {
				for (int segmentIndex = filledSegments; segmentIndex >= 0; segmentIndex--) {
					int reversedIndex = ((!reversed) ? segmentIndex : (segmentCount - segmentIndex));
					Vector2 vector2 = arcPoints[reversedIndex];
					if (segmentIndex < filledSegments) {
						geometrySink.AddLine(vector2);
					} else {
						geometrySink.BeginFigure(vector2, FigureBegin.Hollow);
					}
				}
			}
			geometrySink.EndFigure(FigureEnd.Open);
			geometrySink.Close();
		}
		geometryCache[geometryKey] = pathGeometry;
		return pathGeometry;
	}

	private void DrawArcBar(Player player, float radius, int segmentCount, float sweepDegrees, float rotation, bool reversed, RenderBrush renderBrush, RenderBrush emptyBrush, float resourceMaxPri, float resourceCurPri)
	{
		if (resourceMaxPri <= 0f || segmentCount <= 1) {
			return;
		}
		try {
			int filledSegments = ((resourceCurPri > 0f) ? Convert.ToInt32(Math.Max(0.0, Math.Min(2147483647.0, Math.Min(segmentCount, Math.Floor(resourceCurPri / resourceMaxPri * (float)segmentCount))))) : 0);
			if (filledSegments < segmentCount - 1) {
				PathGeometry emptyGeometry = GetArcGeometry(player, radius, segmentCount, sweepDegrees, rotation, reversed, filledSegments, drawRemainder: true);
				emptyBrush.DrawGeometry(emptyGeometry);
			}
			if (filledSegments > 0) {
				PathGeometry filledGeometry = GetArcGeometry(player, radius, segmentCount, sweepDegrees, rotation, reversed, filledSegments, drawRemainder: false);
				renderBrush.DrawGeometry(filledGeometry);
			}
		} catch (Exception e) {
			Logger.LogException(e.ToString());
		}
	}
}
