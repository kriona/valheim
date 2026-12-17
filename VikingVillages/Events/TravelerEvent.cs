using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Traveling Viking event - a Viking from a biome at least three harder than the village's comes by in the
	/// latter half of the day, stays the night by the fire and sets off again the next morning (see Traveler and
	/// EVENTS.md)
	/// </summary>
	internal static class TravelerEvent
	{
		/// <summary>
		/// The event's ID, for the console
		/// </summary>
		internal const string Id = "traveler";

		/// <summary>
		/// The chance it happens on a day, and how many days its cooldown lasts
		/// </summary>
		internal const float Chance = 0.1f;
		internal const int CooldownDays = 6;

		/// <summary>
		/// The time of day the traveler arrives within - from noon to two game hours before dusk, so they come in daylight
		/// </summary>
		internal const float ArriveFrom = 0.5f;
		internal const float ArriveUntil = VillageLife.DuskStart - 2f / 24f;

		/// <summary>
		/// The city edition's chance a day, rolled CityRolls times a day with no cooldown, so a city can have two
		/// travelers at once (see Traveler.CityMost)
		/// </summary>
		internal const float CityChance = 0.66f;
		internal const int CityRolls = 2;

		/// <summary>
		/// The event, for villages of the Meadows through the Plains, and its city edition
		/// </summary>
		public static readonly VillageEvent Event = new VillageEvent(Id, "Traveling Viking", Chance, CooldownDays, VikingGear.IndexOf(Heightmap.Biome.Meadows), VikingGear.IndexOf(Heightmap.Biome.Plains), ArriveFrom, ArriveUntil, CanStart, Start)
		{
			City = new VillageEvent.CityEdition { Chance = CityChance, CooldownDays = 0, Rolls = CityRolls }
		};

		/// <summary>
		/// Checks whether a traveler can arrive at a village now - not while a raid is on it, nor at a city that already
		/// has Traveler.CityMost
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they can</returns>
		private static bool CanStart(Village village)
		{
			return(!VillageRaids.On(village) && (!village.IsCity() || Traveler.VisitingNow(village).Count < Traveler.CityMost));
		}

		/// <summary>
		/// Sends a traveler to a village, from a biome picked at random on the first try today and kept for every try until
		/// they come (see VillageEvent.HeldOrigin) - picked again only once they can no longer come from there (see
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
				if (TestLog.On && origin >= 0)
				{
					bool byPortal = (village.IsCity() && origin < VillageCooking.BiomeAt(village.Farm));
					Plugin.Log.LogInfo("A traveler for " + VillageNames.Get(village) + " today is from " + Traveler.HomeName(origin) + (byPortal ? ", coming through the portal" : ", coming by the road") + ((held >= 0) ? ", in place of " + Traveler.HomeName(held) + ", whose portal isn't joined any more or who has a traveler there already" : "") + " - kept until they come");
				}
			}
			if (!Send(village, origin, false, false, false))
			{
				return(false);
			}
			Event.ReleaseOrigin(village);
			return(true);
		}

		/// <summary>
		/// Picks the biome a traveler comes to a village from - at a city any of those it can come from (see CityOrigins),
		/// and at a village one at least Traveler.BiomeGap harder than its own (see Traveler.PickOrigin)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The biome, by its index in VikingGear's tables, or -1 when there's none</returns>
		private static int PickOrigin(Village village)
		{
			if (village.IsCity())
			{
				return(Traveler.PickOf(CityOrigins(village), Random.value));
			}
			return(Traveler.PickOrigin(VillageCooking.BiomeAt(village.Farm), VikingGear.Biomes.Length - 1, Random.value));
		}

		/// <summary>
		/// Lists the biomes a traveler to a city can come from now - by the road, or through a joined portal of its hub,
		/// but not those its travelers already there come from (see Traveler.CityOriginBiomes)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The biomes, easiest first</returns>
		private static List<int> CityOrigins(Village village)
		{
			List<int> present = Traveler.VisitingNow(village).ConvertAll((ZDO other) => other.GetInt(Traveler.OriginKey, -1));
			return(Traveler.CityOriginBiomes(VillageCooking.BiomeAt(village.Farm), VikingGear.Biomes.Length - 1, CityHub.JoinedBiomes(village), present));
		}

		/// <summary>
		/// Checks whether a traveler can still come to a village from a biome picked for them - always but at a city, from
		/// a biome whose portal its hub no longer has joined or that a traveler there already comes from (see
		/// CityOrigins)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="origin">The biome, by its index in VikingGear's tables</param>
		/// <returns>True when they can</returns>
		private static bool OriginOpen(Village village, int origin)
		{
			return(!village.IsCity() || CityOrigins(village).Contains(origin));
		}

		/// <summary>
		/// Sends a traveler to a village - spawning a PC viking marked as a traveler outside the farm's fence, out of every
		/// player's sight, the way a newcomer comes (see VillageRespawn.ReadyToArrive), to walk in - from a biome at least
		/// Traveler.BiomeGap harder than the village's, picked at random among them, or the one given. It comes from one
		/// village and goes to another (see TravelerPlaces), maybe bringing an animal of its biome (see TravelerPets) - one
		/// flown in on a valkyrie starting farther out (see TravelerPets.FlightPlan) - and leaves the morning after it
		/// arrives, a while after the vikings wake (see Traveler.LeaveAt). A traveler to a city comes from any biome but
		/// the city's that none of its travelers there comes from (see Traveler.CityOriginBiomes) - one from an easier
		/// biome out of the hub's portal to it, coming from the village on its other side and going home there - and
		/// leaves at least EventRules.ArrivalGap apart from them. One from the Mistlands or the Ashlands is now and then one
		/// of the game's Dvergr of that biome instead (see Traveler.DvergrComes and SpawnDvergr)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1 to pick one</param>
		/// <param name="pet">Whether it always brings its biome's animal, when its biome has one (see TravelerPets.Pick)</param>
		/// <param name="dvergr">Whether it's always one of the game's Dvergr, when its biome has them</param>
		/// <param name="now">Whether it comes at once, sent from the console - from outside the fence nearest the player,
		/// in sight or not and whatever enemies are near (see VillageRespawn.ArriveNow), or out of a city's hub portal
		/// whatever is in front of it</param>
		/// <returns>False when none could come yet - with an enemy near, no spot to come from, or no biome hard enough</returns>
		internal static bool Send(Village village, int origin, bool pet, bool dvergr, bool now)
		{
			int biome = VillageCooking.BiomeAt(village.Farm);
			if (origin < 0)
			{
				origin = PickOrigin(village);
			}
			if (origin < 0 || ZNetScene.instance == null || ZNet.instance == null || EnvMan.instance == null)
			{
				return(false);
			}
			// A traveler to a city from an easier biome comes out of the hub's portal to it, from the village on its other side
			Vector3 spot;
			bool outside;
			string portalName = "";
			bool byPortal = (village.IsCity() && origin < biome);
			if (byPortal)
			{
				outside = false;
				if (!CityHub.JoinedPortal(village, origin, out spot, out portalName))
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("A traveler can't come through the portal to " + VillageNames.Get(village) + " yet - the portal from " + Traveler.HomeName(origin) + " isn't joined or loaded");
					}
					return(false);
				}
				// Only a raid or an enemy in front of the portal keeps them from coming out of it, as for a quest coming home
				if (!now && !VillageRespawn.ClearToComeInside(village, spot, out string blocked))
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("A traveler can't come through the portal to " + VillageNames.Get(village) + " yet - " + blocked);
					}
					return(false);
				}
			}
			else if (now)
			{
				if (!VillageRespawn.ArriveNow(village, out spot, out outside))
				{
					Plugin.Log.LogInfo("A traveler can't come to " + VillageNames.Get(village) + " at once - there's no open ground in or around it to come from");
					return(false);
				}
			}
			else if (!VillageRespawn.ReadyToArrive(village, out spot, out outside, out string why))
			{
				if (TestLog.On)
				{
					Plugin.Log.LogInfo("A traveler can't come to " + VillageNames.Get(village) + " yet - " + why);
				}
				return(false);
			}
			// One by the road from the Mistlands or the Ashlands is now and then one of the game's Dvergr of that biome
			bool asDvergr = (!byPortal && Traveler.DvergrHome(origin) && (dvergr || Traveler.DvergrComes(origin, Random.value)));
			GameObject prefab = (asDvergr ? ZNetScene.instance.GetPrefab(Traveler.DvergrPrefab(origin, Random.value, Random.value)) : ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash));
			if (prefab == null)
			{
				return(false);
			}
			// One flown in on a valkyrie starts farther out, and she lands them at the village's edge
			TravelerPets.Kind animal = TravelerPets.Pick(origin, pet);
			Vector3 from = spot;
			Vector3 petSpot = spot;
			if (animal != null && animal.Flies)
			{
				TravelerPets.FlightPlan(village, spot, out from, out petSpot);
			}
			GameObject instance = Object.Instantiate(prefab, from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
			ZDO zdo = instance.GetComponent<ZNetView>().GetZDO();
			double leaveAt = Traveler.LeaveAt(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec, Random.Range(Traveler.StayMinHours, Traveler.StayMaxHours));
			// A city's guests leave apart, as they arrive
			long leaveTicks = Traveler.StaggeredLeave(village, (long)(leaveAt * System.TimeSpan.TicksPerSecond));
			string fromName;
			string toName;
			if (byPortal)
			{
				// One through a portal comes from the village on its other side, and goes home there
				fromName = portalName;
				toName = portalName;
				zdo.Set(Traveler.PortalKey, spot);
			}
			else
			{
				TravelerPlaces.PickPair(TravelerPlaces.Candidates(VillageNames.Typed(village)), Random.value, Random.value, out fromName, out toName);
			}
			zdo.Set(Traveler.HostKey, village.Farm);
			zdo.Set(Traveler.OriginKey, origin);
			zdo.Set(Traveler.LeaveAtKey, leaveTicks);
			zdo.Set(Traveler.FromKey, fromName);
			zdo.Set(Traveler.ToKey, toName);
			if (asDvergr)
			{
				SpawnDvergr(instance, zdo, village, origin, leaveTicks, spot);
			}
			else
			{
				zdo.Set(VillageLife.ArrivingKey, outside);
			}
			TravelerPlaces.AskFolk(zdo);
			TravelerPets.Bring(zdo, animal, from, petSpot, village);
			TestLog.Count("Events", asDvergr ? "Traveling Viking (Dvergr)" : "Traveling Viking");
			Plugin.Log.LogInfo("A traveler from " + Traveler.HomeName(origin) + (asDvergr ? " (" + Utils.GetPrefabName(instance) + " " + DvergrNames.Get(zdo) + ")" : "") + " came to " + VillageNames.Get(village) + " at " + Coords.Of(from) + (byPortal ? ", through the portal from " + fromName : ", from " + fromName + " on the way to " + toName));
			return(true);
		}

		/// <summary>
		/// Makes a traveler just spawned as one of the game's Dvergr live a Dvergr envoy's life - marked as one of an envoy
		/// of one, from its biome, leaving when it leaves, keeping to the village's middle while the game's AI has it
		/// wander - which runs its traveler's or wandering trader's day (see EnvoyLife), and gives it its name at once, for
		/// the village to talk of it by (see DvergrNames)
		/// </summary>
		/// <param name="instance">The Dvergr's game object</param>
		/// <param name="zdo">Its ZDO, owned by this client</param>
		/// <param name="village">The village it visits</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables</param>
		/// <param name="leaveAt">When it leaves, in ZNet time ticks</param>
		/// <param name="spot">Where it came in from</param>
		internal static void SpawnDvergr(GameObject instance, ZDO zdo, Village village, int origin, long leaveAt, Vector3 spot)
		{
			zdo.Set(Envoy.HostKey, village.Farm);
			zdo.Set(Envoy.RoleKey, DvergrNames.IsMagePrefab(Utils.GetPrefabName(instance)) ? Envoy.MageRole : Envoy.RogueRole);
			zdo.Set(Envoy.IndexKey, 0);
			zdo.Set(Envoy.LeaveAtKey, leaveAt);
			zdo.Set(Envoy.FromKey, spot);
			zdo.Set(Envoy.BiomeKey, origin);
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint(village.Middle);
			}
			DvergrNames.GiveName(instance.GetComponent<Character>());
			EnvoyLife.Attach(instance);
		}
	}
}
