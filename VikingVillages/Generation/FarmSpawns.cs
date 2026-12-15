using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The abandoned farms PC vikings come to - noted as they're generated, for PC vikings to come to once each
	/// has its bonfire (see VillageRespawn.Populated) - the empty abandoned houses near them the vikings take in, the
	/// livestock their pens spawn, and the chests they're generated with, which are the vikings' own
	/// </summary>
	internal static class FarmSpawns
	{
		/// <summary>
		/// On an animal a farm's pen spawned tamed, that it's the vikings' livestock
		/// </summary>
		public static readonly int LivestockKey = "kriona.VikingVillages.livestock".GetStableHashCode();

		/// <summary>
		/// The start of the name of the abandoned houses
		/// </summary>
		private const string HousePrefix = "WoodHouse";

		/// <summary>
		/// The start of the name of the abandoned farms, and of their farmhouses
		/// </summary>
		private const string FarmPrefix = "WoodFarm";
		public const string FarmhousePrefix = "woodfarm_farmhouse";

		/// <summary>
		/// How far past a widened farm's farthest fence its pens' spawners can stand and still be the farm's, in meters
		/// </summary>
		private const float FenceMargin = 4f;

		/// <summary>
		/// How close a PC viking has to be to a farm's pen for the animals it spawns to be tamed, in meters - about
		/// the farm's size
		/// </summary>
		private const float FarmKeeperRange = 40f;

		/// <summary>
		/// How far from an abandoned farm an empty abandoned house is taken in by its PC vikings, in meters
		/// </summary>
		internal const float FarmGuardRange = 100f;

		/// <summary>
		/// How close two abandoned farms have to be for a path to join their villages, in meters
		/// </summary>
		private const float FarmLinkRange = 100f;

		/// <summary>
		/// How far an abandoned house's walls reach from its middle, in meters, for placing its beehive outside
		/// </summary>
		private const float HouseHalfSize = 4f;

		/// <summary>
		/// The share of the world's abandoned farms left abandoned - the game's own, with no village - picked by where
		/// each stands and the world's seed, so the server and every client pick the same ones
		/// </summary>
		internal const float AbandonedShare = 0.25f;

		/// <summary>
		/// How far, in meters, a farm spawned by a command is moved at most to stand where a farm isn't left abandoned
		/// </summary>
		private const int VillageSpotReach = 3;

		/// <summary>
		/// The start of the names of the building pieces of a farm or a house its vikings have taken in - its roofs,
		/// walls, floors and doors, and the sections of roof a house leaves out as a group - and of the vines a house
		/// is overgrown with, which they clear
		/// </summary>
		private const string BuildingPiecePrefix = "wood_";
		private const string RoofGroupPrefix = "random_roof";
		private const string VinesPrefix = "vines";

		/// <summary>
		/// The wild beehive a farmhouse may hang inside, whose bees sting anything near it, the beehive piece a farm gets
		/// in its place, and how far outside the farmhouse's walls that piece stands, in meters
		/// </summary>
		private const string WildHivePrefix = "Beehive";
		private const string HivePiece = "piece_beehive";
		private const float HiveClearance = 2f;

		/// <summary>
		/// A farmhouse of the farm being placed - where its middle stands, how far its walls reach from it, at most and
		/// across and along it, and which way it's turned (see VillagePaths.House)
		/// </summary>
		internal struct Farmhouse
		{
			public Vector3 Center;
			public float HalfSize;
			public Vector2 Half;
			public float Yaw;

			/// <summary>
			/// Gets the farmhouse as a house of the village
			/// </summary>
			/// <returns>The house</returns>
			public VillagePaths.House ToHouse()
			{
				return(new VillagePaths.House { Center = Center, HalfSize = HalfSize, Half = Half, Yaw = Yaw });
			}
		}

		/// <summary>
		/// An abandoned farm the world plans - where it stands, and whether its zone has been generated
		/// </summary>
		internal struct PlannedFarm
		{
			public Vector3 Position;
			public bool Placed;
		}

		/// <summary>
		/// The farmhouses of the farm being placed, gathered as its rooms are generated
		/// </summary>
		private static readonly List<Farmhouse> farmhouses = new List<Farmhouse>();

		/// <summary>
		/// Where the wild beehives the farm being placed would have had hang, gathered as its rooms are generated
		/// </summary>
		private static readonly List<Vector3> hives = new List<Vector3>();

		/// <summary>
		/// Whether an abandoned farm, or an empty abandoned house near one that its PC vikings take in, is being
		/// generated for the first time, so its pieces start out whole
		/// </summary>
		private static bool generatingFarm;
		private static bool generatingOutpost;

		/// <summary>
		/// Whether a farm left abandoned (see StaysAbandoned) is being generated, so the game lays it out its own way
		/// </summary>
		private static bool generatingAbandoned;

		/// <summary>
		/// How many locations are being shown to a client inside the placement of another
		/// </summary>
		/// <remarks>
		/// Placing a location in full makes its proxy, which shows the location at once by placing it again for a client,
		/// inside the first placement - so a client placement leaves the first one's state alone and isn't fixed up
		/// </remarks>
		private static int clientDepth;

		/// <summary>
		/// Whether a farm left abandoned is being generated - placed for the first time, not shown to a client - so the
		/// game lays it out its own way, with no village
		/// </summary>
		internal static bool GeneratingAbandoned => (generatingAbandoned && clientDepth == 0);

		/// <summary>
		/// Checks whether the farm planned at a spot is left abandoned, the game's own, with no village - AbandonedShare
		/// of the world's farms, picked by the world's seed, and any the world plans within VillageSites.FarmGap of
		/// another farm kept for a village (see Crowded)
		/// </summary>
		/// <param name="spot">The farm's planned spot, where its location stands</param>
		/// <returns>True when it's left abandoned</returns>
		public static bool StaysAbandoned(Vector3 spot)
		{
			return(WorldGenerator.instance != null && (StaysAbandoned(WorldGenerator.instance.GetSeed(), spot) || Crowded(spot)));
		}

		/// <summary>
		/// The spots, rounded to the meter, of the farms the world plans that are left abandoned for standing too near
		/// another farm's village (see CrowdedFarms), and how many locations the world planned when they were worked out
		/// </summary>
		private static HashSet<long> crowded;
		private static int crowdedFor = -1;

		/// <summary>
		/// Checks whether a farm the world plans is left abandoned for standing within VillageSites.FarmGap of another
		/// farm kept for a village - worked out again whenever the world plans more locations
		/// </summary>
		/// <param name="spot">The farm's planned spot</param>
		/// <returns>True when it is - never for a spot no farm is planned at</returns>
		private static bool Crowded(Vector3 spot)
		{
			if (ZoneSystem.instance == null)
			{
				return(false);
			}
			Dictionary<Vector2s, ZoneSystem.LocationInstance> instances = ZoneSystem.instance.m_locationInstances;
			if (crowded == null || crowdedFor != instances.Count)
			{
				int seed = WorldGenerator.instance.GetSeed();
				List<Vector2> farms = new List<Vector2>();
				foreach (ZoneSystem.LocationInstance instance in instances.Values)
				{
					if (IsFarm(instance.m_location) && !StaysAbandoned(seed, instance.m_position))
					{
						farms.Add(new Vector2(instance.m_position.x, instance.m_position.z));
					}
				}
				crowded = new HashSet<long>();
				foreach (int index in CrowdedFarms(seed, farms, VillageSites.FarmGap))
				{
					crowded.Add(SpotKey(farms[index]));
				}
				crowdedFor = instances.Count;
			}
			return(crowded.Contains(SpotKey(new Vector2(spot.x, spot.z))));
		}

		/// <summary>
		/// Gets a key for a spot, rounded to the meter
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <returns>The key</returns>
		private static long SpotKey(Vector2 spot)
		{
			return(((long)Mathf.RoundToInt(spot.x) << 32) ^ (uint)Mathf.RoundToInt(spot.y));
		}

		/// <summary>
		/// Picks which of the farms the world plans for villages are left abandoned so every village keeps a gap from
		/// the next - taking them in an order picked by the world's seed and where each stands, keeping each that's at
		/// least the gap from every one kept before it
		/// </summary>
		/// <param name="seed">The world's seed</param>
		/// <param name="farms">Where the farms stand, seen from above</param>
		/// <param name="gap">The least distance between two villages, in meters</param>
		/// <returns>The indexes of the farms left abandoned</returns>
		internal static List<int> CrowdedFarms(int seed, List<Vector2> farms, float gap)
		{
			List<int> order = Enumerable.Range(0, farms.Count).ToList();
			List<uint> ranks = farms.ConvertAll((Vector2 farm) => Mix(Mix(Mix((uint)seed ^ 0x7F4A7C15u) ^ (uint)Mathf.RoundToInt(farm.x)) ^ (uint)Mathf.RoundToInt(farm.y)));
			order.Sort((int a, int b) => ((ranks[a] != ranks[b]) ? ranks[a].CompareTo(ranks[b]) : a.CompareTo(b)));
			List<int> kept = new List<int>();
			List<int> dropped = new List<int>();
			foreach (int index in order)
			{
				if (kept.Exists((int other) => Vector2.Distance(farms[other], farms[index]) < gap))
				{
					dropped.Add(index);
				}
				else
				{
					kept.Add(index);
				}
			}
			return(dropped);
		}

		/// <summary>
		/// Checks whether any farm the world plans, abandoned or not, stands within a distance of a spot, other than one
		/// at the spot itself
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="reach">The distance, in meters</param>
		/// <returns>True when one does</returns>
		internal static bool FarmNear(Vector3 spot, float reach)
		{
			Vector2s center = ZoneSystem.GetZone(spot);
			int zones = Mathf.CeilToInt(reach / ZoneSystem.c_ZoneSize);
			for (int x = -zones; x <= zones; x++)
			{
				for (int y = -zones; y <= zones; y++)
				{
					if (ZoneSystem.instance.m_locationInstances.TryGetValue(new Vector2s(center.x + x, center.y + y), out ZoneSystem.LocationInstance instance) && IsFarm(instance.m_location))
					{
						float distance = Utils.DistanceXZ(instance.m_position, spot);
						if (distance < reach && distance > 1f)
						{
							return(true);
						}
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the farm planned at a spot is left abandoned in a world with a seed - AbandonedShare of the
		/// spots, by a hash of the seed and the spot rounded to the meter
		/// </summary>
		/// <param name="seed">The world's seed</param>
		/// <param name="spot">The farm's planned spot</param>
		/// <returns>True when it's left abandoned</returns>
		internal static bool StaysAbandoned(int seed, Vector3 spot)
		{
			uint hash = Mix((uint)seed ^ 0x9E3779B9u);
			hash = Mix(hash ^ (uint)Mathf.RoundToInt(spot.x));
			hash = Mix(hash ^ (uint)Mathf.RoundToInt(spot.z));
			return((hash & 0xFFFFFFu) < (uint)(AbandonedShare * 0x1000000));
		}

		/// <summary>
		/// Scrambles a number's bits, so numbers near each other hash far apart (MurmurHash3's finalizer)
		/// </summary>
		/// <param name="value">The number</param>
		/// <returns>The scrambled number</returns>
		internal static uint Mix(uint value)
		{
			value ^= value >> 16;
			value *= 0x85EBCA6Bu;
			value ^= value >> 13;
			value *= 0xC2B2AE35u;
			value ^= value >> 16;
			return(value);
		}

		/// <summary>
		/// Finds the spot nearest a point, a whole number of meters away along each axis and at most VillageSpotReach,
		/// where a farm isn't left abandoned - for a farm spawned by a command, which always gets its village
		/// </summary>
		/// <param name="seed">The world's seed</param>
		/// <param name="point">Where the farm would stand</param>
		/// <returns>The spot, or the point itself when every spot that near is left abandoned</returns>
		internal static Vector3 VillageSpot(int seed, Vector3 point)
		{
			for (int ring = 0; ring <= VillageSpotReach; ring++)
			{
				for (int dx = -ring; dx <= ring; dx++)
				{
					for (int dz = -ring; dz <= ring; dz++)
					{
						if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring)
						{
							continue;
						}
						Vector3 spot = new Vector3(point.x + dx, point.y, point.z + dz);
						if (!StaysAbandoned(seed, spot))
						{
							return(spot);
						}
					}
				}
			}
			return(point);
		}

		/// <summary>
		/// Checks whether a farm the world plans gets a village - one of the game's abandoned farms, not left abandoned
		/// </summary>
		/// <param name="instance">The planned location</param>
		/// <returns>True when it does</returns>
		internal static bool IsVillageFarm(ZoneSystem.LocationInstance instance)
		{
			return(IsFarm(instance.m_location) && !StaysAbandoned(instance.m_position));
		}

		/// <summary>
		/// Checks whether a farm the world plans stands within FarmGuardRange of a point, whether or not it's left
		/// abandoned
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when one does</returns>
		public static bool AnyFarmNear(Vector3 point)
		{
			if (ZoneSystem.instance == null)
			{
				return(false);
			}
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				if (IsFarm(instance.m_location) && Utils.DistanceXZ(instance.m_position, point) <= FarmGuardRange)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the hover text of the vikings' livestock - its name, and after it that it's its village's livestock, or
		/// the vikings' when it stands in no loaded village or the village has no name
		/// </summary>
		/// <param name="animal">The animal's name</param>
		/// <param name="village">Its village's name, or ""</param>
		/// <returns>The hover text</returns>
		internal static string LivestockHover(string animal, string village)
		{
			return(animal + " (" + (string.IsNullOrEmpty(village) ? "Viking" : village) + " livestock)");
		}

		/// <summary>
		/// Checks whether an animal is a farm's livestock, which the vikings keep rather than players
		/// </summary>
		/// <param name="part">Any component on the animal</param>
		/// <returns>True when it's livestock</returns>
		public static bool IsLivestock(Component part)
		{
			ZNetView nview = part.GetComponent<ZNetView>();
			return(nview != null && nview.IsValid() && nview.GetZDO().GetBool(LivestockKey));
		}

		/// <summary>
		/// Checks whether a point is inside an abandoned farm - within its location's radius, or within its widened
		/// fence, which reaches past that radius
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InFarm(Vector3 point)
		{
			return(FindFarm(point) != null);
		}

		/// <summary>
		/// Finds the abandoned farm a point is inside - within its location's radius, or within its widened fence, which
		/// reaches past that radius - leaving out a farm left abandoned, with no village
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The farm's location, which stands at its middle, or null when the point is in none</returns>
		internal static Location FindFarm(Vector3 point)
		{
			foreach (Location location in Location.s_allLocations)
			{
				if (location == null || !Utils.GetPrefabName(location.gameObject).StartsWith(FarmPrefix, System.StringComparison.OrdinalIgnoreCase) || StaysAbandoned(location.transform.position))
				{
					continue;
				}
				float radius = Mathf.Max(location.GetMaxRadius(), VillageFarmhouses.FenceRadiusGrown + FenceMargin);
				if (Utils.DistanceXZ(location.transform.position, point) < radius)
				{
					return(location);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether an abandoned farm stands, or will stand, within FarmGuardRange of a point, so its PC vikings
		/// take in an empty abandoned house there
		/// </summary>
		/// <remarks>
		/// The world plans where every location goes when it's made, so a farm counts before its zone is generated, and
		/// a house generated first is taken in the same as one generated after
		/// </remarks>
		/// <param name="point">The point</param>
		/// <returns>True when a farm is that close</returns>
		public static bool FarmNear(Vector3 point)
		{
			return(NearestFarm(point, out _));
		}

		/// <summary>
		/// Lists the empty abandoned houses the world plans near a farm that its PC vikings take in, whether or not
		/// they've been generated yet (see TakesHouse)
		/// </summary>
		/// <param name="farm">Where the farm stands, its planned spot or near it</param>
		/// <param name="reach">How far from its planned spot the farm can stand, in meters</param>
		/// <returns>The houses</returns>
		public static List<VillagePaths.House> PlannedHouses(Vector3 farm, float reach)
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			bool farmPlanned = PlannedFarms().Exists((Vector3 spot) => Utils.DistanceXZ(spot, farm) <= reach);
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name) : null);
				if (name == null || !name.StartsWith(HousePrefix, System.StringComparison.OrdinalIgnoreCase) || Utils.DistanceXZ(instance.m_position, farm) > FarmGuardRange + reach)
				{
					continue;
				}
				bool houseHasFarm = NearestFarm(instance.m_position, out Vector3 nearest);
				if (TakesHouse(instance.m_position, farm, reach, farmPlanned, houseHasFarm, nearest) && IsEmpty(location))
				{
					houses.Add(new VillagePaths.House { Center = instance.m_position, HalfSize = HouseHalfSize });
				}
			}
			return(houses);
		}

		/// <summary>
		/// Checks whether a farm's PC vikings take in an empty abandoned house - for a farm in the world's plan, one whose
		/// nearest planned farm it is, and for one left out of the plan, like a farm spawned by a command into a zone that
		/// already has a location, any within FarmGuardRange of it, the houses FindOutposts gives its village
		/// </summary>
		/// <param name="house">Where the house stands</param>
		/// <param name="farm">Where the farm stands, its planned spot or near it</param>
		/// <param name="reach">How far from its planned spot the farm can stand, in meters</param>
		/// <param name="farmPlanned">Whether the world plans a farm within reach of it</param>
		/// <param name="houseHasFarm">Whether the world plans a farm within FarmGuardRange of the house</param>
		/// <param name="houseFarm">The planned spot of the farm nearest the house, when it has one</param>
		/// <returns>True when they do</returns>
		internal static bool TakesHouse(Vector3 house, Vector3 farm, float reach, bool farmPlanned, bool houseHasFarm, Vector3 houseFarm)
		{
			if (!farmPlanned)
			{
				return(Utils.DistanceXZ(house, farm) <= FarmGuardRange);
			}
			return(houseHasFarm && Utils.DistanceXZ(houseFarm, farm) <= reach);
		}

		/// <summary>
		/// Finds the planned spot of the abandoned farm nearest a point, within FarmGuardRange of it - the farm whose
		/// PC vikings take in an empty house there - leaving out farms left abandoned, with no village
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="farm">The farm's planned spot, or the point when there's none</param>
		/// <returns>False when no farm is that close</returns>
		public static bool NearestFarm(Vector3 point, out Vector3 farm)
		{
			farm = point;
			float nearest = float.MaxValue;
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				float distance = Utils.DistanceXZ(instance.m_position, point);
				if (distance <= FarmGuardRange && distance < nearest && IsVillageFarm(instance))
				{
					farm = instance.m_position;
					nearest = distance;
				}
			}
			return(nearest < float.MaxValue);
		}

		/// <summary>
		/// Lists where every farm the world was planned with stands - generated or not yet - from the world's plan of its
		/// locations, which only the server has, leaving out farms left abandoned, with no village
		/// </summary>
		/// <returns>The farms' planned spots</returns>
		public static List<Vector3> PlannedFarms()
		{
			List<Vector3> farms = new List<Vector3>();
			if (ZoneSystem.instance == null)
			{
				return(farms);
			}
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				if (IsVillageFarm(instance))
				{
					farms.Add(instance.m_position);
				}
			}
			return(farms);
		}

		/// <summary>
		/// Checks whether a location is one of the game's abandoned farms
		/// </summary>
		/// <param name="location">The location, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsFarm(ZoneSystem.ZoneLocation location)
		{
			string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name) : null);
			return(name != null && name.StartsWith(FarmPrefix, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Adds the empty abandoned houses within FarmGuardRange of a farm, which its PC vikings have taken in, to a
		/// village's houses
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <param name="houses">The village's houses, added to</param>
		/// <returns>False when a house near the farm hasn't been generated yet, so the village isn't finished</returns>
		public static bool FindOutposts(Vector3 farm, List<VillagePaths.House> houses)
		{
			List<VillagePaths.House> found = new List<VillagePaths.House>();
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name) : null);
				if (name == null || !name.StartsWith(HousePrefix, System.StringComparison.OrdinalIgnoreCase) || Utils.DistanceXZ(instance.m_position, farm) > FarmGuardRange)
				{
					continue;
				}
				if (!instance.m_placed)
				{
					return(false);
				}
				if (IsEmpty(location))
				{
					found.Add(new VillagePaths.House { Center = instance.m_position, HalfSize = HouseHalfSize });
				}
			}
			houses.AddRange(found);
			return(true);
		}

		/// <summary>
		/// Finds a farm's own planned spot and the other abandoned farms within FarmLinkRange of it, whose villages a
		/// path joins it to - leaving out farms left abandoned, with no village
		/// </summary>
		/// <param name="farm">Where the farm's generator stands, near its planned spot</param>
		/// <param name="reach">How far from its planned spot the generator can stand</param>
		/// <param name="self">The farm's planned spot</param>
		/// <param name="farms">The other farms' planned spots</param>
		/// <returns>False when one of them hasn't been generated yet</returns>
		public static bool FindNearbyFarms(Vector3 farm, float reach, out Vector3 self, out List<Vector3> farms)
		{
			List<PlannedFarm> planned = new List<PlannedFarm>();
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				if (IsVillageFarm(instance))
				{
					planned.Add(new PlannedFarm { Position = instance.m_position, Placed = instance.m_placed });
				}
			}
			return(NearbyFarms(farm, reach, planned, out self, out farms));
		}

		/// <summary>
		/// Picks a farm's own planned spot and the other farms within FarmLinkRange of it, looking among the farms the
		/// world plans within FarmLinkRange and the generator's reach of where its generator stands - its own being the one
		/// nearest the generator
		/// </summary>
		/// <param name="farm">Where the farm's generator stands, near its planned spot</param>
		/// <param name="reach">How far from its planned spot the generator can stand</param>
		/// <param name="planned">The farms the world plans</param>
		/// <param name="self">The farm's planned spot, or where its generator stands when no farm is near enough</param>
		/// <param name="farms">The other farms' planned spots</param>
		/// <returns>False when one of the farms looked among hasn't been generated yet</returns>
		internal static bool NearbyFarms(Vector3 farm, float reach, List<PlannedFarm> planned, out Vector3 self, out List<Vector3> farms)
		{
			farms = new List<Vector3>();
			self = farm;
			List<Vector3> near = new List<Vector3>();
			float nearest = float.MaxValue;
			foreach (PlannedFarm candidate in planned)
			{
				float distance = Utils.DistanceXZ(candidate.Position, farm);
				if (distance > FarmLinkRange + reach)
				{
					continue;
				}
				if (!candidate.Placed)
				{
					return(false);
				}
				if (distance < nearest)
				{
					nearest = distance;
					self = candidate.Position;
				}
				near.Add(candidate.Position);
			}
			foreach (Vector3 spot in near)
			{
				float distance = Utils.DistanceXZ(spot, self);
				if (distance > 0.5f && distance <= FarmLinkRange)
				{
					farms.Add(spot);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a PC viking is within FarmKeeperRange of a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when one is</returns>
		public static bool PCVikingNear(Vector3 point)
		{
			List<Character> nearby = new List<Character>();
			Character.GetCharactersInRange(point, FarmKeeperRange, nearby);
			return(nearby.Any((Character character) => !character.IsDead() && VikingCore.IsPlayerLikeViking(character)));
		}

		/// <summary>
		/// Forgets the farmhouses of the last location placed as a new one starts, and notes whether it's a farm, or an
		/// empty house within FarmGuardRange of one, being generated for the first time - or a farm left abandoned
		/// </summary>
		/// <param name="location">The location being placed</param>
		/// <param name="position">Where it's being placed</param>
		/// <param name="mode">How it's being placed</param>
		public static void OnLocationStarting(ZoneSystem.ZoneLocation location, Vector3 position, ZoneSystem.SpawnMode mode)
		{
			if (mode == ZoneSystem.SpawnMode.Client)
			{
				clientDepth++;
				return;
			}
			farmhouses.Clear();
			hives.Clear();
			generatingFarm = false;
			generatingOutpost = false;
			generatingAbandoned = false;
			string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name) : null);
			if (name == null)
			{
				return;
			}
			bool farm = name.StartsWith(FarmPrefix, System.StringComparison.OrdinalIgnoreCase);
			generatingAbandoned = (farm && StaysAbandoned(position));
			generatingFarm = (farm && !generatingAbandoned);
			if (generatingAbandoned)
			{
				Plugin.Log.LogInfo("Left the farm " + name + " at " + position.ToString("F0") + " abandoned, with no village");
			}
			generatingOutpost = (name.StartsWith(HousePrefix, System.StringComparison.OrdinalIgnoreCase) && FarmNear(position) && IsEmpty(location));
		}

		/// <summary>
		/// Forgets what was noted as a location started being placed, when placing it threw
		/// </summary>
		/// <param name="mode">How it was being placed</param>
		public static void OnLocationFailed(ZoneSystem.SpawnMode mode)
		{
			if (mode == ZoneSystem.SpawnMode.Client)
			{
				clientDepth = Mathf.Max(0, clientDepth - 1);
				return;
			}
			farmhouses.Clear();
			hives.Clear();
			generatingFarm = false;
			generatingOutpost = false;
			generatingAbandoned = false;
		}

		/// <summary>
		/// For a farm or house its PC vikings keep in repair, puts back a building piece it left out by chance, like
		/// a roof tile or a door, clears the vines it's overgrown with, and takes out the wild beehive, noting where it
		/// would have hung so a beehive piece can stand outside instead - its other furnishings are still left to chance
		/// </summary>
		/// <remarks>
		/// The chance is still rolled, so the rest of the location's random choices come out as they would have
		/// </remarks>
		/// <param name="spawn">The piece's random spawn, just rolled</param>
		/// <param name="position">Where the piece stands in the world</param>
		public static void OnRandomized(RandomSpawn spawn, Vector3 position)
		{
			if ((!generatingFarm && !generatingOutpost) || clientDepth > 0)
			{
				return;
			}
			string name = spawn.gameObject.name;
			if (name.StartsWith(WildHivePrefix, System.StringComparison.OrdinalIgnoreCase))
			{
				if (spawn.gameObject.activeSelf)
				{
					hives.Add(position);
				}
				SetSpawned(spawn, false);
			}
			else if (name.StartsWith(VinesPrefix, System.StringComparison.OrdinalIgnoreCase))
			{
				SetSpawned(spawn, false);
			}
			else if ((name.StartsWith(BuildingPiecePrefix, System.StringComparison.OrdinalIgnoreCase) || name.StartsWith(RoofGroupPrefix, System.StringComparison.OrdinalIgnoreCase)) && !spawn.gameObject.activeSelf)
			{
				SetSpawned(spawn, true);
			}
		}

		/// <summary>
		/// Shows or leaves out a randomly spawned piece and its networked parts, overriding its roll
		/// </summary>
		/// <param name="spawn">The piece's random spawn</param>
		/// <param name="spawned">True to show it</param>
		private static void SetSpawned(RandomSpawn spawn, bool spawned)
		{
			spawn.gameObject.SetActive(spawned);
			if (spawn.m_childNetViews != null)
			{
				foreach (ZNetView child in spawn.m_childNetViews)
				{
					child.gameObject.SetActive(spawned);
				}
			}
			if (spawn.m_OffObject != null)
			{
				spawn.m_OffObject.SetActive(!spawned);
			}
		}

		/// <summary>
		/// Keeps the pieces of a farm, or a house its PC vikings have taken in, from starting out damaged as it's
		/// generated, since the vikings have kept it in repair
		/// </summary>
		public static void OnPieceAwake()
		{
			if ((generatingFarm || generatingOutpost) && clientDepth == 0)
			{
				WearNTear.m_randomInitialDamage = false;
			}
		}

		/// <summary>
		/// Makes one of the game's treasure chests that a farm, or a house its PC vikings take in, is generated with
		/// one of the village's own chests - starting empty, as a chest built as a piece does, and no longer counted as a
		/// treasure chest (see VillageLife.IsTreasureChest) - so its vikings keep their things in it. A buried one, which
		/// the vikings can't reach and the wishbone finds, stays the world's
		/// </summary>
		/// <remarks>
		/// It's called as the chest wakes, before it fills itself with its loot, which it does only while that hasn't
		/// been noted as done
		/// </remarks>
		/// <param name="chest">The chest, waking</param>
		public static void OnChestAwake(Container chest)
		{
			if ((!generatingFarm && !generatingOutpost) || clientDepth > 0 || chest.m_rootObjectOverride != null || !VillageLife.HasDefaultLoot(chest) || chest.GetComponent<Beacon>() != null)
			{
				return;
			}
			ZNetView view = chest.GetComponent<ZNetView>();
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			if (zdo == null)
			{
				return;
			}
			zdo.Set(ZDOVars.s_addedDefaultItems, true);
			zdo.Set(VillageLife.OwnChestKey, true);
		}

		/// <summary>
		/// Notes a house built in an abandoned farm being generated as one of its farmhouses, for PC vikings to live
		/// in
		/// </summary>
		/// <param name="center">Where the house's middle stands</param>
		/// <param name="half">Half its width and depth, in meters, before it's turned</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		public static void AddFarmhouse(Vector3 center, Vector2 half, float yaw)
		{
			if (clientDepth > 0)
			{
				return;
			}
			Farmhouse house = new Farmhouse();
			house.Center = center;
			house.HalfSize = Mathf.Max(half.x, half.y);
			house.Half = half;
			house.Yaw = yaw;
			farmhouses.Add(house);
		}

		/// <summary>
		/// Notes where an abandoned farm's farmhouses stand as its rooms are generated, for PC vikings to live in
		/// </summary>
		/// <param name="rooms">The rooms just placed</param>
		public static void OnRoomsGenerated(List<Room> rooms)
		{
			if (clientDepth > 0)
			{
				return;
			}
			foreach (Room room in rooms)
			{
				if (room != null && room.gameObject.name.StartsWith(FarmhousePrefix, System.StringComparison.OrdinalIgnoreCase))
				{
					Farmhouse house = new Farmhouse();
					house.Center = room.transform.position;
					house.HalfSize = Mathf.Max(room.m_size.x, room.m_size.z) / 2f;
					house.Half = new Vector2(room.m_size.x / 2f, room.m_size.z / 2f);
					house.Yaw = room.transform.rotation.eulerAngles.y;
					farmhouses.Add(house);
				}
			}
		}

		/// <summary>
		/// Notes an abandoned farm's farmhouses for PC vikings to come to as the location is generated - which
		/// happens once, the first time its zone is - and fixes up an empty house near a farm for the farm's vikings
		/// </summary>
		/// <param name="location">The location just placed</param>
		/// <param name="position">Where it stands</param>
		/// <param name="mode">How it was placed - in full or as a ghost being saved without being shown, or for a client
		/// showing a location that's already there</param>
		/// <param name="ghosts">The objects of a ghost placement, which the game saves and removes</param>
		public static void OnLocationSpawned(ZoneSystem.ZoneLocation location, Vector3 position, ZoneSystem.SpawnMode mode, List<GameObject> ghosts)
		{
			if (mode == ZoneSystem.SpawnMode.Client)
			{
				clientDepth = Mathf.Max(0, clientDepth - 1);
				return;
			}
			List<Farmhouse> houses = new List<Farmhouse>(farmhouses);
			farmhouses.Clear();
			List<Vector3> hiveSpots = new List<Vector3>(hives);
			hives.Clear();
			bool farm = generatingFarm;
			bool outpost = generatingOutpost;
			generatingFarm = false;
			generatingOutpost = false;
			generatingAbandoned = false;
			if (outpost)
			{
				Farmhouse house = new Farmhouse();
				house.Center = position;
				house.HalfSize = HouseHalfSize;
				houses.Add(house);
			}
			// A farm none of whose farmhouses found room, as past the Meadows where the game's are never built, stays an
			// abandoned farm
			if (farm && houses.Count == 0)
			{
				VillagePaths.RecordAbandoned(position);
				Plugin.Log.LogInfo("Found no farmhouses for PC vikings in " + location.m_prefabName + " at " + position.ToString("F0") + ", so it stays an abandoned farm");
			}
			if (location == null || ZNetScene.instance == null || (!farm && !outpost) || houses.Count == 0)
			{
				return;
			}
			string name = (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name);
			List<VillagePaths.House> villageHouses = houses.Select((Farmhouse house) => house.ToHouse()).ToList();
			// The wild beehives are taken out wherever the farm is, and only a biome bees live in gets beehives in their place
			if (VillageHives.AllowedIn(VillageCooking.BiomeAt(position)))
			{
				foreach (Vector3 hive in hiveSpots)
				{
					PlaceHive(hive, houses, mode, ghosts, out Vector3 _);
				}
			}
			// No vikings come as the farm is generated - only once its bonfire has been built, which needs everything
			// around the farm loaded to find room for it (see VillageRespawn.Populated)
			if (farm)
			{
				VillagePaths.RecordVillage(position, villageHouses);
				VillageRespawn.MarkPlanned(position);
			}
			Plugin.Log.LogInfo((farm ? "Farm for PC vikings: " : "Fixed up for PC vikings: ") + name + " at " + position.ToString("F0"));
		}

		/// <summary>
		/// Puts a beehive piece on the ground outside the farmhouse a wild beehive would have hung in, past the wall it
		/// hung by and facing away from the house
		/// </summary>
		/// <remarks>
		/// The ground's height here is only a first guess - the farmhouses' own leveling of the ground hasn't reached the
		/// heightmap yet as the farm is placed, and a ghost placement has no ground to find at all - so the hive is put
		/// onto the ground with the farm's other pieces once its paths are laid (see FarmSupport.TrySupport)
		/// </remarks>
		/// <param name="hive">Where the wild beehive would have hung</param>
		/// <param name="houses">The farm's farmhouses</param>
		/// <param name="mode">How the farm was placed</param>
		/// <param name="ghosts">The objects of a ghost placement, which the game saves and removes</param>
		/// <param name="point">Set to where the beehive piece was put</param>
		/// <returns>False when none was put up</returns>
		private static bool PlaceHive(Vector3 hive, List<Farmhouse> houses, ZoneSystem.SpawnMode mode, List<GameObject> ghosts, out Vector3 point)
		{
			point = hive;
			GameObject piece = ZNetScene.instance.GetPrefab(HivePiece);
			if (piece == null || houses.Count == 0)
			{
				return(false);
			}
			point = HiveSpot(hive, houses, out Vector3 outward);
			point.y = ZoneSystem.instance.GetGroundHeight(point);
			if (mode == ZoneSystem.SpawnMode.Ghost)
			{
				ZNetView.StartGhostInit();
			}
			GameObject instance = Object.Instantiate(piece, point, Quaternion.LookRotation(outward));
			VillageRecords.MarkBuilt(instance);
			if (mode == ZoneSystem.SpawnMode.Ghost)
			{
				ghosts.Add(instance);
				ZNetView.FinishGhostInit();
			}
			return(true);
		}

		/// <summary>
		/// What fixing up an abandoned house taken in after it was generated does with one of the objects in it
		/// </summary>
		internal enum LateFix
		{
			None,
			TakeOutHive,
			ClearVines,
			Repair
		}

		/// <summary>
		/// Fixes up the abandoned houses a farm's village took in that were generated before the farm was there to fix
		/// them up as they were, like those beside a farm spawned with vv_spawnvillage, the way a house generated near
		/// a farm is (see OnRandomized and OnPieceAwake) - taking out the wild beehive hanging inside, and in a biome bees
		/// live in putting a beehive piece up outside the house in its place, clearing the vines it's overgrown with and
		/// repairing the pieces the game damaged as it placed the house. The pieces the game left out as it rolled the
		/// house can't be put back. It goes by the zones' ZDOs, so what the game hasn't made an object for yet is fixed
		/// too. A wild beehive has no Piece, so tearing a house down to rebuild it from a blueprint leaves it, and this
		/// comes first
		/// </summary>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="farmhouses">The farm's own farmhouses among them, which were fixed up as they were generated</param>
		/// <returns>How many houses had anything to fix</returns>
		public static int FixUpLateHouses(Vector3 farm, List<VillagePaths.House> houses, List<VillagePaths.House> farmhouses)
		{
			List<VillagePaths.House> takenIn = houses.FindAll((VillagePaths.House house) => !farmhouses.Exists((VillagePaths.House own) => Utils.DistanceXZ(own.Center, house.Center) <= AbandonedHouses.LocationMatch));
			if (takenIn.Count == 0 || ZNetScene.instance == null || ZDOMan.instance == null)
			{
				return(0);
			}
			List<float> reaches = takenIn.Select((VillagePaths.House house) => AbandonedHouses.Reach(house.Center)).ToList();
			HashSet<ZDO> found = new HashSet<ZDO>();
			for (int i = 0; i < takenIn.Count; i++)
			{
				List<ZDO> zdos = new List<ZDO>();
				VillageRespawn.ZdosNear(takenIn[i].Center, reaches[i], zdos);
				found.UnionWith(zdos);
			}
			bool bees = VillageHives.AllowedIn(VillageCooking.BiomeAt(farm));
			int[] hives = new int[takenIn.Count];
			int[] vines = new int[takenIn.Count];
			int[] repaired = new int[takenIn.Count];
			List<string>[] hiveSpots = new List<string>[takenIn.Count];
			foreach (ZDO zdo in found)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
				if (prefab == null)
				{
					continue;
				}
				WearNTear wear = prefab.GetComponent<WearNTear>();
				LateFix fix = LateFixFor(prefab.name, wear != null, zdo.GetLong(ZDOVars.s_creator, 0L) != 0L, zdo.GetBool(VillageRecords.BuiltKey));
				if (fix == LateFix.None)
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				int index = HouseOf(position, takenIn, reaches);
				if (index < 0)
				{
					continue;
				}
				if (fix == LateFix.Repair)
				{
					if (RepairLate(zdo, wear))
					{
						repaired[index]++;
					}
					continue;
				}
				ZNetView view = ZNetScene.instance.FindInstance(zdo);
				if (view != null)
				{
					view.ClaimOwnership();
					ZNetScene.instance.Destroy(view.gameObject);
				}
				else
				{
					zdo.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(zdo);
				}
				if (fix == LateFix.ClearVines)
				{
					vines[index]++;
					continue;
				}
				hives[index]++;
				VillagePaths.House house = takenIn[index];
				List<Farmhouse> outside = new List<Farmhouse> { new Farmhouse { Center = house.Center, HalfSize = house.HalfSize } };
				if (bees && PlaceHive(position, outside, ZoneSystem.SpawnMode.Full, null, out Vector3 point))
				{
					if (hiveSpots[index] == null)
					{
						hiveSpots[index] = new List<string>();
					}
					hiveSpots[index].Add(point.ToString("F1"));
				}
			}
			int fixedUp = 0;
			for (int i = 0; i < takenIn.Count; i++)
			{
				if (hives[i] + vines[i] + repaired[i] == 0)
				{
					continue;
				}
				fixedUp++;
				string beehives = ((hiveSpots[i] != null) ? ", putting up a beehive outside it at " + string.Join(" and ", hiveSpots[i]) : "");
				Plugin.Log.LogInfo("Fixed up the abandoned house at " + takenIn[i].Center.ToString("F0") + ", generated before the farm at " + farm.ToString("F0") + " was there: took out " + hives[i] + " wild beehives" + beehives + ", cleared " + vines[i] + " vines and repaired " + repaired[i] + " damaged pieces");
			}
			return(fixedUp);
		}

		/// <summary>
		/// Works out what fixing up an abandoned house taken in after it was generated does with an object in it - takes
		/// out a wild beehive, clears vines and repairs anything else that wears, leaving what a player or the village
		/// built alone
		/// </summary>
		/// <param name="prefab">The object's prefab name</param>
		/// <param name="wears">Whether it wears and can be damaged</param>
		/// <param name="playerBuilt">Whether a player built it</param>
		/// <param name="villageBuilt">Whether the village built it</param>
		/// <returns>What's done with it</returns>
		internal static LateFix LateFixFor(string prefab, bool wears, bool playerBuilt, bool villageBuilt)
		{
			if (prefab == WildHives.Prefab)
			{
				return(LateFix.TakeOutHive);
			}
			if (playerBuilt || villageBuilt)
			{
				return(LateFix.None);
			}
			if (prefab.StartsWith(VinesPrefix, System.StringComparison.OrdinalIgnoreCase))
			{
				return(LateFix.ClearVines);
			}
			return(wears ? LateFix.Repair : LateFix.None);
		}

		/// <summary>
		/// Repairs a piece of an abandoned house taken in after it was generated, when the game damaged it as it placed
		/// the house - through the piece's own repair when it's loaded, or else setting the health its ZDO holds to what
		/// WearNTear.Awake makes full for the world's level
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <param name="prefab">Its prefab's WearNTear</param>
		/// <returns>True when it was damaged</returns>
		private static bool RepairLate(ZDO zdo, WearNTear prefab)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			WearNTear wear = ((view != null) ? view.GetComponent<WearNTear>() : null);
			if (wear != null)
			{
				return(wear.GetHealthPercentage() < 1f && wear.Repair());
			}
			float stored = zdo.GetFloat(ZDOVars.s_health, -1f);
			float full = prefab.m_health + ((Game.instance != null) ? Game.m_worldLevel * Game.instance.m_worldLevelPieceHPMultiplier * prefab.m_health : 0f);
			if (stored < 0f || stored >= full)
			{
				return(false);
			}
			zdo.SetOwner(ZDOMan.GetSessionID());
			zdo.Set(ZDOVars.s_health, full);
			return(true);
		}

		/// <summary>
		/// Finds the house an object stands in - the one whose middle is nearest it, seen from above, among those
		/// reaching it
		/// </summary>
		/// <param name="point">Where the object is</param>
		/// <param name="houses">The houses</param>
		/// <param name="reaches">How far each house reaches from its middle, in meters, in the same order</param>
		/// <returns>The house's place among them, or -1 when it stands in none</returns>
		internal static int HouseOf(Vector3 point, List<VillagePaths.House> houses, List<float> reaches)
		{
			int best = -1;
			float nearest = float.MaxValue;
			for (int i = 0; i < houses.Count; i++)
			{
				float distance = Utils.DistanceXZ(point, houses[i].Center);
				if (distance <= reaches[i] && distance < nearest)
				{
					best = i;
					nearest = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out where a beehive piece stands for a wild beehive - HiveClearance outside the walls of the farmhouse
		/// nearest it, on the side it hung by, or along the world's forward axis when it hung right over its middle
		/// </summary>
		/// <param name="hive">Where the wild beehive would have hung</param>
		/// <param name="houses">The farm's farmhouses, at least one</param>
		/// <param name="outward">The way from the farmhouse's middle to the spot, flat on the ground</param>
		/// <returns>The spot, at the height of the farmhouse's middle</returns>
		internal static Vector3 HiveSpot(Vector3 hive, List<Farmhouse> houses, out Vector3 outward)
		{
			Farmhouse house = houses.OrderBy((Farmhouse candidate) => Utils.DistanceXZ(candidate.Center, hive)).First();
			outward = hive - house.Center;
			outward.y = 0f;
			if (outward.sqrMagnitude < 0.01f)
			{
				outward = Vector3.forward;
			}
			outward.Normalize();
			return(house.Center + outward * (house.HalfSize + HiveClearance));
		}

		/// <summary>
		/// Checks whether a location has no creature spawners or spawn areas of its own
		/// </summary>
		/// <param name="location">The location</param>
		/// <returns>True when it's empty</returns>
		private static bool IsEmpty(ZoneSystem.ZoneLocation location)
		{
			location.m_prefab.Load();
			GameObject asset = location.m_prefab.Asset;
			bool empty = (asset != null && asset.GetComponentsInChildren<CreatureSpawner>(true).Length == 0 && asset.GetComponentsInChildren<SpawnArea>(true).Length == 0);
			location.m_prefab.Release();
			return(empty);
		}
	}
}
