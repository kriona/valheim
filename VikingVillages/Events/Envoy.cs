using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr envoy - two Dvergr rogues, a Dvergr mage and one or two Dvergr vikings to a Mistlands village, or three
	/// of the Ashlands' Dvergr rogues and one or two Dvergr vikings to an Ashlands village - that comes in the morning,
	/// idles, strolls, pets its animals and talks with its vikings, leaves it a gift and goes in the afternoon (see
	/// EnvoyEvent, EnvoyLife and EVENTS.md). The rogues and mages are PC Dvergr
	/// </summary>
	/// <remarks>
	/// Each of the envoy is marked with the farm of the village it visits and when it leaves, which is also what tells
	/// one visit from another. It can't be hurt by a player without PvP on, the way a PC viking can't (see
	/// VikingPvpPatch), and it's never at odds with the vikings or the village's animals (see EnvoyEnemyPatch)
	/// </remarks>
	internal static class Envoy
	{
		/// <summary>
		/// What one of the envoy is - a Dvergr rogue, the Dvergr mage or a Dvergr viking
		/// </summary>
		internal const int RogueRole = 0;
		internal const int MageRole = 1;
		internal const int VikingRole = 2;

		/// <summary>
		/// What a Dvergr viking of the envoy is to the village - one of its own who left to work for the Dvergr, an old
		/// friend who has come with the Dvergr before, or one just glad to be among vikings again
		/// </summary>
		internal const int FormerVillager = 0;
		internal const int OldFriend = 1;
		internal const int BackAmongVikings = 2;
		internal const int BackgroundCount = 3;

		/// <summary>
		/// On one of the envoy, the farm of the village it visits, what it is, its place in the envoy as it was sent, its
		/// background for a Dvergr viking, when the envoy leaves in ZNet time ticks, where it came in from, and the index
		/// of the biome it comes from (see VikingGear.Biomes), which a Dvergr viking of it is rolled for
		/// </summary>
		public static readonly int HostKey = "kriona.VikingVillages.envoyHost".GetStableHashCode();
		public static readonly int RoleKey = "kriona.VikingVillages.envoyRole".GetStableHashCode();
		public static readonly int IndexKey = "kriona.VikingVillages.envoyIndex".GetStableHashCode();
		public static readonly int BackgroundKey = "kriona.VikingVillages.envoyBackground".GetStableHashCode();
		public static readonly int LeaveAtKey = "kriona.VikingVillages.envoyLeaveAt".GetStableHashCode();
		public static readonly int FromKey = "kriona.VikingVillages.envoyFrom".GetStableHashCode();
		public static readonly int BiomeKey = "kriona.VikingVillages.envoyBiome".GetStableHashCode();

		/// <summary>
		/// On one of the envoy, when its owner last noted it loaded in ZNet time ticks, whether it has come to the
		/// village's middle, and where one of the envoy died, or zero while none has
		/// </summary>
		public static readonly int SeenKey = "kriona.VikingVillages.envoySeen".GetStableHashCode();
		public static readonly int ArrivedKey = "kriona.VikingVillages.envoyArrived".GetStableHashCode();
		public static readonly int LostKey = "kriona.VikingVillages.envoyLost".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the last envoy to visit - when it leaves, which tells its visit, its Dvergr vikings by
		/// name, one a line, and until when in ZNet time ticks the village talks about it, or 0 once one of it died there
		/// </summary>
		public static readonly int VisitKey = "kriona.VikingVillages.envoyVisit".GetStableHashCode();
		public static readonly int VisitNamesKey = "kriona.VikingVillages.envoyVisitNames".GetStableHashCode();
		public static readonly int VisitUntilKey = "kriona.VikingVillages.envoyVisitUntil".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the last visit an envoy's gift was handed over on (see VisitKey), so the rest of the
		/// envoy don't hand over another once the giver is gone
		/// </summary>
		public static readonly int GiftVisitKey = "kriona.VikingVillages.envoyGiftVisit".GetStableHashCode();

		/// <summary>
		/// The RPC one of the envoy is told by that another of it died, with where and its name
		/// </summary>
		public const string LostRpc = "vv_EnvoyLost";

		/// <summary>
		/// How many Dvergr rogues come with a mage, and in its place from the Ashlands, and how many Dvergr vikings
		/// </summary>
		internal const int Rogues = 2;
		internal const int AshlandsRogues = 3;
		internal const int Vikings = 2;

		/// <summary>
		/// How many Dvergr mages and rogues come to a city
		/// </summary>
		internal const int CityMages = 4;
		internal const int CityRogues = 2;

		/// <summary>
		/// What one of an envoy does in a city: strolls the city and visits its shops, or keeps with the Merchant in their
		/// shop, or with the Jarl in their house
		/// </summary>
		internal const int CityStroll = 0;
		internal const int CityMerchant = 1;
		internal const int CityJarl = 2;

		/// <summary>
		/// On one of an envoy in a city, what it does there (see CityStroll, CityMerchant and CityJarl)
		/// </summary>
		public static readonly int CityTaskKey = "kriona.VikingVillages.envoyCityTask".GetStableHashCode();

		/// <summary>
		/// The level of a city's Ambassador, who has 2 stars
		/// </summary>
		internal const int AmbassadorLevel = 3;

		/// <summary>
		/// The marks after the names of an envoy in a city - its Ambassador's, the rest's, and their color
		/// </summary>
		internal const string AmbassadorMark = "(Ambassador)";
		internal const string EnvoyMark = "(Envoy)";
		internal const string CityMarkColor = "#B366FF";

		/// <summary>
		/// The time of day the envoy sets off again, and how many game hours it stays at least, for one sent late in the
		/// day from the console
		/// </summary>
		internal const float LeaveFraction = 0.65f;
		internal const float StayAtLeastHours = 3f;

		/// <summary>
		/// How many game days after the envoy leaves the village still talks about it
		/// </summary>
		internal const float TalkDays = 2f;

		/// <summary>
		/// How often one of the envoy's owner notes it's loaded, and how long it goes unnoted before it counts as having
		/// been out of every player's reach, in seconds
		/// </summary>
		internal const float SeenInterval = 10f;
		internal const float UnseenGap = 30f;

		/// <summary>
		/// A gift the envoy can leave - an item and how many, at least and at most
		/// </summary>
		internal struct Gift
		{
			public string Prefab;
			public int Min;
			public int Max;

			/// <summary>
			/// Makes a gift
			/// </summary>
			/// <param name="prefab">The item's prefab</param>
			/// <param name="min">How many at least</param>
			/// <param name="max">How many at most</param>
			public Gift(string prefab, int min, int max)
			{
				Prefab = prefab;
				Min = min;
				Max = max;
			}
		}

		/// <summary>
		/// The gifts an envoy from the Mistlands and one from the Ashlands leave, one picked at random, each as likely
		/// (see EVENTS.md)
		/// </summary>
		internal static readonly Gift[] Gifts =
		{
			new Gift("BlackCore", 2, 3),
			new Gift("Softtissue", 10, 15),
			new Gift("BlackMarble", 15, 20),
			new Gift("JuteBlue", 5, 8),
			new Gift("DvergrNeedle", 3, 5)
		};
		internal static readonly Gift[] AshlandsGifts =
		{
			new Gift("Grausten", 15, 20),
			new Gift("Blackwood", 15, 20),
			new Gift("CeramicPlate", 5, 8),
			new Gift("SulfurStone", 10, 15),
			new Gift("FlametalOreNew", 3, 5)
		};

		/// <summary>
		/// Works out the biome an envoy comes from - the Ashlands for an Ashlands village, and the Mistlands for any
		/// other, the one a village of an easier biome gets from the console
		/// </summary>
		/// <param name="villageBiome">The index of the village's biome (see VikingGear.Biomes)</param>
		/// <returns>The index of the envoy's biome</returns>
		internal static int HomeIndex(int villageBiome)
		{
			return(DvergrVikingSpawnRules.HomeIndex(villageBiome));
		}

		/// <summary>
		/// Works out the biome an envoy to a village or city comes from - a Mistlands city's from the Ashlands, and any
		/// other's by its biome alone
		/// </summary>
		/// <param name="villageBiome">The index of the village's biome (see VikingGear.Biomes)</param>
		/// <param name="city">Whether it's a city</param>
		/// <returns>The index of the envoy's biome</returns>
		internal static int HomeIndex(int villageBiome, bool city)
		{
			if (city && villageBiome == VikingGear.IndexOf(Heightmap.Biome.Mistlands))
			{
				return(VikingGear.IndexOf(Heightmap.Biome.AshLands));
			}
			return(HomeIndex(villageBiome));
		}

		/// <summary>
		/// Checks whether one of an envoy comes from the Ashlands
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it does</returns>
		public static bool FromAshlands(ZDO zdo)
		{
			return(zdo != null && zdo.GetInt(BiomeKey, VikingGear.IndexOf(Heightmap.Biome.Mistlands)) == VikingGear.IndexOf(Heightmap.Biome.AshLands));
		}

		/// <summary>
		/// Checks whether the envoy a village has, or last had, comes from the Ashlands, by the village's biome (see
		/// HomeIndex)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		public static bool FromAshlands(Village village)
		{
			return(village != null && HomeIndex(VillageCooking.BiomeAt(village.Farm), village.IsCity()) == VikingGear.IndexOf(Heightmap.Biome.AshLands));
		}

		/// <summary>
		/// Gets the gifts an envoy can leave, by where it comes from
		/// </summary>
		/// <param name="ashlands">Whether it comes from the Ashlands</param>
		/// <returns>The gifts</returns>
		internal static Gift[] GiftsFrom(bool ashlands)
		{
			return(ashlands ? AshlandsGifts : Gifts);
		}

		/// <summary>
		/// Checks whether a creature's ZDO is one of an envoy's
		/// </summary>
		/// <param name="zdo">The ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && zdo.GetVec3(HostKey, Vector3.zero) != Vector3.zero);
		}

		/// <summary>
		/// Checks whether a creature is one of an envoy
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && Is(character.m_nview.GetZDO()));
		}

		/// <summary>
		/// Gets the mark shown after the name of one of an envoy while it's in a city (see CityNameMark by whether it's
		/// the Ambassador)
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>The mark, as rich text, or "" for one that isn't of an envoy visiting a city</returns>
		public static string CityNameMark(Character character)
		{
			if (!Is(character))
			{
				return("");
			}
			ZDO zdo = character.m_nview.GetZDO();
			Village village = Village.ForFarm(HostOf(zdo));
			if (village == null || !village.IsCity())
			{
				return("");
			}
			return(CityNameMark(EnvoyAmbassador.Is(zdo)));
		}

		/// <summary>
		/// Gets the mark shown after the name of one of an envoy in a city - AmbassadorMark after its Ambassador's and
		/// EnvoyMark after the rest's, in CityMarkColor
		/// </summary>
		/// <param name="ambassador">Whether it's the Ambassador</param>
		/// <returns>The mark, as rich text</returns>
		internal static string CityNameMark(bool ambassador)
		{
			return("<color=" + CityMarkColor + ">" + (ambassador ? AmbassadorMark : EnvoyMark) + "</color>");
		}

		/// <summary>
		/// Gets the farm of the village one of an envoy visits
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The farm, or zero for a creature that isn't one of an envoy</returns>
		public static Vector3 HostOf(ZDO zdo)
		{
			return(zdo.GetVec3(HostKey, Vector3.zero));
		}

		/// <summary>
		/// Picks one of a number of choices, each as likely
		/// </summary>
		/// <param name="count">How many there are</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The choice's index</returns>
		internal static int PickIndex(int count, float roll)
		{
			return(Mathf.Clamp(Mathf.FloorToInt(roll * count), 0, Mathf.Max(0, count - 1)));
		}

		/// <summary>
		/// Lists what the envoy to a village is made of as it's sent, in its order - the Dvergr vikings first, then the mage,
		/// then the rogues, Rogues of them with a mage and AshlandsRogues without one from the Ashlands
		/// </summary>
		/// <param name="vikings">How many Dvergr vikings come</param>
		/// <param name="ashlands">Whether it comes from the Ashlands</param>
		/// <returns>Each one's role</returns>
		internal static List<int> Roles(int vikings, bool ashlands)
		{
			List<int> roles = new List<int>();
			for (int i = 0; i < vikings; i++)
			{
				roles.Add(VikingRole);
			}
			if (!ashlands)
			{
				roles.Add(MageRole);
			}
			int rogues = (ashlands ? AshlandsRogues : Rogues);
			for (int i = 0; i < rogues; i++)
			{
				roles.Add(RogueRole);
			}
			return(roles);
		}

		/// <summary>
		/// Lists what an envoy coming to a city is made of, in its order - the Dvergr vikings first, then CityMages mages,
		/// then CityRogues rogues
		/// </summary>
		/// <param name="vikings">How many Dvergr vikings come</param>
		/// <returns>Each one's role</returns>
		internal static List<int> CityRoles(int vikings)
		{
			List<int> roles = new List<int>();
			for (int i = 0; i < vikings; i++)
			{
				roles.Add(VikingRole);
			}
			for (int i = 0; i < CityMages; i++)
			{
				roles.Add(MageRole);
			}
			for (int i = 0; i < CityRogues; i++)
			{
				roles.Add(RogueRole);
			}
			return(roles);
		}

		/// <summary>
		/// Works out what one of an envoy does in a city - the first two mages keep with the Merchant, the other two with
		/// the Jarl, and the rogues and Dvergr vikings stroll the city
		/// </summary>
		/// <param name="roles">Each one's role, in the envoy's order</param>
		/// <param name="index">Its place in the envoy</param>
		/// <returns>What it does (see CityStroll, CityMerchant and CityJarl)</returns>
		internal static int CityTaskOf(List<int> roles, int index)
		{
			if (roles[index] != MageRole)
			{
				return(CityStroll);
			}
			int mage = roles.GetRange(0, index).FindAll((int role) => role == MageRole).Count;
			return((mage < CityMages / 2) ? CityMerchant : CityJarl);
		}

		/// <summary>
		/// Checks whether one of an envoy to a city is its Ambassador - the first of the two mages keeping with the Jarl
		/// </summary>
		/// <param name="roles">Each one's role, in the envoy's order</param>
		/// <param name="index">Its place in the envoy</param>
		/// <returns>True when it is</returns>
		internal static bool CityAmbassador(List<int> roles, int index)
		{
			return(CityTaskOf(roles, index) == CityJarl && (index == 0 || CityTaskOf(roles, index - 1) != CityJarl));
		}

		/// <summary>
		/// Picks the kind of mage one of an envoy is (see PCDvergrMage.Key) - the city's own for its Ambassador (see
		/// CityAmbassador and EnvoyAmbassador.Kind), each kind as likely for its other mages, and none for the rest
		/// </summary>
		/// <param name="roles">Each one's role, in the envoy's order</param>
		/// <param name="index">Its place in the envoy</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <param name="ambassador">The kind the city's Ambassador is, or PCDvergrMage.None for an envoy to a village</param>
		/// <returns>The kind</returns>
		internal static int MageKind(List<int> roles, int index, float roll, int ambassador)
		{
			if (roles[index] != MageRole)
			{
				return(PCDvergrMage.None);
			}
			return((ambassador != PCDvergrMage.None && CityAmbassador(roles, index)) ? ambassador : PCDvergrMage.Pick(roll));
		}

		/// <summary>
		/// Works out which of the envoy gives the gift - the first of its Dvergr vikings still about, or else the first
		/// of the rest
		/// </summary>
		/// <param name="members">Each one about, as its role and its place in the envoy</param>
		/// <returns>The giver's place in the envoy, or -1 when none is about</returns>
		internal static int GiverIndex(List<KeyValuePair<int, int>> members)
		{
			int best = -1;
			bool bestViking = false;
			foreach (KeyValuePair<int, int> member in members)
			{
				bool viking = (member.Key == VikingRole);
				if (best < 0 || (viking && !bestViking) || (viking == bestViking && member.Value < best))
				{
					best = member.Value;
					bestViking = viking;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out the spot by the village's fire one of the envoy keeps to - each on a ring around it, spread out
		/// evenly, the first on the side the envoy came in from
		/// </summary>
		/// <param name="center">The fire, or the village's middle</param>
		/// <param name="from">Where the envoy came in from</param>
		/// <param name="index">Its place in the envoy</param>
		/// <param name="count">How many came</param>
		/// <param name="radius">How far from the fire, in meters</param>
		/// <returns>The spot, at the center's height</returns>
		internal static Vector3 RingSpot(Vector3 center, Vector3 from, int index, int count, float radius)
		{
			Vector3 way = from - center;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
			float angle = ((count <= 1) ? 0f : index * (360f / count));
			float radians = angle * Mathf.Deg2Rad;
			Vector3 turned = new Vector3(way.x * Mathf.Cos(radians) - way.z * Mathf.Sin(radians), 0f, way.x * Mathf.Sin(radians) + way.z * Mathf.Cos(radians));
			return(center + turned * radius);
		}

		/// <summary>
		/// Works out when an envoy arriving at a time leaves - at LeaveFraction of the day it arrives, or StayAtLeastHours
		/// after it arrives when that's later
		/// </summary>
		/// <param name="now">When it arrives, in world seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>When it leaves, in world seconds</returns>
		internal static double LeaveAt(double now, long dayLength)
		{
			return(EventRules.LeaveAt(now, dayLength, LeaveFraction, StayAtLeastHours));
		}

		/// <summary>
		/// Checks whether one of an envoy leaves now - once another of the envoy has died or it's time, but never through a
		/// raid, which it stays to fight
		/// </summary>
		/// <param name="raid">Whether a raid is on the village</param>
		/// <param name="lost">Whether another of the envoy has died</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <param name="leaveAt">When the envoy leaves, in ZNet time ticks</param>
		/// <returns>True when it does</returns>
		internal static bool TimeToLeave(bool raid, bool lost, long now, long leaveAt)
		{
			return(!raid && (lost || now >= leaveAt));
		}

		/// <summary>
		/// How long a mage walks in after its escort before walking on to its spot alone, in seconds - about twice what the
		/// walk from the gate to the Jarl's house takes
		/// </summary>
		internal const float EscortInMax = 240f;

		/// <summary>
		/// Checks whether a mage walking in after its escort has done so for longer than EscortInMax
		/// </summary>
		/// <param name="since">When it started, in seconds, or -1 when it hasn't</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool EscortInOver(float since, float now)
		{
			return(since >= 0f && now - since > EscortInMax);
		}

		/// <summary>
		/// Notes an envoy on the village it visits as it's sent, for the village to talk about it while it's there and
		/// for TalkDays after it leaves, on the client that owns the village - its Dvergr vikings' names are added once
		/// they have them (see NoteName)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="leaveAt">When the envoy leaves, in ZNet time ticks</param>
		public static void NoteVisit(Village village, long leaveAt)
		{
			if (village == null || village.Zdo == null || !village.IsOwner() || EnvMan.instance == null)
			{
				return;
			}
			village.Zdo.Set(VisitKey, leaveAt);
			village.Zdo.Set(VisitNamesKey, "");
			village.Zdo.Set(VisitUntilKey, leaveAt + NetTime.Ticks(TalkDays * EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// Adds the name of one of an envoy's Dvergr vikings to the village it visits, on the client that owns the village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="zdo">The Dvergr viking's ZDO</param>
		/// <returns>True once it's noted, or there's nothing to note it on</returns>
		public static bool NoteName(Village village, ZDO zdo)
		{
			string name = VikingNames.Get(zdo);
			if (village == null || village.Zdo == null || name.Length == 0)
			{
				return(name.Length > 0 || village == null);
			}
			if (!village.IsOwner() || village.Zdo.GetLong(VisitKey, 0L) != zdo.GetLong(LeaveAtKey, 0L))
			{
				return(true);
			}
			List<string> names = Traveler.SplitNames(village.Zdo.GetString(VisitNamesKey));
			if (!names.Contains(name))
			{
				names.Add(name);
				village.Zdo.Set(VisitNamesKey, string.Join("\n", names));
			}
			return(true);
		}

		/// <summary>
		/// What a village remembers of the last envoy to visit it
		/// </summary>
		public class Visit
		{
			public List<string> Vikings;
			public bool Here;
		}

		/// <summary>
		/// Reads the last envoy to visit a village, while the village still talks about it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The visit, or null when there's none to talk about</returns>
		public static Visit VisitOf(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(null);
			}
			long visit = village.Zdo.GetLong(VisitKey, 0L);
			if (visit == 0L || NetTime.Now() >= village.Zdo.GetLong(VisitUntilKey, 0L))
			{
				return(null);
			}
			Visit found = new Visit();
			found.Vikings = Traveler.SplitNames(village.Zdo.GetString(VisitNamesKey));
			found.Here = EnvoyLife.All.Exists((EnvoyLife life) => life.Visits(village) && life.VisitId() == visit && !life.Gone());
			return(found);
		}

		/// <summary>
		/// Tells the rest of an envoy that one of it died, on the clients that own them, so they leave at once (see
		/// EnvoyLife) - and has the village stop talking about the envoy, and a city forget its Ambassador when it was them
		/// (see EnvoyAmbassador.Forget)
		/// </summary>
		/// <param name="character">The creature that died</param>
		public static void OnDeath(Character character)
		{
			if (!Is(character))
			{
				return;
			}
			ZDO zdo = character.m_nview.GetZDO();
			long visit = zdo.GetLong(LeaveAtKey, 0L);
			Vector3 farm = HostOf(zdo);
			if (EnvoyAmbassador.Is(zdo))
			{
				EnvoyAmbassador.Forget(farm);
			}
			string name = VikingNames.Get(zdo);
			// Only a Dvergr viking is mourned by name
			string told = (VikingCore.IsDvergrViking(character) ? name : "");
			foreach (EnvoyLife other in EnvoyLife.All)
			{
				if (other.Body() != character && other.VisitId() == visit && other.HostFarm() == farm)
				{
					other.Told(character.transform.position, told);
				}
			}
			Plugin.Log.LogInfo("One of the Dvergr envoy (" + Utils.GetPrefabName(character.gameObject) + ((name.Length > 0) ? " " + name : "") + ") died at " + Coords.Of(character.transform.position));
			Village village = Village.ForFarm(farm);
			if (village != null && village.Zdo != null && village.IsOwner() && village.Zdo.GetLong(VisitKey, 0L) == visit)
			{
				village.Zdo.Set(VisitUntilKey, 0L);
			}
		}

		/// <summary>
		/// Gets the item a gift is, by its prefab - a copy with its drop prefab set, which a viking needs to carry it (see
		/// VillageLife.TakeGift)
		/// </summary>
		/// <param name="gift">The gift</param>
		/// <returns>The item's data, or null when the game has no such item</returns>
		public static ItemDrop.ItemData GiftItem(Gift gift)
		{
			return(QuestGame.ItemData(gift.Prefab));
		}

		/// <summary>
		/// Notes on a village that an envoy's gift was handed over, on the client that owns the village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="visit">The envoy's visit (see EnvoyLife.VisitId)</param>
		public static void NoteGift(Village village, long visit)
		{
			if (village != null && village.Zdo != null && village.IsOwner())
			{
				village.Zdo.Set(GiftVisitKey, visit);
			}
		}

		/// <summary>
		/// Checks whether a village has been handed an envoy's gift
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <param name="visit">The envoy's visit (see EnvoyLife.VisitId)</param>
		/// <returns>True when it has</returns>
		public static bool GiftGiven(Village village, long visit)
		{
			return(village != null && village.Zdo != null && GiftGiven(village.Zdo.GetLong(GiftVisitKey, 0L), visit));
		}

		/// <summary>
		/// Checks whether the last visit a gift was handed over on is an envoy's
		/// </summary>
		/// <param name="noted">The last visit a gift was handed over on, or 0 when none was</param>
		/// <param name="visit">The envoy's visit, or 0 when it's gone</param>
		/// <returns>True when it is</returns>
		internal static bool GiftGiven(long noted, long visit)
		{
			return(visit != 0L && noted == visit);
		}
	}
}
