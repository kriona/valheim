using System.Collections.Generic;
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
		/// Sends a traveler to a village, from a biome picked at random (see Send)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>False when none could come yet</returns>
		private static bool Start(Village village)
		{
			return(Send(village, -1, false));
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
		/// leaves at least EventRules.ArrivalGap apart from them
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="origin">The biome it comes from, by its index in VikingGear's tables, or -1 to pick one</param>
		/// <param name="pet">Whether it always brings its biome's animal, when its biome has one (see TravelerPets.Pick)</param>
		/// <returns>False when none could come yet - with an enemy near, no spot to come from, or no biome hard enough</returns>
		internal static bool Send(Village village, int origin, bool pet)
		{
			int biome = VillageCooking.BiomeAt(village.Farm);
			List<ZDO> visiting = (village.IsCity() ? Traveler.VisitingNow(village) : new List<ZDO>());
			if (origin < 0)
			{
				if (village.IsCity())
				{
					List<int> present = visiting.ConvertAll((ZDO other) => other.GetInt(Traveler.OriginKey, -1));
					origin = Traveler.PickOf(Traveler.CityOriginBiomes(biome, VikingGear.Biomes.Length - 1, CityHub.JoinedBiomes(village), present), Random.value);
				}
				else
				{
					origin = Traveler.PickOrigin(biome, VikingGear.Biomes.Length - 1, Random.value);
				}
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
				if (!VillageRespawn.ClearToComeInside(village, spot, out string blocked))
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("A traveler can't come through the portal to " + VillageNames.Get(village) + " yet - " + blocked);
					}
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
			GameObject prefab = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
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
			zdo.Set(VillageLife.ArrivingKey, outside);
			TravelerPlaces.AskFolk(zdo);
			TravelerPets.Bring(zdo, animal, from, petSpot, village);
			TestLog.Count("Events", "Traveling Viking");
			Plugin.Log.LogInfo("A traveler from " + Traveler.HomeName(origin) + " came to " + VillageNames.Get(village) + " at " + from.ToString("F0") + (byPortal ? ", through the portal from " + fromName : ", from " + fromName + " on the way to " + toName));
			return(true);
		}
	}
}
