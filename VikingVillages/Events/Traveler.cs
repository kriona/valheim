using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A traveling viking - a PC viking from a biome at least BiomeGap harder than the village it visits, which comes
	/// by in the latter half of a day, stays the night by the fire and sets off again the next morning, trading some of
	/// its food for the village's on the way out (see TravelerEvent and EVENTS.md)
	/// </summary>
	/// <remarks>
	/// A traveler is marked with the farm of the village it visits, and never noted as one of the village's own, so it
	/// takes no bed, keeps no watch, goes on no quests and isn't counted, mourned or brought back. It never learns,
	/// uses or teaches a forsaken power, and players can't name it or open its inventory. One from the Mistlands or the
	/// Ashlands is now and then one of the game's Dvergr instead (see DvergrComes), marked as one of a Dvergr envoy too,
	/// whose life it lives with a traveler's day of its own (see EnvoyLife)
	/// </remarks>
	internal static class Traveler
	{
		/// <summary>
		/// On a traveler, the farm of the village it visits, the biome it comes from by its index in VikingGear's tables,
		/// and when it leaves in ZNet time ticks
		/// </summary>
		public static readonly int HostKey = "kriona.VikingVillages.travelerHost".GetStableHashCode();
		public static readonly int OriginKey = "kriona.VikingVillages.travelerOrigin".GetStableHashCode();
		public static readonly int LeaveAtKey = "kriona.VikingVillages.travelerLeaveAt".GetStableHashCode();

		/// <summary>
		/// On a traveler, the village it came from and the one it goes to, and some of the vikings of each, by name, one a
		/// line
		/// </summary>
		public static readonly int FromKey = "kriona.VikingVillages.travelerFrom".GetStableHashCode();
		public static readonly int ToKey = "kriona.VikingVillages.travelerTo".GetStableHashCode();
		public static readonly int FromFolkKey = "kriona.VikingVillages.travelerFromFolk".GetStableHashCode();
		public static readonly int ToFolkKey = "kriona.VikingVillages.travelerToFolk".GetStableHashCode();

		/// <summary>
		/// On a traveler, when its owner last noted it loaded in ZNet time ticks, and whether it has traded its food with
		/// the village
		/// </summary>
		public static readonly int SeenKey = "kriona.VikingVillages.travelerSeen".GetStableHashCode();
		public static readonly int TradedKey = "kriona.VikingVillages.travelerTraded".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the last traveler to visit - the link to it (see ZdoLink), its name, the biome it came
		/// from, the villages it came from and goes to - and until when in ZNet time ticks the village talks about it, or
		/// 0 once it died there
		/// </summary>
		public static readonly ZdoLink VisitorLink = new ZdoLink("kriona.VikingVillages.visitor");
		public static readonly int VisitorNameKey = "kriona.VikingVillages.visitorName".GetStableHashCode();
		public static readonly int VisitorOriginKey = "kriona.VikingVillages.visitorOrigin".GetStableHashCode();
		public static readonly int VisitorFromKey = "kriona.VikingVillages.visitorFrom".GetStableHashCode();
		public static readonly int VisitorToKey = "kriona.VikingVillages.visitorTo".GetStableHashCode();
		public static readonly int VisitorUntilKey = "kriona.VikingVillages.visitorUntil".GetStableHashCode();

		/// <summary>
		/// On a farm's generator or a city's anchor, whether the last traveler to visit came through a city's portal hub,
		/// and whether it was one of the game's Dvergr
		/// </summary>
		public static readonly int VisitorPortalKey = "kriona.VikingVillages.visitorPortal".GetStableHashCode();
		public static readonly int VisitorDvergrKey = "kriona.VikingVillages.visitorDvergr".GetStableHashCode();

		/// <summary>
		/// How likely a traveler from the Mistlands or the Ashlands is to be a PC Dvergr of that biome rather than a viking,
		/// and how likely a trader's Dvergr guard from the Mistlands is to be a mage rather than a rogue
		/// </summary>
		internal const float DvergrChance = 0.2f;
		internal const float DvergrMageChance = 0.5f;

		/// <summary>
		/// On a traveler that came to a city through its portal hub, the spot in front of the portal it came out of and
		/// leaves through (see CityPortalSpot)
		/// </summary>
		public static readonly int PortalKey = "kriona.VikingVillages.travelerPortal".GetStableHashCode();

		/// <summary>
		/// On a traveler visiting a city, whether the city's Jarl has welcomed it (see VillageLife.WelcomeTalk)
		/// </summary>
		public static readonly int GreetedKey = "kriona.VikingVillages.travelerGreeted".GetStableHashCode();

		/// <summary>
		/// How many biomes harder than the village's a traveler's own biome is, at least
		/// </summary>
		internal const int BiomeGap = 3;

		/// <summary>
		/// How many travelers a city has at once, at most
		/// </summary>
		internal const int CityMost = 2;

		/// <summary>
		/// Lists the biomes a traveler to a city can come from - every biome easier than the city's that its portal hub
		/// has a joined portal to, coming through it, and every biome harder, coming by the road - leaving out those its
		/// travelers already there come from
		/// </summary>
		/// <param name="city">The city's biome, by its index in VikingGear's tables</param>
		/// <param name="hardest">The hardest biome's index</param>
		/// <param name="portals">The biomes the hub's joined portals lead to</param>
		/// <param name="present">The biomes the travelers already there come from</param>
		/// <returns>The biomes, easiest first</returns>
		internal static List<int> CityOriginBiomes(int city, int hardest, List<int> portals, List<int> present)
		{
			List<int> biomes = new List<int>();
			for (int biome = 0; biome <= hardest; biome++)
			{
				if (biome != city && (biome > city || portals.Contains(biome)) && !present.Contains(biome))
				{
					biomes.Add(biome);
				}
			}
			return(biomes);
		}

		/// <summary>
		/// Picks one of a list of biomes, each as likely
		/// </summary>
		/// <param name="biomes">The biomes</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome, or -1 when there are none</returns>
		internal static int PickOf(List<int> biomes, float roll)
		{
			if (biomes.Count == 0)
			{
				return(-1);
			}
			return(biomes[Mathf.Clamp(Mathf.FloorToInt(roll * biomes.Count), 0, biomes.Count - 1)]);
		}

		/// <summary>
		/// Lists the travelers visiting a village, by their ZDOs - those loaded, leaving out a merchant's party
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Their ZDOs</returns>
		internal static List<ZDO> VisitingNow(Village village)
		{
			List<ZDO> visiting = new List<ZDO>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !Is(character) || Merchant.InParty(character))
				{
					continue;
				}
				ZDO zdo = character.m_nview.GetZDO();
				if (Utils.DistanceXZ(HostOf(zdo), village.Farm) < 0.5f)
				{
					visiting.Add(zdo);
				}
			}
			return(visiting);
		}

		/// <summary>
		/// Lists when each loaded guest of a village leaves - its travelers, any merchant's party and any Dvergr envoy -
		/// for a new guest to leave apart from them (see EventRules.StaggerLeave)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>When they leave, in ZNet time ticks</returns>
		internal static List<long> GuestLeaveTimes(Village village)
		{
			List<long> times = new List<long>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead())
				{
					continue;
				}
				if (Is(character) && Utils.DistanceXZ(HostOf(character.m_nview.GetZDO()), village.Farm) < 0.5f)
				{
					times.Add(character.m_nview.GetZDO().GetLong(LeaveAtKey, 0L));
				}
				else if (Envoy.Is(character) && Utils.DistanceXZ(Envoy.HostOf(character.m_nview.GetZDO()), village.Farm) < 0.5f)
				{
					times.Add(character.m_nview.GetZDO().GetLong(Envoy.LeaveAtKey, 0L));
				}
			}
			return(times);
		}

		/// <summary>
		/// Works out when a city's new guest leaves - apart from its other guests by EventRules.ArrivalGap - or as given at a
		/// village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="leaveAt">When it would leave, in ZNet time ticks</param>
		/// <returns>When it leaves, in ZNet time ticks</returns>
		internal static long StaggeredLeave(Village village, long leaveAt)
		{
			if (!village.IsCity() || EnvMan.instance == null)
			{
				return(leaveAt);
			}
			double leaveSeconds = leaveAt / (double)System.TimeSpan.TicksPerSecond;
			float gap = (float)(DayClock.Later(leaveSeconds, EventRules.ArrivalGap * 24f, EnvMan.instance.m_dayLengthSec) - leaveSeconds);
			return(EventRules.StaggerLeave(leaveAt, GuestLeaveTimes(village), NetTime.Ticks(gap)));
		}

		/// <summary>
		/// Checks whether a traveler came through a city's portal hub, and leaves through it
		/// </summary>
		/// <param name="zdo">The traveler's ZDO</param>
		/// <returns>True when it did</returns>
		public static bool ByPortal(ZDO zdo)
		{
			return(zdo != null && zdo.GetVec3(PortalKey, Vector3.zero) != Vector3.zero);
		}

		/// <summary>
		/// How many foods a traveler carries as it arrives, besides the three it has eaten
		/// </summary>
		internal const int FoodMin = 25;
		internal const int FoodMax = 30;

		/// <summary>
		/// How many foods it takes from a village chest as it leaves, and how many of its own it leaves there
		/// </summary>
		internal const int TradeMin = 3;
		internal const int TradeMax = 4;

		/// <summary>
		/// The time of day the vikings wake, and how many game hours a traveler stays after it before leaving
		/// </summary>
		internal const float DawnFraction = 0.25f;
		internal const float StayMinHours = 1f;
		internal const float StayMaxHours = 2f;

		/// <summary>
		/// How many game days after a traveler leaves the village still talks about it
		/// </summary>
		internal const float TalkDays = 2f;

		/// <summary>
		/// How often a traveler's owner notes it's loaded, and how long it goes unnoted before it counts as having been out
		/// of every player's reach, in seconds
		/// </summary>
		internal const float SeenInterval = 10f;
		internal const float UnseenGap = 30f;

		/// <summary>
		/// How long past its time to leave a traveler still trading its food goes on before it leaves anyway, in game hours
		/// </summary>
		internal const float TradeTimeoutHours = 1f;

		/// <summary>
		/// Checks whether a viking is a traveler
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && zdo.GetVec3(HostKey, Vector3.zero) != Vector3.zero);
		}

		/// <summary>
		/// Checks whether a character is a traveler
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && Is(character.m_nview.GetZDO()));
		}

		/// <summary>
		/// Gets the farm of the village a traveler visits
		/// </summary>
		/// <param name="zdo">The traveler's ZDO</param>
		/// <returns>The farm, or zero for a viking that isn't a traveler</returns>
		public static Vector3 HostOf(ZDO zdo)
		{
			return(zdo.GetVec3(HostKey, Vector3.zero));
		}

		/// <summary>
		/// Checks whether a traveler is a Dvergr rather than a viking - a PC Dvergr, or one of the game's Dvergr of a
		/// wandering trader's party, who are marked as one of a Dvergr envoy too
		/// </summary>
		/// <param name="zdo">The creature's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsDvergr(ZDO zdo)
		{
			return(Is(zdo) && (PCDvergr.Is(zdo) || Envoy.Is(zdo)));
		}

		/// <summary>
		/// Checks whether a traveler from a biome can be a Dvergr - from the Mistlands or the Ashlands, where they live
		/// </summary>
		/// <param name="origin">The biome, by its index in VikingGear's tables</param>
		/// <returns>True when it can</returns>
		internal static bool DvergrHome(int origin)
		{
			return(origin >= 0 && (origin == VikingGear.IndexOf(Heightmap.Biome.Mistlands) || origin == VikingGear.IndexOf(Heightmap.Biome.AshLands)));
		}

		/// <summary>
		/// Works out whether a traveler from a biome comes as a Dvergr - DvergrChance of the time from the Mistlands or the
		/// Ashlands, and never from anywhere else
		/// </summary>
		/// <param name="origin">The biome, by its index in VikingGear's tables</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True when it does</returns>
		internal static bool DvergrComes(int origin, float roll)
		{
			return(DvergrHome(origin) && roll < DvergrChance);
		}

		/// <summary>
		/// Picks the prefab of a wandering trader's Dvergr guard - from the Ashlands, their rogue, and from the Mistlands a rogue
		/// or, DvergrMageChance of the time, a mage of a kind picked from Envoy.MagePrefabs, each as likely
		/// </summary>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables</param>
		/// <param name="mageRoll">A random number from 0 to 1, for whether it's a mage</param>
		/// <param name="kindRoll">A random number from 0 to 1, for the kind of mage</param>
		/// <returns>The prefab's name</returns>
		internal static string DvergrPrefab(int origin, float mageRoll, float kindRoll)
		{
			if (origin == VikingGear.IndexOf(Heightmap.Biome.AshLands))
			{
				return(Envoy.AshlandsRoguePrefab);
			}
			if (mageRoll < DvergrMageChance)
			{
				return(Envoy.MagePrefabs[Envoy.PickIndex(Envoy.MagePrefabs.Length, kindRoll)]);
			}
			return(Envoy.RoguePrefab);
		}

		/// <summary>
		/// Gets a traveler's name - a viking's, or a Dvergr's (see DvergrNames)
		/// </summary>
		/// <param name="zdo">The traveler's ZDO</param>
		/// <returns>The name, or "" while it has none</returns>
		public static string NameOf(ZDO zdo)
		{
			return(Envoy.Is(zdo) ? DvergrNames.Get(zdo) : VikingNames.Get(zdo));
		}

		/// <summary>
		/// Lists the biomes a traveler to a village can come from - every biome at least BiomeGap harder than the
		/// village's, up to the hardest
		/// </summary>
		/// <param name="village">The village's biome, by its index in VikingGear's tables</param>
		/// <param name="hardest">The hardest biome's index</param>
		/// <returns>The biomes, easiest first, or none when the village's is too hard</returns>
		internal static List<int> OriginBiomes(int village, int hardest)
		{
			List<int> biomes = new List<int>();
			for (int biome = Mathf.Max(0, village) + BiomeGap; biome <= hardest; biome++)
			{
				biomes.Add(biome);
			}
			return(biomes);
		}

		/// <summary>
		/// Picks the biome a traveler to a village comes from, each that it can come from as likely
		/// </summary>
		/// <param name="village">The village's biome, by its index in VikingGear's tables</param>
		/// <param name="hardest">The hardest biome's index</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome's index, or -1 when there's none it can come from</returns>
		internal static int PickOrigin(int village, int hardest, float roll)
		{
			return(PickOf(OriginBiomes(village, hardest), roll));
		}

		/// <summary>
		/// Works out when a traveler arriving at a time leaves - the next time the vikings wake after it arrives, and some
		/// game hours after that
		/// </summary>
		/// <param name="now">When it arrives, in world seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="stayHours">How many game hours it stays after waking</param>
		/// <returns>When it leaves, in world seconds</returns>
		internal static double LeaveAt(double now, long dayLength, float stayHours)
		{
			if (dayLength <= 0)
			{
				return(now);
			}
			double dawn = (System.Math.Floor(now / dayLength) + DayClock.Unscaled(DawnFraction)) * dayLength;
			if (now >= dawn)
			{
				dawn += dayLength;
			}
			return(DayClock.Later(dawn, stayHours, dayLength));
		}

		/// <summary>
		/// Checks whether a traveler left while it was out of every player's reach - it was last noted loaded long enough
		/// ago to have been away, and its time to leave has passed
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="leaveAt">When it was to leave, in ticks</param>
		/// <param name="seen">When it was last noted loaded, in ticks, or 0 when it never was</param>
		/// <param name="gap">How long it goes unnoted while loaded, at most, in ticks</param>
		/// <returns>True when it did</returns>
		internal static bool LeftWhileAway(long now, long leaveAt, long seen, long gap)
		{
			return(seen > 0L && now - seen > gap && now >= leaveAt);
		}

		/// <summary>
		/// Works out how many of a food a traveler takes from a chest, keeping to what's there
		/// </summary>
		/// <param name="wanted">How many it wants</param>
		/// <param name="inChest">How many the chest holds</param>
		/// <returns>How many it takes</returns>
		internal static int TakeCount(int wanted, int inChest)
		{
			return(Mathf.Clamp(wanted, 0, Mathf.Max(0, inChest)));
		}

		/// <summary>
		/// Notes a traveler on the village it visits, for the village to talk about it while it's there and for TalkDays
		/// after it leaves, on the client that owns the village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="zdo">The traveler's ZDO</param>
		public static void NoteVisit(Village village, ZDO zdo)
		{
			if (village == null || village.Zdo == null || !village.IsOwner() || EnvMan.instance == null)
			{
				return;
			}
			VisitorLink.Set(village.Zdo, zdo);
			village.Zdo.Set(VisitorNameKey, NameOf(zdo));
			village.Zdo.Set(VisitorDvergrKey, IsDvergr(zdo));
			village.Zdo.Set(VisitorOriginKey, zdo.GetInt(OriginKey, -1));
			village.Zdo.Set(VisitorFromKey, zdo.GetString(FromKey));
			village.Zdo.Set(VisitorToKey, zdo.GetString(ToKey));
			village.Zdo.Set(VisitorUntilKey, zdo.GetLong(LeaveAtKey, 0L) + NetTime.Ticks(TalkDays * EnvMan.instance.m_dayLengthSec));
			village.Zdo.Set(VisitorPortalKey, ByPortal(zdo));
		}

		/// <summary>
		/// What a village remembers of the last traveler to visit it
		/// </summary>
		public class Visit
		{
			public string Name;
			public string Home;
			public string From;
			public string To;
			public bool Here;
			public bool ByPortal;
			public bool Dvergr;
		}

		/// <summary>
		/// Reads the last traveler to visit a village, while the village still talks about it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The visit, or null when there's none to talk about</returns>
		public static Visit VisitOf(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(null);
			}
			long now = NetTime.Now();
			string name = village.Zdo.GetString(VisitorNameKey);
			if (name.Length == 0 || now >= village.Zdo.GetLong(VisitorUntilKey, 0L))
			{
				return(null);
			}
			Visit visit = new Visit();
			visit.Name = name;
			visit.Home = HomeName(village.Zdo.GetInt(VisitorOriginKey, -1));
			visit.From = village.Zdo.GetString(VisitorFromKey);
			visit.To = village.Zdo.GetString(VisitorToKey);
			visit.ByPortal = village.Zdo.GetBool(VisitorPortalKey);
			visit.Dvergr = village.Zdo.GetBool(VisitorDvergrKey);
			ZDO visitor = VisitorLink.Find(village.Zdo, ZdoLink.LoadedCharacters());
			GameObject found = ((ZNetScene.instance != null && visitor != null) ? ZNetScene.instance.FindInstance(visitor.m_uid) : null);
			Character here = ((found != null) ? found.GetComponent<Character>() : null);
			visit.Here = (here != null && !here.IsDead());
			return(visit);
		}

		/// <summary>
		/// Has the village a traveler visits stop talking about it as it dies, on the client that owns the village, and
		/// leaves its animal to the village (see TravelerPets.Orphan) - or for one of a merchant's party, tells the other
		/// of the two (see Merchant.OnDeath)
		/// </summary>
		/// <param name="character">The creature that died</param>
		public static void OnDeath(Character character)
		{
			if (!Is(character))
			{
				return;
			}
			if (Merchant.InParty(character))
			{
				Merchant.OnDeath(character);
				return;
			}
			TravelerPets.Orphan(character.m_nview.GetZDO());
			Village village = Village.ForFarm(HostOf(character.m_nview.GetZDO()));
			if (village != null && village.Zdo != null && village.IsOwner() && VisitorLink.Points(village.Zdo, character.m_nview.GetZDO()))
			{
				village.Zdo.Set(VisitorUntilKey, 0L);
			}
		}

		/// <summary>
		/// Gets the name of the biome a traveler comes from, the way a viking says it
		/// </summary>
		/// <param name="biome">The biome's index in VikingGear's tables, or -1</param>
		/// <returns>The name, like "the Mountains", or "" when it's unknown</returns>
		public static string HomeName(int biome)
		{
			if (biome < 0 || biome >= VikingGear.Biomes.Length)
			{
				return("");
			}
			return(VillagePortalSpeech.BiomeName(VikingGear.Biomes[biome].Biome));
		}

		/// <summary>
		/// Reads the names of some of the vikings of the village a traveler came from or goes to
		/// </summary>
		/// <param name="zdo">The traveler's ZDO</param>
		/// <param name="key">FromFolkKey or ToFolkKey</param>
		/// <returns>The names</returns>
		public static List<string> Folk(ZDO zdo, int key)
		{
			return(SplitNames(zdo.GetString(key)));
		}

		/// <summary>
		/// Splits names written one a line
		/// </summary>
		/// <param name="text">The names</param>
		/// <returns>The names, leaving out blank lines</returns>
		internal static List<string> SplitNames(string text)
		{
			List<string> names = new List<string>();
			foreach (string line in (text ?? "").Split('\n'))
			{
				string name = line.Trim();
				if (name.Length > 0)
				{
					names.Add(name);
				}
			}
			return(names);
		}
	}
}
