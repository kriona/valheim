using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picks where a world's cities go, on the server, once the world's locations are planned - Plains under the walls,
	/// the moat and both farms, fairly level land big enough for a city, spread out, away from the world's start and
	/// every other location - and saves a city's anchor at each, for the city to be built once its ground loads around a
	/// player (see CityBuilder). What a spot's ground has to be is checked in one place (see Measure), the same for
	/// picking the world's cities, the kri_vv_scancities command (see CitySiteScan) and spawning one with
	/// kri_vv_spawncity (see GroundProblem)
	/// </summary>
	/// <remarks>
	/// Every spot on a grid SearchStep apart across the world is measured, a few milliseconds a frame so the server
	/// doesn't stall (see CitySiteSearch), and the cities go on those that fit, the flattest first (see PickCities). A
	/// spot whose ground has never been generated is taken first; with too few of those, one on ground already
	/// generated with nothing players built near it. A world that already has a city has its cities, and none are
	/// added
	/// </remarks>
	internal static class CitySites
	{
		/// <summary>
		/// How many cities a world gets
		/// </summary>
		internal const int CityCount = 3;

		/// <summary>
		/// How far from its plaza a city's ground reaches - its walls, moat, banks and farms - how far its walls reach,
		/// and how far out all of its ground has to be Plains - its walls and its moat - in meters. The largest of the
		/// layouts reach 152.5 and 67, which leaves room for the buildings' blueprints to grow
		/// </summary>
		internal const float SiteReach = 160f;
		internal const float WalledReach = 75f;
		internal const float PlainsReach = 90f;

		/// <summary>
		/// How many of a city's sides need Plains past them for a farm - one past each of the first two gates (see
		/// CityGateSides.Farmable)
		/// </summary>
		internal const int FarmSidesNeeded = 2;

		/// <summary>
		/// The most the ground can rise and fall across where a city's walls go and across the whole of its ground, in
		/// meters, how far above the water all of its ground has to be, and how far apart the ground is checked
		/// </summary>
		internal const float WalledRise = 14f;
		internal const float SiteRise = 30f;
		internal const float AboveWater = 1f;
		internal const float SampleStep = 10f;

		/// <summary>
		/// How far a city keeps from the world's start, every other location and another city, past its own ground, in
		/// meters
		/// </summary>
		private const float StartGap = 300f;
		private const float LocationGap = 30f;
		internal const float CityGap = 1500f;

		/// <summary>
		/// How far apart the spots measured for the world's cities are, in meters, and how long the search runs each
		/// frame, in milliseconds
		/// </summary>
		internal const float SearchStep = 50f;
		internal const double FrameBudget = 8.0;

		/// <summary>
		/// How far from the world's middle a city can go, in meters - short of the world's edge
		/// </summary>
		internal const float WorldReach = WorldGenerator.worldSize - 500f;

		/// <summary>
		/// What was found measuring a spot for a city (see Measure)
		/// </summary>
		internal struct Survey
		{
			/// <summary>
			/// Where the city's plaza would stand, seen from above
			/// </summary>
			public Vector2 Spot;

			/// <summary>
			/// Why a city can't go there however much its ground rises and falls - its middle out of the Plains, its ground
			/// out of the Plains where it has to be or in the water, or too few sides for a farm - and where, or null when
			/// there's nothing
			/// </summary>
			public string Failed;
			public string At;

			/// <summary>
			/// How much the ground rises and falls inside where its walls go, and across all of its ground, in meters
			/// </summary>
			public float WalledRise;
			public float SiteRise;
		}

		/// <summary>
		/// Whether this server has picked this world's cities yet, and the search for them while it runs
		/// </summary>
		private static bool done;
		private static CitySiteSearch search;

		/// <summary>
		/// Forgets this world's cities as the world is left
		/// </summary>
		public static void Forget()
		{
			done = false;
			search = null;
		}

		/// <summary>
		/// Picks the world's cities, on the server, once its locations are planned - measuring the spots across the world
		/// a few milliseconds a frame, then saving an anchor at each spot picked - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (done || ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated || ZDOMan.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (search == null)
			{
				List<ZDO> anchors = All();
				if (anchors.Count > 0)
				{
					done = true;
					Plugin.Log.LogInfo("The world has " + anchors.Count + " cities");
					return;
				}
				search = new CitySiteSearch(SearchStep);
			}
			if (!search.Step(FrameBudget))
			{
				return;
			}
			done = true;
			List<Vector2> spots = PickCities(search.Fitting(WalledRise, SiteRise));
			foreach (Vector2 point in spots)
			{
				Vector3 spot = new Vector3(point.x, WorldGenerator.instance.GetHeight(point.x, point.y), point.y);
				ZDO anchor = CityAnchor.Save(spot, Random.Range(1, int.MaxValue));
				Plugin.Log.LogInfo("Picked the spot at " + spot.ToString("F0") + " for a city" + ((anchor == null) ? ", but couldn't save its anchor" : ""));
			}
			double frequency = System.Diagnostics.Stopwatch.Frequency;
			Plugin.Log.LogInfo("Picked " + spots.Count + " spots for cities of the " + CityCount + " a world gets, from " + search.Measured + " spots " + SearchStep + " meters apart, taking " + StepTimer.Format(search.Ticks * 1000.0 / frequency) + " over " + search.Frames + " frames, the slowest " + StepTimer.Format(search.Worst * 1000.0 / frequency));
			search = null;
		}

		/// <summary>
		/// Picks the spots for the world's cities from those whose ground fits, the flattest first - each CityGap from
		/// those picked before it, away from the world's locations, and on ground never generated, then, with too few of
		/// those, on ground already generated with nothing players built near it
		/// </summary>
		/// <param name="fitting">The spots whose ground fits, the flattest first (see CitySiteSearch.Fitting)</param>
		/// <returns>The spots, up to CityCount</returns>
		internal static List<Vector2> PickCities(List<Vector2> fitting)
		{
			List<Vector2> taken = new List<Vector2>();
			Pick(fitting, taken, (Vector2 spot) => AwayFromLocations(At(spot)) && ZonesFit(At(spot), true), CityCount, CityGap);
			Pick(fitting, taken, (Vector2 spot) => AwayFromLocations(At(spot)) && NothingBuilt(At(spot)), CityCount, CityGap);
			return(taken);
		}

		/// <summary>
		/// Takes spots in order, each one a rule allows that keeps a gap from those taken before it, until there are
		/// enough
		/// </summary>
		/// <param name="spots">The spots, in the order to take them</param>
		/// <param name="taken">The spots taken, added to</param>
		/// <param name="allowed">Which spots may be taken, or null for any</param>
		/// <param name="count">How many to have taken at most</param>
		/// <param name="gap">How far apart they keep</param>
		internal static void Pick(List<Vector2> spots, List<Vector2> taken, System.Predicate<Vector2> allowed, int count, float gap)
		{
			foreach (Vector2 spot in spots)
			{
				if (taken.Count >= count)
				{
					return;
				}
				if (taken.Exists((Vector2 other) => Vector2.Distance(other, spot) < gap) || (allowed != null && !allowed(spot)))
				{
					continue;
				}
				taken.Add(spot);
			}
		}

		/// <summary>
		/// Gets a spot seen from above as a point on the ground's plane, for the checks that take one
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The point</returns>
		private static Vector3 At(Vector2 spot)
		{
			return(new Vector3(spot.x, 0f, spot.y));
		}

		/// <summary>
		/// Lists the anchors of the world's cities, on the server, or of those loaded on a client
		/// </summary>
		/// <returns>Their ZDOs</returns>
		public static List<ZDO> All()
		{
			List<ZDO> anchors = new List<ZDO>();
			if (ZDOMan.instance == null)
			{
				return(anchors);
			}
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.PrefabName, anchors, ref index))
			{
			}
			return(anchors);
		}

		/// <summary>
		/// The points a spot's ground is read at, from the spot - the middle and the corners first, so most spots are
		/// turned down after a few looks, then every SampleStep across the city's ground
		/// </summary>
		private static readonly List<Vector2> SamplePoints = MakeSamplePoints();

		/// <summary>
		/// Lists the points a spot's ground is read at (see SamplePoints)
		/// </summary>
		/// <returns>The points, from the spot</returns>
		private static List<Vector2> MakeSamplePoints()
		{
			List<Vector2> points = new List<Vector2>();
			points.Add(Vector2.zero);
			foreach (float reach in new[] { PlainsReach, SiteReach })
			{
				foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
				{
					points.Add(corner * reach);
				}
			}
			for (float x = -SiteReach; x <= SiteReach; x += SampleStep)
			{
				for (float z = -SiteReach; z <= SiteReach; z += SampleStep)
				{
					points.Add(new Vector2(x, z));
				}
			}
			return(points);
		}

		/// <summary>
		/// Measures the ground across a city's spot - the one check of it, for picking the world's cities, the scan and
		/// spawning one. Its middle and all of its ground out to PlainsReach have to be Plains, with every corner of the
		/// zones under that Plains too, at least FarmSidesNeeded of its sides need Plains past them for a farm (see
		/// CityGateSides.Farmable), and the rest of its ground only has to be land - all of it at least AboveWater over
		/// the water. It notes how much the ground rises and falls inside where the walls go and across all of it, for
		/// the limits to be checked against (see Fits)
		/// </summary>
		/// <remarks>
		/// A zone's heightmap gives everything on it the biome of its nearest corner (see Heightmap.GetBiome), which is
		/// what the farms' crops grow by, so a zone with a corner in another biome would put part of a farm in it however
		/// Plains the ground itself is
		/// </remarks>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <returns>What was found</returns>
		internal static Survey Measure(Vector2 spot)
		{
			WorldGenerator world = WorldGenerator.instance;
			Survey survey = new Survey { Spot = spot };
			float water = ZoneSystem.instance.m_waterLevel;
			float walledLow = float.MaxValue;
			float walledHigh = float.MinValue;
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (Vector2 offset in SamplePoints)
			{
				float x = spot.x + offset.x;
				float z = spot.y + offset.y;
				if (Mathf.Abs(offset.x) <= PlainsReach && Mathf.Abs(offset.y) <= PlainsReach)
				{
					Heightmap.Biome biome = world.GetBiome(x, z);
					if (biome != Heightmap.Biome.Plains)
					{
						survey.Failed = ((offset == Vector2.zero) ? "its middle is in the " + biome : "the ground under its walls and moat reaches into the " + biome);
						survey.At = Where(x, z);
						return(survey);
					}
				}
				float height = world.GetHeight(x, z);
				if (height < water + AboveWater)
				{
					survey.Failed = "its ground reaches into the water";
					survey.At = Where(x, z);
					return(survey);
				}
				low = Mathf.Min(low, height);
				high = Mathf.Max(high, height);
				if (Mathf.Abs(offset.x) <= WalledReach && Mathf.Abs(offset.y) <= WalledReach)
				{
					walledLow = Mathf.Min(walledLow, height);
					walledHigh = Mathf.Max(walledHigh, height);
				}
			}
			foreach (Vector2 corner in ZoneCorners(spot - Vector2.one * PlainsReach, spot + Vector2.one * PlainsReach))
			{
				Heightmap.Biome biome = world.GetBiomeSector(corner.x, corner.y).Biome;
				if (biome != Heightmap.Biome.Plains)
				{
					survey.Failed = "a zone under its walls and moat takes in the " + biome + " from a corner";
					survey.At = Where(corner.x, corner.y);
					return(survey);
				}
			}
			int farmSides = 0;
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				if (CityGateSides.Farmable(spot, side))
				{
					farmSides++;
				}
			}
			if (farmSides < FarmSidesNeeded)
			{
				survey.Failed = "fewer than " + FarmSidesNeeded + " of its sides have Plains past them for a farm";
				return(survey);
			}
			survey.WalledRise = walledHigh - walledLow;
			survey.SiteRise = high - low;
			return(survey);
		}

		/// <summary>
		/// Checks whether what was found at a spot fits a city - nothing that turns it down, and its ground rising and
		/// falling no more than the limits given
		/// </summary>
		/// <param name="survey">What was found (see Measure)</param>
		/// <param name="walled">How much the ground inside its walls may rise and fall</param>
		/// <param name="site">How much the ground across all of it may</param>
		/// <returns>True when it fits</returns>
		internal static bool Fits(Survey survey, float walled = WalledRise, float site = SiteRise)
		{
			return(survey.Failed == null && survey.WalledRise <= walled && survey.SiteRise <= site);
		}

		/// <summary>
		/// Says what's wrong with the ground at a spot for a city, measured as the world's cities are picked (see Measure)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>What's wrong with it, or null when it fits</returns>
		internal static string GroundProblem(Vector3 spot)
		{
			return(Problem(Measure(new Vector2(spot.x, spot.z))));
		}

		/// <summary>
		/// Says what's wrong with what was found at a spot for a city
		/// </summary>
		/// <param name="survey">What was found (see Measure)</param>
		/// <returns>What's wrong with it, or null when it fits</returns>
		internal static string Problem(Survey survey)
		{
			if (survey.Failed != null)
			{
				return(survey.Failed + ((survey.At != null) ? " at " + survey.At : ""));
			}
			if (survey.WalledRise > WalledRise)
			{
				return("the ground inside its walls rises and falls " + survey.WalledRise.ToString("F1") + " meters, more than " + WalledRise);
			}
			if (survey.SiteRise > SiteRise)
			{
				return("its ground rises and falls " + survey.SiteRise.ToString("F1") + " meters, more than " + SiteRise);
			}
			return(null);
		}

		/// <summary>
		/// Lists the corners of the zones a stretch of ground reaches into, seen from above - where each zone's heightmap
		/// reads the biomes it gives the ground on it (see HeightmapBuilder)
		/// </summary>
		/// <param name="min">The stretch's corner with the lowest x and z</param>
		/// <param name="max">Its corner with the highest</param>
		/// <returns>The corners, each once</returns>
		internal static List<Vector2> ZoneCorners(Vector2 min, Vector2 max)
		{
			List<Vector2> corners = new List<Vector2>();
			int west = CityGround.ZoneOf(min.x);
			int east = CityGround.ZoneOf(max.x);
			int south = CityGround.ZoneOf(min.y);
			int north = CityGround.ZoneOf(max.y);
			for (int x = west; x <= east + 1; x++)
			{
				for (int z = south; z <= north + 1; z++)
				{
					corners.Add(new Vector2(x * ZoneSystem.c_ZoneSize - ZoneSystem.c_ZoneSizeHalf, z * ZoneSystem.c_ZoneSize - ZoneSystem.c_ZoneSizeHalf));
				}
			}
			return(corners);
		}

		/// <summary>
		/// Writes a spot seen from above for a message
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">Its z</param>
		/// <returns>The words</returns>
		private static string Where(float x, float z)
		{
			return("(" + Mathf.RoundToInt(x) + ", " + Mathf.RoundToInt(z) + ")");
		}

		/// <summary>
		/// Checks whether the zones under a city's ground have never been generated, or have all been, as asked
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="ungenerated">True for zones never generated</param>
		/// <returns>True when they are</returns>
		private static bool ZonesFit(Vector3 spot, bool ungenerated)
		{
			if (!ungenerated)
			{
				return(true);
			}
			for (float x = -SiteReach; x <= SiteReach + ZoneSystem.c_ZoneSize; x += ZoneSystem.c_ZoneSize)
			{
				for (float z = -SiteReach; z <= SiteReach + ZoneSystem.c_ZoneSize; z += ZoneSystem.c_ZoneSize)
				{
					Vector3 at = spot + new Vector3(Mathf.Min(x, SiteReach), 0f, Mathf.Min(z, SiteReach));
					if (ZoneSystem.instance.IsZoneGenerated(ZoneSystem.GetZone(at)))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a city's ground keeps clear of every location the world planned - the start by StartGap, and
		/// every other by LocationGap past its own reach
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>True when it does</returns>
		internal static bool AwayFromLocations(Vector3 spot)
		{
			if (StartClearance.NearStart(spot))
			{
				return(false);
			}
			string start = ((Game.instance != null && !string.IsNullOrEmpty(Game.instance.m_StartLocation)) ? Game.instance.m_StartLocation : "StartTemple");
			// Past the corners of the city's square ground
			float siteRadius = SiteReach * 1.42f;
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				float locationReach = ((location != null) ? Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) : 0f);
				string name = ((location != null) ? location.m_prefabName : "");
				float gap = (string.Equals(name, start, System.StringComparison.OrdinalIgnoreCase) ? StartGap : LocationGap);
				if (Utils.DistanceXZ(instance.m_position, spot) < siteRadius + locationReach + gap)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether there's nothing near a city's spot on ground already generated - nothing players built, no
		/// portal, and no village's generator or anchor
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>True when there's nothing</returns>
		private static bool NothingBuilt(Vector3 spot)
		{
			List<ZDO> zdos = new List<ZDO>();
			float reach = SiteReach * 1.42f + LocationGap;
			VillageRespawn.ZdosNear(spot, reach, zdos);
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || Game.instance.PortalPrefabHash.Contains(prefab) || Village.IsAnchorPrefab(prefab))
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
