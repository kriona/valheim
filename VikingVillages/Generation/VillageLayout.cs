using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out a village on an abandoned farm's ground, with its farmhouses in the middle and its fields and pens packed
	/// in around them, in place of the generator scattering every room of the farm anywhere inside it
	/// </summary>
	/// <remarks>
	/// It places the rooms the way the generator's radial camp does - as many as its widened room count, but no more
	/// farmhouses than the game's own count would have, each a weighted pick among the farm's
	/// rooms, at a random spot inside the fence on ground that isn't too steep or low, facing the way the room asks,
	/// clear of the rooms already placed, the oaks around (see VillageOaks) and the game's locations standing there (see
	/// FarmNearbyLocations), then the fence around them - except that
	/// the farmhouses are placed first, within HouseShare of the fence's radius from the middle - or one built from a
	/// blueprint too deep for that, as far past it as keeps its front clear of the plaza (see BlueprintBand), or one with
	/// no room there, out to the farm's reach (see OuterBand) - then
	/// the rest. The fields, the village's own pens and its windmill take their room once the station buildings and the
	/// fewest houses it needs stand (see VillageFarmhouses.ShortOf), nearest the fence first (see
	/// FarmPlots.SpotsOutward), and any farmhouses past those and the rest keep clear of them. No room covers the open
	/// ground within PlazaRadius of the middle, where the bonfire goes. The game's pens, rooms with an animal spawner in
	/// them, are left out. It runs with the generator's random numbers seeded, so a farm comes out the same each time
	/// </remarks>
	internal static class VillageLayout
	{
		/// <summary>
		/// How far out from the middle a farmhouse can stand, and how far out a pen has to, as shares of the fence's
		/// radius
		/// </summary>
		private const float HouseShare = 0.45f;
		private const float PenShare = 0.65f;

		/// <summary>
		/// The least distance from the middle a farmhouse can stand out to, in meters, however small the farm, so a small
		/// farm still has room for its farmhouses past the plaza - no farther than the farm's reach
		/// </summary>
		private const float HouseReachMin = 15f;

		/// <summary>
		/// How far from the middle the ground is kept clear of rooms for the bonfire and the vikings gathered around it,
		/// in meters
		/// </summary>
		internal const float PlazaRadius = 7f;

		/// <summary>
		/// The steps a player turns a piece in as they build, in degrees, as Player.m_placeRotationDegrees has them - a
		/// house is turned only in these, so what a player builds beside it can line up with it
		/// </summary>
		internal const float BuildStep = 22.5f;

		/// <summary>
		/// The order the kinds of room are placed in, and their names in the log
		/// </summary>
		private const int FarmhouseKind = 0;
		private const int OtherKind = 1;
		private const int PenKind = 2;
		private static readonly string[] kindNames = { "farmhouse", "other", "pen" };

		/// <summary>
		/// How many spots are tried for each room the farm gets, the same as the generator
		/// </summary>
		private const int TriesPerRoom = 20;

		/// <summary>
		/// How many picks are made for a room past the game's own count before giving up on one that isn't a farmhouse
		/// </summary>
		private const int RepickTries = 10;

		/// <summary>
		/// How far below a spot's ground can be at the most for a room, the same as the generator, in meters
		/// </summary>
		private const float AltitudeOffset = 30f;

		/// <summary>
		/// How far either side of a spot the world's heights are read to work out how the ground slopes there, in meters
		/// </summary>
		private const float SlopeStep = 1f;

		/// <summary>
		/// Whether each room is a pen, by its room data
		/// </summary>
		private static readonly Dictionary<DungeonDB.RoomData, bool> pens = new Dictionary<DungeonDB.RoomData, bool>();

		/// <summary>
		/// How far out past the nearest it can stand a house built from a blueprint can stand at the least, however far
		/// out the farmhouses' band ends, in meters - room for a deep design to be placed, and for its turn to be off by
		/// up to half a building step, which brings a corner of its front nearer the plaza
		/// </summary>
		private const float BandSlack = 3f;

		/// <summary>
		/// The ground a room or house takes up, seen from above - where its middle is, which way it faces, and half its
		/// size across and deep
		/// </summary>
		internal struct Footprint
		{
			public Vector3 Center;
			public Quaternion Rotation;
			public Vector2 Half;
		}

		/// <summary>
		/// The houses built from blueprints in the farm being generated
		/// </summary>
		private static readonly List<Footprint> blueprintHouses = new List<Footprint>();

		/// <summary>
		/// Forgets which rooms are pens when leaving a world, since its room data goes with it
		/// </summary>
		public static void Forget()
		{
			pens.Clear();
		}

		/// <summary>
		/// Lays out a village's farm being generated, in place of the generator's radial camp
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <returns>False when it isn't a village's farm, so the generator lays it out itself</returns>
		public static bool Generate(DungeonGenerator generator, ZoneSystem.SpawnMode mode)
		{
			if (!VillageFarmhouses.IsVillageFarm(generator, mode))
			{
				return(false);
			}
			Generating = true;
			try
			{
				Lay(generator, mode);
			}
			finally
			{
				Generating = false;
			}
			return(true);
		}

		/// <summary>
		/// Whether a village's farm is being laid out, while the ground the game's own placing reads is taken from the
		/// world's heights where its terrain isn't loaded (see GroundHeight and FarmGroundPatch)
		/// </summary>
		public static bool Generating { get; private set; }

		/// <summary>
		/// Lays out a village's farm - its rooms, farmhouses first, then its fence (see Generate)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="mode">How the farm is being placed</param>
		private static void Lay(DungeonGenerator generator, ZoneSystem.SpawnMode mode)
		{
			float radius = Random.Range(generator.m_campRadiusMin, generator.m_campRadiusMax);
			float reach = Mathf.Max(0f, radius - generator.m_perimeterBuffer);
			float steepest = Mathf.Cos(Mathf.Deg2Rad * generator.m_maxTilt);
			int wanted = Random.Range(generator.m_minRooms, generator.m_maxRooms);
			// The rooms are picked first and placed farmhouses first, so the fields don't take the middle before them. The
			// game's pens are left out, since the village builds pens of its own for the animals it keeps (see FarmPens),
			// and from the Swamp on so are its woodpiles, leaving the room to the fields and pens
			bool woodpiles = !LeavesOutWoodpiles(VillageCooking.BiomeAt(generator.transform.position));
			List<DungeonDB.RoomData> rooms = PickRooms<DungeonDB.RoomData>(wanted, VillageFarmhouses.RoomScale, () => generator.GetRandomWeightedRoom(false), (DungeonDB.RoomData room) => room.RoomInPrefab != null && !IsPen(room) && (woodpiles || !IsWoodpile(room)), IsFarmhouse);
			int[] picked = new int[kindNames.Length];
			int[] placed = new int[kindNames.Length];
			float[] nearest = new float[kindNames.Length];
			for (int kind = 0; kind < kindNames.Length; kind++)
			{
				nearest[kind] = float.MaxValue;
			}
			Vector3 middle = generator.transform.position;
			blueprintHouses.Clear();
			FarmPlots.StartFarm();
			List<VillageBlueprints.Design> plan = PlanBlueprints(generator, rooms);
			int biomeIndex = VillageCooking.BiomeAt(middle);
			bool walled = VillageStakeWall.GetsWall(biomeIndex);
			int farmhouseIndex = 0;
			int blueprintsBuilt = 0;
			int stations = BlueprintPlan.StationCount(plan);
			bool grounds = false;
			for (int kind = FarmhouseKind; kind <= PenKind; kind++)
			{
				// A farm that never had the fewest houses it needs plans its fields, pens and windmill with every farmhouse
				// placed, still ahead of the other rooms, which keep clear of them
				if (kind == OtherKind && !grounds)
				{
					PlanGrounds(generator, middle, reach, (walled ? radius : 0f));
				}
				float near = ((kind == PenKind) ? reach * PenShare : 0f);
				float far = ((kind == FarmhouseKind) ? HouseReach(reach) : reach);
				foreach (DungeonDB.RoomData room in rooms)
				{
					if (Kind(room) != kind)
					{
						continue;
					}
					// The fields, pens and windmill take their room as soon as the farm has its station buildings and the
					// fewest houses it needs, and the farmhouses after that go in the room left
					if (kind == FarmhouseKind && !grounds && farmhouseIndex >= stations && VillageFarmhouses.ShortOf(generator, out int _, out int _) == 0)
					{
						grounds = true;
						PlanGrounds(generator, middle, reach, (walled ? radius : 0f));
					}
					picked[kind]++;
					// In a village built from blueprints, each farmhouse is built from its design instead, or when the design
					// finds no room from another of its station folder's for a station building, or else from a tier A
					// house - and when none does, from the game's farmhouse in the Meadows, and left out past it
					if (kind == FarmhouseKind && plan != null)
					{
						VillageBlueprints.Design design = ((farmhouseIndex < plan.Count) ? plan[farmhouseIndex] : null);
						farmhouseIndex++;
						if (BuildPlanned(generator, design, middle, far, reach, mode, biomeIndex))
						{
							// The house just built is the last noted
							blueprintsBuilt++;
							placed[kind]++;
							nearest[kind] = Mathf.Min(nearest[kind], Utils.DistanceXZ(blueprintHouses[blueprintHouses.Count - 1].Center, middle));
							continue;
						}
						if (!BlueprintPlan.BuildsGameFarmhouses(biomeIndex))
						{
							continue;
						}
					}
					for (int tries = 0; tries < TriesPerRoom; tries++)
					{
						Vector3 point = middle + Quaternion.Euler(0f, Random.Range(0, 360), 0f) * Vector3.forward * Random.Range(near, far);
						GroundData(ref point, out Vector3 normal);
						if (normal.y < steepest || point.y - AltitudeOffset < generator.m_minAltitude)
						{
							continue;
						}
						Quaternion rotation = generator.GetCampRoomRotation(room, point);
						if (CoversPlaza(RoomFootprint(room.RoomInPrefab, point, rotation), middle) || OverlapsReserved(room.RoomInPrefab, point, rotation) || generator.TestCollision(room.RoomInPrefab, point, rotation))
						{
							continue;
						}
						generator.PlaceRoom(room, point, rotation, null, mode);
						placed[kind]++;
						nearest[kind] = Mathf.Min(nearest[kind], Utils.DistanceXZ(point, middle));
						break;
					}
				}
				// A farm with fewer farmhouses than its biome has station folders still gets a building from each, past
				// its farmhouses
				for (; kind == FarmhouseKind && plan != null && farmhouseIndex < plan.Count; farmhouseIndex++)
				{
					picked[kind]++;
					if (BuildPlanned(generator, plan[farmhouseIndex], middle, far, reach, mode, biomeIndex))
					{
						blueprintsBuilt++;
						placed[kind]++;
						nearest[kind] = Mathf.Min(nearest[kind], Utils.DistanceXZ(blueprintHouses[blueprintHouses.Count - 1].Center, middle));
					}
				}
				// Past the Meadows, a farm short of houses gets those it was planned and is missing on moved ground, while
				// the fields, pens and fence haven't taken their room yet
				if (kind == FarmhouseKind && plan != null && !BlueprintPlan.BuildsGameFarmhouses(biomeIndex) && placed[kind] < picked[kind])
				{
					int before = blueprintHouses.Count;
					int built = BuildMissingHouses(generator, picked[kind] - placed[kind], middle, far, reach, mode, biomeIndex);
					blueprintsBuilt += built;
					placed[kind] += built;
					for (int i = before; i < blueprintHouses.Count; i++)
					{
						nearest[kind] = Mathf.Min(nearest[kind], Utils.DistanceXZ(blueprintHouses[i].Center, middle));
					}
				}
			}
			// A walled village's stake wall stands where its fence would, built along with its paths
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			if (walled && zdo != null)
			{
				zdo.Set(VillageFarmhouses.FenceKey, radius);
			}
			else if (generator.m_perimeterSections > 0)
			{
				generator.PlaceWall(radius, generator.m_perimeterSections, mode);
			}
			string summary = "Laid out the farm at " + Coords.Of(middle) + " with its " + (walled ? "stake wall" : "fence") + " " + radius.ToString("F0") + "m out:";
			for (int kind = 0; kind < kindNames.Length; kind++)
			{
				summary += " " + placed[kind] + "/" + picked[kind] + " " + kindNames[kind] + ((placed[kind] > 0) ? " (nearest " + nearest[kind].ToString("F0") + "m)" : "");
			}
			summary += ", " + blueprintsBuilt + " of the farmhouses built from " + ((plan != null) ? plan.Count : 0) + " planned blueprints, kept clear of " + VillageOaks.FarmOakCount + " oaks and " + FarmNearbyLocations.FarmSpotCount + " locations";
			Plugin.Log.LogInfo(summary);
		}

		/// <summary>
		/// Plans a farm's big pens, fields, small pens and windmill, in that order, each clear of what's placed and planned
		/// before it
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="wallRadius">How far from the middle its stake wall stands, in meters, or 0 when it has none</param>
		private static void PlanGrounds(DungeonGenerator generator, Vector3 middle, float reach, float wallRadius)
		{
			List<FarmPens.Pen> pens = new List<FarmPens.Pen>();
			FarmPens.PlaceSized(generator, middle, reach, PlazaRadius, wallRadius, true, pens);
			FarmPlots.Plan(generator, middle, reach, PlazaRadius);
			FarmPens.PlaceSized(generator, middle, reach, PlazaRadius, wallRadius, false, pens);
			FarmPens.Note(generator, middle, pens);
			FarmMill.Plan(generator, middle, reach, PlazaRadius);
		}

		/// <summary>
		/// Builds the houses a farm is short of (see VillageFarmhouses.ShortOf) from its biome's tier A designs, smallest
		/// first, each where the ground is raised or dug to suit it when none fits as it is, the way a required building
		/// is (see BuildBlueprint). A farm with enough houses rolls no random numbers here, so the rest of it comes out the
		/// same
		/// </summary>
		/// <param name="generator">The farm's generator, with its farmhouses just placed</param>
		/// <param name="leftOut">How many of its planned farmhouses found no room, the most it builds</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="far">How far from the middle a farmhouse can stand, in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>How many it built</returns>
		private static int BuildMissingHouses(DungeonGenerator generator, int leftOut, Vector3 middle, float far, float reach, ZoneSystem.SpawnMode mode, int biome)
		{
			int missing = VillageFarmhouses.ShortOf(generator, out int _, out int houses);
			if (missing == 0 || !VillageBlueprints.ForBiome(VillageCooking.GameBiomeAt(middle), out List<List<VillageBlueprints.Design>> stationFolders, out List<VillageBlueprints.Design> designs))
			{
				return(0);
			}
			List<VillageBlueprints.Design> order = BlueprintPlan.Fallbacks(null, stationFolders, designs);
			int wanted = Mathf.Min(missing, leftOut);
			int built = 0;
			while (built < wanted && order.Exists((VillageBlueprints.Design design) => BuildBlueprint(generator, design, middle, far, reach, mode, biome, true)))
			{
				built++;
			}
			Plugin.Log.LogInfo("Built " + built + " of the " + missing + " houses the farm at " + Coords.Of(middle) + " was short of, with " + houses + " of the " + (houses + missing) + " it needs, letting the ground be moved to suit them");
			return(built);
		}

		/// <summary>
		/// Builds one more house in a farm being generated from one of its biome's tier A designs, smallest first, for a
		/// farm short of houses (see VillageFarmhouses.EnsureHouses)
		/// </summary>
		/// <param name="generator">The farm's generator, with its rooms just placed</param>
		/// <param name="reach">How far from the farm's middle its rooms can stand, in meters</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <returns>True when one found room and was built</returns>
		internal static bool BuildTierAHouse(DungeonGenerator generator, float reach, ZoneSystem.SpawnMode mode)
		{
			Vector3 middle = generator.transform.position;
			return(BuildFallback(generator, null, middle, HouseReach(reach), reach, mode, VillageCooking.BiomeAt(middle)));
		}

		/// <summary>
		/// Picks the designs a farm's farmhouses are built from, when its village's biome has blueprints (see
		/// BlueprintPlan.Pick) - a building from each station folder even when it has fewer farmhouses than that - noting
		/// in its generator the crafting stations its station buildings bring, which are all it gets, when its biome has
		/// station buildings of its own
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="rooms">The farm's rooms, as picked</param>
		/// <returns>A design for each farmhouse in the order they're placed, and any station buildings past them, null for
		/// one built as the game's own, or null when the biome has no blueprints, so every farmhouse is the game's
		/// own</returns>
		private static List<VillageBlueprints.Design> PlanBlueprints(DungeonGenerator generator, List<DungeonDB.RoomData> rooms)
		{
			Heightmap.Biome biome = VillageCooking.GameBiomeAt(generator.transform.position);
			if (!VillageBlueprints.ForBiome(biome, out List<List<VillageBlueprints.Design>> stationFolders, out List<VillageBlueprints.Design> houses))
			{
				return(null);
			}
			int farmhouses = rooms.FindAll((DungeonDB.RoomData room) => Kind(room) == FarmhouseKind).Count;
			List<VillageBlueprints.Design> plan = BlueprintPlan.Pick(Mathf.Max(farmhouses, stationFolders.Count), stationFolders, houses, (int count) => Random.Range(0, count));
			List<string> stations = new List<string>();
			foreach (VillageBlueprints.Design design in plan)
			{
				if (design == null || string.Equals(design.Kind, BlueprintPlan.HousesFolder, System.StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				foreach (string station in design.Stations)
				{
					// A cauldron cooks only over its cookhouse's fire, so one whose cookhouse found no room isn't put up elsewhere
					if (!stations.Contains(station) && station != VillageCooking.CauldronPrefab)
					{
						stations.Add(station);
					}
				}
			}
			// A biome with no station buildings of its own, past a cookhouse it borrows, gets its usual stations, put up as
			// any village's are
			if (stationFolders.Exists((List<VillageBlueprints.Design> folder) => folder.Count > 0 && BlueprintPlan.FolderIsBiome(folder[0].Biome, biome.ToString())))
			{
				VillageBlueprints.RecordStations(generator, stations);
			}
			Plugin.Log.LogInfo("Planned the " + farmhouses + " farmhouses of the " + biome + " village at " + Coords.Of(generator.transform.position) + " from blueprints: " + string.Join(", ", plan.ConvertAll((VillageBlueprints.Design design) => (design != null) ? design.Name : "the game's farmhouse")));
			return(plan);
		}

		/// <summary>
		/// Picks a farm's rooms, as many as it wants - a widened farm gets more rooms to fill its ground, but only as many
		/// farmhouses as its first CapIndex picks come to, the game's own count of rooms, since each brings more vikings. A
		/// farmhouse picked past that is picked again, up to RepickTries times before the room is given up on, and a
		/// pick that isn't usable gives the room up at once
		/// </summary>
		/// <typeparam name="T">The kind of room</typeparam>
		/// <param name="wanted">How many rooms the farm wants</param>
		/// <param name="roomScale">How many times as many rooms the farm gets as the game would give it</param>
		/// <param name="pick">Picks a room at random, or null when it found none</param>
		/// <param name="usable">Checks whether a room picked can be placed</param>
		/// <param name="isFarmhouse">Checks whether a usable room is a farmhouse</param>
		/// <returns>The rooms, in the order they were picked</returns>
		internal static List<T> PickRooms<T>(int wanted, float roomScale, System.Func<T> pick, System.Func<T, bool> usable, System.Func<T, bool> isFarmhouse) where T : class
		{
			List<T> rooms = new List<T>();
			int capAt = CapIndex(wanted, roomScale);
			int farmhousesMax = int.MaxValue;
			int farmhouses = 0;
			for (int i = 0; i < wanted; i++)
			{
				// Set as each pick starts, so the cap comes in after the game's own count of picks even when one of them
				// found no room
				if (i == capAt)
				{
					farmhousesMax = farmhouses;
				}
				T room = null;
				for (int tries = 0; tries < RepickTries && room == null; tries++)
				{
					room = pick();
					if (room != null && usable(room) && isFarmhouse(room) && farmhouses >= farmhousesMax)
					{
						room = null;
					}
				}
				if (room == null || !usable(room))
				{
					continue;
				}
				rooms.Add(room);
				if (isFarmhouse(room))
				{
					farmhouses++;
				}
			}
			return(rooms);
		}

		/// <summary>
		/// Works out how many of a widened farm's picks come to the game's own count of rooms, after which it gets no more
		/// farmhouses than it has
		/// </summary>
		/// <param name="wanted">How many rooms the farm wants</param>
		/// <param name="roomScale">How many times as many rooms the farm gets as the game would give it</param>
		/// <returns>The number of picks, at least 1</returns>
		internal static int CapIndex(int wanted, float roomScale)
		{
			return(Mathf.Max(1, Mathf.RoundToInt(wanted / roomScale)));
		}

		/// <summary>
		/// Works out how far from a farm's middle its farmhouses can stand - HouseShare of its reach, or HouseReachMin when
		/// that's more and the farm reaches that far, and always past the plaza
		/// </summary>
		/// <param name="reach">How far from its middle the farm's rooms can stand, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float HouseReach(float reach)
		{
			return(Mathf.Max(PlazaRadius + 1f, Mathf.Max(reach * HouseShare, Mathf.Min(HouseReachMin, reach))));
		}

		/// <summary>
		/// Works out how far from a farm's middle a house built from a design can stand, turned with its doors toward the
		/// middle - no nearer than keeps its front, the side its doors face from, clear of the plaza, and out to the
		/// farmhouses' band or BandSlack past that nearest, whichever is farther, but no farther than keeps its back within
		/// the farm's reach
		/// </summary>
		/// <param name="half">Half the design's size across and deep, before it's turned</param>
		/// <param name="doors">Which way its doors face, unturned, level and of length 1</param>
		/// <param name="far">How far from the middle a farmhouse can stand (see HouseReach), in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="near">Set to the least distance its middle can stand from the farm's middle, in meters</param>
		/// <param name="farthest">Set to the most, in meters</param>
		/// <returns>False when it's too deep for the farm, with its back past the farm's reach wherever its front is clear
		/// of the plaza</returns>
		internal static bool BlueprintBand(Vector2 half, Vector3 doors, float far, float reach, out float near, out float farthest)
		{
			float depth = Depth(half, doors);
			near = PlazaRadius + depth;
			farthest = Mathf.Min(Mathf.Max(far, near + BandSlack), reach - depth);
			return(farthest >= near);
		}

		/// <summary>
		/// Works out how far past its band a house built from a design can stand when it finds no room in the band (see
		/// BlueprintBand), turned with its doors toward the middle - out to where its back reaches the farm's reach
		/// </summary>
		/// <param name="half">Half the design's size across and deep, before it's turned</param>
		/// <param name="doors">Which way its doors face, unturned, level and of length 1</param>
		/// <param name="farthest">The farthest its middle can stand in its band, in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="outermost">Set to the farthest its middle can stand past the band, in meters</param>
		/// <returns>False when the band already reaches that far</returns>
		internal static bool OuterBand(Vector2 half, Vector3 doors, float farthest, float reach, out float outermost)
		{
			outermost = reach - Depth(half, doors);
			return(outermost > farthest);
		}

		/// <summary>
		/// Works out how far a house built from a design reaches from its middle along the way its doors face, which is
		/// turned toward the farm's middle
		/// </summary>
		/// <param name="half">Half the design's size across and deep, before it's turned</param>
		/// <param name="doors">Which way its doors face, unturned, level and of length 1</param>
		/// <returns>The distance, in meters</returns>
		internal static float Depth(Vector2 half, Vector3 doors)
		{
			return(Mathf.Abs(doors.x) * half.x + Mathf.Abs(doors.z) * half.y);
		}

		/// <summary>
		/// Works out the least reach a farm needs for a house built from a design to stand around its plaza, with its
		/// front clear of the plaza, its back within the reach, and BandSlack between for it to move along the band
		/// </summary>
		/// <param name="half">Half the design's size across and deep, before it's turned</param>
		/// <param name="doors">Which way its doors face, unturned, level and of length 1</param>
		/// <returns>The reach, in meters</returns>
		internal static float HouseFitReach(Vector2 half, Vector3 doors)
		{
			return(PlazaRadius + 2f * Depth(half, doors) + BandSlack);
		}

		/// <summary>
		/// Finds the ground at a spot and how it slopes, the way the generator does - from the terrain where it's loaded,
		/// and from the world's own heights where it isn't (see GroundHeight)
		/// </summary>
		/// <param name="point">The spot, set to the ground's height there</param>
		/// <param name="normal">Set to the ground's slope there, as its normal</param>
		public static void GroundData(ref Vector3 point, out Vector3 normal)
		{
			ZoneSystem.instance.GetGroundData(ref point, out normal, out Heightmap.Biome _, out Heightmap.BiomeArea _, out Heightmap terrain);
			if (terrain == null)
			{
				GroundFromWorld(ref point, ref normal);
			}
		}

		/// <summary>
		/// Sets a spot's height and slope from the world's own heights, which the terrain is built from, for a spot whose
		/// terrain isn't loaded (see GroundHeight)
		/// </summary>
		/// <param name="point">The spot, set to the ground's height there</param>
		/// <param name="normal">Set to the ground's slope there, as its normal</param>
		public static void GroundFromWorld(ref Vector3 point, ref Vector3 normal)
		{
			WorldGenerator world = WorldGenerator.instance;
			if (world == null)
			{
				return;
			}
			point.y = world.GetHeight(point.x, point.z);
			float east = world.GetHeight(point.x + SlopeStep, point.z);
			float west = world.GetHeight(point.x - SlopeStep, point.z);
			float north = world.GetHeight(point.x, point.z + SlopeStep);
			float south = world.GetHeight(point.x, point.z - SlopeStep);
			normal = new Vector3(west - east, 2f * SlopeStep, south - north).normalized;
		}

		/// <summary>
		/// Finds the ground's height at a spot - from the terrain where it's loaded, and from the world's own heights where
		/// it isn't
		/// </summary>
		/// <remarks>
		/// A farm being generated can reach past its zone into one whose terrain isn't loaded - always on a dedicated
		/// server, which generates each zone with only its own terrain - where the game's raycast finds nothing and leaves
		/// the height where it was, the farm's middle. A room placed there levels the ground to that height, cutting a
		/// hole into higher ground or raising lower ground, so the world's own heights, which the terrain is built from,
		/// are read there instead
		/// </remarks>
		/// <param name="point">The spot</param>
		/// <returns>The height</returns>
		public static float GroundHeight(Vector3 point)
		{
			GroundData(ref point, out Vector3 _);
			return(point.y);
		}

		/// <summary>
		/// Lists the houses built from blueprints in the farm being generated, as farmhouses
		/// </summary>
		/// <returns>The houses</returns>
		public static List<VillagePaths.House> BlueprintHouses()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			foreach (Footprint house in blueprintHouses)
			{
				houses.Add(new VillagePaths.House { Center = house.Center, HalfSize = Mathf.Max(house.Half.x, house.Half.y), Half = house.Half, Yaw = house.Rotation.eulerAngles.y });
			}
			return(houses);
		}

		/// <summary>
		/// Checks whether a room placed at a spot would overlap a house built from a blueprint or a field planned in the
		/// farm being generated
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="point">Where its middle would go</param>
		/// <param name="rotation">Which way it would face</param>
		/// <returns>True when it would</returns>
		public static bool OverlapsReserved(Room room, Vector3 point, Quaternion rotation)
		{
			Footprint footprint = RoomFootprint(room, point, rotation);
			return(OverlapsHouse(footprint) || FarmPlots.OverlapsPlanned(footprint));
		}

		/// <summary>
		/// Checks whether a footprint would overlap a house built from a blueprint in the farm being generated
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <returns>True when it would</returns>
		public static bool OverlapsHouse(Footprint footprint)
		{
			return(blueprintHouses.Exists((Footprint house) => Overlaps(footprint, house)));
		}

		/// <summary>
		/// Works out how a house design is turned so its doors face a point - the turn a player can build at nearest
		/// facing it straight, a multiple of BuildStep, so its doors face within half a step of it
		/// </summary>
		/// <param name="doors">Which way the design's doors face, unturned</param>
		/// <param name="at">Where the house stands</param>
		/// <param name="toward">The point its doors face</param>
		/// <returns>The turn, in degrees about the vertical, from -180 to 180</returns>
		internal static float FacingYaw(Vector3 doors, Vector3 at, Vector3 toward)
		{
			Vector3 way = toward - at;
			way.y = 0f;
			doors.y = 0f;
			float yaw = Mathf.Round(Vector3.SignedAngle(doors, way, Vector3.up) / BuildStep) * BuildStep;
			return((yaw <= -180f) ? yaw + 360f : yaw);
		}

		/// <summary>
		/// Builds a house from a design in the farm's house band - or as far past it as keeps the design's front clear of
		/// the plaza (see BlueprintBand), and when the band has no room for it, past the band out to the farm's reach (see
		/// OuterBand) - on ground even enough for it, clear of the rooms placed, the fields, pens and windmill planned (see
		/// FarmPlots.OverlapsPlanned), the farm's middle, the branches of the oaks around and the game's locations standing
		/// there (see FarmNearbyLocations), with its doors facing the middle as near as a player could turn it (see
		/// FacingYaw) - built mirrored half the time (see BlueprintMirror) - and noting it as a farmhouse for vikings to
		/// live in. It takes the first spot that fits, but for a Swamp design whose fire stands on the ground, which takes
		/// the best ground of BestGroundTries times as many (see BlueprintPlan.GroundScore). A required building, like the
		/// cookhouse, or a house its farm is short of (see BuildMissingHouses), that finds no ground fitting it as it is
		/// can stand at the spot refused for its ground that moves the ground least to suit it, up to
		/// BlueprintPlan.RequiredGroundMove (see NoteRaising). With the test log on, it writes why a design found no room
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="design">The design</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="far">How far from the middle a farmhouse can stand, in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <param name="moveGround">True for a required building or a house its farm is short of, to let it stand where the
		/// ground has to be raised or dug to suit it, when no spot fits it as it is</param>
		/// <returns>True when it found room and was built</returns>
		private static bool BuildBlueprint(DungeonGenerator generator, VillageBlueprints.Design design, Vector3 middle, float far, float reach, ZoneSystem.SpawnMode mode, int biome, bool moveGround)
		{
			if (Random.value < BlueprintMirror.Chance)
			{
				design = BlueprintMirror.Mirrored(design);
			}
			bool logging = (TestLog.On || Player.m_debugMode);
			if (!BlueprintBand(design.Half, design.DoorDirection, far, reach, out float near, out float farthest))
			{
				if (logging)
				{
					Plugin.Log.LogInfo("Blueprint room: no room for the house blueprint " + design.Name + " in the farm at " + Coords.Of(middle) + " - it's " + (near - PlazaRadius).ToString("F1") + "m deep from its middle to its doors' side, so its middle stands at least " + near.ToString("F1") + "m out, and its back would pass the farm's reach of " + reach.ToString("F0") + "m");
				}
				return(false);
			}
			int plaza = 0;
			int houses = 0;
			int oaks = 0;
			int locations = 0;
			int rooms = 0;
			int plots = 0;
			int uneven = 0;
			int low = 0;
			// A Swamp design whose fire stands on the ground, like its cookhouse, takes the best ground of more spots rather
			// than the first that fits, so its fire stands as far out of the water as the farm allows
			bool bestGround = (biome == ResourceBook.Swamp && design.Parts.Exists((VillageBlueprints.Part part) => part.IsFire && !part.OnFloor));
			int spots = (bestGround ? TriesPerRoom * BlueprintPlan.BestGroundTries : TriesPerRoom);
			// With no room in its band, it tries as many spots again past it, out to the farm's reach
			bool beyond = OuterBand(design.Half, design.DoorDirection, farthest, reach, out float outermost);
			int allSpots = spots + (beyond ? spots : 0);
			float bestScore = float.MinValue;
			Footprint best = new Footprint();
			VillageBlueprints.Design bestBuilt = null;
			// A building that can move the ground notes the spot refused for its ground that moves it least to suit the
			// building, for when no spot fits as it is
			float leastMove = float.MaxValue;
			Footprint raisedTo = new Footprint();
			for (int tries = 0; tries < allSpots; tries++)
			{
				if (tries == spots && bestBuilt != null)
				{
					break;
				}
				bool past = (tries >= spots);
				Vector3 point = middle + Quaternion.Euler(0f, Random.Range(0, 360), 0f) * Vector3.forward * (past ? Random.Range(farthest, outermost) : Random.Range(near, farthest));
				Quaternion rotation = Quaternion.Euler(0f, FacingYaw(design.DoorDirection, point, middle), 0f);
				Footprint footprint = new Footprint { Center = point, Rotation = rotation, Half = design.Half };
				if (CoversPlaza(footprint, middle))
				{
					plaza++;
					continue;
				}
				if (blueprintHouses.Exists((Footprint house) => Overlaps(footprint, house)))
				{
					houses++;
					continue;
				}
				if (VillageOaks.CrowdsHouse(footprint))
				{
					oaks++;
					continue;
				}
				if (FarmNearbyLocations.Crowds(footprint))
				{
					locations++;
					continue;
				}
				if (DungeonGenerator.m_placedRooms.Exists((Room placed) => placed != null && Overlaps(footprint, RoomFootprint(placed, placed.transform.position, placed.transform.rotation))))
				{
					rooms++;
					continue;
				}
				// The farm's fields, pens and windmill are planned once it has the fewest houses it needs (see Lay)
				if (FarmPlots.OverlapsPlanned(footprint))
				{
					plots++;
					continue;
				}
				float lowestGround = generator.m_minAltitude + AltitudeOffset;
				if (!GroundUnder(footprint, design, lowestGround, biome, out VillageBlueprints.Design built, out float ground))
				{
					uneven++;
					if (moveGround)
					{
						NoteRaising(footprint, design, lowestGround, ref leastMove, ref raisedTo);
					}
					continue;
				}
				if (!BlueprintPlan.HighEnough(ground, lowestGround, ZoneSystem.instance.m_waterLevel, built.Raised, built.Lift))
				{
					low++;
					if (moveGround)
					{
						NoteRaising(footprint, design, lowestGround, ref leastMove, ref raisedTo);
					}
					continue;
				}
				point.y = ground;
				footprint.Center = point;
				if (!bestGround)
				{
					BuildAt(generator, built, design, footprint, mode, biome, (past ? ", past the farmhouses' band" : ""));
					return(true);
				}
				SampleGround(footprint, out float lowest, out float highest, out float _);
				float score = BlueprintPlan.GroundScore(lowest, highest);
				if (score > bestScore)
				{
					bestScore = score;
					best = footprint;
					bestBuilt = built;
				}
			}
			if (bestBuilt != null)
			{
				BuildAt(generator, bestBuilt, design, best, mode, biome, ", on the best ground of " + spots + " spots");
				return(true);
			}
			string refused = " in " + spots + " spots " + near.ToString("F1") + "-" + farthest.ToString("F1") + "m out" + (beyond ? " and " + spots + " more out to " + outermost.ToString("F1") + "m" : "") + " - " + plaza + " over the plaza, " + houses + " crowding a house, " + oaks + " an oak, " + locations + " a location, " + rooms + " a room, " + plots + " a field, pen or windmill, " + uneven + " on uneven ground, " + low + " too low";
			if (leastMove <= BlueprintPlan.RequiredGroundMove)
			{
				BuildAt(generator, design, design, raisedTo, mode, biome, ", on ground moved up to " + leastMove.ToString("F1") + "m to suit it, with no ground fitting it as it is" + refused);
				return(true);
			}
			string moving = (moveGround ? ", even moving the ground up to " + BlueprintPlan.RequiredGroundMove.ToString("F0") + "m to suit it" : "");
			if (moveGround && BlueprintPlan.IsRequired(design.Kind))
			{
				Plugin.Log.LogWarning("Found no room for the required blueprint " + design.Name + " in the farm at " + Coords.Of(middle) + moving + refused);
			}
			else if (logging)
			{
				Plugin.Log.LogInfo("Blueprint room: no room for the house blueprint " + design.Name + " in the farm at " + Coords.Of(middle) + moving + refused);
			}
			return(false);
		}

		/// <summary>
		/// Builds a house from a design at the spot it found, noting it as a farmhouse for vikings to live in
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="built">The design it's built from - the design, or a raised design's copy on the ground</param>
		/// <param name="design">The design it was planned as</param>
		/// <param name="footprint">Where it stands, its middle at the height its lowest floor or base stands at</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <param name="how">How its spot was picked, for the log, or ""</param>
		private static void BuildAt(DungeonGenerator generator, VillageBlueprints.Design built, VillageBlueprints.Design design, Footprint footprint, ZoneSystem.SpawnMode mode, int biome, string how)
		{
			Vector3 point = footprint.Center;
			VillageBlueprints.RecordLeftOut(generator, VillageBlueprints.Build(built, point, footprint.Rotation, mode, biome));
			VillageBlueprints.RecordHouse(generator, point, built);
			FarmSpawns.AddFarmhouse(point, built.Half, footprint.Rotation.eulerAngles.y);
			blueprintHouses.Add(footprint);
			Plugin.Log.LogInfo("Built the house blueprint " + built.Name + " at " + Coords.Of(point) + ((built != design) ? " on the ground, without its stilts" : "") + how);
		}

		/// <summary>
		/// Builds a farmhouse from the design planned for it, or when it finds no room, or none was planned, from another
		/// design instead (see BuildFallback)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="design">The design planned, or null</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="far">How far from the middle a farmhouse can stand, in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>True when one found room and was built</returns>
		private static bool BuildPlanned(DungeonGenerator generator, VillageBlueprints.Design design, Vector3 middle, float far, float reach, ZoneSystem.SpawnMode mode, int biome)
		{
			return((design != null && BuildBlueprint(generator, design, middle, far, reach, mode, biome, false)) || BuildFallback(generator, design, middle, far, reach, mode, biome));
		}

		/// <summary>
		/// Builds a farmhouse whose design found no room from another design instead - for a station building, one of
		/// the other designs of its station folder, and then one of its biome's tier A houses - trying each in turn (see
		/// BlueprintPlan.Fallbacks). A required building, like the cookhouse, tries each of its folder's designs again
		/// where the ground has to be raised or dug to suit it before a house takes its place (see
		/// BlueprintPlan.IsRequired)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="failed">The design that found no room, which isn't tried again, or null</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="far">How far from the middle a farmhouse can stand, in meters</param>
		/// <param name="reach">How far from the middle the farm's rooms can stand, in meters</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>True when one found room and was built</returns>
		private static bool BuildFallback(DungeonGenerator generator, VillageBlueprints.Design failed, Vector3 middle, float far, float reach, ZoneSystem.SpawnMode mode, int biome)
		{
			if (!VillageBlueprints.ForBiome(VillageCooking.GameBiomeAt(generator.transform.position), out List<List<VillageBlueprints.Design>> stationFolders, out List<VillageBlueprints.Design> houses))
			{
				return(false);
			}
			List<VillageBlueprints.Design> order = BlueprintPlan.Fallbacks(failed, stationFolders, houses);
			if (failed != null && BlueprintPlan.IsRequired(failed.Kind))
			{
				List<VillageBlueprints.Design> folder = order.FindAll((VillageBlueprints.Design design) => string.Equals(design.Kind, failed.Kind, System.StringComparison.OrdinalIgnoreCase));
				foreach (VillageBlueprints.Design design in folder)
				{
					if (BuildBlueprint(generator, design, middle, far, reach, mode, biome, false))
					{
						return(true);
					}
				}
				folder.Insert(0, failed);
				foreach (VillageBlueprints.Design design in folder)
				{
					if (BuildBlueprint(generator, design, middle, far, reach, mode, biome, true))
					{
						return(true);
					}
				}
				order.RemoveAll((VillageBlueprints.Design design) => folder.Contains(design));
			}
			foreach (VillageBlueprints.Design design in order)
			{
				if (BuildBlueprint(generator, design, middle, far, reach, mode, biome, false))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the height a house built from a blueprint stands at over its footprint - the average of the ground under
		/// its middle, corners and the middles of its sides, or for a raised design, where the ground under those needs
		/// the least raising or lowering (see BlueprintPlan.RaisedBase) - when the ground is even enough for it (see
		/// BlueprintPlan.GroundFits), which is less even in the Mountains (see BlueprintPlan.Unevenness). A raised design on
		/// dry, even ground is built on the ground instead, without its stilts (see BlueprintPlan.StandsOnGround)
		/// </summary>
		/// <param name="footprint">The house's footprint</param>
		/// <param name="design">The house's design</param>
		/// <param name="lowestGround">The lowest a raised design can stand on the ground instead</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <param name="built">Set to the design it's built from - the raised design's copy on the ground (see
		/// BlueprintGround), or the design itself</param>
		/// <param name="ground">The height its lowest floor stands at, or a raised design's base</param>
		/// <returns>False when the ground rises and falls too much under it</returns>
		internal static bool GroundUnder(Footprint footprint, VillageBlueprints.Design design, float lowestGround, int biome, out VillageBlueprints.Design built, out float ground)
		{
			SampleGround(footprint, out float low, out float high, out float average);
			built = design;
			if (design.Raised && BlueprintPlan.StandsOnGround(low, high, average, lowestGround, ZoneSystem.instance.m_waterLevel))
			{
				built = BlueprintGround.Grounded(design);
				ground = average;
				return(true);
			}
			ground = (design.Raised ? BlueprintPlan.RaisedBase(low, high, design.Lift) : average);
			return(BlueprintPlan.GroundFits(low, high, design.Raised, BlueprintPlan.Unevenness(biome)));
		}

		/// <summary>
		/// Notes a spot refused for its ground as the one a required building stands at when no spot fits it as it is,
		/// when it moves the ground less to suit the building than any noted before - to meet its lowest floor (see
		/// BlueprintPlan.RequiredFloor), or for a raised design, to stay between its stilts' feet and its floor (see
		/// BlueprintPlan.RequiredRaisedBase)
		/// </summary>
		/// <param name="footprint">The building's footprint at the spot</param>
		/// <param name="design">The building's design</param>
		/// <param name="lowestGround">The lowest the farm's own rooms can stand</param>
		/// <param name="leastMove">The least the ground moves at a spot noted so far, in meters, set to this spot's when
		/// it's less</param>
		/// <param name="raisedTo">The spot noted, its middle at the height its lowest floor stands at, or a raised design's
		/// base, set to this spot when it's noted</param>
		private static void NoteRaising(Footprint footprint, VillageBlueprints.Design design, float lowestGround, ref float leastMove, ref Footprint raisedTo)
		{
			SampleGround(footprint, out float low, out float high, out float average);
			float water = ZoneSystem.instance.m_waterLevel;
			float ground = (design.Raised ? BlueprintPlan.RequiredRaisedBase(low, high, design.Lift, water) : BlueprintPlan.RequiredFloor(average, lowestGround, water));
			float move = (design.Raised ? BlueprintPlan.RaisedGroundMove(low, high, ground + design.Lift) : BlueprintPlan.GroundMove(low, high, ground));
			if (move >= leastMove)
			{
				return;
			}
			leastMove = move;
			raisedTo = footprint;
			raisedTo.Center = new Vector3(footprint.Center.x, ground, footprint.Center.z);
		}

		/// <summary>
		/// Reads the ground under a footprint - under its middle, corners and the middles of its sides
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="low">Set to the lowest ground under it</param>
		/// <param name="high">Set to the highest</param>
		/// <param name="average">Set to the average</param>
		private static void SampleGround(Footprint footprint, out float low, out float high, out float average)
		{
			low = float.MaxValue;
			high = float.MinValue;
			float sum = 0f;
			int count = 0;
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					Vector3 point = footprint.Center + footprint.Rotation * new Vector3(x * footprint.Half.x, 0f, z * footprint.Half.y);
					float height = GroundHeight(point);
					low = Mathf.Min(low, height);
					high = Mathf.Max(high, height);
					sum += height;
					count++;
				}
			}
			average = sum / count;
		}

		/// <summary>
		/// Works out the footprint a room takes up at a spot
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="point">Where its middle is</param>
		/// <param name="rotation">Which way it faces</param>
		/// <returns>Its footprint</returns>
		internal static Footprint RoomFootprint(Room room, Vector3 point, Quaternion rotation)
		{
			return(new Footprint { Center = point, Rotation = rotation, Half = new Vector2(room.m_size.x / 2f, room.m_size.z / 2f) });
		}

		/// <summary>
		/// Checks whether two footprints overlap, seen from above
		/// </summary>
		/// <param name="a">One footprint</param>
		/// <param name="b">The other</param>
		/// <returns>True when they do</returns>
		internal static bool Overlaps(Footprint a, Footprint b)
		{
			Vector2 offset = new Vector2(b.Center.x - a.Center.x, b.Center.z - a.Center.z);
			Vector2[] axes = { Axis(a.Rotation, Vector3.right), Axis(a.Rotation, Vector3.forward), Axis(b.Rotation, Vector3.right), Axis(b.Rotation, Vector3.forward) };
			foreach (Vector2 axis in axes)
			{
				if (Mathf.Abs(Vector2.Dot(offset, axis)) >= Reach(a, axis) + Reach(b, axis))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out how far a footprint reaches from its middle along a direction, seen from above
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="axis">The direction</param>
		/// <returns>The reach, in meters</returns>
		private static float Reach(Footprint footprint, Vector2 axis)
		{
			return(footprint.Half.x * Mathf.Abs(Vector2.Dot(Axis(footprint.Rotation, Vector3.right), axis)) + footprint.Half.y * Mathf.Abs(Vector2.Dot(Axis(footprint.Rotation, Vector3.forward), axis)));
		}

		/// <summary>
		/// Turns a direction and flattens it onto the ground, seen from above
		/// </summary>
		/// <param name="rotation">The turn</param>
		/// <param name="direction">The direction</param>
		/// <returns>The flattened direction</returns>
		private static Vector2 Axis(Quaternion rotation, Vector3 direction)
		{
			Vector3 turned = rotation * direction;
			return(new Vector2(turned.x, turned.z).normalized);
		}

		/// <summary>
		/// Works out which kind of room a room is, for the order the rooms are placed in
		/// </summary>
		/// <param name="room">The room</param>
		/// <returns>FarmhouseKind, PenKind or OtherKind</returns>
		private static int Kind(DungeonDB.RoomData room)
		{
			if (IsFarmhouse(room))
			{
				return(FarmhouseKind);
			}
			return(IsPen(room) ? PenKind : OtherKind);
		}

		/// <summary>
		/// Checks whether a footprint would cover any of the open ground kept around the farm's middle
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="middle">The farm's middle</param>
		/// <returns>True when it would</returns>
		internal static bool CoversPlaza(Footprint footprint, Vector3 middle)
		{
			return(Within(footprint, middle, PlazaRadius));
		}

		/// <summary>
		/// Checks whether any of a footprint comes within a distance of a point, seen from above
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="point">The point</param>
		/// <param name="distance">The distance, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool Within(Footprint footprint, Vector3 point, float distance)
		{
			// A footprint's turn is a unit quaternion, whose inverse is its conjugate
			Quaternion unturn = new Quaternion(-footprint.Rotation.x, -footprint.Rotation.y, -footprint.Rotation.z, footprint.Rotation.w);
			Vector3 local = unturn * (point - footprint.Center);
			Vector2 nearestPoint = new Vector2(Mathf.Clamp(local.x, -footprint.Half.x, footprint.Half.x), Mathf.Clamp(local.z, -footprint.Half.y, footprint.Half.y));
			return(Vector2.Distance(nearestPoint, new Vector2(local.x, local.z)) < distance);
		}

		/// <summary>
		/// Checks whether a room is a farmhouse
		/// </summary>
		/// <param name="room">The room</param>
		/// <returns>True when it is</returns>
		private static bool IsFarmhouse(DungeonDB.RoomData room)
		{
			return(room.RoomInPrefab.gameObject.name.StartsWith(FarmSpawns.FarmhousePrefix, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// The name of the farm's woodpile room
		/// </summary>
		private const string WoodpileRoom = "woodfarm_woodpile";

		/// <summary>
		/// Checks whether a room is the farm's woodpile
		/// </summary>
		/// <param name="room">The room</param>
		/// <returns>True when it is</returns>
		private static bool IsWoodpile(DungeonDB.RoomData room)
		{
			return(room.RoomInPrefab.gameObject.name.StartsWith(WoodpileRoom, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether a village of a biome leaves the woodpiles out of its farm, as one of the Swamp or after does, so
		/// its fields and pens have the room
		/// </summary>
		/// <param name="biome">The village's biome, from 0 for the Meadows</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesOutWoodpiles(int biome)
		{
			return(biome >= VikingGear.IndexOf(Heightmap.Biome.Swamp));
		}

		/// <summary>
		/// Checks whether a room is a pen - one with an animal spawner in it - remembering the answer
		/// </summary>
		/// <param name="room">The room</param>
		/// <returns>True when it is</returns>
		private static bool IsPen(DungeonDB.RoomData room)
		{
			if (!pens.TryGetValue(room, out bool pen))
			{
				pen = (room.RoomInPrefab.GetComponentsInChildren<CreatureSpawner>(true).Length > 0);
				pens[room] = pen;
			}
			return(pen);
		}
	}
}
