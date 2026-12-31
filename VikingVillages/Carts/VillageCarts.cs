using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps track of each village's cart - the one parked beside a house, or on open ground when no house has room for
	/// it (see FindSpot), when the village is generated, or built by its
	/// vikings - noting it on the village's generator, and working out what it's up to for the vikings (see
	/// VillageLife.FindCartWork): whether it's home, standing loaded outside the village to fetch back, out of reach,
	/// or missing - destroyed, or gone a game day - to build again. A Meadows or Ashlands village keeps none
	/// </summary>
	/// <remarks>
	/// Each cart notes its village's farm, and the village links to its own cart (see ZdoLink), so a cart of the
	/// village's that isn't the one it links to - an old one that turned up again after the village built another, or
	/// one whose viking died on the road nearby (see AdoptAbandoned) - is emptied and taken down. The link finds the
	/// cart again after the world loads, when the game gives every ZDO a new ID. A cart this client doesn't know, where
	/// it was last seen is loaded, was destroyed; one where it isn't loaded is only out of reach
	/// </remarks>
	internal static class VillageCarts
	{
		/// <summary>
		/// The cart's prefab
		/// </summary>
		internal const string CartPrefab = "Cart";

		/// <summary>
		/// On a farm's generator, the link to its village's cart, where it was last seen, and since when in ZNet time
		/// ticks it has been out of reach, or 0 while it isn't
		/// </summary>
		private static readonly ZdoLink CartLink = new ZdoLink("kriona.VikingVillages.villageCart");
		private static readonly int SeenKey = "kriona.VikingVillages.villageCartSeen".GetStableHashCode();
		private static readonly int AwaySinceKey = "kriona.VikingVillages.villageCartAwaySince".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, that its village has been given its cart as it was generated, which happens once
		/// </summary>
		internal static readonly int PlacedKey = "kriona.VikingVillages.villageCartPlaced".GetStableHashCode();

		/// <summary>
		/// On a cart, the farm of the village it belongs to, and whether it came to its village with what it holds still
		/// to be put away
		/// </summary>
		internal static readonly int VillageKey = "kriona.VikingVillages.cartVillage".GetStableHashCode();
		internal static readonly int UnloadKey = "kriona.VikingVillages.cartUnload".GetStableHashCode();

		/// <summary>
		/// On a cart, that the vikings put it up - from nothing, like their boats, so it drops nothing it's built from
		/// when it breaks (see VikingCartDropPatch), and a player only pulls it with no viking near enough to see, which
		/// makes it theirs (see Claim)
		/// </summary>
		private static readonly int VikingKey = "kriona.VikingVillages.vikingCart".GetStableHashCode();

		/// <summary>
		/// On a cart, the index of the hardest biome what it holds may come from, which keeps it shut to players in an
		/// easier one (see VikingVehicles.IsShut)
		/// </summary>
		private static readonly int BiomeKey = "kriona.VikingVillages.cartBiome".GetStableHashCode();

		/// <summary>
		/// On a cart a viking took along on the road, that the viking has died or gone on without it, so a village near it
		/// takes it on (see AdoptAbandoned)
		/// </summary>
		private static readonly int AbandonedKey = "kriona.VikingVillages.cartAbandoned".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, until when in ZNet time ticks its village's cart is out on a quest, or 0 while it isn't -
		/// once that's past without it coming home, it's lost, and the vikings build another
		/// </summary>
		private static readonly int OnQuestUntilKey = "kriona.VikingVillages.villageCartOnQuestUntil".GetStableHashCode();

		/// <summary>
		/// How long past when its quest was due a cart that hasn't come home with it counts as lost, in seconds
		/// </summary>
		private const float QuestGrace = 1800f;

		/// <summary>
		/// Seconds between looks at each village's cart, and how long a village has to have been loaded before a cart
		/// it doesn't know counts as destroyed, so its ZDO has had time to arrive
		/// </summary>
		private const float CheckInterval = 5f;
		private const float SettleTime = 30f;

		/// <summary>
		/// How far a parked cart keeps from a house's walls, and from every door and doorstep, past its own half
		/// length, how far the ground under it can rise, how far along the wall from its middle it's tried, and how far
		/// above the ground it's put down, in meters
		/// </summary>
		private const float WallGap = 0.6f;
		private const float DoorClearance = 2.5f;
		private const float Flatness = 0.5f;
		private static readonly float[] Shifts = { 0f, 2f, -2f, 4f, -4f };
		private const float Lift = 0.1f;

		/// <summary>
		/// What a village's cart is up to - its state, the cart when it's loaded, the village's empty old carts loaded here
		/// to take down, and its carts with things still in them to put away - its own standing in the village, or old
		/// ones wherever they're loaded (see CartRules.WorkFor)
		/// </summary>
		internal class Status
		{
			public CartRules.CartState State;
			public Vagon Cart;
			public ZDOID Id;
			public readonly List<Vagon> Extras = new List<Vagon>();
			public readonly List<Vagon> Unload = new List<Vagon>();
		}

		/// <summary>
		/// Each loaded village's cart, by its generator, as last looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, Status> statuses = new Dictionary<ZDOID, Status>();

		/// <summary>
		/// When each village was first seen loaded, in Time.time seconds, by its generator
		/// </summary>
		private static readonly Dictionary<ZDOID, float> loadedSince = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When the carts are next looked at, in Time.time seconds
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Forgets which villages were seen loaded and their carts as last looked at, so each village loaded is given
		/// SettleTime again before its cart is counted missing - for when the mod is turned off, as the villages load and
		/// unload unseen until it's back on
		/// </summary>
		public static void ForgetLoaded()
		{
			statuses.Clear();
			loadedSince.Clear();
			nextCheck = 0f;
		}

		/// <summary>
		/// Until when each village, by its generator, isn't given a cart again after no room was found for one, in
		/// Time.time seconds, and how long that lasts
		/// </summary>
		private static readonly Dictionary<ZDOID, float> noRoomUntil = new Dictionary<ZDOID, float>();
		private const float NoRoomWait = 600f;

		/// <summary>
		/// Notes that no room was found for a village's cart, so its vikings don't try to build one again for a while
		/// </summary>
		/// <param name="village">The village</param>
		public static void NoteNoRoom(Village village)
		{
			noRoomUntil[village.Zdo.m_uid] = Time.time + NoRoomWait;
		}

		/// <summary>
		/// Checks whether a village's vikings may try building its cart - not for a while after no room was found for one
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they may</returns>
		public static bool MayBuild(Village village)
		{
			return(!noRoomUntil.TryGetValue(village.Zdo.m_uid, out float until) || Time.time >= until);
		}

		/// <summary>
		/// Looks at the cart of each loaded village every CheckInterval seconds
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNetScene.instance == null || ZDOMan.instance == null || ZNet.instance == null || ZoneSystem.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			AdoptAbandoned();
			HashSet<ZDOID> seen = new HashSet<ZDOID>();
			foreach (Village village in Village.Loaded())
			{
				if (village == null || village.Zdo == null)
				{
					continue;
				}
				ZDOID id = village.Zdo.m_uid;
				seen.Add(id);
				if (!loadedSince.ContainsKey(id))
				{
					loadedSince[id] = Time.time;
				}
				statuses[id] = Check(village);
			}
			foreach (ZDOID gone in new List<ZDOID>(statuses.Keys))
			{
				if (!seen.Contains(gone))
				{
					statuses.Remove(gone);
					loadedSince.Remove(gone);
				}
			}
		}

		/// <summary>
		/// Finds what a village's cart is up to, as last looked at
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What it's up to</returns>
		public static Status Of(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new Status { State = CartRules.CartState.None });
			}
			if (!statuses.TryGetValue(village.Zdo.m_uid, out Status status))
			{
				status = Check(village);
				statuses[village.Zdo.m_uid] = status;
			}
			return(status);
		}

		/// <summary>
		/// Looks at a village's cart again at once, after it was built or taken down
		/// </summary>
		/// <param name="village">The village</param>
		public static void Refresh(Village village)
		{
			if (village != null && village.Zdo != null)
			{
				statuses[village.Zdo.m_uid] = Check(village);
			}
		}

		/// <summary>
		/// Checks whether a village keeps a cart (see CartRules.Allowed)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		public static bool Allowed(Village village)
		{
			return(village != null && CartRules.Allowed(VillageCooking.VillageBiome(village)));
		}

		/// <summary>
		/// Notes a cart the vikings put up as theirs (see VikingKey)
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		public static void MarkViking(ZDO cart)
		{
			cart.Set(VikingKey, true);
		}

		/// <summary>
		/// Notes the hardest biome what a cart holds may come from (see BiomeKey)
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <param name="biome">The biome's index</param>
		public static void NoteBiome(ZDO cart, int biome)
		{
			cart.Set(BiomeKey, biome);
		}

		/// <summary>
		/// Gets the hardest biome what a cart holds may come from (see BiomeKey)
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <returns>The biome's index</returns>
		public static int BiomeOf(ZDO cart)
		{
			return(cart.GetInt(BiomeKey, 0));
		}

		/// <summary>
		/// Checks whether the vikings put a cart up (see VikingKey)
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when they did</returns>
		public static bool IsVikingCart(Vagon cart)
		{
			return(cart != null && cart.m_nview != null && cart.m_nview.IsValid() && cart.m_nview.GetZDO().GetBool(VikingKey));
		}

		/// <summary>
		/// Makes a cart of the vikings' a player's, as they take it with no viking near (see VikingVehicles) - a cart like
		/// any they built from then on, no village's, which the vikings leave alone, and which drops what it's built of
		/// when it breaks. Its village, once it sees the cart isn't its own, builds another (see Check)
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <param name="player">Who takes it</param>
		public static void Claim(Vagon cart, Player player)
		{
			ZNetView view = cart.m_nview;
			if (view == null || !view.IsValid())
			{
				return;
			}
			view.ClaimOwnership();
			ZDO zdo = view.GetZDO();
			zdo.Set(VikingKey, false);
			zdo.Set(VillageKey, Vector3.zero);
			zdo.Set(UnloadKey, false);
			zdo.Set(AbandonedKey, false);
			VikingVehicles.SetCreator(cart.GetComponent<Piece>(), player);
			Plugin.Log.LogInfo("Cart: " + player.GetPlayerName() + " took a Vikings' cart at " + Coords.Of(cart.transform.position));
		}

		/// <summary>
		/// Marks a vikings' cart as left behind by the viking that took it along on the road, no village's until one near
		/// it takes it on (see AdoptAbandoned), whether or not the cart is loaded - never one a player took
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		public static void Abandon(ZDO cart)
		{
			if (!cart.GetBool(VikingKey))
			{
				return;
			}
			if (!cart.IsOwner())
			{
				cart.SetOwner(ZDOMan.GetSessionID());
			}
			cart.Set(VillageKey, Vector3.zero);
			cart.Set(AbandonedKey, true);
			Plugin.Log.LogInfo("Cart: a cart was left behind on the road at " + Coords.Of(cart.GetPosition()));
		}

		/// <summary>
		/// Has each cart left behind on the road (see Abandon) taken on by the village it stands in or near (see
		/// Village.Find), on the client that owns the village - but not one in a ward, or by a city, one out of reach of
		/// the Farm Guards who look after its carts
		/// </summary>
		private static void AdoptAbandoned()
		{
			foreach (Vagon cart in new List<Vagon>(Vagon.m_instances))
			{
				if (!IsVikingCart(cart) || !cart.m_nview.GetZDO().GetBool(AbandonedKey) || cart.IsAttached())
				{
					continue;
				}
				Vector3 at = cart.transform.position;
				Village village = Village.Find(at);
				if (village == null || !village.IsOwner() || VillageLife.Warded(at) || !CityRange.Allows(village, CityProfessions.Profession.FarmGuard, at))
				{
					continue;
				}
				if (!cart.m_nview.IsOwner())
				{
					cart.m_nview.ClaimOwnership();
				}
				cart.m_container.Load();
				Adopt(village, cart);
				Plugin.Log.LogInfo("Cart: the village at " + Coords.Of(village.Farm) + " took on a cart left behind on the road at " + Coords.Of(at));
			}
		}

		/// <summary>
		/// Checks whether a point is in a village, or in one of its houses
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool Inside(Village village, Vector3 point)
		{
			return(village.Contains(point) || village.InHouse(point, 0.5f));
		}

		/// <summary>
		/// How near the way through a city's gate a cart's origin still has it standing in the way, in meters - about half
		/// its width - and how much farther from a stake wall's gates one is parked than it has to stand to be out of
		/// their way
		/// </summary>
		private const float GateMargin = 1f;

		/// <summary>
		/// Checks whether a cart at a point is home - in the village, and in a city inside its walls, but not in a gateway
		/// of a city or a stake wall, where it would block the way
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">Where the cart stands</param>
		/// <returns>True when it is</returns>
		internal static bool IsHome(Village village, Vector3 point)
		{
			return(Inside(village, point) && InWalls(village, point) && !CityGates.BlocksGate(village, point, GateMargin) && !VillageStakeWall.BlocksGate(village, point, 0f));
		}

		/// <summary>
		/// Checks whether a cart at a point stands inside a city's walls - a city's zones reach out over its farms and the
		/// wild ground beside its walls. IsHome and Fits both go by it, so a cart fetched home is always parked where it
		/// counts as home
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="origin">Where the cart's origin stands</param>
		/// <returns>True when it does, or for a village that isn't a city or when its plan can't be made</returns>
		private static bool InWalls(Village village, Vector3 origin)
		{
			return(!village.IsCity() || CityBuilder.PlanOf(village.Zdo) == null || CityBounds.Inside(village, origin));
		}

		/// <summary>
		/// Checks whether a cart belongs to a village
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		public static bool IsVillageCart(ZDO cart, Village village)
		{
			if (cart == null || village == null)
			{
				return(false);
			}
			Vector3 farm = cart.GetVec3(VillageKey, Vector3.zero);
			return(farm != Vector3.zero && Utils.DistanceXZ(farm, village.Farm) < 1f);
		}

		/// <summary>
		/// Works out what a village's cart is up to - finding its cart by its link, adopting a cart of its own loaded here
		/// when it has none noted, and on the client that keeps track of the village, noting where its cart was last
		/// seen and since when it has been out of reach, and forgetting it once it counts as missing
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What it's up to</returns>
		private static Status Check(Village village)
		{
			Status status = new Status();
			bool allowed = Allowed(village);
			bool owner = village.IsOwner();
			bool recorded = CartLink.IsSet(village.Zdo);
			ZDO noted = CartLink.Find(village.Zdo, LoadedCarts());
			ZDOID id = ((noted != null) ? noted.m_uid : ZDOID.None);
			if (owner && noted != null && !IsVillageCart(noted, village))
			{
				Plugin.Log.LogInfo("Cart: the cart of the village at " + Coords.Of(village.Farm) + " was taken by a player");
				Forget(village);
				id = ZDOID.None;
				recorded = false;
				noted = null;
			}
			foreach (Vagon cart in Vagon.m_instances)
			{
				ZDO zdo = ((cart != null && cart.m_nview != null && cart.m_nview.IsValid()) ? cart.m_nview.GetZDO() : null);
				if (zdo == null || !IsVillageCart(zdo, village))
				{
					continue;
				}
				if (!recorded && allowed && owner)
				{
					Record(village, zdo);
					id = zdo.m_uid;
					noted = zdo;
					recorded = true;
				}
				if (recorded && zdo.m_uid == id)
				{
					status.Cart = cart;
				}
				// A cart just loaded reads empty until its container has read what it holds
				cart.m_container.Load();
				bool holds = HoldsAnything(cart);
				bool unload = zdo.GetBool(UnloadKey);
				if (unload && !holds)
				{
					zdo.Set(UnloadKey, false);
				}
				// Until the village's owner has noted one as its own, any of its carts may be the one
				bool own = (status.Cart == cart || (!recorded && allowed));
				bool atHome = IsHome(village, cart.transform.position);
				bool brought = (!own && !atHome && VillageLife.BroughtAlong(zdo));
				CartRules.CartWork work = CartRules.WorkFor(own, atHome, holds, unload, cart.IsAttached(), brought);
				if (work == CartRules.CartWork.Unload)
				{
					status.Unload.Add(cart);
				}
				else if (work == CartRules.CartWork.TakeDown)
				{
					status.Extras.Add(cart);
				}
			}
			status.Id = id;
			ZDO known = (recorded ? noted : null);
			Vector3 seen = village.Zdo.GetVec3(SeenKey, Vector3.zero);
			bool settled = (loadedSince.TryGetValue(village.Zdo.m_uid, out float since) && Time.time - since >= SettleTime);
			bool lastSeenLoaded = (settled && recorded && known == null && ZoneSystem.instance != null && ZoneSystem.instance.IsZoneLoaded(seen));
			bool loaded = (status.Cart != null);
			Vector3 position = (loaded ? status.Cart.transform.position : ((known != null) ? known.GetPosition() : seen));
			if (owner && known != null)
			{
				village.Zdo.Set(SeenKey, position);
			}
			double awaySeconds = 0;
			if (recorded && !loaded)
			{
				long awaySince = village.Zdo.GetLong(AwaySinceKey, 0L);
				if (awaySince == 0L && owner)
				{
					awaySince = NetTime.Now();
					village.Zdo.Set(AwaySinceKey, awaySince);
				}
				awaySeconds = ((awaySince > 0L) ? (NetTime.Now() - awaySince) / (double)System.TimeSpan.TicksPerSecond : 0);
			}
			else if (owner && village.Zdo.GetLong(AwaySinceKey, 0L) != 0L)
			{
				village.Zdo.Set(AwaySinceKey, 0L);
			}
			bool inside = (loaded && IsHome(village, position));
			double day = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800.0);
			long questUntil = village.Zdo.GetLong(OnQuestUntilKey, 0L);
			bool onQuest = (questUntil > 0L && NetTime.Now() < questUntil);
			if (questUntil > 0L && !onQuest && owner)
			{
				Plugin.Log.LogInfo("Cart: the cart of the village at " + Coords.Of(village.Farm) + " never came home from its quest");
				village.Zdo.Set(OnQuestUntilKey, 0L);
			}
			status.State = CartRules.Decide(allowed, onQuest, recorded, known != null, lastSeenLoaded, loaded, inside, awaySeconds, day);
			if (status.State == CartRules.CartState.Missing && recorded && owner)
			{
				Plugin.Log.LogInfo("Cart: the village at " + Coords.Of(village.Farm) + " has lost its cart, last seen at " + Coords.Of(seen) + " - " + ((known == null) ? "destroyed" : "gone " + (awaySeconds / 60.0).ToString("F0") + " minutes"));
				Forget(village);
				status.Id = ZDOID.None;
				status.Cart = null;
			}
			return(status);
		}

		/// <summary>
		/// Lists the ZDOs of the carts loaded here, for the links to carts to look through (see ZdoLink.Find)
		/// </summary>
		/// <returns>The ZDOs</returns>
		internal static IEnumerable<ZDO> LoadedCarts()
		{
			foreach (Vagon cart in Vagon.m_instances)
			{
				if (cart != null && cart.m_nview != null && cart.m_nview.IsValid())
				{
					yield return cart.m_nview.GetZDO();
				}
			}
		}

		/// <summary>
		/// Notes a cart as a village's own
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="cart">The cart's ZDO</param>
		private static void Record(Village village, ZDO cart)
		{
			CartLink.Set(village.Zdo, cart);
			village.Zdo.Set(SeenKey, cart.GetPosition());
			village.Zdo.Set(AwaySinceKey, 0L);
		}

		/// <summary>
		/// Forgets a village's cart, so its vikings build another - and the old one, should it turn up again, is taken
		/// down
		/// </summary>
		/// <param name="village">The village</param>
		private static void Forget(Village village)
		{
			CartLink.Clear(village.Zdo);
			village.Zdo.Set(AwaySinceKey, 0L);
		}

		/// <summary>
		/// Checks whether a cart holds anything
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>True when it does</returns>
		public static bool HoldsAnything(Vagon cart)
		{
			return(cart != null && cart.m_container != null && cart.m_container.GetInventory() != null && cart.m_container.GetInventory().NrOfItems() > 0);
		}

		/// <summary>
		/// Counts the slots a cart has, from the game's own cart
		/// </summary>
		/// <returns>The slots, or 0 when the game has no cart</returns>
		public static int Slots()
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(CartPrefab) : null);
			Vagon cart = ((prefab != null) ? prefab.GetComponent<Vagon>() : null);
			Container container = ((cart != null) ? cart.m_container : null);
			return((container != null) ? container.m_width * container.m_height : 0);
		}

		/// <summary>
		/// Checks whether a quest can take the village's cart along - when it keeps one, and the cart stands empty at home,
		/// or beside a city where its Farm Guards don't go to fetch it (see CartRules.QuestTakes)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it can</returns>
		public static bool AtHome(Village village)
		{
			Status status = Of(village);
			if (status.Cart == null || HoldsAnything(status.Cart))
			{
				return(false);
			}
			Vector3 at = status.Cart.transform.position;
			return(CartRules.QuestTakes(status.State, Inside(village, at), CityRange.Allows(village, CityProfessions.Profession.FarmGuard, at)));
		}

		/// <summary>
		/// Takes a village's cart out of the world as it leaves on a quest with the viking pulling it - it isn't missing
		/// while the quest is out, and comes home with it (see Return), or counts as lost once QuestGrace has passed
		/// since the quest was due
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="cart">The cart, owned by this client</param>
		/// <param name="due">When the quest is due back, in ZNet time ticks</param>
		public static void LeaveWithQuest(Village village, Vagon cart, long due)
		{
			village.Zdo.Set(OnQuestUntilKey, due + NetTime.Ticks(QuestGrace));
			if (cart.m_nview != null && cart.m_nview.IsValid() && CartLink.Points(village.Zdo, cart.m_nview.GetZDO()))
			{
				Forget(village);
			}
			CartHitch.Unhitch(cart);
			// Nothing drops, as it isn't broken - it goes along
			if (cart.m_nview != null && cart.m_nview.IsValid())
			{
				cart.m_nview.ClaimOwnership();
				cart.m_nview.Destroy();
			}
			Plugin.Log.LogInfo("Cart: the cart of the village at " + Coords.Of(village.Farm) + " went out on a quest");
			Refresh(village);
		}

		/// <summary>
		/// Brings a village's cart back into the world with a quest's viking - set down behind it, holding what the quest
		/// brought home in it, marked to be put away - as the village's own when it has none, or else as an old one,
		/// taken down once it's emptied
		/// </summary>
		/// <param name="village">The village the viking comes home to</param>
		/// <param name="puller">The viking</param>
		/// <param name="load">What the cart holds, each item and how many</param>
		/// <returns>The cart, or null when the game has none</returns>
		public static Vagon Return(Village village, Humanoid puller, List<KeyValuePair<string, int>> load)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(CartPrefab) : null);
			if (prefab == null)
			{
				return(null);
			}
			Vector3 behind = -puller.transform.forward;
			Vector3 spot = puller.transform.position + behind * 2.5f;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot) + 0.3f;
			GameObject made = Object.Instantiate(prefab, spot, Quaternion.LookRotation(puller.transform.forward));
			ZNetView view = made.GetComponent<ZNetView>();
			Vagon cart = made.GetComponent<Vagon>();
			if (view == null || !view.IsValid() || cart == null)
			{
				return(null);
			}
			MarkViking(view.GetZDO());
			view.GetZDO().Set(VillageKey, village.Farm);
			view.GetZDO().Set(UnloadKey, true);
			NoteBiome(view.GetZDO(), VillageCooking.VillageBiome(village));
			WearNTear wear = made.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Inventory inventory = cart.m_container.GetInventory();
			foreach (KeyValuePair<string, int> entry in load)
			{
				int left = entry.Value;
				GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(entry.Key) : null);
				ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
				int maxStack = ((drop != null) ? Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize) : 1);
				while (left > 0 && drop != null)
				{
					int stack = Mathf.Min(left, maxStack);
					if (inventory.AddItem(entry.Key, stack, 1, 0, 0L, "", false) == null)
					{
						TestLog.Count("Left behind on quests", entry.Key, left);
						break;
					}
					TestLog.Count("Brought home from quests", entry.Key, stack);
					FoodLedger.In(village, "brought home from quests", entry.Key, stack);
					if (GoldLedger.IsCoins(entry.Key))
					{
						GoldLedger.In(village, "earned on quests", "in a quest's cart", stack);
					}
					left -= stack;
				}
			}
			village.Zdo.Set(OnQuestUntilKey, 0L);
			if (!CartLink.IsSet(village.Zdo) && Allowed(village))
			{
				Record(village, view.GetZDO());
			}
			CartHitch.Hitch(cart, puller, behind);
			Plugin.Log.LogInfo("Cart: the cart of the village at " + Coords.Of(village.Farm) + " came home from a quest with " + load.Count + " kinds of loot");
			Refresh(village);
			return(cart);
		}

		/// <summary>
		/// Makes a cart that came to a village one of its own - marked to have what it holds put away, and noted as the
		/// village's cart when the village keeps one and has none, or else an old one, taken down once it's emptied. What
		/// it holds from biomes harder than the village's is left behind (see LeftBehind)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="cart">The cart</param>
		public static void Adopt(Village village, Vagon cart)
		{
			LeftBehind.Empty(cart, village);
			ZDO zdo = cart.m_nview.GetZDO();
			zdo.Set(VillageKey, village.Farm);
			zdo.Set(UnloadKey, HoldsAnything(cart));
			zdo.Set(AbandonedKey, false);
			NoteBiome(zdo, VillageCooking.VillageBiome(village));
			if (!CartLink.IsSet(village.Zdo) && village.Zdo.GetLong(OnQuestUntilKey, 0L) == 0L && Allowed(village))
			{
				Record(village, zdo);
			}
			Refresh(village);
		}

		/// <summary>
		/// Parks a cart in a village as it's generated (see FindSpot), once, when it keeps one - its vikings build any
		/// later one themselves
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void PlaceGenerated(Village village)
		{
			if (village.Zdo.GetBool(PlacedKey))
			{
				return;
			}
			village.Zdo.Set(PlacedKey, true);
			if (!Allowed(village))
			{
				return;
			}
			if (!FindSpot(village, village.Farm, null, out Vector3 spot, out Quaternion rotation))
			{
				Plugin.Log.LogWarning("Cart: found no room for a cart anywhere in the village at " + Coords.Of(village.Farm));
				return;
			}
			Spawn(village, spot, rotation);
		}

		/// <summary>
		/// Puts up a cart for a village, noting it as the village's own
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where it stands, on the ground</param>
		/// <param name="rotation">Which way it faces</param>
		/// <returns>The cart, or null when the game has none</returns>
		public static Vagon Spawn(Village village, Vector3 spot, Quaternion rotation)
		{
			Vagon made = SpawnFree(spot, rotation);
			if (made == null)
			{
				return(null);
			}
			ZNetView view = made.m_nview;
			view.GetZDO().Set(VillageKey, village.Farm);
			NoteBiome(view.GetZDO(), VillageCooking.VillageBiome(village));
			Record(village, view.GetZDO());
			Plugin.Log.LogInfo("Cart: put up the cart of the village at " + Coords.Of(village.Farm) + " at " + Coords.Of(spot, "F1"));
			Refresh(village);
			return(made);
		}

		/// <summary>
		/// Puts up a cart the vikings built (see VikingKey) that no village owns - for a village, or a merchant's guard to
		/// pull (see Merchant)
		/// </summary>
		/// <param name="spot">Where it stands, on the ground</param>
		/// <param name="rotation">Which way it faces</param>
		/// <returns>The cart, or null when the game has none</returns>
		public static Vagon SpawnFree(Vector3 spot, Quaternion rotation)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(CartPrefab) : null);
			if (prefab == null)
			{
				return(null);
			}
			GameObject made = Object.Instantiate(prefab, spot + Vector3.up * Lift, rotation);
			ZNetView view = made.GetComponent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			MarkViking(view.GetZDO());
			WearNTear wear = made.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			return(made.GetComponent<Vagon>());
		}

		/// <summary>
		/// Finds where a village's cart is parked - outside beside a house of its core, nearest a point first: on the side
		/// opposite its door, or else to the door's left or right, never the side the door is on, keeping clear of every
		/// door and doorstep in the village, on fairly flat ground with nothing in the way, inside the village and away
		/// from the fire - off painted ground like a path where it can, or else on it. When no house has room, like on a
		/// hillside, or the village has no house of its own, like one a player started, it's parked at the open spot
		/// nearest the point that fits, turned along the slope there where it can (see CartRules.Headings). In a test run
		/// or debug mode, why each side of each house and the open ground had no room is written to the log
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="near">The point</param>
		/// <param name="ignore">A cart that's in the way of nothing, since it's the one being parked, or null</param>
		/// <param name="spot">Set to where the cart's origin stands, on the ground</param>
		/// <param name="rotation">Set to which way it faces - along the house's wall, or on open ground along the slope</param>
		/// <returns>False when there's no room anywhere</returns>
		public static bool FindSpot(Village village, Vector3 near, Vagon ignore, out Vector3 spot, out Quaternion rotation)
		{
			spot = Vector3.zero;
			rotation = Quaternion.identity;
			if (!VillageFurnishing.Footprint(CartPrefab, out Bounds size))
			{
				return(false);
			}
			bool log = (TestLog.On || Player.m_debugMode);
			List<Vector2> doors = DoorPoints(village);
			List<VillagePaths.House> houses = village.Houses.FindAll((VillagePaths.House house) => village.IsCore(house));
			houses.Sort((VillagePaths.House a, VillagePaths.House b) => Utils.DistanceXZ(a.Center, near).CompareTo(Utils.DistanceXZ(b.Center, near)));
			List<List<CartRules.SpotMisses>> houseMisses = new List<List<CartRules.SpotMisses>>();
			Collider[] own = ((ignore != null) ? ignore.GetComponentsInChildren<Collider>() : new Collider[0]);
			SetEnabled(own, false);
			try
			{
				for (int pass = 0; pass < 2; pass++)
				{
					foreach (VillagePaths.House house in houses)
					{
						// Only the pass that takes painted ground too is counted, since it's the one whose misses keep the cart away
						List<CartRules.SpotMisses> sides = ((log && pass == 1) ? new List<CartRules.SpotMisses>() : null);
						if (BesideHouse(village, house, size, doors, pass == 1, sides, out spot, out rotation))
						{
							return(true);
						}
						if (sides != null)
						{
							houseMisses.Add(sides);
						}
					}
				}
				if (log)
				{
					for (int i = 0; i < houseMisses.Count; i++)
					{
						Plugin.Log.LogInfo("Cart room: no room beside the house at " + Coords.Of(houses[i].Center) + " of the village at " + Coords.Of(village.Farm) + " - " + string.Join("; ", houseMisses[i].ConvertAll((CartRules.SpotMisses side) => side.Describe())));
					}
				}
				float flatYaw = Random.Range(0f, 360f);
				CartRules.SpotMisses openMisses = (log ? new CartRules.SpotMisses("open ground") : null);
				System.Predicate<Vector3> fits = (Vector3 point) => FitsAnyHeading(village, point, flatYaw, size, doors, openMisses, out Quaternion _, out float _);
				// The spot found is the nearest of those that fit, so it's checked again for which way it faces there
				if (village.OpenSpotNear(near, out Vector3 open, fits) && FitsAnyHeading(village, open, flatYaw, size, doors, null, out Quaternion turned, out float found))
				{
					spot = new Vector3(open.x, found, open.z);
					rotation = turned;
					if (log && houses.Count > 0)
					{
						Vector3 facing = turned * Vector3.forward;
						Plugin.Log.LogInfo("Cart room: the village at " + Coords.Of(village.Farm) + " has no room for its cart beside any house, so it goes on open ground at " + Coords.Of(spot, "F1") + ", facing " + CartRules.Compass(new Vector2(facing.x, facing.z)));
					}
					return(true);
				}
				if (log)
				{
					Plugin.Log.LogInfo("Cart room: no open ground for the cart of the village at " + Coords.Of(village.Farm) + " near " + Coords.Of(near) + " - " + ((openMisses.Tried > 0) ? openMisses.Describe() : "no open ground a viking can reach found"));
				}
				return(false);
			}
			finally
			{
				SetEnabled(own, true);
			}
		}

		/// <summary>
		/// How far to either side of a spot the ground is looked at to find how it slopes there, in meters
		/// </summary>
		private const float SlopeStep = 1f;

		/// <summary>
		/// Checks whether a cart fits at a spot on open ground away from the houses, facing any of the ways
		/// CartRules.Headings gives for the slope there, on painted ground or off it (see Fits)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="origin">Where the cart's origin would stand</param>
		/// <param name="flatYaw">The heading tried first on flat ground, in degrees</param>
		/// <param name="size">Its size, around its origin</param>
		/// <param name="doors">Every door and doorstep in the village, seen from above</param>
		/// <param name="misses">Counts why it didn't fit each way tried, or null</param>
		/// <param name="rotation">Set to the first way it fits facing</param>
		/// <param name="ground">Set to the highest ground under it</param>
		/// <returns>True when it fits any way</returns>
		private static bool FitsAnyHeading(Village village, Vector3 origin, float flatYaw, Bounds size, List<Vector2> doors, CartRules.SpotMisses misses, out Quaternion rotation, out float ground)
		{
			float east = ZoneSystem.instance.GetGroundHeight(origin + Vector3.right * SlopeStep);
			float west = ZoneSystem.instance.GetGroundHeight(origin - Vector3.right * SlopeStep);
			float north = ZoneSystem.instance.GetGroundHeight(origin + Vector3.forward * SlopeStep);
			float south = ZoneSystem.instance.GetGroundHeight(origin - Vector3.forward * SlopeStep);
			Vector2 rise = new Vector2((east - west) / (2f * SlopeStep), (north - south) / (2f * SlopeStep));
			foreach (float yaw in CartRules.Headings(rise, flatYaw))
			{
				rotation = Quaternion.Euler(0f, yaw, 0f);
				if (Fits(village, origin, rotation, size, doors, true, misses, out ground))
				{
					return(true);
				}
			}
			rotation = Quaternion.identity;
			ground = origin.y;
			return(false);
		}

		/// <summary>
		/// Turns a cart's colliders off or on, so it isn't in the way of the spot it's parked in
		/// </summary>
		/// <param name="colliders">The colliders</param>
		/// <param name="enabled">True to turn them on</param>
		private static void SetEnabled(Collider[] colliders, bool enabled)
		{
			foreach (Collider collider in colliders)
			{
				if (collider != null)
				{
					collider.enabled = enabled;
				}
			}
			if (colliders.Length > 0)
			{
				Physics.SyncTransforms();
			}
		}

		/// <summary>
		/// Finds a spot for a cart beside a house - along each side not facing its door, in the order CartRules.Sides
		/// gives, trying along the wall from its middle out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <param name="size">The cart's size, around its origin</param>
		/// <param name="doors">Every door and doorstep in the village, seen from above</param>
		/// <param name="painted">True when painted ground like a path is fine</param>
		/// <param name="sides">Added to with why the cart didn't fit along each side tried, or null</param>
		/// <param name="spot">Set to where the cart's origin stands, on the ground</param>
		/// <param name="rotation">Set to which way it faces</param>
		/// <returns>False when no side has room</returns>
		private static bool BesideHouse(Village village, VillagePaths.House house, Bounds size, List<Vector2> doors, bool painted, List<CartRules.SpotMisses> sides, out Vector3 spot, out Quaternion rotation)
		{
			spot = Vector3.zero;
			rotation = Quaternion.identity;
			Vector2 front = Vector2.zero;
			foreach (Vector3 door in Village.Doors(house))
			{
				front += new Vector2(door.x - house.Center.x, door.z - house.Center.z);
			}
			float distance = CartRules.SideDistance(house.HalfSize, WallGap, size.extents.x);
			foreach (Vector2 side in CartRules.Sides(front, Random.value < 0.5f))
			{
				Vector3 outward = new Vector3(side.x, 0f, side.y);
				Vector3 along = new Vector3(-side.y, 0f, side.x);
				Quaternion turned = Quaternion.LookRotation(along);
				Vector3 middle = house.Center + outward * distance;
				CartRules.SpotMisses misses = null;
				if (sides != null)
				{
					misses = new CartRules.SpotMisses(CartRules.Compass(side) + " side");
					sides.Add(misses);
				}
				foreach (float shift in Shifts)
				{
					Vector3 center = middle + along * shift;
					// The cart's own middle may be off its origin, so its origin is put where its middle comes out there
					Vector3 origin = center - turned * new Vector3(size.center.x, 0f, size.center.z);
					if (Fits(village, origin, turned, size, doors, painted, misses, out float ground))
					{
						spot = new Vector3(origin.x, ground, origin.z);
						rotation = turned;
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a cart fits at a spot - inside the village, and a city's walls (see InWalls), clear of every door
		/// and doorstep and the way through a city's or a stake wall's gates, away from the fire's flames, on open ground (see
		/// VillageFurnishing.OpenGround)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="origin">Where the cart's origin would stand</param>
		/// <param name="rotation">Which way it would face</param>
		/// <param name="size">Its size, around its origin</param>
		/// <param name="doors">Every door and doorstep in the village, seen from above</param>
		/// <param name="painted">True when painted ground like a path is fine</param>
		/// <param name="misses">Counts why it didn't fit, or null</param>
		/// <param name="ground">Set to the highest ground under it</param>
		/// <returns>True when it fits</returns>
		private static bool Fits(Village village, Vector3 origin, Quaternion rotation, Bounds size, List<Vector2> doors, bool painted, CartRules.SpotMisses misses, out float ground)
		{
			ground = origin.y;
			Vector3 center = origin + rotation * size.center;
			Vector2 flat = new Vector2(center.x, center.z);
			float reach = DoorClearance + Mathf.Max(size.extents.x, size.extents.z);
			CartRules.SpotMiss? miss = null;
			if (!village.Contains(center) || !InWalls(village, origin))
			{
				miss = CartRules.SpotMiss.Outside;
			}
			else if (CartRules.BlocksDoor(flat, doors, reach) || CityGates.BlocksGate(village, new Vector3(center.x, origin.y, center.z), reach) || VillageStakeWall.BlocksGate(village, origin, GateMargin))
			{
				miss = CartRules.SpotMiss.Door;
			}
			else if (Village.NearFlames(center))
			{
				miss = CartRules.SpotMiss.Flames;
			}
			if (miss != null)
			{
				if (misses != null)
				{
					misses.Note(miss.Value);
				}
				return(false);
			}
			if (VillageFurnishing.OpenGround(village, origin, rotation, size, Flatness, painted, out ground, out VillageFurnishing.GroundCheck check))
			{
				return(true);
			}
			if (misses != null)
			{
				misses.NoteGround(check.InHouse, check.Rise, Flatness, check.Painted && !painted, check.Clearable, check.Blockers);
			}
			return(false);
		}

		/// <summary>
		/// Lists every door and doorstep of a village's houses, seen from above
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The points</returns>
		internal static List<Vector2> DoorPoints(Village village)
		{
			List<Vector2> points = new List<Vector2>();
			foreach (VillagePaths.House house in village.Houses)
			{
				foreach (Vector3 door in Village.Doors(house))
				{
					points.Add(new Vector2(door.x, door.z));
				}
				foreach (Vector3 step in Village.Doorsteps(house))
				{
					points.Add(new Vector2(step.x, step.z));
				}
			}
			return(points);
		}

		/// <summary>
		/// Describes a village's cart for the debug hover text of its fire
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break, or "" for a village that keeps none</returns>
		public static string Describe(Village village)
		{
			Status status = Of(village);
			if (status.State == CartRules.CartState.None)
			{
				return("");
			}
			string where = ((status.Cart != null) ? " at " + Coords.Of(status.Cart.transform.position) : "");
			string extras = ((status.Extras.Count > 0) ? ", " + status.Extras.Count + " old to take down" : "");
			string unload = ((status.Unload.Count > 0) ? ", " + status.Unload.Count + " to empty" : "");
			return("Cart: " + status.State.ToString().ToLowerInvariant() + where + extras + unload + "\n");
		}
	}
}
