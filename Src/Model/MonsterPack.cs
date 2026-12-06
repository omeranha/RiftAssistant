using System.Collections.Generic;
using System.Diagnostics;

namespace RiftAssistant.Model;

public class MonsterPack
{

	public Stopwatch LastActive { get; } = new Stopwatch();

	public bool IsFullChampionPack { get; set; }

	public SnoMonster LeadSnoMonster { get; set; } = null!;

	public IEnumerable<SnoMonsterAffix> AffixSnoList => Affixes;

	public IEnumerable<Monster> MonstersAlive => AliveMonstersByMaxHealth.Values;

	public IEnumerable<Monster> MonstersKilled => KilledMonstersByMaxHealth.Values;

	public IEnumerable<Monster> MonstersUnknown => UnknownMonstersByMaxHealth.Values;

	public SnoMonster MinionSnoMonster { get; set; } = null!;

	public string LeadAffixKey { get; set; } = null!;

	public string MinionAffixKey { get; set; } = null!;

	public List<SnoMonsterAffix> Affixes { get; set; } = null!;

	public Dictionary<double, Monster> AliveMonstersByMaxHealth { get; } = new Dictionary<double, Monster>();

	public Dictionary<double, Monster> KilledMonstersByMaxHealth { get; } = new Dictionary<double, Monster>();

	public Dictionary<double, Monster> UnknownMonstersByMaxHealth { get; } = new Dictionary<double, Monster>();
}
