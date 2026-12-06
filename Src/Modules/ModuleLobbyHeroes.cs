#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RectangleF = System.Drawing.RectangleF;

namespace RiftAssistant.Modules;

internal class ModuleLobbyHeroes : Module
{
	public Hero? trackedHero;

	internal StatTracker? currentAccountTotal;

	internal StatTracker? currentAccountLastMonth;

	internal StatTracker? currentAccountLastWeek;

	internal StatTracker? currentAccountYesterday;

	internal StatTracker? currentAccountToday;

	internal StatTracker? tracker;

	internal StatTracker? heroLastMonth;

	internal StatTracker? heroLastWeek;

	internal StatTracker? heroYesterday;

	internal StatTracker? heroToday;

	private readonly RenderBrush detailBackgroundBrush;

	private readonly RenderBrush topBarBrush;

	private readonly RenderFont nameFont;

	private readonly RenderFont hardcoreNameFont;

	private readonly RenderFont hoveredNameFont;

	private readonly RenderFont detailFont;

	private readonly RenderFont levelFont;

	private readonly RenderFont paragonLevelFont;

	public ModuleLobbyHeroes(Settings settings) : base(true)
	{
		Show = settings.Overlay.EnableLobbyHeroes;
		detailBackgroundBrush = new RenderBrush(192, 1, 1, 1, 0f);
		topBarBrush = new RenderBrush(96, 1, 1, 1, 0f);
		nameFont = new RenderFont(255, 205, 205, 205, "Arial", true, false, 6f, Alignment.Left, false, true);
		hardcoreNameFont = new RenderFont(255, 255, 100, 100, "Arial", true, false, 6f, Alignment.Left, false, true);
		hoveredNameFont = new RenderFont(255, 200, 255, 200, "Arial", true, false, 6f, Alignment.Left, false, true);
		detailFont = new RenderFont(255, 255, 255, 255, "Arial", true, false, 6f, Alignment.Left, false, false);
		levelFont = new RenderFont(255, 200, 200, 200, "Arial", false, false, 6f, Alignment.Left, false, true)
		{
			HeavyShadow = true
		};
		paragonLevelFont = new RenderFont(255, 107, 187, 255, "Arial", false, false, 6f, Alignment.Left, false, true)
		{
			HeavyShadow = true
		};
		SetTransparentComponents(detailBackgroundBrush, topBarBrush, nameFont, hardcoreNameFont, hoveredNameFont, detailFont, levelFont, paragonLevelFont);
	}

	protected void Dispose(bool disposing)
	{
		Overlay.Instance.DisposeRenders(detailBackgroundBrush, topBarBrush, nameFont, hardcoreNameFont, hoveredNameFont, detailFont, levelFont, paragonLevelFont);
		base.Dispose();
	}

	public void Update()
	{
		bool isVisible;
		if (!(isVisible = !CoreCollector.IsGameReady && CoreCollector.UiElements.QuestNameValue.Visible && !CoreCollector.UiElements.BattleNetProfileMainLayoutRootOverlayContainer.Visible && !CoreCollector.UiElements.BattleNetGameSettingsMainLayoutRootOverlayContainer.Visible && !CoreCollector.UiElements.BattleNetAchievementsMainLayoutRootOverlayContainer.Visible && !CoreCollector.UiElements.GuildFinderMainLayoutRootOverlayContainer.Visible && !CoreCollector.UiElements.GamemenuBkgrnd.Visible && CoreCollector.HeroCollector.HeroList.Any()))
		{
			trackedHero = null;
			currentAccountTotal = null;
			currentAccountLastMonth = null;
			currentAccountLastWeek = null;
			currentAccountYesterday = null;
			currentAccountToday = null;
			tracker = null;
			heroLastMonth = null;
			heroLastWeek = null;
			heroYesterday = null;
			heroToday = null;
			return;
		}
		if (!UpdateVisibility(isVisible))
		{
			trackedHero = null;
			currentAccountTotal = null;
			currentAccountLastMonth = null;
			currentAccountLastWeek = null;
			currentAccountYesterday = null;
			currentAccountToday = null;
			tracker = null;
			heroLastMonth = null;
			heroLastWeek = null;
			heroYesterday = null;
			heroToday = null;
			return;
		}
		List<Hero> heroesByPlaytime = CoreCollector.HeroCollector.HeroList.OrderByDescending((Hero lobbyHero) => lobbyHero.PlayedSeconds).ToList();
		int iconSize = GameWindowManager.Window.Size.Height / 20;
		int nameY = iconSize;
		float headerHeight = (float)iconSize * 1.289f;
		topBarBrush.DrawRectangle(0f, 0f, GameWindowManager.Window.Size.Width, headerHeight);
		float totalNamesWidth = 0f;
		TextLayout[] nameLayouts = new TextLayout[heroesByPlaytime.Count];
		string[] nameTexts = new string[heroesByPlaytime.Count];
		for (int heroIndex = 0; heroIndex < heroesByPlaytime.Count; heroIndex++)
		{
			Hero hero = heroesByPlaytime[heroIndex];
			string heroName = hero.Name;
			if ((hero.Flags & 8) == 8)
			{
				heroName += " (dead)";
			}
			TextLayout textLayout = (nameLayouts[heroIndex] = nameFont.GetTextLayout(heroName));
			nameTexts[heroIndex] = heroName;
			totalNamesWidth += textLayout.Metrics.Width;
		}
		float nameSpacing = ((float)GameWindowManager.Window.Size.Width - totalNamesWidth) / (float)(heroesByPlaytime.Count + 1);
		float nameX = nameSpacing;
		float lineGap = 2f;
		float padding = (float)GameWindowManager.Window.Size.Height / 100f;
		Hero? hoveredHero = null;
		for (int drawIndex = 0; drawIndex < heroesByPlaytime.Count; drawIndex++)
		{
			Hero listedHero = heroesByPlaytime[drawIndex];
			RectangleF rectangle = new RectangleF(nameX + (nameLayouts[drawIndex].Metrics.Width - (float)iconSize) / 2f, 0f, iconSize, iconSize);
			bool isHovered = rectangle.Contains(GameWindowManager.Window.CursorX, GameWindowManager.Window.CursorY);
			if (isHovered)
			{
				hoveredHero = listedHero;
			}
			RenderFont transparent = (isHovered ? hoveredNameFont : (listedHero.Hardcore ? hardcoreNameFont : nameFont));
			TextLayout nameLayout = ((transparent == nameFont) ? nameLayouts[drawIndex] : transparent.GetTextLayout(nameTexts[drawIndex]));
			int nameDrawY = nameY;
			transparent.DrawText(nameLayout, nameX, nameDrawY);
			string classCode = listedHero.ClassDefinition.Code.ToLowerInvariant();
			Texture? portraitTexture = TextureManager.GetTextureByName("Portrait_" + classCode.Substring(0, 1).ToUpperInvariant() + classCode.Substring(1) + (listedHero.IsMale ? "_Male" : "_Female"));
			portraitTexture.Draw(rectangle);
			TextLayout levelLayout = levelFont.GetTextLayout(listedHero.Level.ToString("D", CultureInfo.InvariantCulture));
			levelFont.DrawText(levelLayout, rectangle.Left, rectangle.Top + (float)iconSize * 0.1f);
			TextLayout paragonLayout = paragonLevelFont.GetTextLayout(listedHero.ParagonLevel.ToString("D", CultureInfo.InvariantCulture));
			paragonLevelFont.DrawText(paragonLayout, rectangle.Left, rectangle.Top + (float)iconSize * 0.28f);
			if (listedHero.Seasonal)
			{
				RectangleF seasonIconRect = new RectangleF(rectangle.Left + (float)iconSize * 0.6f, rectangle.Bottom - (float)iconSize * 0.5f, (float)iconSize * 0.6f, (float)iconSize * 0.6f);
				Texture? seasonIcon = TextureManager.GetTextureByName("BattleNet_SeasonIcon");
				seasonIcon.Draw(seasonIconRect, 2f);
			}
			if (listedHero.Hardcore)
			{
				RectangleF hardcoreIconRect = new RectangleF(rectangle.Left, rectangle.Bottom - (float)iconSize * 0.5f, (float)iconSize * 0.6f, (float)iconSize * 0.6f);
				Texture? hardcoreIcon = TextureManager.GetTextureByName("BattleNet_HardcoreIcon");
				hardcoreIcon.Draw(hardcoreIconRect, 2f);
			}
			nameX += nameLayouts[drawIndex].Metrics.Width + nameSpacing;
		}
		float infoBarHeight = (float)GameWindowManager.Window.Size.Height * 0.034f;
		if (hoveredHero != null)
		{
			int playedHours = hoveredHero.PlayedSeconds / 60 / 60;
			int playedMinutes = (hoveredHero.PlayedSeconds - playedHours * 60 * 60) / 60;
			string lastPlayedText = SnoData.Strings.GetStringByCode(StringListSnoEnum._bnet_heroselect, "LastAct").Replace("{s1}", hoveredHero.LastPlayedDT.ToString("yyyy.MM.dd HH:mm", CultureInfo.InvariantCulture)) + "  |  " + SnoData.Strings.GetStringByCode(StringListSnoEnum._bnet_heroselect, "TimePlayed").Replace("{s1}", playedHours.ToString("D", CultureInfo.InvariantCulture) + " h, " + playedMinutes.ToString("D", CultureInfo.InvariantCulture) + " m");
			string lastQuestText = ((hoveredHero.QuestStep != null) ? SnoData.Strings.GetStringByCode(StringListSnoEnum._bnet_tooltips, "QuestSelectorQuestLastPlayed").Replace("{s1}", hoveredHero.QuestStep.SnoQuest.NameLocalized + " / " + hoveredHero.QuestStep.BnetTitleLocalized) : "");
			TextLayout lastPlayedLayout = detailFont.GetTextLayout(lastPlayedText);
			TextLayout lastQuestLayout = detailFont.GetTextLayout(lastQuestText);
			float textX = ((float)GameWindowManager.Window.Size.Width - lastPlayedLayout.Metrics.Width - padding * 2f) / 2f;
			detailBackgroundBrush.DrawRectangle(textX - padding, headerHeight, lastPlayedLayout.Metrics.Width + padding * 2f, infoBarHeight);
			float textY = headerHeight + (infoBarHeight - lastPlayedLayout.Metrics.Height - lastQuestLayout.Metrics.Height - lineGap) / 2f;
			detailFont.DrawText(lastPlayedLayout, textX, textY - lineGap / 2f);
			textX = ((float)GameWindowManager.Window.Size.Width - lastQuestLayout.Metrics.Width - padding * 2f) / 2f;
			detailFont.DrawText(lastQuestLayout, textX, textY + lastPlayedLayout.Metrics.Height + lineGap);
			if (currentAccountTotal != null && !(currentAccountTotal.Id != CoreCollector.BattleTag) && tracker != null && !(tracker.Id != hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture)) && trackedHero == hoveredHero)
			{
				return;
			}
			trackedHero = hoveredHero;
			DateTime now = DateTime.Now;
			currentAccountTotal = new StatTracker(CoreCollector.BattleTag, false, "ACCOUNT TOTAL", "total");
			currentAccountYesterday = new StatTracker(CoreCollector.BattleTag, false, "yesterday", "total_" + now.AddDays(-1.0).ToString("yyyyMMdd", CultureInfo.InvariantCulture));
			currentAccountToday = new StatTracker(CoreCollector.BattleTag, false, "today", "total_" + now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
			tracker = new StatTracker(hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture), false, "HERO TOTAL", "total");
			heroYesterday = new StatTracker(hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture), false, "yesterday", "total_" + now.AddDays(-1.0).ToString("yyyyMMdd", CultureInfo.InvariantCulture));
			heroToday = new StatTracker(hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture), false, "today", "total_" + now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
			List<string> last30DayKeys = new List<string>();
			List<string> last7DayKeys = new List<string>();
			for (int dayOffset = 0; dayOffset < 30; dayOffset++)
			{
				string dayKey = "total_" + now.AddDays(-dayOffset).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
				last30DayKeys.Add(dayKey);
				if (dayOffset <= 6)
				{
					last7DayKeys.Add(dayKey);
				}
			}
			heroLastMonth = new StatTracker(hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture), false, "last 30 days", last30DayKeys);
			heroLastWeek = new StatTracker(hoveredHero.Id.ToString("D", CultureInfo.InvariantCulture), false, "last 7 days", last7DayKeys);
			currentAccountLastMonth = new StatTracker(CoreCollector.BattleTag, false, "last 30 days", last30DayKeys);
			currentAccountLastWeek = new StatTracker(CoreCollector.BattleTag, false, "last 7 days", last7DayKeys);
		}
		else
		{
			trackedHero = null;
			currentAccountTotal = null;
			currentAccountLastMonth = null;
			currentAccountLastWeek = null;
			currentAccountYesterday = null;
			currentAccountToday = null;
			tracker = null;
			heroLastMonth = null;
			heroLastWeek = null;
			heroYesterday = null;
			heroToday = null;
		}
	}
}
