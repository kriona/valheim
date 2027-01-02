using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the farms of the world's cities a place in the Meadows (see CityOutpostSites), one city at a time, a few
	/// milliseconds a frame on the server, which alone knows the world's locations, and notes it on the city's anchor for
	/// the game running the city to build it (see CityOutpostBuilder). A Deep North city gets a farm by itself, and any
	/// other only when it's asked for (see CityOutpostCommand)
	/// </summary>
	internal static class CityOutpostSearch
	{
		/// <summary>
		/// How many milliseconds a frame are spent looking, and how often the server looks for a city with no farm, in
		/// seconds
		/// </summary>
		private const double FrameBudget = 4.0;
		private const float CheckInterval = 5f;

		/// <summary>
		/// How far a farm's ground keeps from the reach of a location, from the middle of a village's farm, from what
		/// players built and villages' middles, and from a city or another city's farm, in meters
		/// </summary>
		private const float LocationGap = 30f;
		private const float VillageGap = 250f;
		private const float BuiltGap = 150f;
		private const float CityGap = 400f;

		/// <summary>
		/// The city a farm is being found for, or ZDOID.None, the spots to measure, the next of them, the world's plan
		/// they're measured by, half the farm's size and what was found
		/// </summary>
		private static ZDOID city = ZDOID.None;
		private static List<Vector2> spots;
		private static int next;
		private static CityOutpostSites.World world;
		private static Vector2 half;
		private static readonly List<CityOutpostSites.Survey> found = new List<CityOutpostSites.Survey>();

		/// <summary>
		/// The cities the world had no room for a farm for, and when the server next looks for a city with none
		/// </summary>
		private static readonly HashSet<ZDOID> without = new HashSet<ZDOID>();
		private static float nextCheck;

		/// <summary>
		/// Forgets the search under way, as the world is left
		/// </summary>
		public static void Forget()
		{
			Stop();
			without.Clear();
			nextCheck = 0f;
		}

		/// <summary>
		/// Starts looking for a place for a city's farm, on the server
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <returns>False while it's looking for another's, or the world's locations aren't planned yet</returns>
		internal static bool Start(ZDO anchor)
		{
			if (anchor == null || spots != null || ZNet.instance == null || !ZNet.instance.IsServer() || WorldGenerator.instance == null || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated || ZNetScene.instance == null)
			{
				return(false);
			}
			city = anchor.m_uid;
			half = CityOutpost.Lay(CityOutpostBuilder.SpacingOf).Half;
			spots = CitySiteSearch.Grid(CityOutpostSites.SearchStep, CitySites.WorldReach).FindAll((Vector2 spot) => spot.magnitude >= CityOutpostSites.Nearest);
			next = 0;
			found.Clear();
			world = new CityOutpostSites.World
			{
				Water = ZoneSystem.instance.m_waterLevel,
				Height = (float x, float z) => WorldGenerator.instance.GetHeight(x, z),
				Biome = (float x, float z) => WorldGenerator.instance.GetBiome(x, z)
			};
			return(true);
		}

		/// <summary>
		/// Measures the next spots for FrameBudget milliseconds and picks one once they're all measured, or looks for a
		/// city that has no farm and needs one - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (spots == null)
			{
				if (Time.time >= nextCheck)
				{
					nextCheck = Time.time + CheckInterval;
					StartNext();
				}
				return;
			}
			long until = Stopwatch.GetTimestamp() + (long)(FrameBudget * Stopwatch.Frequency / 1000.0);
			while (next < spots.Count && Stopwatch.GetTimestamp() < until)
			{
				CityOutpostSites.Survey survey = CityOutpostSites.Measure(spots[next], half, world);
				if (survey.Fits)
				{
					found.Add(survey);
				}
				next++;
			}
			if (next >= spots.Count)
			{
				Finish();
			}
		}

		/// <summary>
		/// Starts on the next Deep North city with no farm, among the cities found in the server's last look through the
		/// world
		/// </summary>
		private static void StartNext()
		{
			ZDO anchor = WardSimulation.CityAnchors().Find((ZDO zdo) => CityKind.BaseOf(zdo) == CityKind.DeepNorth && CityOutpost.SiteOf(zdo) == Vector3.zero && !without.Contains(zdo.m_uid));
			if (anchor != null)
			{
				Start(anchor);
			}
		}

		/// <summary>
		/// Picks a spot among those found and notes it on the city's anchor - once no other player's game runs the city,
		/// since only the game that owns the anchor can note anything on it, looking again until then
		/// </summary>
		private static void Finish()
		{
			ZDO anchor = ZDOMan.instance.GetZDO(city);
			if (anchor == null || CityOutpost.SiteOf(anchor) != Vector3.zero)
			{
				Stop();
				return;
			}
			if (anchor.HasOwner() && !anchor.IsOwner() && ZDOMan.instance.IsInPeerActiveArea(anchor.GetPosition(), anchor.GetOwner()))
			{
				return;
			}
			List<ZDO> cities = CitySites.All();
			if (CityOutpostSites.Pick(found, (Vector2 spot) => Free(spot, cities), out CityOutpostSites.Survey picked))
			{
				Vector3 site = new Vector3(picked.Spot.x, picked.Level, picked.Spot.y);
				anchor.SetOwner(ZDOMan.GetSessionID());
				anchor.Set(CityOutpost.SiteKey, site);
				anchor.Set(CityOutpost.StageKey, (int)CityOutpost.Stage.Sited);
				Plugin.Log.LogInfo("City farm: the city at " + Coords.Of(anchor.GetPosition()) + " gets its farm at " + Coords.Of(site) + " in the Meadows, its ground at most " + picked.Rise.ToString("F1") + "m from its height, the flattest of the " + found.Count + " spots it fits that nothing else stands near");
			}
			else
			{
				without.Add(city);
				Plugin.Log.LogWarning("City farm: found nowhere in the Meadows for the farm of the city at " + Coords.Of(anchor.GetPosition()) + ", of " + spots.Count + " spots looked at and " + found.Count + " flat enough");
			}
			Stop();
		}

		/// <summary>
		/// Ends the search and lets go of what it found
		/// </summary>
		private static void Stop()
		{
			city = ZDOID.None;
			spots = null;
			world = null;
			found.Clear();
		}

		/// <summary>
		/// Checks whether nothing else stands near a spot for a farm - no location, village, city, other city's farm, nor
		/// anything players built
		/// </summary>
		/// <param name="spot">Where the farm's middle would stand, seen from above</param>
		/// <param name="cities">The world's cities</param>
		/// <returns>True when nothing does</returns>
		private static bool Free(Vector2 spot, List<ZDO> cities)
		{
			Vector3 at = CitySites.At(spot);
			if (StartClearance.NearStart(at))
			{
				return(false);
			}
			foreach (ZDO other in cities)
			{
				Vector3 farm = CityOutpost.SiteOf(other);
				if (Utils.DistanceXZ(other.GetPosition(), at) < CityGap || (farm != Vector3.zero && Utils.DistanceXZ(farm, at) < CityGap))
				{
					return(false);
				}
			}
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				float reach = ((instance.m_location != null) ? Mathf.Max(instance.m_location.m_exteriorRadius, instance.m_location.m_interiorRadius) : 0f);
				float gap = (FarmSpawns.IsFarm(instance.m_location) ? VillageGap : half.magnitude + reach + LocationGap);
				if (Utils.DistanceXZ(instance.m_position, at) < gap)
				{
					return(false);
				}
			}
			return(CitySites.NothingBuilt(at, BuiltGap));
		}
	}
}
