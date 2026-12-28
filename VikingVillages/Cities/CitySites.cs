using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picks where a world's cities go, on the server, once the world's locations are planned - Plains under the walls,
	/// the moat and both farms, with the ground around the walls and under the farms near the city's height, spread out,
	/// away from the world's start and the locations a city keeps (see KeptLocations) - and saves a city's anchor at
	/// each, for the city to be built once its ground loads around a player (see CityBuilder). What a spot's ground has to be is checked in one place (see Measure), the same for
	/// picking the world's cities, the vv_scancities command (see CitySiteScan) and spawning one with
	/// vv_spawncity (see GroundProblem)
	/// </summary>
	/// <remarks>
	/// Every spot on a grid SearchStep apart across the world is measured, a few milliseconds a frame so the server
	/// doesn't stall (see CitySiteSearch), and the cities go on those that fit, the flattest first (see PickCities). A
	/// spot whose ground has never been generated is taken first; with too few of those, one on ground already
	/// generated with nothing players built near it. With too few spots that fit, a world still gets CityCount cities,
	/// on the best spots it has, each step down taken only once the one before it is used up (see TiersOf). A world
	/// with fewer cities than that gets the rest, kept apart from those it has
	/// </remarks>
	internal static class CitySites
	{
		/// <summary>
		/// How many Plains cities a world gets
		/// </summary>
		internal const int CityCount = 3;

		/// <summary>
		/// How far from its plaza a city's ground reaches - its walls, moat, banks and farms - how far its walls reach,
		/// and how far out all of its ground has to be Plains - its walls and its moat - in meters. The largest of the
		/// layouts reach 144.5 and 71, which leaves room for the buildings' blueprints to grow. This and the reaches worked
		/// out from it are for a city of the usual size - one with larger added buildings reaches farther (see CitySize)
		/// </summary>
		internal const float SiteReach = 150f;
		internal const float WalledReach = 75f;
		internal const float PlainsReach = 90f;

		/// <summary>
		/// How far from its plaza the corners of a city's square ground reach, in meters
		/// </summary>
		internal const float SiteRadius = SiteReach * 1.42f;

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
		/// How far the area the game runs around a point reaches from the middle of the point's zone, in zones - out to
		/// each side of a square (see ZNetScene.PointInsideActiveArea)
		/// </summary>
		private const float ActiveAreaZones = 1.5f;

		/// <summary>
		/// How far apart two cities' middles keep so a player running one never runs the other too, in meters - a city's
		/// wards stand within SiteReach of its middle, each at most half a zone from the middle of its zone, the area the
		/// game runs around a ward reaches ActiveAreaZones from there, out to the square's corners, and a city is run
		/// whole as soon as one of those areas comes within a zone of its ground (see WardSimulation.Reached). For cities
		/// larger than the usual size, see CitySize.RunGap
		/// </summary>
		internal const float RunGap = SiteReach + (0.5f + ActiveAreaZones) * ZoneSystem.c_ZoneSize * 1.42f + ZoneSystem.c_ZoneSize + SiteReach;

		/// <summary>
		/// How far apart cities keep when too few spots that far apart can be found (see TiersOf), and at the least - far
		/// enough that neither runs the other (see RunGap), which also keeps them past each other's ground, corners and
		/// all, with a location's gap between - in meters
		/// </summary>
		internal const float NearCityGap = 750f;
		internal const float LeastCityGap = RunGap;

		/// <summary>
		/// How bad what's wrong with the ground under a spot's walls and moat is, which a city goes on only when the
		/// world has too few spots without it (see TiersOf) - nothing, another biome than the Plains, or the water
		/// </summary>
		internal const int NoFlaw = 0;
		internal const int BiomeFlaw = 1;
		internal const int WaterFlaw = 2;

		/// <summary>
		/// One step of the spots a world's cities are picked from, the best first (see TiersOf) - what's said of a city
		/// picked from it, its spots, the flattest first, and how far apart its cities keep
		/// </summary>
		internal class Tier
		{
			public string Name;
			public List<Vector2> Spots;
			public float Gap;
		}

		/// <summary>
		/// The locations a city keeps clear of, by prefab - the places a player goes into or comes back to: the entrance of
		/// every dungeon, every boss's altar, the Ashlands' fortress and tombs, the traders' camps and Hildir's locations,
		/// which building the city would take away whole (see CityClearing). Any other location, like a fuling village, a
		/// tar pit or ruins whose only use is their vegvisir, a city may be placed over, and it's taken away as the city is
		/// built. A vegvisir shows the way to a boss whose map the wandering traders sell, and the city's Merchant sells
		/// Yagluth's, whose vegvisirs stand in the Plains (see TraderMaps.ShopPlaceMaps)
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
			// The Ashlands' fortress and tombs
			"CharredFortress",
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
			/// Why a city can't go there however its ground lies - its middle out of the Plains, or too few sides with
			/// Plains above the water for a farm - and where, seen from above, or null when there's nothing
			/// </summary>
			public string Failed;
			public Vector2? At;

			/// <summary>
			/// What's wrong with the ground under its walls and moat that a city can still go on when the world has
			/// nowhere better - another biome or the water - where, seen from above, and how bad it is (NoFlaw, BiomeFlaw or
			/// WaterFlaw), or null and NoFlaw when there's nothing
			/// </summary>
			public string Flaw;
			public Vector2? FlawAt;
			public int FlawRank;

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
		/// Whether this server has picked this world's cities yet, and while it's picking them, their seeds with the size
		/// they need, and the search for their spots
		/// </summary>
		private static bool done;
		private static CitySizing sizing;
		private static CitySiteSearch search;

		/// <summary>
		/// Whether this server has picked this world's cities, so the villages added to the world can keep away from
		/// them (see VillageSites)
		/// </summary>
		internal static bool Done
		{
			get
			{
				return(done);
			}
		}

		/// <summary>
		/// Forgets this world's cities as the world is left
		/// </summary>
		public static void Forget()
		{
			done = false;
			sizing = null;
			search = null;
		}

		/// <summary>
		/// Picks the world's cities, on the server, once its locations are planned - while it has fewer than CityCount,
		/// working out how large the rest have to be (see CitySizing), then measuring the spots across the world a few
		/// milliseconds a frame, then saving an anchor at each spot picked - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (done || ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated || ZDOMan.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (search == null)
			{
				if (sizing == null)
				{
					int had = OfKind(CityKind.Plains).Count;
					if (had >= CityCount)
					{
						done = true;
						Plugin.Log.LogInfo("The world has " + had + " cities");
						return;
					}
					sizing = new CitySizing(CityKind.Plains, CityCount - had);
				}
				if (!sizing.Done)
				{
					return;
				}
				search = new CitySiteSearch(SearchStep, sizing.Result());
				if (search.Size.Room > 0)
				{
					Plugin.Log.LogInfo("Looking for spots with room for cities " + search.Size.Room + " meters larger each way than usual, for the buildings other mods and content packs add");
				}
			}
			if (!search.Step(FrameBudget))
			{
				return;
			}
			done = true;
			List<ZDO> cities = OfKind(CityKind.Plains);
			List<Vector2> existing = cities.ConvertAll((ZDO zdo) => new Vector2(zdo.GetPosition().x, zdo.GetPosition().z));
			CitySize largest = search.Size;
			foreach (ZDO city in cities)
			{
				CitySize size = CitySize.Of(city);
				largest = ((size.Room > largest.Room) ? size : largest);
			}
			List<string> why = new List<string>();
			List<Vector2> spots = PickCities(TiersOf(search, largest), existing, why, search.Size);
			for (int i = 0; i < spots.Count; i++)
			{
				Vector3 spot = new Vector3(spots[i].x, WorldGenerator.instance.GetHeight(spots[i].x, spots[i].y), spots[i].y);
				ZDO anchor = CityAnchor.Save(CityKind.Plains, spot, sizing.Seeds[i], search.Size);
				Plugin.Log.LogInfo("Picked the spot at " + Coords.Of(spot) + " for a city, " + why[i] + ((anchor == null) ? ", but couldn't save its anchor" : ""));
			}
			if (existing.Count + spots.Count < CityCount)
			{
				Plugin.Log.LogWarning("Found room for only " + (existing.Count + spots.Count) + " of the " + CityCount + " cities a world gets - no Plains is left clear of the locations cities keep and of what players built");
			}
			double frequency = System.Diagnostics.Stopwatch.Frequency;
			Plugin.Log.LogInfo("Picked " + spots.Count + " spots for cities, with " + existing.Count + " the world had, of the " + CityCount + " a world gets, from " + search.Measured + " spots " + SearchStep + " meters apart, taking " + StepTimer.Format(search.Ticks * 1000.0 / frequency) + " over " + search.Frames + " frames, the slowest " + StepTimer.Format(search.Worst * 1000.0 / frequency));
			search = null;
			sizing = null;
		}

		/// <summary>
		/// Lists the steps of spots a world's cities are picked from, the best first, each taken only once the ones before
		/// it have no more room - the spots that fit, CityGap apart; then those whose ground around the walls and past the
		/// farms' sides stands any distance from the city's height; then those NearCityGap apart; then those with another
		/// biome under their walls or moat; then those reaching into the water; and last, all of those only as far apart as
		/// cities have to be (see CitySize.RunGap)
		/// </summary>
		/// <param name="search">The finished search of the world's spots</param>
		/// <param name="largest">The size of the largest city in the world, those searched for included</param>
		/// <returns>The steps</returns>
		internal static List<Tier> TiersOf(CitySiteSearch search, CitySize largest)
		{
			List<Vector2> unflawed = search.Usable(NoFlaw);
			List<Vector2> anyBiome = search.Usable(BiomeFlaw);
			List<Vector2> any = search.Usable(WaterFlaw);
			return(new List<Tier>
			{
				new Tier { Name = "on ground that fits", Spots = search.Fitting(BankRise, FarmRise), Gap = CityGap },
				new Tier { Name = "on ground steeper than a city wants", Spots = unflawed, Gap = CityGap },
				new Tier { Name = "nearer another city than a city wants", Spots = unflawed, Gap = NearCityGap },
				new Tier { Name = "with another biome under its walls or moat", Spots = anyBiome, Gap = NearCityGap },
				new Tier { Name = "with water under its walls or moat", Spots = any, Gap = NearCityGap },
				new Tier { Name = "close by another city", Spots = any, Gap = CitySize.RunGap(search.Size, largest) }
			});
		}

		/// <summary>
		/// Picks the spots for the rest of the world's cities, step by step down the tiers, the flattest first in each -
		/// each its tier's gap from the cities before it, away from the locations a city keeps, and on ground never
		/// generated, then, with too few of those, on ground already generated with nothing players built near it
		/// </summary>
		/// <param name="tiers">The steps of spots to pick from, the best first (see TiersOf)</param>
		/// <param name="existing">Where the cities the world has stand, seen from above</param>
		/// <param name="why">What's said of each spot picked, added to in order</param>
		/// <param name="size">How far the new cities may reach</param>
		/// <returns>The new spots, as many as the world needs to have CityCount cities, or as many as it has room for</returns>
		internal static List<Vector2> PickCities(List<Tier> tiers, List<Vector2> existing, List<string> why, CitySize size)
		{
			List<Vector2> taken = new List<Vector2>(existing);
			List<System.Predicate<Vector2>> rules = new List<System.Predicate<Vector2>>
			{
				(Vector2 spot) => AwayFromLocations(At(spot), size.SiteRadius) && ZonesFit(At(spot), true, size.Site),
				(Vector2 spot) => AwayFromLocations(At(spot), size.SiteRadius) && NothingBuilt(At(spot), size.SiteRadius)
			};
			PickInTiers(tiers, taken, rules, CityCount, why);
			return(taken.GetRange(existing.Count, taken.Count - existing.Count));
		}

		/// <summary>
		/// Takes spots tier by tier, the best tier first, until there are enough - in each tier, those each rule allows in
		/// turn, keeping the tier's gap from all those taken before (see Pick)
		/// </summary>
		/// <param name="tiers">The tiers, the best first</param>
		/// <param name="taken">The spots taken, added to</param>
		/// <param name="rules">Which spots may be taken, tried in turn in each tier</param>
		/// <param name="count">How many to have taken at most</param>
		/// <param name="why">The name of the tier each spot was taken from, added to in order</param>
		internal static void PickInTiers(List<Tier> tiers, List<Vector2> taken, List<System.Predicate<Vector2>> rules, int count, List<string> why)
		{
			foreach (Tier tier in tiers)
			{
				foreach (System.Predicate<Vector2> rule in rules)
				{
					int before = taken.Count;
					Pick(tier.Spots, taken, rule, count, tier.Gap);
					for (int i = before; i < taken.Count; i++)
					{
						why.Add(tier.Name);
					}
				}
				if (taken.Count >= count)
				{
					return;
				}
			}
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
		internal static Vector3 At(Vector2 spot)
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
		/// Lists the anchors of the world's cities of a kind (see All)
		/// </summary>
		/// <param name="city">The kind</param>
		/// <returns>Their ZDOs</returns>
		public static List<ZDO> OfKind(CityKind city)
		{
			return(All().FindAll((ZDO anchor) => CityKind.BaseOf(anchor) == city));
		}

		/// <summary>
		/// Measures the ground across a city's spot - the one check of it, for picking the world's cities, the scan and
		/// spawning one. Its middle has to be Plains, and at least FarmSidesNeeded of its sides need Plains above the
		/// water past them for a farm (see CityGateSides.FarmGround), or it's turned down. All of its ground under its
		/// walls and moat (see CitySize.Plains) should be Plains at least AboveWater over the water, with every corner of
		/// the zones under it Plains too - ground that isn't is noted as its flaw, the worst found, which a city only goes
		/// on when the world has nowhere better (see TiersOf). It notes the height its ground would be leveled to, how far
		/// the ground around its walls stands from that, and how far the ground past each side does, for the limits to be
		/// checked against (see Fits)
		/// </summary>
		/// <remarks>
		/// A zone's heightmap gives everything on it the biome of its nearest corner (see Heightmap.GetBiome), which is
		/// what the farms' crops grow by, so a zone with a corner in another biome would put part of a farm in it however
		/// Plains the ground itself is
		/// </remarks>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>What was found</returns>
		internal static Survey Measure(Vector2 spot, CitySize size)
		{
			WorldGenerator world = WorldGenerator.instance;
			Survey survey = new Survey { Spot = spot };
			float water = ZoneSystem.instance.m_waterLevel;
			// Only a flaw worse than the one noted is kept, so nothing is worked out for the rest, and once the worst is
			// noted no other point can change what was found
			for (int i = 0; i < size.SamplePoints.Count && survey.FlawRank < WaterFlaw; i++)
			{
				Vector2 offset = size.SamplePoints[i];
				float x = spot.x + offset.x;
				float z = spot.y + offset.y;
				Heightmap.Biome biome = world.GetBiome(x, z);
				if (biome != Heightmap.Biome.Plains)
				{
					if (offset == Vector2.zero)
					{
						survey.Failed = BiomeWords(MiddleWords, "its middle is in the ", biome, "");
						survey.At = new Vector2(x, z);
						return(survey);
					}
					if (survey.FlawRank < BiomeFlaw)
					{
						AddFlaw(ref survey, BiomeFlaw, BiomeWords(GroundWords, "the ground under its walls and moat reaches into the ", biome, ""), new Vector2(x, z));
					}
				}
				else if (world.GetHeight(x, z) < water + AboveWater)
				{
					AddFlaw(ref survey, WaterFlaw, "the ground under its walls and moat reaches into the water", new Vector2(x, z));
				}
			}
			if (survey.FlawRank == NoFlaw)
			{
				List<Vector2> corners = ScratchCorners();
				ZoneCorners(spot - Vector2.one * size.Plains, spot + Vector2.one * size.Plains, corners);
				for (int i = 0; i < corners.Count; i++)
				{
					Vector2 corner = corners[i];
					Heightmap.Biome biome = world.GetBiomeSector(corner.x, corner.y).Biome;
					if (biome != Heightmap.Biome.Plains)
					{
						AddFlaw(ref survey, BiomeFlaw, BiomeWords(CornerWords, "a zone under its walls and moat takes in the ", biome, " from a corner"), corner);
						break;
					}
				}
			}
			survey.Level = LevelAt(spot, size);
			survey.Sides = new float[CityLayout.Sides.Length];
			for (int side = 0; side < survey.Sides.Length; side++)
			{
				survey.Sides[side] = CityGateSides.FarmGround(spot, side, survey.Level, water, size);
			}
			survey.FarmRise = FarmRiseOf(survey.Sides);
			if (float.IsPositiveInfinity(survey.FarmRise))
			{
				survey.Failed = "fewer than " + FarmSidesNeeded + " of its sides have Plains above the water past them for a farm";
				return(survey);
			}
			foreach (Vector2 offset in size.BankPoints)
			{
				survey.BankRise = Mathf.Max(survey.BankRise, Stands(world.GetHeight(spot.x + offset.x, spot.y + offset.y), survey.Level, water));
			}
			return(survey);
		}

		/// <summary>
		/// Notes what's wrong with the ground under a spot's walls and moat, when it's worse than what was noted before
		/// </summary>
		/// <param name="survey">What was found at the spot</param>
		/// <param name="rank">How bad it is (BiomeFlaw or WaterFlaw)</param>
		/// <param name="flaw">What's wrong</param>
		/// <param name="at">Where, seen from above</param>
		internal static void AddFlaw(ref Survey survey, int rank, string flaw, Vector2 at)
		{
			if (rank > survey.FlawRank)
			{
				survey.FlawRank = rank;
				survey.Flaw = flaw;
				survey.FlawAt = at;
			}
		}

		/// <summary>
		/// Works out about the height a city's ground would be leveled to at a spot - the middle of the world's heights
		/// inside the farthest its walls may reach, read every SampleStep, the way the city's own is worked out inside its
		/// moat (see CityPlan.Level)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>The height</returns>
		internal static float LevelAt(Vector2 spot, CitySize size)
		{
			WorldGenerator world = WorldGenerator.instance;
			if (levelHeights == null)
			{
				levelHeights = new List<float>();
			}
			List<float> heights = levelHeights;
			heights.Clear();
			List<float> steps = size.LevelSteps;
			for (int x = 0; x < steps.Count; x++)
			{
				for (int z = 0; z < steps.Count; z++)
				{
					heights.Add(world.GetHeight(spot.x + steps[x], spot.y + steps[z]));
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
			// The FarmSidesNeeded-th nearest is the one with fewer than that nearer than it, counting those as near too
			for (int i = 0; i < sides.Length; i++)
			{
				int nearer = 0;
				int asNear = 0;
				for (int j = 0; j < sides.Length; j++)
				{
					if (sides[j] < sides[i])
					{
						nearer++;
					}
					if (sides[j] <= sides[i])
					{
						asNear++;
					}
				}
				if (nearer < FarmSidesNeeded && FarmSidesNeeded <= asNear)
				{
					return(sides[i]);
				}
			}
			return(float.PositiveInfinity);
		}

		/// <summary>
		/// Checks whether what was found at a spot fits a city - nothing that turns it down or is wrong with the ground
		/// under its walls and moat, and the ground around its walls and past the sides its farms would go on standing no
		/// farther from its height than the limits given
		/// </summary>
		/// <param name="survey">What was found (see Measure)</param>
		/// <param name="bank">How far the ground around its walls may stand from its height</param>
		/// <param name="farm">How far the ground past its farms' sides may</param>
		/// <returns>True when it fits</returns>
		internal static bool Fits(Survey survey, float bank = BankRise, float farm = FarmRise)
		{
			return(survey.Failed == null && survey.FlawRank == NoFlaw && survey.BankRise <= bank && survey.FarmRise <= farm);
		}

		/// <summary>
		/// Says what's wrong with the ground at a spot for a city, measured as the world's cities are picked (see Measure)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>What's wrong with it, or null when it fits</returns>
		internal static string GroundProblem(Vector3 spot, CitySize size)
		{
			return(Problem(Measure(new Vector2(spot.x, spot.z), size)));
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
				return(survey.Failed + (survey.At.HasValue ? " at " + Where(survey.At.Value) : ""));
			}
			if (survey.Flaw != null)
			{
				return(survey.Flaw + (survey.FlawAt.HasValue ? " at " + Where(survey.FlawAt.Value) : ""));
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
			ZoneCorners(min, max, corners);
			return(corners);
		}

		/// <summary>
		/// Fills a list with the corners of the zones a stretch of ground reaches into, seen from above (see ZoneCorners),
		/// emptying it first
		/// </summary>
		/// <param name="min">The stretch's corner with the lowest x and z</param>
		/// <param name="max">Its corner with the highest</param>
		/// <param name="corners">The list to fill</param>
		internal static void ZoneCorners(Vector2 min, Vector2 max, List<Vector2> corners)
		{
			corners.Clear();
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
		}

		/// <summary>
		/// The lists Measure and CityGateSides.Farmable read zone corners into, kept for each thread so measuring a spot
		/// makes none, and the heights LevelAt reads
		/// </summary>
		[System.ThreadStatic]
		private static List<Vector2> measureCorners;
		[System.ThreadStatic]
		private static List<Vector2> farmCorners;
		[System.ThreadStatic]
		private static List<float> levelHeights;

		/// <summary>
		/// What's wrong with a spot's ground, by the biome it names - its middle in it, the ground under its walls and
		/// moat reaching into it, and a zone under them taking it in from a corner - worked out once for each biome
		/// </summary>
		private static readonly Dictionary<int, string> MiddleWords = new Dictionary<int, string>();
		private static readonly Dictionary<int, string> GroundWords = new Dictionary<int, string>();
		private static readonly Dictionary<int, string> CornerWords = new Dictionary<int, string>();

		/// <summary>
		/// Gets the list Measure reads a spot's zone corners into
		/// </summary>
		/// <returns>The list</returns>
		private static List<Vector2> ScratchCorners()
		{
			if (measureCorners == null)
			{
				measureCorners = new List<Vector2>();
			}
			return(measureCorners);
		}

		/// <summary>
		/// Gets the list CityGateSides.Farmable reads a side's zone corners into
		/// </summary>
		/// <returns>The list</returns>
		internal static List<Vector2> ScratchFarmCorners()
		{
			if (farmCorners == null)
			{
				farmCorners = new List<Vector2>();
			}
			return(farmCorners);
		}

		/// <summary>
		/// Gets the words for what's wrong with a spot's ground naming a biome, putting them together the first time
		/// </summary>
		/// <param name="known">The words already put together for this kind, by biome</param>
		/// <param name="before">The words before the biome</param>
		/// <param name="biome">The biome</param>
		/// <param name="after">The words after it</param>
		/// <returns>The words</returns>
		internal static string BiomeWords(Dictionary<int, string> known, string before, Heightmap.Biome biome, string after)
		{
			lock (known)
			{
				if (!known.TryGetValue((int)biome, out string words))
				{
					words = before + biome + after;
					known[(int)biome] = words;
				}
				return(words);
			}
		}

		/// <summary>
		/// Writes a spot seen from above for a message
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The words</returns>
		private static string Where(Vector2 spot)
		{
			return("(" + Mathf.RoundToInt(spot.x) + ", " + Mathf.RoundToInt(spot.y) + ")");
		}

		/// <summary>
		/// Checks whether the zones under a city's ground have never been generated, or have all been, as asked
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="ungenerated">True for zones never generated</param>
		/// <param name="siteReach">How far from its plaza its ground reaches along x and z</param>
		/// <returns>True when they are</returns>
		internal static bool ZonesFit(Vector3 spot, bool ungenerated, float siteReach = SiteReach)
		{
			if (!ungenerated)
			{
				return(true);
			}
			for (float x = -siteReach; x <= siteReach + ZoneSystem.c_ZoneSize; x += ZoneSystem.c_ZoneSize)
			{
				for (float z = -siteReach; z <= siteReach + ZoneSystem.c_ZoneSize; z += ZoneSystem.c_ZoneSize)
				{
					Vector3 at = spot + new Vector3(Mathf.Min(x, siteReach), 0f, Mathf.Min(z, siteReach));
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
		/// <param name="siteRadius">How far from there its ground reaches</param>
		/// <returns>True when it does</returns>
		internal static bool AwayFromLocations(Vector3 spot, float siteRadius = SiteRadius)
		{
			return(!NearKeptLocation(spot, out ZoneSystem.LocationInstance _, siteRadius));
		}

		/// <summary>
		/// Says which location a city's ground at a spot would come too near, for the scan (see NearKeptLocation)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="siteRadius">How far from there its ground reaches</param>
		/// <returns>The location's name, where it stands and how far from the spot, or null when it keeps clear of them
		/// all</returns>
		internal static string KeptLocationWords(Vector3 spot, float siteRadius)
		{
			if (!NearKeptLocation(spot, out ZoneSystem.LocationInstance near, siteRadius))
			{
				return(null);
			}
			if (near.m_location == null)
			{
				return("the world's start");
			}
			Vector2 at = new Vector2(near.m_position.x, near.m_position.z);
			return(near.m_location.m_prefabName + " at " + Where(at) + ", " + Mathf.RoundToInt(Utils.DistanceXZ(near.m_position, spot)) + " meters away");
		}

		/// <summary>
		/// Finds a location the world planned that a city's ground at a spot would come too near - the start within
		/// StartGap, or another it keeps (see Keeps) within LocationGap past its own reach
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="near">The location, with no location of its own when it's the start found by StartClearance</param>
		/// <param name="siteRadius">How far from the plaza the city's ground reaches</param>
		/// <returns>True when there is one</returns>
		internal static bool NearKeptLocation(Vector3 spot, out ZoneSystem.LocationInstance near, float siteRadius = SiteRadius)
		{
			near = default(ZoneSystem.LocationInstance);
			if (StartClearance.NearStart(spot))
			{
				return(true);
			}
			string start = ((Game.instance != null && !string.IsNullOrEmpty(Game.instance.m_StartLocation)) ? Game.instance.m_StartLocation : "StartTemple");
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
					near = instance;
					return(true);
				}
			}
			return(false);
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
		/// <param name="siteRadius">How far from there its ground reaches</param>
		/// <returns>True when there's nothing</returns>
		internal static bool NothingBuilt(Vector3 spot, float siteRadius = SiteRadius)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(spot, siteRadius + LocationGap, zdos);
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
