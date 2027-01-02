using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant's party - an NPC viking merchant and the PC vikings who guard them, one of whom pulls their
	/// cart of wares - that comes to a village in the morning, sets the cart down at its edge, trades from its middle and
	/// leaves in the afternoon (see MerchantEvent, MerchantParty, EVENTS.md and TRADER.md)
	/// </summary>
	/// <remarks>
	/// They're all travelers (see Traveler), marked with the village they visit, so they're never the village's own - no bed,
	/// watch, quests or chores, no forsaken powers or renaming - with a role on top that gives them their own
	/// day. The merchant keeps its wares on its ZDO, apart from its inventory, so they weigh nothing and never drop
	/// </remarks>
	internal static class Merchant
	{
		/// <summary>
		/// What a traveler is to its party - a plain traveler, a guard or the merchant
		/// </summary>
		internal const int TravelerRole = 0;
		internal const int GuardRole = 1;
		internal const int MerchantRole = 2;

		/// <summary>
		/// On a traveler, its role in a merchant's party
		/// </summary>
		public static readonly int RoleKey = "kriona.VikingVillages.merchantRole".GetStableHashCode();

		/// <summary>
		/// On each of a party, the link to its cart and where the first guard set it down
		/// </summary>
		public static readonly ZdoLink CartLink = new ZdoLink("kriona.VikingVillages.merchantCart");
		public static readonly int CartSpotKey = "kriona.VikingVillages.merchantCartSpot".GetStableHashCode();

		/// <summary>
		/// On the merchant at a city, its spot in the city's Merchant's shop, which its first guard stands beside
		/// </summary>
		public static readonly int ShopSpotKey = "kriona.VikingVillages.merchantShopSpot".GetStableHashCode();

		/// <summary>
		/// On the merchant, what it has in stock (see TraderStock.Write) and the biome its wares go by - the village's, or
		/// at a city the merchant's own when it came through the city's portal hub, and otherwise the city's
		/// </summary>
		public static readonly int StockKey = "kriona.VikingVillages.merchantStock".GetStableHashCode();
		public static readonly int WaresBiomeKey = "kriona.VikingVillages.merchantWaresBiome".GetStableHashCode();

		/// <summary>
		/// On a merchant, how many of each item it has bought from the village or city this visit (see TraderStock.Write
		/// and CityTraderDeal.VisitSale)
		/// </summary>
		public static readonly int VisitBoughtKey = "kriona.VikingVillages.merchantVisitBought".GetStableHashCode();

		/// <summary>
		/// On a merchant stocked for a city, 1 more than its kind's Id, or unset for a village (see
		/// TraderStock.CityLinesFor)
		/// </summary>
		public static readonly int CityWaresKey = "kriona.VikingVillages.merchantCityWares".GetStableHashCode();

		/// <summary>
		/// On each of a party, whether it has come to the village's middle and introduced itself, where another of them
		/// died, or zero while they all live, and whether it has mourned them
		/// </summary>
		public static readonly int ArrivedKey = "kriona.VikingVillages.merchantArrived".GetStableHashCode();
		public static readonly int PartnerDiedKey = "kriona.VikingVillages.merchantPartnerDied".GetStableHashCode();
		public static readonly int MournedKey = "kriona.VikingVillages.merchantMourned".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the link to the last merchant to visit, it and its first guard by name, the biome they came
		/// from, and until when in ZNet time ticks the village talks about them
		/// </summary>
		public static readonly ZdoLink VisitLink = new ZdoLink("kriona.VikingVillages.merchantVisit");
		public static readonly int VisitNameKey = "kriona.VikingVillages.merchantVisitName".GetStableHashCode();
		public static readonly int VisitGuardKey = "kriona.VikingVillages.merchantVisitGuard".GetStableHashCode();
		public static readonly int VisitOriginKey = "kriona.VikingVillages.merchantVisitOrigin".GetStableHashCode();
		public static readonly int VisitUntilKey = "kriona.VikingVillages.merchantVisitUntil".GetStableHashCode();

		/// <summary>
		/// How likely a party from the Meadows to the Plains is to be all Dvergr, and how likely the merchant and the guards
		/// of a party from the Mistlands, the Ashlands or the Deep North each are to be one
		/// </summary>
		internal const float DvergrPartyChance = 0.2f;
		internal const float DvergrEachChance = 0.5f;

		/// <summary>
		/// Which of a merchant's party are Dvergr rather than vikings - the merchant an NPC Dvergr, the guards PC Dvergr
		/// </summary>
		internal struct DvergrParty
		{
			/// <summary>
			/// Whether the merchant is one, and whether each guard is, by its number
			/// </summary>
			public bool Merchant;
			public bool[] Guards;

			/// <summary>
			/// Makes a party whose guards are either all Dvergr or all vikings
			/// </summary>
			/// <param name="merchant">Whether the merchant is a Dvergr</param>
			/// <param name="guards">Whether the guards are</param>
			public DvergrParty(bool merchant, bool guards)
			{
				Merchant = merchant;
				Guards = new bool[MerchantParty.MostGuards];
				for (int i = 0; i < Guards.Length; i++)
				{
					Guards[i] = guards;
				}
			}
		}

		/// <summary>
		/// Works out which of a party from a biome are Dvergr - from the Meadows to the Plains all of them
		/// DvergrPartyChance of the time and none otherwise, and from the Mistlands, the Ashlands or the Deep North each
		/// of them DvergrEachChance of the time
		/// </summary>
		/// <param name="origin">The biome the party comes from, by its index in VikingGear's tables</param>
		/// <param name="partyRoll">A random number from 0 to 1, for a party from the Meadows to the Plains</param>
		/// <param name="merchantRoll">A random number from 0 to 1, for the merchant of a party from the Mistlands, the
		/// Ashlands or the Deep North</param>
		/// <param name="guardRolls">Random numbers from 0 to 1, for each of its guards, MerchantParty.MostGuards at
		/// most</param>
		/// <returns>Which are Dvergr</returns>
		internal static DvergrParty PickDvergr(int origin, float partyRoll, float merchantRoll, params float[] guardRolls)
		{
			if (Traveler.DvergrHome(origin))
			{
				DvergrParty party = new DvergrParty(merchantRoll < DvergrEachChance, false);
				for (int i = 0; i < guardRolls.Length; i++)
				{
					party.Guards[i] = (guardRolls[i] < DvergrEachChance);
				}
				return(party);
			}
			bool all = (origin >= 0 && origin <= VikingGear.IndexOf(Heightmap.Biome.Plains) && partyRoll < DvergrPartyChance);
			return(new DvergrParty(all, all));
		}

		/// <summary>
		/// How likely a merchant is to be from the village's own biome or one easier, and from two easier otherwise - with
		/// none easier than the Meadows, which count for any past them
		/// </summary>
		internal const float SameBiomeChance = 0.5f;
		internal const float OneEasierChance = 0.25f;

		/// <summary>
		/// The time of day the party sets off again, and how many game hours it stays at least, for one sent late in the
		/// day from the console
		/// </summary>
		internal const float LeaveFraction = 0.65f;
		internal const float StayAtLeastHours = 3f;

		/// <summary>
		/// How many game days after the party leaves the village still talks about it
		/// </summary>
		internal const float TalkDays = 2f;

		/// <summary>
		/// How far from players a cart left without its party has to be before it's taken away, in meters,
		/// and how often carts are checked, in seconds
		/// </summary>
		internal const float CartGoneReach = 40f;
		private const float CartCheckInterval = 2f;

		/// <summary>
		/// How far from where the guard set it down, or else from the party's viking, a party's cart is looked for when
		/// the viking doesn't know it by its ID, as after the world loads, in meters
		/// </summary>
		private const float CartFindReach = 60f;

		/// <summary>
		/// The cart's prefab, by its hash
		/// </summary>
		private static readonly int CartHash = VillageCarts.CartPrefab.GetStableHashCode();

		/// <summary>
		/// When the carts are next checked, in Time.time seconds
		/// </summary>
		private static float nextCartCheck;

		/// <summary>
		/// Checks whether a viking is of a merchant's party
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool InParty(ZDO zdo)
		{
			return(Traveler.Is(zdo) && zdo.GetInt(RoleKey, TravelerRole) != TravelerRole);
		}

		/// <summary>
		/// Checks whether a character is of a merchant's party
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>True when it is</returns>
		public static bool InParty(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && InParty(character.m_nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether a viking is a merchant
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsMerchant(ZDO zdo)
		{
			return(Traveler.Is(zdo) && zdo.GetInt(RoleKey, TravelerRole) == MerchantRole);
		}

		/// <summary>
		/// Checks whether a character is a merchant
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsMerchant(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && IsMerchant(character.m_nview.GetZDO()));
		}

		/// <summary>
		/// Picks the biome a merchant and its guards come from for a village - the village's own half the time, one easier a
		/// quarter and two easier a quarter, never past the Meadows, and never a harder one
		/// </summary>
		/// <param name="village">The village's biome</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome</returns>
		internal static int PickBiome(int village, float roll)
		{
			int easier = ((roll < SameBiomeChance) ? 0 : ((roll < SameBiomeChance + OneEasierChance) ? 1 : 2));
			return(Mathf.Max(0, village - easier));
		}

		/// <summary>
		/// How likely a merchant coming to a city is to come through its portal hub from an easier biome, when the hub has
		/// a joined portal to one
		/// </summary>
		internal const float CityPortalChance = 0.5f;

		/// <summary>
		/// How many days apart a merchant from the Mistlands comes to an Ashlands city, which lives on what it brings (see
		/// TraderStock.AshlandsSupply)
		/// </summary>
		internal const int SupplierDays = 2;

		/// <summary>
		/// On an Ashlands city's anchor, the day a merchant from the Mistlands last came
		/// </summary>
		public static readonly int SupplierDayKey = "kriona.VikingVillages.supplierDay".GetStableHashCode();

		/// <summary>
		/// Checks whether a merchant from the Mistlands is due at an Ashlands city - SupplierDays after the last, or on the
		/// days after that until one has come
		/// </summary>
		/// <param name="last">The day one last came, or -1 when none has</param>
		/// <param name="today">Today, by the world's clock</param>
		/// <returns>True when it is</returns>
		internal static bool SupplierDue(long last, long today)
		{
			return(last < 0 || today >= last + SupplierDays);
		}

		/// <summary>
		/// Checks whether merchants from a biome come to a kind of city as its suppliers, on days of their own rather than
		/// by chance and never through a portal (see SupplierDue)
		/// </summary>
		/// <param name="city">The city's biome</param>
		/// <param name="origin">The biome they come from</param>
		/// <returns>True when they do</returns>
		internal static bool Supplies(int city, int origin)
		{
			return(city == TraderStock.Ashlands && origin == TraderStock.Mistlands);
		}

		/// <summary>
		/// Checks whether a merchant coming to a city from a biome comes through the city's portal hub - from any easier
		/// biome, but for its suppliers (see Supplies)
		/// </summary>
		/// <param name="city">The city's biome</param>
		/// <param name="origin">The biome it comes from</param>
		/// <returns>True when it does</returns>
		internal static bool ThroughPortal(int city, int origin)
		{
			return(origin < city && !Supplies(city, origin));
		}

		/// <summary>
		/// Picks the biome a merchant and its guards come to a city from - CityPortalChance of the time one of the easier
		/// biomes the city's portal hub has a joined portal to, each as likely, coming through it, and otherwise the city's
		/// own, coming by the road. Never a harder one, nor the biome of the city's suppliers (see Supplies)
		/// </summary>
		/// <param name="city">The city's biome</param>
		/// <param name="portals">The biomes the hub's joined portals lead to</param>
		/// <param name="portalRoll">A random number from 0 to 1, for whether it comes through a portal</param>
		/// <param name="roll">A random number from 0 to 1, for which portal's biome</param>
		/// <returns>The biome</returns>
		internal static int PickCityBiome(int city, List<int> portals, float portalRoll, float roll)
		{
			List<int> easier = portals.FindAll((int biome) => ThroughPortal(city, biome));
			if (easier.Count > 0 && portalRoll < CityPortalChance)
			{
				easier.Sort();
				return(Traveler.PickOf(easier, roll));
			}
			return(city);
		}

		/// <summary>
		/// Checks whether a merchant can still come to a city from a biome picked for it - by the road from the city's
		/// own or its suppliers' (see Supplies), and from another easier one only while the city's portal hub has a joined
		/// portal to it
		/// </summary>
		/// <param name="city">The city's biome</param>
		/// <param name="origin">The biome picked</param>
		/// <param name="portals">The biomes the hub's joined portals lead to</param>
		/// <returns>True when it can</returns>
		internal static bool CityOriginOpen(int city, int origin, List<int> portals)
		{
			return(origin == city || Supplies(city, origin) || (origin < city && portals.Contains(origin)));
		}

		/// <summary>
		/// Works out when a party arriving at a time leaves - at LeaveFraction of the day it arrives, or StayAtLeastHours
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
		/// Works out a spot on a circle around the village's middle, toward a point and some way in from the circle - where a
		/// party or a traveler leaving the village heads, past all of it
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">The circle's radius</param>
		/// <param name="from">The point it lies toward</param>
		/// <param name="inside">How far in from the circle, in meters</param>
		/// <returns>The spot, at the middle's height</returns>
		internal static Vector3 EdgeSpot(Vector3 middle, float radius, Vector3 from, float inside)
		{
			Vector3 way = from - middle;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
			return(middle + way * Mathf.Max(0f, radius - inside));
		}

		/// <summary>
		/// How far apart the points looked at along the way in are, finding where the village starts (see EdgeIn), in
		/// meters
		/// </summary>
		internal const float EdgeStep = 1f;

		/// <summary>
		/// Works out where the guard sets the cart down coming in - where the way in from where the party stands to the
		/// village's middle first reaches the village, a little further in, or a little in from where it stands when it's
		/// already inside. Unlike EdgeSpot, it goes by the village's own ground rather than the circle around all of it,
		/// which reaches out along its paths and so lies past the fence on most sides
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="from">Where the party stands</param>
		/// <param name="inside">How far in from the edge, in meters</param>
		/// <param name="contains">Whether a point is in the village (see Village.Contains)</param>
		/// <returns>The spot, at the height along the way from where it stands to the middle</returns>
		internal static Vector3 EdgeIn(Vector3 middle, Vector3 from, float inside, System.Func<Vector3, bool> contains)
		{
			Vector3 way = middle - from;
			float length = Mathf.Sqrt(way.x * way.x + way.z * way.z);
			if (length < 0.01f)
			{
				return(from);
			}
			for (float along = 0f; along < length; along += EdgeStep)
			{
				Vector3 point = from + way * (along / length);
				if (contains(point))
				{
					return(from + way * (Mathf.Min(length, along + inside) / length));
				}
			}
			return(middle);
		}

		/// <summary>
		/// How far ahead a party leaving past the village's edge aims each step, in meters, and the turns from straight out
		/// it tries in order when the ground straight out can't be walked, in degrees
		/// </summary>
		internal const float AwayStep = 10f;
		internal static readonly float[] AwayTurns = { 0f, 45f, -45f, 90f, -90f };

		/// <summary>
		/// Heads a trader or one of its guards on out once past the village's edge, away from its middle, for the caller to be gone
		/// once no player is near - the way out turned aside when the ground straight out can't be walked, and away from
		/// the nearest player when none can (see BaseAI.MoveAwayAndDespawn)
		/// </summary>
		/// <param name="ai">The trader's or guard's AI</param>
		/// <param name="middle">The village's middle</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		internal static void HeadAway(BaseAI ai, Vector3 middle, float dt)
		{
			Vector3 position = ai.transform.position;
			foreach (float turn in AwayTurns)
			{
				Vector3 aim = position + AwayWay(middle, position, turn) * AwayStep;
				if (NavmeshPoints.FindValidPoint(out Vector3 point, aim, 3f, ai.m_pathAgentType) && Utils.DistanceXZ(point, position) > AwayStep * 0.5f)
				{
					ai.MoveTo(dt, point, 0f, false);
					return;
				}
			}
			ai.MoveAwayAndDespawn(dt, false);
		}

		/// <summary>
		/// Works out the way out of a village from where something stands - straight away from the middle, turned aside by
		/// some degrees, flat on the ground
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="position">Where it stands</param>
		/// <param name="turn">How far to turn from straight out, in degrees, clockwise seen from above</param>
		/// <returns>The way, one meter long - north from the middle when it stands at the middle</returns>
		internal static Vector3 AwayWay(Vector3 middle, Vector3 position, float turn)
		{
			Vector3 way = position - middle;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
			float radians = turn * Mathf.Deg2Rad;
			float sin = Mathf.Sin(radians);
			float cos = Mathf.Cos(radians);
			return(new Vector3(way.x * cos + way.z * sin, 0f, way.z * cos - way.x * sin));
		}

		/// <summary>
		/// Gives a merchant its wares for the village's biome - between StartShareLeast and all of what its lists start
		/// with of each item, by the game's stack sizes, and at least one - and one copy of each map it sells there that's
		/// one copy a visit (see TraderMaps.IsOneCopy). What it always brings all of comes whole (see
		/// TraderStock.Line.Full)
		/// </summary>
		/// <param name="zdo">The merchant's ZDO</param>
		/// <param name="biome">The village's biome, or at a city the wares' biome - the merchant's own when it comes
		/// from an easier biome, and otherwise the city's</param>
		/// <param name="city">The kind of city it's coming to, which it's stocked for instead (see
		/// TraderStock.CityLinesFor), or null for a village</param>
		public static void Stock(ZDO zdo, int biome, CityKind city)
		{
			Dictionary<string, int> stock = new Dictionary<string, int>();
			zdo.Set(CityWaresKey, ((city != null) ? city.Id + 1 : 0));
			foreach (TraderStock.Line line in TraderStock.LinesFor(biome, ZombieLink.Active(), city))
			{
				ItemDrop.ItemData item = ItemData(line.Prefab);
				if (item == null)
				{
					continue;
				}
				int full = TraderStock.StartCount(line, item.m_shared.m_maxStackSize);
				stock[line.Prefab] = (line.Full ? full : Random.Range(TraderStock.StartLeast(full), full + 1));
			}
			foreach (TraderMaps.Offer map in TraderMaps.For(biome))
			{
				if (TraderMaps.IsOneCopy(map))
				{
					stock[TraderMaps.StockKey(map)] = 1;
				}
			}
			zdo.Set(WaresBiomeKey, biome);
			zdo.Set(StockKey, TraderStock.Write(stock));
		}

		/// <summary>
		/// Gets an item's data by its prefab
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>The item's data, or null when the game has no such item</returns>
		public static ItemDrop.ItemData ItemData(string prefab)
		{
			GameObject found = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((found != null) ? found.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData : null);
		}

		/// <summary>
		/// Finds a viking's partner in its party, when it's loaded (see PartnerNumber)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The partner, or null</returns>
		public static Character PartnerOf(ZDO zdo)
		{
			return(MerchantParty.Member(zdo, PartnerNumber(zdo)));
		}

		/// <summary>
		/// Finds the ZDO of a viking's partner in its party, loaded or not (see PartnerNumber and MerchantParty.MemberZdo)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The partner's ZDO, or null</returns>
		public static ZDO PartnerZdoOf(ZDO zdo)
		{
			return(MerchantParty.MemberZdo(zdo, PartnerNumber(zdo)));
		}

		/// <summary>
		/// Gets the number of the one of its party a viking keeps to and speaks of - for a guard the merchant, and for the
		/// merchant the first of its guards who's alive
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The number, or -1 when it knows them to have died</returns>
		private static int PartnerNumber(ZDO zdo)
		{
			if (IsMerchant(zdo))
			{
				int puller = MerchantParty.PullerNumber(zdo);
				return((puller == MerchantParty.MerchantNumber) ? -1 : puller);
			}
			return(MerchantParty.KnowsDead(zdo, MerchantParty.MerchantNumber) ? -1 : MerchantParty.MerchantNumber);
		}

		/// <summary>
		/// Finds the cart of a party's viking, when it's loaded and still the vikings' (see VillageCarts.Claim)
		/// </summary>
		/// <param name="zdo">The guard's or merchant's ZDO</param>
		/// <returns>The cart, or null</returns>
		public static Vagon CartOf(ZDO zdo)
		{
			ZDO cartZdo = CartLink.Find(zdo, VillageCarts.LoadedCarts());
			GameObject found = ((cartZdo != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(cartZdo.m_uid) : null);
			Vagon cart = ((found != null) ? found.GetComponent<Vagon>() : null);
			return(VillageCarts.IsVikingCart(cart) ? cart : null);
		}

		/// <summary>
		/// Finds the ZDO of the cart of a party's viking, loaded or not - looking within CartFindReach of where the guard
		/// set it down, or else of the viking, when the viking doesn't know it by its ID
		/// </summary>
		/// <param name="zdo">The guard's or merchant's ZDO</param>
		/// <returns>The cart's ZDO, or null when it has none or it's nowhere near</returns>
		private static ZDO CartZdoOf(ZDO zdo)
		{
			Vector3 spot = zdo.GetVec3(CartSpotKey, Vector3.zero);
			return(CartLink.FindNear(zdo, ((spot != Vector3.zero) ? spot : zdo.GetPosition()), CartFindReach));
		}

		/// <summary>
		/// Works out why the cart of a party's viking can't be found (see CartOf), for the log
		/// </summary>
		/// <param name="zdo">The guard's or merchant's ZDO</param>
		/// <param name="from">Where the viking stands</param>
		/// <returns>Why</returns>
		public static string NoCartReason(ZDO zdo, Vector3 from)
		{
			if (!CartLink.IsSet(zdo))
			{
				return("it was given none");
			}
			ZDO cart = CartZdoOf(zdo);
			if (cart == null)
			{
				return("it was destroyed, or is farther than " + CartFindReach.ToString("F0") + "m from where it was set down");
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(cart.m_uid) : null);
			if (found == null)
			{
				return("it isn't loaded, " + Vector3.Distance(cart.GetPosition(), from).ToString("F0") + "m away at " + Coords.Of(cart.GetPosition()));
			}
			return("a player took it, at " + Coords.Of(found.transform.position));
		}

		/// <summary>
		/// Checks whether a cart is a merchant's
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it is</returns>
		public static bool IsMerchantCart(Vagon cart)
		{
			if (cart == null || cart.m_nview == null || !cart.m_nview.IsValid())
			{
				return(false);
			}
			return(MerchantParty.HasParty(cart.m_nview.GetZDO()));
		}

		/// <summary>
		/// Takes the cart of a party's viking away with it, on this client, whether or not the cart is loaded
		/// </summary>
		/// <param name="zdo">The guard's or merchant's ZDO</param>
		public static void TakeCart(ZDO zdo)
		{
			if (!CartLink.IsSet(zdo) || ZDOMan.instance == null)
			{
				return;
			}
			Vagon cart = CartOf(zdo);
			if (cart != null)
			{
				if (!cart.m_nview.IsOwner())
				{
					cart.m_nview.ClaimOwnership();
				}
				cart.m_nview.Destroy();
				return;
			}
			ZDO cartZdo = CartZdoOf(zdo);
			if (cartZdo != null && cartZdo.GetPrefab() == CartHash)
			{
				cartZdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(cartZdo);
			}
		}

		/// <summary>
		/// Takes away the merchants' carts this client owns that have lost all of their party, once no player is within
		/// CartGoneReach - one is lost when it isn't the one last found by its ID, isn't loaded here and isn't within
		/// CartGoneReach of the cart, loaded or not. A cart whose party all died is no longer a merchant's (see LeaveCart),
		/// so it stays. Call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCartCheck || ZDOMan.instance == null)
			{
				return;
			}
			nextCartCheck = Time.time + CartCheckInterval;
			foreach (Vagon cart in new List<Vagon>(Vagon.m_instances))
			{
				if (!IsMerchantCart(cart) || !cart.m_nview.IsOwner() || Player.GetClosestPlayer(cart.transform.position, CartGoneReach) != null)
				{
					continue;
				}
				if (MerchantParty.AnyLeft(cart.m_nview.GetZDO(), cart.transform.position, CartGoneReach))
				{
					continue;
				}
				Plugin.Log.LogInfo("A trader's cart with no guard or trader left to pull it was taken away at " + Coords.Of(cart.transform.position));
				cart.m_nview.Destroy();
			}
		}

		/// <summary>
		/// Leaves the party's cart where it stands once all of the party have died - an empty cart of the vikings', no
		/// longer a merchant's, so it opens and is never taken away (see Update). It's done on this client when the cart
		/// is loaded here, taking it over
		/// </summary>
		/// <param name="zdo">The ZDO of the one of the party that died last</param>
		private static void LeaveCart(ZDO zdo)
		{
			Vagon cart = CartOf(zdo);
			if (cart == null)
			{
				return;
			}
			if (!cart.m_nview.IsOwner())
			{
				cart.m_nview.ClaimOwnership();
			}
			MerchantParty.UnlinkCart(cart.m_nview.GetZDO());
			Plugin.Log.LogInfo("A trader's cart was left at " + Coords.Of(cart.transform.position) + " with all of the party dead");
		}

		/// <summary>
		/// Notes a merchant's party on the village it visits, for the village to talk about it while it's there and for
		/// TalkDays after it leaves, on the client that owns the village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="merchant">The merchant's ZDO</param>
		public static void NoteVisit(Village village, ZDO merchant)
		{
			if (village == null || village.Zdo == null || !village.IsOwner() || EnvMan.instance == null)
			{
				return;
			}
			ZDO guard = PartnerZdoOf(merchant);
			VisitLink.Set(village.Zdo, merchant);
			village.Zdo.Set(VisitNameKey, VikingNames.Get(merchant));
			village.Zdo.Set(VisitGuardKey, VikingNames.Get(guard));
			village.Zdo.Set(VisitOriginKey, merchant.GetInt(Traveler.OriginKey, -1));
			village.Zdo.Set(VisitUntilKey, merchant.GetLong(Traveler.LeaveAtKey, 0L) + NetTime.Ticks(TalkDays * EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// What a village remembers of the last merchant to visit it, and whether it's there now, having come through a
		/// city's portal hub
		/// </summary>
		public class Visit
		{
			public string Name;
			public string Guard;
			public string Home;
			public bool Here;
			public bool ByPortal;
		}

		/// <summary>
		/// Reads the last merchant to visit a village, while the village still talks about it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The visit, or null when there's none to talk about</returns>
		public static Visit VisitOf(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(null);
			}
			string name = village.Zdo.GetString(VisitNameKey);
			if (name.Length == 0 || NetTime.Now() >= village.Zdo.GetLong(VisitUntilKey, 0L))
			{
				return(null);
			}
			Visit visit = new Visit();
			visit.Name = name;
			visit.Guard = village.Zdo.GetString(VisitGuardKey);
			visit.Home = Traveler.HomeName(village.Zdo.GetInt(VisitOriginKey, -1));
			ZDO merchant = VisitLink.Find(village.Zdo, ZdoLink.LoadedCharacters());
			GameObject found = ((ZNetScene.instance != null && merchant != null) ? ZNetScene.instance.FindInstance(merchant.m_uid) : null);
			Character here = ((found != null) ? found.GetComponent<Character>() : null);
			visit.Here = (here != null && !here.IsDead());
			visit.ByPortal = (visit.Here && Traveler.ByPortal(merchant));
			return(visit);
		}

		/// <summary>
		/// Tells the others of a party that one of them died, on the clients that own them, so they mourn and leave (see
		/// VillageLife.ChooseMerchantJob) - or leaves the cart behind when the others all died already (see LeaveCart) -
		/// and has the village stop talking about a merchant that died
		/// </summary>
		/// <param name="character">The viking that died</param>
		public static void OnDeath(Character character)
		{
			if (!InParty(character))
			{
				return;
			}
			ZDO zdo = character.m_nview.GetZDO();
			if (MerchantParty.IsLast(zdo))
			{
				LeaveCart(zdo);
			}
			foreach (Character other in MerchantParty.Others(zdo))
			{
				other.m_nview.InvokeRPC(PartnerDiedRpc, character.transform.position, VikingNames.Get(zdo), MerchantParty.NumberOf(zdo));
			}
			Plugin.Log.LogInfo("A " + ((zdo.GetInt(RoleKey, 0) == MerchantRole) ? "trader" : "trader's guard") + " died at " + Coords.Of(character.transform.position));
			if (!IsMerchant(zdo))
			{
				return;
			}
			Village village = Village.ForFarm(Traveler.HostOf(zdo));
			if (village != null && village.Zdo != null && village.IsOwner() && VisitLink.Points(village.Zdo, zdo))
			{
				village.Zdo.Set(VisitUntilKey, 0L);
			}
		}

		/// <summary>
		/// The RPC a party's viking is told by that another of them died, with where, its name and its number
		/// </summary>
		public const string PartnerDiedRpc = "vv_MerchantPartnerDied";
	}
}
