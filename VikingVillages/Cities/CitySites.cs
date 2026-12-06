using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picks where a world's cities go, on the server, once the world's locations are planned - Plains under the walls,
	/// the moat and both farms, with the ground around the walls and under the farms near the city's height, spread out,
	/// away from the world's start and the locations a city keeps (see KeptLocations) - and saves a city's anchor at
	/// each, for the city to be built once its ground loads around a player (see CityBuilder). What a spot's ground has to be is checked in one place (see Measure), the same for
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
		/// How far from its plaza the ground around a city's walls is checked, where its moat's bank runs back to the
		/// world's ground, in meters
		/// </summary>
		internal const float BankReach = WalledReach + CityPlan.BankMax;

		/// <summary>
		/// How many of a city's sides need ground past them for a farm - one past each of the first two gates (see
		/// CityGateSides.FarmGround)
		/// </summary>
		internal const int FarmSidesNeeded = 2;

		/// <summary>
		/// The most the ground around a city's walls can stand from its height, above it or below it down to the water,
		/// so its moat's bank keeps a gentle slope (see CityPlan.BankWidth), and the most the ground past a side can for
		/// a farm, which follows it in terraces (see CityFarms), in meters. The ground inside the walls is leveled
		/// however it lies, and the corners between the farms are left as the world made them, so neither is checked
		/// </summary>
		internal const float BankRise = CityPlan.BankMax / CityPlan.BankRun;
		internal const float FarmRise = 12f;

		/// <summary>
		/// How far above the water the ground under a city's walls, moat and farms has to be, and how far apart the
		/// ground is checked, in meters
		/// </summary>
		internal const float AboveWater = 1f;
		internal const float SampleStep = 10f;

		/// <summary>
		/// How far a city keeps from the world's start, every location it keeps (see KeptLocations) and another city, past
		/// its own ground, in meters
		/// </summary>
		private const float StartGap = 300f;
		private const float LocationGap = 30f;
		internal const float CityGap = 1500f;

		/// <summary>
		/// The locations a city keeps clear of, by prefab - the entrance of every dungeon, every boss's altar, every
		/// location with a vegvisir, the traders' camps and Hildir's locations, which building the city would take away
		/// whole (see CityClearing). Any other location, like a fuling village or a tar pit, a city may be placed over,
		/// and it's taken away as the city is built
		/// </summary>
		private static readonly HashSet<string> KeptLocations = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
		{
			// Dungeon entrances
			"BearCave",
			"Crypt2",
			"Crypt3",
			"Crypt4",
			"TrollCave02",
			"SunkenCrypt4",
			"MountainCave02",
			"Mistlands_DvergrTownEntrance1",
			"Mistlands_DvergrTownEntrance2",
			"MorgenHole1",
			"MorgenHole2",
			"MorgenHole3",
			"PlaceofMystery3",
			"MorkBorg",
			"TheHole01",
			"TheDarkestHole",
			// Boss altars
			"Eikthyrnir",
			"GDKing",
			"Bonemass",
			"Dragonqueen",
			"GoblinKing",
			"Mistlands_DvergrBossEntrance1",
			"FaderLocation",
			"DN_Bossroom",
			"NorthMemorialPlace",
			// Vegvisirs
			"Ruin2",
			"StoneTowerRuins03",
			"StoneTowerRuins04",
			"SwampRuin1",
			"SwampRuin2",
			"StoneHenge1",
			"StoneHenge3",
			"StoneHenge4",
			"StoneHenge5",
			"StoneTower1",
			"StoneTower3",
			"CharredFortress",
			"CharredRuins1",
			"CharredRuins2",
			"CharredRuins3",
			"CharredRuins4",
			"PlaceofMystery1",
			"PlaceofMystery2",
			// Traders and Hildir
			"Vendor_BlackForest",
			"BogWitch_Camp",
			"Hildir_camp",
			"Hildir_crypt",
			"Hildir_cave",
			"Hildir_plainsfortress"
		};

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
			/// Why a city can't go there however its ground lies - its middle out of the Plains, the ground under its walls
			/// and moat out of the Plains or in the water, or too few sides with Plains above the water for a farm - and
			/// where, or null when there's nothing
			/// </summary>
			public string Failed;
			public string At;

			/// <summary>
			/// The height its ground would be leveled to, about (see LevelAt), how far the ground around its walls stands
			/// from that at most, and how far the ground past each side stands from it at most, by side, infinite for a
			/// side with no ground for a farm (see CityGateSides.FarmGround), in meters
			/// </summary>
			public float Level;
			public float BankRise;
			public float[] Sides;

			/// <summary>
			/// How far the ground past the sides its farms would go on stands from its height at most - the
			/// FarmSidesNeeded sides with the ground nearest it - in meters
			/// </summary>
			public float FarmRise;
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
			List<Vector2> spots = PickCities(search.Fitting(BankRise, FarmRise));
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
		/// those picked before it, away from the locations a city keeps, and on ground never generated, then, with too few of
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
		/// The points the ground under a spot's walls and moat is read at, from the spot - the middle and the corners
		/// first, so most spots are turned down after a few looks, then every SampleStep out to PlainsReach
		/// </summary>
		private static readonly List<Vector2> SamplePoints = MakeSamplePoints();

		/// <summary>
		/// The points the ground around a spot's walls is read at, from the spot - every SampleStep past WalledReach out
		/// to BankReach
		/// </summary>
		private static readonly List<Vector2> BankPoints = MakeBankPoints();

		/// <summary>
		/// Lists the points the ground under a spot's walls and moat is read at (see SamplePoints)
		/// </summary>
		/// <returns>The points, from the spot</returns>
		private static List<Vector2> MakeSamplePoints()
		{
			List<Vector2> points = new List<Vector2>();
			points.Add(Vector2.zero);
			foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
			{
				points.Add(corner * PlainsReach);
			}
			for (float x = -PlainsReach; x <= PlainsReach; x += SampleStep)
			{
				for (float z = -PlainsReach; z <= PlainsReach; z += SampleStep)
				{
					points.Add(new Vector2(x, z));
				}
			}
			return(points);
		}

		/// <summary>
		/// Lists the points the ground around a spot's walls is read at (see BankPoints)
		/// </summary>
		/// <returns>The points, from the spot</returns>
		private static List<Vector2> MakeBankPoints()
		{
			List<Vector2> points = new List<Vector2>();
			for (float x = -BankReach; x <= BankReach + 0.001f; x += SampleStep)
			{
				for (float z = -BankReach; z <= BankReach + 0.001f; z += SampleStep)
				{
					if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > WalledReach)
					{
						points.Add(new Vector2(x, z));
					}
				}
			}
			return(points);
		}

		/// <summary>
		/// Measures the ground across a city's spot - the one check of it, for picking the world's cities, the scan and
		/// spawning one. Its middle and all of its ground out to PlainsReach, under its walls and moat, have to be Plains
		/// at least AboveWater over the water, with every corner of the zones under it Plains too, and at least
		/// FarmSidesNeeded of its sides need Plains above the water past them for a farm (see CityGateSides.FarmGround).
		/// It notes the height its ground would be leveled to, how far the ground around its walls stands from that, and
		/// how far the ground past each side does, for the limits to be checked against (see Fits)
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
			foreach (Vector2 offset in SamplePoints)
			{
				float x = spot.x + offset.x;
				float z = spot.y + offset.y;
				Heightmap.Biome biome = world.GetBiome(x, z);
				if (biome != Heightmap.Biome.Plains)
				{
					survey.Failed = ((offset == Vector2.zero) ? "its middle is in the " + biome : "the ground under its walls and moat reaches into the " + biome);
					survey.At = Where(x, z);
					return(survey);
				}
				if (world.GetHeight(x, z) < water + AboveWater)
				{
					survey.Failed = "the ground under its walls and moat reaches into the water";
					survey.At = Where(x, z);
					return(survey);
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
			survey.Level = LevelAt(spot);
			survey.Sides = new float[CityLayout.Sides.Length];
			for (int side = 0; side < survey.Sides.Length; side++)
			{
				survey.Sides[side] = CityGateSides.FarmGround(spot, side, survey.Level, water);
			}
			survey.FarmRise = FarmRiseOf(survey.Sides);
			if (float.IsPositiveInfinity(survey.FarmRise))
			{
				survey.Failed = "fewer than " + FarmSidesNeeded + " of its sides have Plains above the water past them for a farm";
				return(survey);
			}
			foreach (Vector2 offset in BankPoints)
			{
				survey.BankRise = Mathf.Max(survey.BankRise, Stands(world.GetHeight(spot.x + offset.x, spot.y + offset.y), survey.Level, water));
			}
			return(survey);
		}

		/// <summary>
		/// Works out about the height a city's ground would be leveled to at a spot - the middle of the world's heights
		/// inside WalledReach, read every SampleStep, the way the city's own is worked out inside its moat (see
		/// CityPlan.Level)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <returns>The height</returns>
		internal static float LevelAt(Vector2 spot)
		{
			WorldGenerator world = WorldGenerator.instance;
			List<float> heights = new List<float>();
			for (float x = -WalledReach; x <= WalledReach; x += SampleStep)
			{
				for (float z = -WalledReach; z <= WalledReach; z += SampleStep)
				{
					heights.Add(world.GetHeight(spot.x + x, spot.y + z));
				}
			}
			heights.Sort();
			return(heights[heights.Count / 2]);
		}

		/// <summary>
		/// Works out how far a height stands from a city's height - above it, or below it down to the water, since a bank
		/// running out into the water ends at the water's edge
		/// </summary>
		/// <param name="height">The height</param>
		/// <param name="level">The city's height</param>
		/// <param name="water">The water's height</param>
		/// <returns>How far, in meters</returns>
		internal static float Stands(float height, float level, float water)
		{
			return((height >= level) ? height - level : level - Mathf.Max(height, water));
		}

		/// <summary>
		/// Works out how far the ground past the sides a city's farms would go on stands from its height - the most of
		/// the FarmSidesNeeded sides whose ground stands nearest it
		/// </summary>
		/// <param name="sides">How far the ground past each side stands from the city's height, infinite for a side
		/// with no ground for a farm</param>
		/// <returns>How far, infinite with too few sides for the farms</returns>
		internal static float FarmRiseOf(float[] sides)
		{
			List<float> sorted = new List<float>(sides);
			sorted.Sort();
			return((sorted.Count >= FarmSidesNeeded) ? sorted[FarmSidesNeeded - 1] : float.PositiveInfinity);
		}

		/// <summary>
		/// Checks whether what was found at a spot fits a city - nothing that turns it down, and the ground around its
		/// walls and past the sides its farms would go on standing no farther from its height than the limits given
		/// </summary>
		/// <param name="survey">What was found (see Measure)</param>
		/// <param name="bank">How far the ground around its walls may stand from its height</param>
		/// <param name="farm">How far the ground past its farms' sides may</param>
		/// <returns>True when it fits</returns>
		internal static bool Fits(Survey survey, float bank = BankRise, float farm = FarmRise)
		{
			return(survey.Failed == null && survey.BankRise <= bank && survey.FarmRise <= farm);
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
			if (survey.BankRise > BankRise)
			{
				return("the ground around its walls stands " + survey.BankRise.ToString("F1") + " meters from its height, more than " + BankRise);
			}
			if (survey.FarmRise > FarmRise)
			{
				return("the ground past its farms' sides stands " + survey.FarmRise.ToString("F1") + " meters from its height, more than " + FarmRise);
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
		/// Checks whether a city's ground keeps clear of the locations the world planned that it keeps - the start by
		/// StartGap, and the others it keeps (see Keeps) by LocationGap past their own reach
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
				string name = ((location != null) ? location.m_prefabName : "");
				bool isStart = string.Equals(name, start, System.StringComparison.OrdinalIgnoreCase);
				if (!isStart && !Keeps(location))
				{
					continue;
				}
				float locationReach = ((location != null) ? Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) : 0f);
				float gap = (isStart ? StartGap : LocationGap);
				if (Utils.DistanceXZ(instance.m_position, spot) < siteRadius + locationReach + gap)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a city keeps clear of a location (see KeptLocations) - by the name of its prefab, or the name
		/// the location list gives it, since the Bog Witch's camps note Hildir's camp as their prefab
		/// </summary>
		/// <param name="location">The location, or null</param>
		/// <returns>True when it does</returns>
		internal static bool Keeps(ZoneSystem.ZoneLocation location)
		{
			if (location == null)
			{
				return(false);
			}
			return(Keeps(location.m_prefabName) || Keeps(location.m_name));
		}

		/// <summary>
		/// Checks whether a city keeps clear of a location by its name (see KeptLocations)
		/// </summary>
		/// <param name="name">The name of the location or its prefab, or null</param>
		/// <returns>True when it does</returns>
		internal static bool Keeps(string name)
		{
			return(!string.IsNullOrEmpty(name) && KeptLocations.Contains(name));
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
