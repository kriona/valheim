using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sizes each farm at random as it's generated, so villages come in a range of sizes, and makes sure every village
	/// has at least MinHouses houses in its core - HardMinHouses in or by a biome harder than the Meadows - where its
	/// vikings live, placing more farmhouses in a farm when its own farmhouses and the empty houses close by them come to
	/// fewer - the outposts standing off on their own don't count (see Village.Core)
	/// </summary>
	/// <remarks>
	/// A farm's generator scatters its rooms around its middle, each a weighted pick among the farm's rooms, so a farm
	/// can come out with few farmhouses. The extra farmhouses are placed the way the generator places its own rooms -
	/// at random spots inside its fence on ground that isn't too steep, clear of every room already placed, its fence
	/// included - or, when the farm is too full for one, just outside its fence. They're placed while the generator
	/// still has its rooms loaded and its random numbers seeded, so they're saved with the farm, get their vikings and
	/// paths like the rest, and come out the same each time the farm is generated
	/// </remarks>
	internal static class VillageFarmhouses
	{
		/// <summary>
		/// The fewest houses a village has, and the fewest a village in or by a biome harder than the Meadows has (see
		/// NearHarderBiome)
		/// </summary>
		private const int MinHouses = 3;
		private const int HardMinHouses = 4;

		/// <summary>
		/// How many random spots are tried for each farmhouse inside the fence, and then outside it
		/// </summary>
		private const int TriesPerHouse = 300;

		/// <summary>
		/// How far past the fence a farmhouse that doesn't fit inside it can stand, in meters
		/// </summary>
		private const float OutsideReach = 14f;

		/// <summary>
		/// The range a farm's fence stands from its middle in before it grows for its fields, pens and windmill, in
		/// meters - the game's own, which fills the farm's zone. Each farm's size is picked at random within it, so
		/// villages come in a range of sizes
		/// </summary>
		public const float FenceRadiusMin = 18f;
		public const float FenceRadiusMax = 32f;

		/// <summary>
		/// The farthest a farm's fence is moved out past its size for the ground its fields, pens and windmill take (see
		/// Grow), and the farthest its fence can stand from its middle with that, in meters
		/// </summary>
		public const float FenceGrowthMax = 20f;
		public const float FenceRadiusGrown = FenceRadiusMax + FenceGrowthMax;

		/// <summary>
		/// How far either side of a farm's picked size its generator may put its fence, in meters
		/// </summary>
		private const float FenceSpread = 2f;

		/// <summary>
		/// How far from a farm's middle a biome harder than the Meadows can be for the farm to be one of the larger ones
		/// with more houses, and for its PC vikings to be that biome's, close enough for its creatures to come into
		/// the village, in meters
		/// </summary>
		private const float HardBiomeReach = 150f;
		public const float HardBiomeVikingReach = 50f;

		/// <summary>
		/// How many directions and how far apart the rings the biomes around a point are looked at in are, in meters, and
		/// how far up the range of sizes a farm by a harder biome has its smallest, from 0 to 1
		/// </summary>
		private const int BiomeDirections = 16;
		private const float BiomeRing = 25f;
		private const float HardSizeFloor = 0.6f;

		/// <summary>
		/// Finds the hardest biome at a point or within a distance of it, from the world's plan, so the answer is the same
		/// however much of the world has been generated - by VikingGear's order, from the Meadows to the Deep North, with
		/// the ocean counting as the Meadows. A farm with one harder than the Meadows within HardBiomeReach is one of the
		/// larger ones, with more houses, and its PC vikings are of the hardest within HardBiomeVikingReach
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from it to look, in meters</param>
		/// <returns>The biome's index into VikingGear's tables (see VikingGear.IndexOf)</returns>
		public static int HardestBiomeNear(Vector3 point, float reach)
		{
			if (WorldGenerator.instance == null)
			{
				return(0);
			}
			int hardest = VikingGear.IndexOf(WorldGenerator.instance.GetBiome(point.x, point.z));
			for (float distance = BiomeRing; distance <= reach; distance += BiomeRing)
			{
				for (int i = 0; i < BiomeDirections; i++)
				{
					Vector3 sample = point + Quaternion.Euler(0f, i * 360f / BiomeDirections, 0f) * Vector3.forward * distance;
					hardest = Mathf.Max(hardest, VikingGear.IndexOf(WorldGenerator.instance.GetBiome(sample.x, sample.z)));
				}
			}
			return(hardest);
		}

		/// <summary>
		/// Checks whether a farm is in or by a biome harder than the Meadows, within HardBiomeReach, so it's one of the
		/// larger farms with at least HardMinHouses houses
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <returns>True when it is</returns>
		public static bool NearHarderBiome(Vector3 farm)
		{
			return(HardestBiomeNear(farm, HardBiomeReach) > VikingGear.IndexOf(Heightmap.Biome.Meadows));
		}

		/// <summary>
		/// On a farm's generator, how far its fence stands from its middle, in meters
		/// </summary>
		public static readonly int FenceKey = "kriona.VikingVillages.villageFence".GetStableHashCode();

		/// <summary>
		/// How far past the fence the generator may place a room, in meters, with room for a farmhouse past the fence
		/// </summary>
		private const float ZoneMargin = 12f;

		/// <summary>
		/// The most times as many rooms as the game's own a widened farm gets
		/// </summary>
		private const float RoomScaleMax = 3f;

		/// <summary>
		/// A farm generator's own settings, put back after it's generated
		/// </summary>
		public struct FarmSettings
		{
			public bool Widened;
			public float RadiusMin;
			public float RadiusMax;
			public int Sections;
			public Vector3 ZoneSize;
			public int MinRooms;
			public int MaxRooms;
		}

		/// <summary>
		/// How many times as many rooms the farm being generated gets as the game would give it, for the ground its
		/// widened fence takes in - 1 for any other
		/// </summary>
		public static float RoomScale { get; private set; } = 1f;

		/// <summary>
		/// Sizes a farm about to be generated, so its fence stands at a size picked between FenceRadiusMin and
		/// FenceRadiusMax from its middle - picked from the farm's own seed, so it's the same each time the farm is
		/// generated - and grown for the ground its fields, pens and windmill take (see Grow), with as many more fence
		/// sections as it's longer than the game's, as many more rooms as it takes in more ground, its rooms allowed past
		/// its own zone, and the oaks and the game's other locations around it noted so its rooms are kept clear of them
		/// (see VillageOaks and FarmNearbyLocations)
		/// </summary>
		/// <param name="generator">The farm's generator, about to place its rooms</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <returns>The generator's own settings, to put back after</returns>
		public static FarmSettings Widen(DungeonGenerator generator, ZoneSystem.SpawnMode mode)
		{
			FarmSettings own = new FarmSettings();
			if (!IsVillageFarm(generator, mode))
			{
				return(own);
			}
			own.Widened = true;
			own.RadiusMin = generator.m_campRadiusMin;
			own.RadiusMax = generator.m_campRadiusMax;
			own.Sections = generator.m_perimeterSections;
			own.ZoneSize = generator.m_zoneSize;
			FarmSize size = Size(generator.GetSeed(), NearHarderBiome(generator.transform.position), FenceFloor(generator.transform.position), own.RadiusMin, own.RadiusMax, own.Sections);
			int biome = VillageCooking.BiomeAt(generator.transform.position);
			float extra = FarmPlots.ExtraArea(CropUse.Wanted(biome)) + FarmPens.ExtraArea(Livestock.Wanted(biome)) + FarmMill.ExtraArea(biome);
			size = Grow(size, extra, own.RadiusMin, own.RadiusMax, own.Sections);
			generator.m_campRadiusMin = size.RadiusMin;
			generator.m_campRadiusMax = size.RadiusMax;
			generator.m_perimeterSections = size.Sections;
			float zone = (generator.m_campRadiusMax + ZoneMargin) * 2f;
			generator.m_zoneSize = new Vector3(Mathf.Max(own.ZoneSize.x, zone), own.ZoneSize.y, Mathf.Max(own.ZoneSize.z, zone));
			own.MinRooms = generator.m_minRooms;
			own.MaxRooms = generator.m_maxRooms;
			RoomScale = size.RoomScale;
			generator.m_minRooms = Mathf.RoundToInt(own.MinRooms * RoomScale);
			generator.m_maxRooms = Mathf.RoundToInt(own.MaxRooms * RoomScale);
			VillageOaks.FindAround(generator.transform.position, generator.m_campRadiusMax + OutsideReach + VillageOaks.SearchMargin);
			FarmNearbyLocations.FindAround(generator.transform.position, generator.m_campRadiusMax + OutsideReach + VillageOaks.SearchMargin);
			return(own);
		}

		/// <summary>
		/// A widened farm's size - the range its fence stands from its middle in, its fence sections, and how many times
		/// as many rooms it gets as the game would give it
		/// </summary>
		internal struct FarmSize
		{
			public float RadiusMin;
			public float RadiusMax;
			public int Sections;
			public float RoomScale;
		}

		/// <summary>
		/// Works out the least distance a farm's fence can stand from its middle for its buildings to stand around its
		/// bonfire (see VillageLayout.HouseFitReach) - the reach the deepest of its biome's tier A houses needs, which its
		/// farmhouses fall back on (see BlueprintPlan.Fallbacks), or the shallowest design of a station folder needs when
		/// that's farther, since each station building tries every design of its folder
		/// </summary>
		/// <param name="middle">The farm's middle</param>
		/// <returns>The distance, in meters, or 0 when its biome has no blueprints</returns>
		private static float FenceFloor(Vector3 middle)
		{
			float floor = 0f;
			if (!VillageBlueprints.ForBiome(VillageCooking.GameBiomeAt(middle), out List<List<VillageBlueprints.Design>> stationFolders, out List<VillageBlueprints.Design> houses))
			{
				return(floor);
			}
			foreach (VillageBlueprints.Design design in houses)
			{
				if (design.Tier == 'A')
				{
					floor = Mathf.Max(floor, VillageLayout.HouseFitReach(design.Half, design.DoorDirection));
				}
			}
			foreach (List<VillageBlueprints.Design> folder in stationFolders)
			{
				float shallowest = float.MaxValue;
				foreach (VillageBlueprints.Design design in folder)
				{
					shallowest = Mathf.Min(shallowest, VillageLayout.HouseFitReach(design.Half, design.DoorDirection));
				}
				if (folder.Count > 0)
				{
					floor = Mathf.Max(floor, shallowest);
				}
			}
			return(floor);
		}

		/// <summary>
		/// Works out a widened farm's size from its seed, so it's the same each time the farm is generated - its fence at
		/// a size picked between FenceRadiusMin and FenceRadiusMax, from the top of that range in or by a biome harder
		/// than the Meadows, and never nearer than a floor, with as many more fence sections as it's longer than the
		/// game's, rounded up, and as many more rooms as it takes in more ground, up to RoomScaleMax times
		/// </summary>
		/// <param name="seed">The farm generator's seed</param>
		/// <param name="nearHarder">Whether the farm is in or by a biome harder than the Meadows (see NearHarderBiome)</param>
		/// <param name="floor">The least distance its fence can stand from its middle (see FenceFloor), in meters, up to
		/// FenceRadiusMax</param>
		/// <param name="ownRadiusMin">The least distance the game's own fence stands from the middle, in meters</param>
		/// <param name="ownRadiusMax">The most distance the game's own fence stands from the middle, in meters</param>
		/// <param name="ownSections">The game's own number of fence sections</param>
		/// <returns>The size</returns>
		internal static FarmSize Size(int seed, bool nearHarder, float floor, float ownRadiusMin, float ownRadiusMax, int ownSections)
		{
			// Its own random numbers, so the generator's rolls come out as they would
			System.Random rolls = new System.Random(seed);
			float least = Mathf.Clamp(floor, FenceRadiusMin, FenceRadiusMax);
			float smallest = Mathf.Max(least, (nearHarder ? Mathf.Lerp(FenceRadiusMin, FenceRadiusMax, HardSizeFloor) : FenceRadiusMin));
			float picked = Mathf.Lerp(smallest, FenceRadiusMax, (float)rolls.NextDouble());
			FarmSize size = new FarmSize();
			size.RadiusMin = Mathf.Max(least, picked - FenceSpread);
			size.RadiusMax = Mathf.Min(FenceRadiusMax, picked + FenceSpread);
			float longer = (size.RadiusMin + size.RadiusMax) / Mathf.Max(1f, ownRadiusMin + ownRadiusMax);
			size.Sections = Mathf.CeilToInt(ownSections * longer);
			size.RoomScale = Mathf.Clamp(longer * longer, 1f, RoomScaleMax);
			return(size);
		}

		/// <summary>
		/// Grows a widened farm to take in more ground for its fields, pens and windmill - its fence moved out as far as
		/// takes in that much more ground, by FenceGrowthMax at the most, with as many more fence sections as it's then
		/// longer than the game's. It gets no more rooms for it, since the ground is theirs
		/// </summary>
		/// <param name="size">The farm's size</param>
		/// <param name="extraArea">The ground its fields, pens and windmill take, in square meters</param>
		/// <param name="ownRadiusMin">The least distance the game's own fence stands from the middle, in meters</param>
		/// <param name="ownRadiusMax">The most distance the game's own fence stands from the middle, in meters</param>
		/// <param name="ownSections">The game's own number of fence sections</param>
		/// <returns>The grown size</returns>
		internal static FarmSize Grow(FarmSize size, float extraArea, float ownRadiusMin, float ownRadiusMax, int ownSections)
		{
			if (extraArea <= 0f)
			{
				return(size);
			}
			float radius = (size.RadiusMin + size.RadiusMax) / 2f;
			float grown = Mathf.Sqrt(radius * radius + extraArea / Mathf.PI);
			float by = Mathf.Min(grown - radius, FenceGrowthMax);
			FarmSize result = size;
			result.RadiusMin = size.RadiusMin + by;
			result.RadiusMax = size.RadiusMax + by;
			float longer = (result.RadiusMin + result.RadiusMax) / Mathf.Max(1f, ownRadiusMin + ownRadiusMax);
			result.Sections = Mathf.CeilToInt(ownSections * longer);
			return(result);
		}

		/// <summary>
		/// Puts a farm generator's own settings back after Widen, and forgets the oaks and locations around it
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="own">Its own settings</param>
		public static void Unwiden(DungeonGenerator generator, FarmSettings own)
		{
			VillageOaks.Forget();
			FarmNearbyLocations.Forget();
			if (!own.Widened)
			{
				return;
			}
			generator.m_campRadiusMin = own.RadiusMin;
			generator.m_campRadiusMax = own.RadiusMax;
			generator.m_perimeterSections = own.Sections;
			generator.m_zoneSize = own.ZoneSize;
			generator.m_minRooms = own.MinRooms;
			generator.m_maxRooms = own.MaxRooms;
			RoomScale = 1f;
		}

		/// <summary>
		/// Checks whether a generator is an abandoned farm's, being generated where it's kept - not one left abandoned
		/// (see FarmSpawns.StaysAbandoned), which the game lays out its own way
		/// </summary>
		/// <param name="generator">The generator</param>
		/// <param name="mode">How its location is being placed</param>
		/// <returns>True when it is</returns>
		public static bool IsVillageFarm(DungeonGenerator generator, ZoneSystem.SpawnMode mode)
		{
			return(mode != ZoneSystem.SpawnMode.Client && generator.m_algorithm == DungeonGenerator.Algorithm.CampRadial && (generator.m_themes & Room.Theme.MeadowsFarm) != 0 && ZoneSystem.instance != null && !FarmSpawns.GeneratingAbandoned);
		}

		/// <summary>
		/// How far from a farm's planned spot its generator can stand, in meters
		/// </summary>
		private const float GeneratorReach = 16f;

		/// <summary>
		/// Counts the houses of a farm being generated that its vikings live in - its farmhouses placed so far and the
		/// empty houses close by them - against the fewest its village has, MinHouses, or HardMinHouses in or by a biome
		/// harder than the Meadows
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="farmhouses">Set to how many farmhouses it has</param>
		/// <param name="houses">Set to how many houses it has, farmhouses included</param>
		/// <returns>How many houses it's short of, or 0 when it has enough</returns>
		internal static int ShortOf(DungeonGenerator generator, out int farmhouses, out int houses)
		{
			List<VillagePaths.House> farmhouseList = new List<VillagePaths.House>();
			foreach (Room room in DungeonGenerator.m_placedRooms)
			{
				if (room != null && IsFarmhouse(room))
				{
					farmhouseList.Add(new VillagePaths.House { Center = room.transform.position, HalfSize = Mathf.Max(room.m_size.x, room.m_size.z) / 2f, Half = new Vector2(room.m_size.x / 2f, room.m_size.z / 2f), Yaw = room.transform.rotation.eulerAngles.y });
				}
			}
			farmhouseList.AddRange(VillageLayout.BlueprintHouses());
			farmhouses = farmhouseList.Count;
			houses = LivedIn(farmhouseList, FarmSpawns.PlannedHouses(generator.transform.position, GeneratorReach));
			int least = (NearHarderBiome(generator.transform.position) ? HardMinHouses : MinHouses);
			return(Mathf.Max(0, least - houses));
		}

		/// <summary>
		/// Counts the houses a farm's vikings live in - its farmhouses and the empty houses close by them, not the
		/// outposts (see Village.Core). A farm with no farmhouses has none, since its vikings live in them
		/// </summary>
		/// <param name="farmhouses">The farm's farmhouses</param>
		/// <param name="empty">The empty houses its vikings take in</param>
		/// <returns>The number of houses</returns>
		internal static int LivedIn(List<VillagePaths.House> farmhouses, List<VillagePaths.House> empty)
		{
			if (farmhouses.Count == 0)
			{
				return(0);
			}
			List<VillagePaths.House> all = new List<VillagePaths.House>(farmhouses);
			all.AddRange(empty);
			return(Village.Core(farmhouses, all).Count);
		}

		/// <summary>
		/// Notes how far a farm just generated has its fence from its middle, and places more farmhouses in it when it's
		/// short of houses (see ShortOf). They're the game's farmhouses in the Meadows, and past it houses built from the
		/// biome's tier A designs (see BlueprintPlan.BuildsGameFarmhouses), for those that found no room even on moved
		/// ground as the farm was laid out (see VillageLayout.BuildMissingHouses)
		/// </summary>
		/// <param name="generator">The farm's generator, with its rooms just placed</param>
		/// <param name="mode">How the farm is being placed</param>
		public static void EnsureHouses(DungeonGenerator generator, ZoneSystem.SpawnMode mode)
		{
			if (!IsVillageFarm(generator, mode))
			{
				return;
			}
			float fence = FenceRadius(generator);
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			if (zdo != null)
			{
				zdo.Set(FenceKey, fence);
			}
			int missing = ShortOf(generator, out int farmhouses, out int houses);
			if (missing == 0)
			{
				return;
			}
			int least = houses + missing;
			// Past the Meadows the game's farmhouses are never built, so the houses it's short of are built from the
			// biome's tier A designs, inside the fence
			if (!BlueprintPlan.BuildsGameFarmhouses(VillageCooking.BiomeAt(generator.transform.position)))
			{
				int built = 0;
				for (int i = houses; i < least; i++)
				{
					if (VillageLayout.BuildTierAHouse(generator, fence - generator.m_perimeterBuffer, mode))
					{
						built++;
					}
				}
				Plugin.Log.LogInfo("Built " + built + " more houses from blueprints in the farm at " + Coords.Of(generator.transform.position) + ", which had " + farmhouses + " and " + (houses - farmhouses) + " houses close by them");
				if (houses + built < least)
				{
					Plugin.Log.LogWarning("Found no room for " + (least - houses - built) + " more houses in the farm at " + Coords.Of(generator.transform.position));
				}
				return;
			}
			List<DungeonDB.RoomData> choices = new List<DungeonDB.RoomData>();
			foreach (DungeonDB.RoomData room in DungeonGenerator.m_availableRooms)
			{
				if (room.RoomInPrefab != null && IsFarmhouse(room.RoomInPrefab))
				{
					choices.Add(room);
				}
			}
			if (choices.Count == 0)
			{
				Plugin.Log.LogWarning("Found no farmhouse rooms to give the farm at " + Coords.Of(generator.transform.position) + " more houses");
				return;
			}
			int inside = 0;
			int outside = 0;
			for (int i = houses; i < least; i++)
			{
				DungeonDB.RoomData room = choices[Random.Range(0, choices.Count)];
				if (PlaceFarmhouse(generator, room, 0f, fence - generator.m_perimeterBuffer, mode))
				{
					inside++;
				}
				else if (PlaceFarmhouse(generator, room, fence + generator.m_perimeterBuffer, fence + OutsideReach, mode))
				{
					outside++;
				}
			}
			Plugin.Log.LogInfo("Placed " + inside + " more farmhouses in the farm at " + Coords.Of(generator.transform.position) + " and " + outside + " just outside its fence, which had " + farmhouses + " and " + (houses - farmhouses) + " houses close by them");
			if (houses + inside + outside < least)
			{
				Plugin.Log.LogWarning("Found no room for " + (least - houses - inside - outside) + " more farmhouses around the farm at " + Coords.Of(generator.transform.position));
			}
		}

		/// <summary>
		/// Works out how far a farm's fence stands from its middle, from the fence sections the generator placed around
		/// it - or, when it placed none, where the farm's stake wall stands (see VillageLayout), or else the farthest the
		/// generator can put it
		/// </summary>
		/// <param name="generator">The farm's generator, with its rooms just placed</param>
		/// <returns>The fence's distance, in meters</returns>
		private static float FenceRadius(DungeonGenerator generator)
		{
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			float wall = ((zdo != null) ? zdo.GetFloat(FenceKey, 0f) : 0f);
			float total = 0f;
			int sections = 0;
			foreach (Room room in DungeonGenerator.m_placedRooms)
			{
				if (room != null && room.m_perimeter)
				{
					total += Utils.DistanceXZ(room.transform.position, generator.transform.position);
					sections++;
				}
			}
			if (sections > 0)
			{
				return(total / sections);
			}
			return((wall > 0f) ? wall : generator.m_campRadiusMax);
		}

		/// <summary>
		/// Places a farmhouse at a random spot between two distances from a farm's middle, on ground that isn't too steep
		/// or low, clear of the farm's middle, where the bonfire goes (see VillageLayout.CoversPlaza), the rooms already
		/// placed and the oaks and locations around, and inside the generator's area - the same checks the generator makes
		/// for its own rooms, with the middle, oaks and locations added (see FarmOakPatch and FarmLocationPatch). With the
		/// test log on, it writes why a farmhouse found no room
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="room">The farmhouse room</param>
		/// <param name="nearest">The least distance from the middle, in meters</param>
		/// <param name="farthest">The most distance from the middle</param>
		/// <param name="mode">How the farm is being placed</param>
		/// <returns>False when no spot had room for it</returns>
		private static bool PlaceFarmhouse(DungeonGenerator generator, DungeonDB.RoomData room, float nearest, float farthest, ZoneSystem.SpawnMode mode)
		{
			float steepest = Mathf.Cos(Mathf.Deg2Rad * generator.m_maxTilt);
			int plaza = 0;
			int houses = 0;
			int plots = 0;
			int past = 0;
			int oaks = 0;
			int locations = 0;
			int rooms = 0;
			int steep = 0;
			int low = 0;
			for (int i = 0; i < TriesPerHouse; i++)
			{
				float distance = Random.Range(nearest, Mathf.Max(nearest, farthest));
				Vector3 point = generator.transform.position + Quaternion.Euler(0f, Random.Range(0, 360), 0f) * Vector3.forward * distance;
				VillageLayout.GroundData(ref point, out Vector3 normal);
				if (normal.y < steepest)
				{
					steep++;
					continue;
				}
				if (point.y - 30f < generator.m_minAltitude)
				{
					low++;
					continue;
				}
				Quaternion rotation = generator.GetCampRoomRotation(room, point);
				VillageLayout.Footprint footprint = VillageLayout.RoomFootprint(room.RoomInPrefab, point, rotation);
				if (VillageLayout.CoversPlaza(footprint, generator.transform.position))
				{
					plaza++;
					continue;
				}
				if (VillageLayout.OverlapsHouse(footprint))
				{
					houses++;
					continue;
				}
				if (FarmPlots.OverlapsPlanned(footprint))
				{
					plots++;
					continue;
				}
				if (!generator.TestCollision(room.RoomInPrefab, point, rotation))
				{
					generator.PlaceRoom(room, point, rotation, null, mode);
					return(true);
				}
				// The test only says the spot is refused, so which of its checks refused it is worked out for the log
				if (!generator.IsInsideDungeon(room.RoomInPrefab, point, rotation))
				{
					past++;
				}
				else if (VillageOaks.Crowds(room.RoomInPrefab, point, rotation))
				{
					oaks++;
				}
				else if (FarmNearbyLocations.Crowds(room.RoomInPrefab, point, rotation))
				{
					locations++;
				}
				else
				{
					rooms++;
				}
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Farmhouse room: no room for the farmhouse " + room.RoomInPrefab.gameObject.name + " in the farm at " + Coords.Of(generator.transform.position) + " in " + TriesPerHouse + " spots " + nearest.ToString("F1") + "-" + Mathf.Max(nearest, farthest).ToString("F1") + "m out - " + plaza + " over the plaza, " + houses + " crowding a house, " + plots + " a field, pen or windmill, " + past + " past the farm's area, " + oaks + " an oak, " + locations + " a location, " + rooms + " a room or the fence, " + steep + " on steep ground, " + low + " too low");
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a room is a farmhouse
		/// </summary>
		/// <param name="room">The room, placed or a prefab's</param>
		/// <returns>True when it is</returns>
		internal static bool IsFarmhouse(Room room)
		{
			return(room.gameObject.name.StartsWith(FarmSpawns.FarmhousePrefix, System.StringComparison.OrdinalIgnoreCase));
		}
	}
}
