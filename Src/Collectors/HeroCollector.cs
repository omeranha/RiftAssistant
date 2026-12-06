using System;
using System.Collections.Generic;
using System.Text;


namespace RiftAssistant.Collectors;

internal class HeroCollector
{

	public const int season_number_dontuse = -1;

	private readonly r_Hero[] buffer = new r_Hero[1];

	private readonly Dictionary<uint, Hero> heroList = new Dictionary<uint, Hero>();

	public EventHandler OnHeroesCollected { get; set; } = null!;

	public Hero? CurrentHero { get; private set; }

	internal int GameCounter { get; private set; }

	public IEnumerable<Hero> HeroList => heroList.Values;

	public Hero? GetHero(uint heroId)
	{
		heroList.TryGetValue(heroId, out var value);
		return value;
	}

	internal void Collect()
	{
		long battleNetClient = CoreCollector.HeapScanner.BattleNetClientAddress;
		long heroTable = GameWindowManager.Read<long>(battleNetClient + 312);
		long accountInfo = GameWindowManager.Read<long>(battleNetClient + 320);
		long gameCounterAddress = GameWindowManager.Read<long>(battleNetClient + 336) + 136;
		uint selectedHeroId = GameWindowManager.Read<uint>(accountInfo + 200);
		if (selectedHeroId == 0)
		{
			heroList.Clear();
			GameCounter = 0;
			CurrentHero = null;
			return;
		}
		int heroCount = GameWindowManager.Read<int>(heroTable + 104);
		long buckets = GameWindowManager.Read<long>(heroTable + 96);
		int bucketCount = GameWindowManager.Read<int>(heroTable + 88);
		GameCounter = GameWindowManager.Read<int>(gameCounterAddress);
		if (heroCount > 0)
		{
			for (int i = 0; i < bucketCount; i++)
			{
				long node = GameWindowManager.Read<long>(buckets + i * 8);
				int guard = 0;
				while (node != 0L && guard < 1000)
				{
					guard++;
					buffer[0] = GameWindowManager.Read<r_Hero>(node);
					ReadHero(ref buffer[0]);
					node = buffer[0].long_0;
				}
			}
		}
		else
		{
			heroList.Clear();
		}
		try
		{
			OnHeroesCollected?.Invoke(this, EventArgs.Empty);
		}
		catch (Exception ex)
		{
			Logger.LogException(ex.ToString());
		}
		heroList.TryGetValue(selectedHeroId, out var value);
		CurrentHero = value;
	}

	internal void ClearHeroes()
	{
		heroList.Clear();
	}

	private void ReadHero(ref r_Hero raw)
	{
		uint heroId = raw.Id;
		if (heroId == uint.MaxValue)
		{
			return;
		}
		try
		{
			Hero? hero = GetHero(heroId) as Hero;
			if (hero == null)
			{
				string name = GameWindowManager.ReadString(raw.NameAddress, 64, Encoding.UTF8, true);
				if (string.IsNullOrEmpty(name))
				{
					return;
				}
				string battleTag = GameWindowManager.ReadString(raw.BattleTagAddress, 64, Encoding.UTF8, true);
				bool hardcore = (raw.flags & 1) == 1;
				bool isMale = (raw.flags & 2) == 0;
				bool seasonal = raw.season > 0 && raw.season == Constants.CurrentSeasonNumber;
				hero = new Hero(heroId, name, battleTag, raw.HeroClass, raw.CreatedMicroseconds, hardcore, isMale, raw.season, seasonal, raw.AccountIdHi, raw.AccountIdLo);
				heroList.Add(heroId, hero);
			}
			hero.PlayedSeconds = raw.playedSeconds;
			hero.Flags = raw.flags;
			hero.Level = raw.level;
			hero.ParagonLevel = raw.paragonLevel;
			if (hero.LastPlayed != raw.lastPlayed)
			{
				hero.LastPlayed = raw.lastPlayed;
				hero.LastPlayedDT = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(raw.lastPlayed / 1000).ToLocalTime();
			}
			hero.QuestStep = SnoData.Quests.GetQuest(raw.sno)?.GetStep(raw.stepId);
		}
		catch (Exception)
		{
		}
	}

}
