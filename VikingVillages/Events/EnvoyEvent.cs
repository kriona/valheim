using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Dvergr Envoy event - two Dvergr rogues, a Dvergr mage and one or two Dvergr vikings come to a Mistlands
	/// village, or three of the Ashlands' Dvergr rogues and one or two Dvergr vikings to an Ashlands village, in the
	/// morning, and leave in the afternoon (see Envoy, EnvoyLife and EVENTS.md)
	/// </summary>
	internal static class EnvoyEvent
	{
		/// <summary>
		/// The event's ID, for the console
		/// </summary>
		internal const string Id = "envoy";

		/// <summary>
		/// The chance it happens on a day, and how many days its cooldown lasts
		/// </summary>
		internal const float Chance = 0.1f;
		internal const int CooldownDays = 6;

		/// <summary>
		/// The time of day the envoy arrives within - from just after dawn to about 8 in the morning
		/// </summary>
		internal const float ArriveFrom = 0.27f;
		internal const float ArriveUntil = 0.33f;

		/// <summary>
		/// How far apart the envoy starts, around the spot it comes in from, in meters
		/// </summary>
		private const float Spread = 2f;

		/// <summary>
		/// The event, for Mistlands and Ashlands villages
		/// </summary>
		public static readonly VillageEvent Event = new VillageEvent(Id, "Dvergr Envoy", Chance, CooldownDays, VikingGear.IndexOf(Heightmap.Biome.Mistlands), VikingGear.IndexOf(Heightmap.Biome.AshLands), ArriveFrom, ArriveUntil, CanStart, Send)
		{
			City = new VillageEvent.CityEdition { Chance = Chance, CooldownDays = CooldownDays }
		};

		/// <summary>
		/// Checks whether an envoy can come to a village now - not while a raid is on it, nor on a day a city celebrates
		/// (see CityCelebration.Holiday)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it can</returns>
		private static bool CanStart(Village village)
		{
			return(!VillageRaids.On(village) && !CityCelebration.Holiday(CityCelebration.Of(village)));
		}

		/// <summary>
		/// Sends an envoy to a village - its Dvergr vikings, mage and rogues, or the Ashlands' rogues without a mage to an
		/// Ashlands village (see Envoy.HomeIndex), spawned together outside the farm's fence out of every player's sight,
		/// the way a newcomer comes (see VillageRespawn.ReadyToArrive), each marked as one of the envoy visiting the
		/// village, leaving in the afternoon (see Envoy.LeaveAt). A city gets Envoy.CityRoles - each mage of a kind picked
		/// for it, the Jarl's first one at 2 stars - each marked with what it does there (see Envoy.CityTaskOf), coming
		/// from the end of the first gate's farm path, in sight or not (see CityGateRoad), and leaving apart from the
		/// city's other guests (see Traveler.StaggeredLeave)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>False when none could come yet - with an enemy near or no spot to come from</returns>
		internal static bool Send(Village village)
		{
			if (ZNetScene.instance == null || ZNet.instance == null || EnvMan.instance == null)
			{
				return(false);
			}
			Vector3 spot;
			string why;
			bool ready = (CityGateRoad(village, out spot) ? VillageRespawn.ReadyToArriveAt(village, spot, out why) : VillageRespawn.ReadyToArrive(village, out spot, out bool _, out why));
			if (!ready)
			{
				if (TestLog.On)
				{
					Plugin.Log.LogInfo("A Dvergr envoy can't come to " + VillageNames.Get(village) + " yet - " + why);
				}
				return(false);
			}
			int home = Envoy.HomeIndex(VillageCooking.BiomeAt(village.Farm));
			bool ashlands = (home == VikingGear.IndexOf(Heightmap.Biome.AshLands));
			GameObject vikingPrefab = ZNetScene.instance.GetPrefab(VikingCore.DvergrPrefabHash);
			GameObject roguePrefab = ZNetScene.instance.GetPrefab(ashlands ? Envoy.AshlandsRoguePrefab : Envoy.RoguePrefab);
			GameObject magePrefab = (ashlands ? null : ZNetScene.instance.GetPrefab(Envoy.MagePrefabs[Envoy.PickIndex(Envoy.MagePrefabs.Length, Random.value)]));
			if (vikingPrefab == null || roguePrefab == null || (magePrefab == null && !ashlands))
			{
				Plugin.Log.LogWarning("A Dvergr envoy can't come to " + VillageNames.Get(village) + " - the game is missing one of its prefabs");
				return(false);
			}
			Vector3 inward = village.Middle - spot;
			inward.y = 0f;
			inward = ((inward.sqrMagnitude > 0.01f) ? inward.normalized : Vector3.forward);
			Quaternion facing = Quaternion.LookRotation(inward);
			// A city's envoy leaves apart from its other guests, as they arrive
			long leaveAt = Traveler.StaggeredLeave(village, (long)(Envoy.LeaveAt(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec) * System.TimeSpan.TicksPerSecond));
			bool city = village.IsCity();
			List<int> roles = (city ? Envoy.CityRoles(Envoy.VikingCount(Random.value)) : Envoy.Roles(Envoy.VikingCount(Random.value), ashlands));
			for (int i = 0; i < roles.Count; i++)
			{
				// A city's mages are each of a kind picked for them
				GameObject mage = ((city && roles[i] == Envoy.MageRole) ? ZNetScene.instance.GetPrefab(Envoy.MagePrefabs[Envoy.PickIndex(Envoy.MagePrefabs.Length, Random.value)]) : magePrefab);
				GameObject prefab = ((roles[i] == Envoy.VikingRole) ? vikingPrefab : ((roles[i] == Envoy.MageRole) ? (mage ?? magePrefab) : roguePrefab));
				Character member = Spawn(prefab, Near(spot, i, roles.Count), facing, village, roles[i], i, leaveAt, spot, home);
				if (city && member != null)
				{
					member.m_nview.GetZDO().Set(Envoy.CityTaskKey, Envoy.CityTaskOf(roles, i));
					if (Envoy.CityTwoStar(roles, i))
					{
						member.SetLevel(Envoy.TwoStarLevel);
					}
				}
			}
			Envoy.NoteVisit(village, leaveAt);
			TestLog.Count("Events", "Dvergr Envoy");
			Plugin.Log.LogInfo("A Dvergr envoy of " + roles.Count + " (" + roles.FindAll((int role) => role == Envoy.VikingRole).Count + " Dvergr vikings, " + ((magePrefab != null) ? magePrefab.name : "no mage") + ", " + roguePrefab.name + " rogues) came to " + VillageNames.Get(village) + " at " + spot.ToString("F0"));
			return(true);
		}

		/// <summary>
		/// Finds where a city's envoy comes from - the far end of the stone path out through the farm outside the city's
		/// first gate, where the Jarl waits for it (see VillageLife.EnvoyGateSpot), so it walks in along the road past them
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot, on the farm's ground</param>
		/// <returns>False when the village isn't a city, or its plan has no farm outside a gate</returns>
		private static bool CityGateRoad(Village village, out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = (village.IsCity() ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || plan.Walls.Gates.Length == 0 || plan.Farms.Count == 0)
			{
				return(false);
			}
			// The farms are laid out one for each of the first gates, in the gates' order
			CityFarms.Farm farm = plan.Farms[0];
			Vector2 end = CityRoads.FarmPathEnd(farm);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			spot = new Vector3(anchor.x + end.x, level + farm.LevelAt(end), anchor.z + end.y);
			return(true);
		}

		/// <summary>
		/// Works out where one of the envoy starts - in a small ring around the spot it comes in from, on ground a
		/// creature can stand on when there's some near
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="index">Its place in the envoy</param>
		/// <param name="count">How many come</param>
		/// <returns>Where it starts</returns>
		private static Vector3 Near(Vector3 spot, int index, int count)
		{
			Vector3 at = ((index == 0) ? spot : Envoy.RingSpot(spot, spot + Vector3.forward, index - 1, count - 1, Spread));
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, at, 2f, Pathfinding.AgentType.Humanoid))
			{
				at = valid;
			}
			return(at);
		}

		/// <summary>
		/// Spawns one of the envoy, marked with the village it visits, what it is, its place in the envoy, when the envoy
		/// leaves, where it came in from and the biome it comes from - a Dvergr viking with a background picked for it,
		/// rolled for that biome as it loads (see VikingCore.GenerateDvergr) - keeping to the village's middle while the
		/// game's AI has it wander, and starts its life in the village (see EnvoyLife)
		/// </summary>
		/// <param name="prefab">Its prefab</param>
		/// <param name="at">Where it starts</param>
		/// <param name="facing">Which way it faces</param>
		/// <param name="village">The village</param>
		/// <param name="role">What it is (see Envoy.RogueRole, MageRole and VikingRole)</param>
		/// <param name="index">Its place in the envoy</param>
		/// <param name="leaveAt">When the envoy leaves, in ZNet time ticks</param>
		/// <param name="from">Where the envoy came in from</param>
		/// <param name="home">The index of the biome it comes from (see Envoy.HomeIndex)</param>
		/// <returns>The creature, or null when it couldn't be marked</returns>
		private static Character Spawn(GameObject prefab, Vector3 at, Quaternion facing, Village village, int role, int index, long leaveAt, Vector3 from, int home)
		{
			GameObject instance = Object.Instantiate(prefab, at, facing);
			ZNetView nview = instance.GetComponent<ZNetView>();
			ZDO zdo = ((nview != null) ? nview.GetZDO() : null);
			if (zdo == null)
			{
				return(null);
			}
			zdo.Set(Envoy.HostKey, village.Farm);
			zdo.Set(Envoy.RoleKey, role);
			zdo.Set(Envoy.IndexKey, index);
			zdo.Set(Envoy.LeaveAtKey, leaveAt);
			zdo.Set(Envoy.FromKey, from);
			zdo.Set(Envoy.BiomeKey, home);
			if (role == Envoy.VikingRole)
			{
				zdo.Set(Envoy.BackgroundKey, Envoy.PickIndex(Envoy.BackgroundCount, Random.value));
			}
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint(village.Middle);
			}
			EnvoyLife.Attach(instance);
			return(instance.GetComponent<Character>());
		}
	}
}
