using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Wandering Trader event - an NPC viking merchant and the PC vikings who guard them, one of whom pulls their cart,
	/// come to a village in the morning, trade from its middle and leave in the afternoon (see Merchant, EVENTS.md and
	/// TRADER.md)
	/// </summary>
	internal static class MerchantEvent
	{
		/// <summary>
		/// The event's ID, for the console
		/// </summary>
		internal const string Id = "trader";

		/// <summary>
		/// The chance it happens on a day, and how many days its cooldown lasts
		/// </summary>
		internal const float Chance = 0.1f;
		internal const int CooldownDays = 6;

		/// <summary>
		/// The time of day the party arrives within - from just after dawn to about 8 in the morning
		/// </summary>
		internal const float ArriveFrom = 0.27f;
		internal const float ArriveUntil = 0.33f;

		/// <summary>
		/// The event, for villages of every biome
		/// </summary>
		public static readonly VillageEvent Event = new VillageEvent(Id, "Wandering Trader", Chance, CooldownDays, VikingGear.IndexOf(Heightmap.Biome.Meadows), VikingGear.IndexOf(Heightmap.Biome.DeepNorth), ArriveFrom, ArriveUntil, CanStart, Start)
		{
			City = new VillageEvent.CityEdition { Chance = CityChance, CooldownDays = CityCooldownDays, WindowStart = CityArriveFrom, WindowEnd = CityArriveUntil, Certain = SupplierDue }
		};

		/// <summary>
		/// Checks whether a merchant the city needs is due there today - at an Ashlands city one from the Mistlands every few
		/// days (see Merchant.SupplierDue), and at a Deep North city one from the Deep North while it's short of a crop (see
		/// DeepNorthSupplies.Short)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it is</returns>
		private static bool SupplierDue(Village village)
		{
			CityKind city = CityKind.BaseOf(village);
			if (city == CityKind.DeepNorth)
			{
				CityLedger ledger = CityLedger.LastCounted(village);
				return(ledger != null && DeepNorthSupplies.Short(ledger));
			}
			return(city == CityKind.Ashlands && EnvMan.instance != null && Merchant.SupplierDue(village.Zdo.GetLong(Merchant.SupplierDayKey, -1L), EnvMan.instance.GetDay()));
		}

		/// <summary>
		/// The city edition's chance a day, and its cooldown - counting the day one comes, so at most one comes a day, and
		/// the next can come the day after, once the one before has left that morning
		/// </summary>
		internal const float CityChance = 0.66f;
		internal const int CityCooldownDays = 1;

		/// <summary>
		/// The time of day the party arrives at a city within - from 9 to 11 in the morning, after the last party, which
		/// stayed the night, has left in the morning (see Traveler.LeaveAt), and before the city's travelers come at noon
		/// </summary>
		internal const float CityArriveFrom = 9f / 24f;
		internal const float CityArriveUntil = 11f / 24f;

		/// <summary>
		/// Checks whether a merchant can come to a village now - not while a raid is on it, nor while another merchant is
		/// at the city
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it can</returns>
		private static bool CanStart(Village village)
		{
			return(!VillageRaids.On(village) && (!village.IsCity() || !VillageLife.MerchantIn(village)));
		}

		/// <summary>
		/// Sends a merchant's party to a village, from a biome picked for it on the first try today and kept for every try
		/// until it comes (see VillageEvent.HeldOrigin) - picked again only once it can no longer come from there (see
		/// OriginOpen)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>False when none could come yet</returns>
		private static bool Start(Village village)
		{
			if (EnvMan.instance == null)
			{
				return(false);
			}
			long today = EnvMan.instance.GetDay();
			int held = Event.HeldOrigin(village, today);
			int origin = held;
			if (origin < 0 || !OriginOpen(village, origin))
			{
				origin = PickOrigin(village);
				Event.HoldOrigin(village, today, origin);
				if (TestLog.On)
				{
					bool byPortal = (village.IsCity() && Merchant.ThroughPortal(VillageCooking.BiomeAt(village.Farm), origin));
					Plugin.Log.LogInfo("A trader's party for " + VillageNames.Get(village) + " today is from " + Traveler.HomeName(origin) + (byPortal ? ", coming through the portal" : ", coming by the road") + ((held >= 0) ? ", in place of " + Traveler.HomeName(held) + ", whose portal isn't joined any more" : "") + " - kept until they come");
				}
			}
			if (!Send(village, origin, false))
			{
				return(false);
			}
			Event.ReleaseOrigin(village);
			return(true);
		}

		/// <summary>
		/// Picks the biome a merchant's party comes to a village from - on a day a city's supplier is due (see SupplierDue),
		/// the Mistlands at an Ashlands city and the Deep North at one there, and otherwise through its portal hub or by the
		/// road (see Merchant.PickCityBiome), and at a village as for its biome (see Merchant.PickBiome) - never one harder
		/// than the village's or city's
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The biome, by its index in VikingGear's tables</returns>
		private static int PickOrigin(Village village)
		{
			int biome = VillageCooking.BiomeAt(village.Farm);
			if (village.IsCity())
			{
				if (SupplierDue(village))
				{
					return((CityKind.BaseOf(village) == CityKind.DeepNorth) ? TraderStock.DeepNorth : TraderStock.Mistlands);
				}
				return(Merchant.PickCityBiome(biome, CityHub.JoinedBiomes(village), Random.value, Random.value));
			}
			return(Merchant.PickBiome(biome, Random.value));
		}

		/// <summary>
		/// Checks whether a merchant's party can still come to a village from a biome picked for it - always but at a city
		/// from a biome whose portal its hub no longer has joined (see Merchant.CityOriginOpen)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="origin">The biome, by its index in VikingGear's tables</param>
		/// <returns>True when it can</returns>
		private static bool OriginOpen(Village village, int origin)
		{
			return(!village.IsCity() || Merchant.CityOriginOpen(VillageCooking.BiomeAt(village.Farm), origin, CityHub.JoinedBiomes(village)));
		}

		/// <summary>
		/// Sends a merchant's party to a village - spawning its first guard, a PC viking, outside the farm's fence out of
		/// every player's sight the way a newcomer comes (see VillageRespawn.ReadyToArrive), pulling a cart set down behind
		/// it, and its merchant, an NPC viking, and its other guards beside it, all marked as travelers visiting the village
		/// with their roles - of the biome given, or one picked for the village, which says how many guards come (see
		/// MerchantParty.GuardsFrom). The merchant gets its wares by the village's biome (see
		/// Merchant.Stock), and they leave in the afternoon (see Merchant.LeaveAt) - or at a city, stocked for the city,
		/// they stay the night and leave the next morning, apart from the city's other guests (see
		/// Traveler.StaggeredLeave). A party coming to a city from an easier biome comes out of the city's portal hub to
		/// it, without a cart, stocked with its own biome's wares, and leaves through it (see Merchant.PickCityBiome) - but
		/// for an Ashlands city's suppliers, who come by the road (see Merchant.Supplies), noted on the city. Any of them may
		/// be a Dvergr in place of a viking, by the party's biome (see Merchant.PickDvergr) - the merchant an NPC Dvergr, a
		/// guard a PC Dvergr
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="origin">The biome they come from, by its index in VikingGear's tables, or -1 to pick one</param>
		/// <param name="now">Whether they come at once, sent from the console - from outside the fence nearest the player,
		/// in sight or not and whatever enemies are near (see VillageRespawn.ArriveNow), or out of a city's hub portal
		/// whatever is in front of it</param>
		/// <param name="dvergr">Which of them are Dvergr, sent from the console, or null to pick by the party's
		/// biome</param>
		/// <returns>False when none could come yet - with an enemy near, no spot to come from, or for a party from an
		/// easier biome than a city's, no joined portal to it</returns>
		internal static bool Send(Village village, int origin, bool now, Merchant.DvergrParty? dvergr = null)
		{
			int biome = VillageCooking.BiomeAt(village.Farm);
			if (origin < 0)
			{
				origin = PickOrigin(village);
			}
			if (ZNetScene.instance == null || ZNet.instance == null || EnvMan.instance == null)
			{
				return(false);
			}
			// A party from an easier biome than a city's comes out of the city's portal hub to it
			bool byPortal = (village.IsCity() && Merchant.ThroughPortal(biome, origin));
			Vector3 spot;
			string portalName = "";
			if (byPortal)
			{
				if (!CityHub.JoinedPortal(village, origin, out spot, out portalName))
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("A trader can't come through the portal to " + VillageNames.Get(village) + " yet - the portal from " + Traveler.HomeName(origin) + " isn't joined or loaded");
					}
					return(false);
				}
				// Only a raid or an enemy in front of the portal keeps them from coming out of it, as for a quest coming home
				if (!now && !VillageRespawn.ClearToComeInside(village, spot, out string blocked))
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("A trader can't come through the portal to " + VillageNames.Get(village) + " yet - " + blocked);
					}
					return(false);
				}
			}
			else if (now)
			{
				if (!VillageRespawn.ArriveNow(village, out spot, out bool _))
				{
					Plugin.Log.LogInfo("A trader can't come to " + VillageNames.Get(village) + " at once - there's no open ground in or around it to come from");
					return(false);
				}
			}
			else if (!VillageRespawn.ReadyToArrive(village, out spot, out bool _, out string why))
			{
				if (TestLog.On)
				{
					Plugin.Log.LogInfo("A trader can't come to " + VillageNames.Get(village) + " yet - " + why);
				}
				return(false);
			}
			Merchant.DvergrParty kinds = (dvergr ?? Merchant.PickDvergr(origin, Random.value, Random.value, Random.value, Random.value, Random.value, Random.value));
			List<GameObject> guardPrefabs = new List<GameObject>();
			for (int number = 0; number < MerchantParty.GuardsFrom(origin); number++)
			{
				guardPrefabs.Add(ZNetScene.instance.GetPrefab(kinds.Guards[number] ? VikingCore.PCDvergrPrefabHash : VikingCore.PCPrefabHash));
			}
			GameObject merchantPrefab = ZNetScene.instance.GetPrefab(kinds.Merchant ? VikingCore.NPCDvergrPrefabHash : VikingCore.NPCPrefabHash);
			if (merchantPrefab == null || guardPrefabs.Exists((GameObject prefab) => prefab == null))
			{
				return(false);
			}
			Vector3 inward = village.Middle - spot;
			inward.y = 0f;
			inward = ((inward.sqrMagnitude > 0.01f) ? inward.normalized : Vector3.forward);
			Quaternion facing = Quaternion.LookRotation(inward);
			// A city's merchant stays the night, leaving the next morning as a traveler does, apart from its other guests
			double leaveSeconds = (village.IsCity() ? Traveler.LeaveAt(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec, Random.Range(Traveler.StayMinHours, Traveler.StayMaxHours)) : Merchant.LeaveAt(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec));
			long leaveAt = Traveler.StaggeredLeave(village, (long)(leaveSeconds * System.TimeSpan.TicksPerSecond));
			ZDO merchant = Spawn(merchantPrefab, StartSpot(spot, inward, MerchantParty.MerchantNumber), facing, village, origin, Merchant.MerchantRole, leaveAt);
			List<ZDO> guards = new List<ZDO>();
			for (int number = 0; number < guardPrefabs.Count; number++)
			{
				guards.Add(Spawn(guardPrefabs[number], StartSpot(spot, inward, number), facing, village, origin, Merchant.GuardRole, leaveAt));
			}
			MerchantParty.Link(merchant, guards);
			bool supplier = (village.IsCity() && Merchant.Supplies(biome, origin));
			if (supplier)
			{
				village.Zdo.Set(Merchant.SupplierDayKey, (long)EnvMan.instance.GetDay());
			}
			Merchant.Stock(merchant, ((byPortal || supplier) ? origin : biome), (village.IsCity() ? CityKind.BaseOf(village) : null));
			if (byPortal)
			{
				merchant.Set(Traveler.PortalKey, spot);
				foreach (ZDO guard in guards)
				{
					guard.Set(Traveler.PortalKey, spot);
				}
			}
			string dvergrOnes = PartyLog(kinds, merchant, guards);
			string who = " with " + guards.Count + ((guards.Count == 1) ? " guard" : " guards") + dvergrOnes;
			string count = ((dvergrOnes.Length > 0) ? "Wandering Trader (Dvergr)" : "Wandering Trader");
			if (byPortal)
			{
				TestLog.Count("Events", count);
				Plugin.Log.LogInfo("A trader's party from " + Traveler.HomeName(origin) + who + " came to " + VillageNames.Get(village) + " at " + Coords.Of(spot) + ", through the portal from " + portalName);
				return(true);
			}
			Vagon cart = VillageCarts.SpawnFree(spot - inward * 2.5f, facing);
			if (cart != null)
			{
				MerchantParty.LinkCart(cart.m_nview.GetZDO(), merchant, guards);
			}
			TestLog.Count("Events", count);
			Plugin.Log.LogInfo("A trader's party from " + Traveler.HomeName(origin) + who + " came to " + VillageNames.Get(village) + " at " + Coords.Of(spot) + ((cart != null) ? ", pulling a cart" : ""));
			return(true);
		}

		/// <summary>
		/// Finds where one of a party starts - beside its first guard (see MerchantParty.StartAside), or where the first
		/// guard does when there's no ground to stand on there
		/// </summary>
		/// <param name="spot">Where the first guard starts</param>
		/// <param name="inward">The way to the village's middle, one meter long and flat</param>
		/// <param name="number">The one's number in the party</param>
		/// <returns>The spot</returns>
		private static Vector3 StartSpot(Vector3 spot, Vector3 inward, int number)
		{
			float aside = MerchantParty.StartAside(number);
			if (aside == 0f || Pathfinding.instance == null || !NavmeshPoints.FindValidPoint(out Vector3 valid, spot + Vector3.Cross(Vector3.up, inward) * aside, 2f, Pathfinding.AgentType.Humanoid))
			{
				return(spot);
			}
			return(valid);
		}

		/// <summary>
		/// Describes which of a party are Dvergr, for the log
		/// </summary>
		/// <param name="kinds">Which of them are Dvergr</param>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <param name="guards">The guards' ZDOs, by number</param>
		/// <returns>The description, like " (Dvergr trader Hróðný as Hildir)", or "" when none is</returns>
		private static string PartyLog(Merchant.DvergrParty kinds, ZDO merchant, List<ZDO> guards)
		{
			List<string> parts = new List<string>();
			if (kinds.Merchant)
			{
				parts.Add("Dvergr trader " + VikingNames.Get(merchant) + " as " + PCDvergrModel.For(merchant.GetInt(PCDvergr.Key, 0)).Prefab);
			}
			for (int number = 0; number < guards.Count; number++)
			{
				if (kinds.Guards[number])
				{
					parts.Add("Dvergr guard " + VikingNames.Get(guards[number]));
				}
			}
			return((parts.Count > 0) ? " (" + string.Join(", ", parts) + ")" : "");
		}

		/// <summary>
		/// Spawns one of a merchant's party, marked as a traveler visiting the village with its role, of its biome, and
		/// leaving when the party does - with its food already traded, since it trades no food
		/// </summary>
		/// <param name="prefab">The viking's prefab</param>
		/// <param name="at">Where it starts</param>
		/// <param name="facing">Which way it faces</param>
		/// <param name="village">The village</param>
		/// <param name="origin">The biome it comes from</param>
		/// <param name="role">Its role (see Merchant.GuardRole and MerchantRole)</param>
		/// <param name="leaveAt">When it leaves, in ZNet time ticks</param>
		/// <returns>Its ZDO</returns>
		private static ZDO Spawn(GameObject prefab, Vector3 at, Quaternion facing, Village village, int origin, int role, long leaveAt)
		{
			GameObject instance = Object.Instantiate(prefab, at, facing);
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
			ZDO zdo = instance.GetComponent<ZNetView>().GetZDO();
			zdo.Set(Traveler.HostKey, village.Farm);
			zdo.Set(Traveler.OriginKey, origin);
			zdo.Set(Traveler.LeaveAtKey, leaveAt);
			zdo.Set(Traveler.TradedKey, true);
			zdo.Set(Merchant.RoleKey, role);
			return(zdo);
		}
	}
}
