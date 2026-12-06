namespace RiftAssistant.Model;

public class PlayerMaterialInfo
{
	public Player Player { get; }

	public long Gold => Player.RawPlayerData.Gold;

	public long BloodShard => Player.RawPlayerData.Bloodshards;

	public long BNetStore => Player.RawPlayerData.BNetStoreCurrency;

	public long ReusableParts => Player.RawPlayerData.ReusableParts;

	public long ArcaneDust => Player.RawPlayerData.ArcaneDust;

	public long VeiledCrystal => Player.RawPlayerData.VeiledCrystal;

	public long DeathsBreath => Player.RawPlayerData.DeathBreaths;

	public long ForgottenSoul => Player.RawPlayerData.ForgottenSoul;

	public long KhanduranRune => Player.RawPlayerData.KhanduranRune;

	public long CaldeumNightShade => Player.RawPlayerData.CaldeumNightShade;

	public long ArreatWarTapestry => Player.RawPlayerData.ArreatWarTapestry;

	public long CorruptedAngelFlesh => Player.RawPlayerData.CorruptedAngelFlesh;

	public long WestmarchHolyWater => Player.RawPlayerData.WestmarchHolyWater;

	public long HeartOfFright => Player.RawPlayerData.HeartOfFright;

	public long VialOfPutridness => Player.RawPlayerData.VialOfPutridness;

	public long IdolOfTerror => Player.RawPlayerData.IdolOfTerror;

	public long LeoricsRegret => Player.RawPlayerData.LeoricsSignet;

	public long GreaterRiftKeystone => Player.RawPlayerData.GreaterRiftKeystones;

	public unsafe long PrimordialAshes
	{
		get
		{
			fixed (r_PlayerData* rawPlayerData = &Player.RawPlayerData)
			{
				byte* ptr = (byte*)rawPlayerData;
				ptr += Constants.PlayerData_PrimordialAshes_Offset;
				return *(long*)ptr;
			}
		}
	}

	public PlayerMaterialInfo(Player player)
	{
		Player = player;
	}
}
