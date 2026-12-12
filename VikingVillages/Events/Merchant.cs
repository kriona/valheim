using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant's party - an NPC viking merchant and the PC viking who guards them and pulls their cart of
	/// wares - that comes to a village in the morning, sets the cart down at its edge, trades from its middle and leaves
	/// in the afternoon (see MerchantEvent, EVENTS.md and TRADER.md)
	/// </summary>
	/// <remarks>
	/// Both are travelers (see Traveler), marked with the village they visit, so they're never the village's own - no bed,
	/// watch, quests or chores, no forsaken powers, renaming or inventory - with a role on top that gives them their own
	/// day. The merchant keeps its wares on its ZDO, apart from its inventory, so they weigh nothing and never drop
	/// </remarks>
	internal static class Merchant
	{
		/// <summary>
		/// What a traveler is to its party - a plain traveler, the guard or the merchant
		/// </summary>
		internal const int TravelerRole = 0;
		internal const int GuardRole = 1;
		internal const int MerchantRole = 2;

		/// <summary>
		/// On a traveler, its role in a merchant's party, and the link to the other of the two (see ZdoLink)
		/// </summary>
		public static readonly int RoleKey = "kriona.VikingVillages.merchantRole".GetStableHashCode();
		public static readonly ZdoLink PartnerLink = new ZdoLink("kriona.VikingVillages.merchantPartner");

		/// <summary>
		/// On the guard and the merchant, the link to the party's cart and where the guard set it down, and on the cart,
		/// the links to the guard who pulls it and the merchant, who pulls it once the guard has died
		/// </summary>
		public static readonly ZdoLink CartLink = new ZdoLink("kriona.VikingVillages.merchantCart");
		public static readonly int CartSpotKey = "kriona.VikingVillages.merchantCartSpot".GetStableHashCode();
		public static readonly ZdoLink CartGuardLink = new ZdoLink("kriona.VikingVillages.merchantCartGuard");
		public static readonly ZdoLink CartMerchantLink = new ZdoLink("kriona.VikingVillages.merchantCartMerchant");

		/// <summary>
		/// On the merchant at a city, its spot in the city's Merchant's shop, which its guard stands beside
		/// </summary>
		public static readonly int ShopSpotKey = "kriona.VikingVillages.merchantShopSpot".GetStableHashCode();

		/// <summary>
		/// On the merchant, what it has in stock (see TraderStock.Write) and the biome its wares go by - the village's, or
		/// at a city the merchant's own when it came through the city's portal hub, and otherwise the city's
		/// </summary>
		public static readonly int StockKey = "kriona.VikingVillages.merchantStock".GetStableHashCode();
		public static readonly int WaresBiomeKey = "kriona.VikingVillages.merchantWaresBiome".GetStableHashCode();

		/// <summary>
		/// On a merchant, whether it's stocked for a city (see TraderStock.CityLinesFor)
		/// </summary>
		public static readonly int CityWaresKey = "kriona.VikingVillages.merchantCityWares".GetStableHashCode();

		/// <summary>
		/// On either, whether it has come to the village's middle and introduced itself, where the other died, or zero
		/// while it lives, and whether it has mourned it
		/// </summary>
		public static readonly int ArrivedKey = "kriona.VikingVillages.merchantArrived".GetStableHashCode();
		public static readonly int PartnerDiedKey = "kriona.VikingVillages.merchantPartnerDied".GetStableHashCode();
		public static readonly int MournedKey = "kriona.VikingVillages.merchantMourned".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the link to the last merchant to visit, it and its guard by name, the biome they came
		/// from, and until when in ZNet time ticks the village talks about them
		/// </summary>
		public static readonly ZdoLink VisitLink = new ZdoLink("kriona.VikingVillages.merchantVisit");
		public static readonly int VisitNameKey = "kriona.VikingVillages.merchantVisitName".GetStableHashCode();
		public static readonly int VisitGuardKey = "kriona.VikingVillages.merchantVisitGuard".GetStableHashCode();
		public static readonly int VisitOriginKey = "kriona.VikingVillages.merchantVisitOrigin".GetStableHashCode();
		public static readonly int VisitUntilKey = "kriona.VikingVillages.merchantVisitUntil".GetStableHashCode();

		/// <summary>
		/// How likely a merchant is to be from the village's own biome, one harder or two harder - none harder than the
		/// Deep North, where the two harder ones are counted as the hardest there is
		/// </summary>
		internal const float SameBiomeChance = 0.5f;
		internal const float OneHarderChance = 0.25f;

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
		/// How far from players a cart left without its guard and merchant has to be before it's taken away, in meters,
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
		/// Picks the biome a merchant and its guard come from for a village - the village's own half the time, one harder a
		/// quarter and two harder a quarter, never past the hardest
		/// </summary>
		/// <param name="village">The village's biome</param>
		/// <param name="hardest">The hardest biome's index</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome</returns>
		internal static int PickBiome(int village, int hardest, float roll)
		{
			int harder = ((roll < SameBiomeChance) ? 0 : ((roll < SameBiomeChance + OneHarderChance) ? 1 : 2));
			return(Mathf.Clamp(village + harder, 0, Mathf.Max(0, hardest)));
		}

		/// <summary>
		/// How likely a merchant coming to a city is to come through its portal hub from an easier biome, when the hub has
		/// a joined portal to one
		/// </summary>
		internal const float CityPortalChance = 0.5f;

		/// <summary>
		/// Picks the biome a merchant and its guard come to a city from - CityPortalChance of the time one of the easier
		/// biomes the city's portal hub has a joined portal to, each as likely, coming through it, and otherwise one picked
		/// as for a village of the city's biome (see PickBiome), coming by the road
		/// </summary>
		/// <param name="city">The city's biome</param>
		/// <param name="hardest">The hardest biome's index</param>
		/// <param name="portals">The biomes the hub's joined portals lead to</param>
		/// <param name="portalRoll">A random number from 0 to 1, for whether it comes through a portal</param>
		/// <param name="roll">A random number from 0 to 1, for the biome</param>
		/// <returns>The biome</returns>
		internal static int PickCityBiome(int city, int hardest, List<int> portals, float portalRoll, float roll)
		{
			List<int> easier = portals.FindAll((int biome) => biome < city);
			if (easier.Count > 0 && portalRoll < CityPortalChance)
			{
				easier.Sort();
				return(Traveler.PickOf(easier, roll));
			}
			return(PickBiome(city, hardest, roll));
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
		/// Works out where the guard sets the cart down - at the village's edge, on the way it came in, a little inside the
		/// fence
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">The village's radius</param>
		/// <param name="from">Where the party came from</param>
		/// <param name="inside">How far inside the edge, in meters</param>
		/// <returns>The spot, at the middle's height</returns>
		internal static Vector3 EdgeSpot(Vector3 middle, float radius, Vector3 from, float inside)
		{
			Vector3 way = from - middle;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
			return(middle + way * Mathf.Max(0f, radius - inside));
		}

		/// <summary>
		/// Gives a merchant its wares for the village's biome - all its lists start with, by the game's stack sizes - and
		/// one copy of each map it sells there that's one copy a visit (see TraderMaps.IsOneCopy)
		/// </summary>
		/// <param name="zdo">The merchant's ZDO</param>
		/// <param name="biome">The village's biome, or at a city the wares' biome - the merchant's own when it comes
		/// through the city's portal hub from an easier biome, and otherwise the city's</param>
		/// <param name="city">Whether it's coming to a city, which it's stocked for instead (see
		/// TraderStock.CityLinesFor)</param>
		public static void Stock(ZDO zdo, int biome, bool city)
		{
			Dictionary<string, int> stock = new Dictionary<string, int>();
			zdo.Set(CityWaresKey, city);
			foreach (TraderStock.Line line in TraderStock.LinesFor(biome, ZombieLink.Active(), city))
			{
				ItemDrop.ItemData item = ItemData(line.Prefab);
				if (item == null)
				{
					continue;
				}
				stock[line.Prefab] = TraderStock.StartCount(line, item.m_shared.m_maxStackSize);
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
		/// Finds a viking's partner in its party, when it's loaded
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The partner, or null</returns>
		public static Character PartnerOf(ZDO zdo)
		{
			ZDO partner = PartnerZdoOf(zdo);
			GameObject found = ((partner != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(partner.m_uid) : null);
			return((found != null) ? found.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Finds the ZDO of a viking's partner in its party - the one it last found by its ID, loaded or not, or else
		/// one loaded here
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The partner's ZDO, or null</returns>
		public static ZDO PartnerZdoOf(ZDO zdo)
		{
			return(PartnerLink.Find(zdo, ZdoLink.LoadedCharacters()));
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
				return("it isn't loaded, " + Vector3.Distance(cart.GetPosition(), from).ToString("F0") + "m away at " + cart.GetPosition().ToString("F0"));
			}
			return("a player took it, at " + found.transform.position.ToString("F0"));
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
			ZDO zdo = cart.m_nview.GetZDO();
			return(CartGuardLink.IsSet(zdo) || CartMerchantLink.IsSet(zdo));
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
		/// Takes away the merchants' carts this client owns that have lost both their guard and their merchant, once no
		/// player is within CartGoneReach - one is lost when it isn't the one last found by its ID, isn't loaded here and
		/// isn't within CartGoneReach of the cart, loaded or not. A cart whose guard and merchant both died is no longer a
		/// merchant's (see LeaveCart), so it stays. Call it from the plugin's Update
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
				ZDO cartZdo = cart.m_nview.GetZDO();
				if (PullerOf(cartZdo, CartGuardLink, cart.transform.position) != null || PullerOf(cartZdo, CartMerchantLink, cart.transform.position) != null)
				{
					continue;
				}
				Plugin.Log.LogInfo("A trader's cart with no guard or trader left to pull it was taken away at " + cart.transform.position.ToString("F0"));
				cart.m_nview.Destroy();
			}
		}

		/// <summary>
		/// Finds one of the party a cart links to - the one last found by its ID, or else one within CartGoneReach of the
		/// cart, loaded or not
		/// </summary>
		/// <param name="cartZdo">The cart's ZDO</param>
		/// <param name="link">The link to the guard or the merchant</param>
		/// <param name="at">Where the cart is</param>
		/// <returns>The viking's ZDO, or null when it's lost</returns>
		private static ZDO PullerOf(ZDO cartZdo, ZdoLink link, Vector3 at)
		{
			return(link.Find(cartZdo, ZdoLink.LoadedCharacters()) ?? link.FindNear(cartZdo, at, CartGoneReach));
		}

		/// <summary>
		/// Leaves the party's cart where it stands once both of the party have died - an empty cart of the vikings', no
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
			ZDO cartZdo = cart.m_nview.GetZDO();
			CartGuardLink.Clear(cartZdo);
			CartMerchantLink.Clear(cartZdo);
			Plugin.Log.LogInfo("A trader's cart was left at " + cart.transform.position.ToString("F0") + " with both of the party dead");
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
			village.Zdo.Set(VisitGuardKey, ((guard != null) ? VikingNames.Get(guard) : ""));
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
		/// Tells the other of a party that one of them died, on the client that owns it, so it mourns and leaves (see
		/// VillageLife.ChooseMerchantJob) - or leaves the cart behind when the other died already (see LeaveCart) - and
		/// has the village stop talking about a merchant that died
		/// </summary>
		/// <param name="character">The viking that died</param>
		public static void OnDeath(Character character)
		{
			if (!InParty(character))
			{
				return;
			}
			ZDO zdo = character.m_nview.GetZDO();
			if (zdo.GetVec3(PartnerDiedKey, Vector3.zero) != Vector3.zero)
			{
				LeaveCart(zdo);
			}
			ZDO partner = PartnerZdoOf(zdo);
			if (partner != null)
			{
				Character loaded = PartnerOf(zdo);
				if (loaded != null && loaded.m_nview != null && loaded.m_nview.IsValid())
				{
					loaded.m_nview.InvokeRPC(PartnerDiedRpc, character.transform.position, VikingNames.Get(zdo));
				}
			}
			Plugin.Log.LogInfo("A " + ((zdo.GetInt(RoleKey, 0) == MerchantRole) ? "trader" : "trader's guard") + " died at " + character.transform.position.ToString("F0"));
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
		/// The RPC a party's viking is told by that its partner died, with where and its name
		/// </summary>
		public const string PartnerDiedRpc = "kri_vv_MerchantPartnerDied";
	}
}
