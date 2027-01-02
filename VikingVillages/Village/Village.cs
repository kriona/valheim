using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village of PC vikings - an abandoned farm's farmhouses and the empty houses near it they've taken in, read
	/// from the farm's generator's ZDO, which also holds what the village keeps track of - or a village a player started
	/// at a bonfire of theirs, with the buildings its beds brought in, read from its anchor's ZDO the same way (see
	/// VillageFounding)
	/// </summary>
	/// <remarks>
	/// A village is known by where its generator stands, which each of its vikings notes in its ZDO along with the
	/// house it calls home. Only villages whose generator is loaded are found. Its core is its farmhouses and the houses
	/// close by them, where its vikings live and keep to at night - the rest are outposts, standing off on their own,
	/// which the vikings only go out to by day (see Core)
	/// </remarks>
	internal class Village
	{
		/// <summary>
		/// On a PC viking, where its village's generator stands and the middle of the house it calls home
		/// </summary>
		public static readonly int VillageKey = "kriona.VikingVillages.vikingVillage".GetStableHashCode();
		public static readonly int HomeKey = "kriona.VikingVillages.vikingHome".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, every house of its village - its farmhouses and the houses near it the vikings have
		/// taken in - once they're known, written the same way as its farmhouses
		/// </summary>
		public static readonly int AllHousesKey = "kriona.VikingVillages.villageAllHouses".GetStableHashCode();

		/// <summary>
		/// How far a village reaches past each of its houses' walls and around each of its pieces, in meters
		/// </summary>
		private const float Margin = 8f;

		/// <summary>
		/// How far a village reaches either side of the line a path runs between two of its houses, how far apart the
		/// circles laying that band out stand along it, and how near its pieces have to be to each other to share a
		/// circle, in meters
		/// </summary>
		public const float PathMargin = 4f;
		public const float PathStep = 3f;
		private const float PieceMerge = 3f;

		/// <summary>
		/// How wide the squares are that PieceZones sorts the circles around pieces into, in meters - a little wider than
		/// PieceMerge, so rounding never puts a circle within PieceMerge of a piece two squares away from it
		/// </summary>
		private const float PieceCell = PieceMerge + 0.5f;

		/// <summary>
		/// How far around its fire a village a player started reaches before Margin, as though the fire were a house of
		/// that half size, in meters
		/// </summary>
		private const float FoundedFireReach = 3f;

		/// <summary>
		/// How far past a farm's fence its core reaches, so the fence itself is in it, in meters
		/// </summary>
		private const float FenceMargin = 2f;

		/// <summary>
		/// How near a house's walls have to be to the walls of a house in the village's core for it to be in the core
		/// too, rather than an outpost, and how near two points have to be to be the same house's middle, in meters
		/// </summary>
		public const float NeighborGap = 15f;
		private const float HouseMatch = 1f;

		/// <summary>
		/// How far outside a village a point can be and still belong to it, for finding a viking's village, in meters
		/// </summary>
		public const float FindReach = 60f;

		/// <summary>
		/// How far past the village's edge a building piece no player built still belongs to the village, like a pen's
		/// fence, in meters
		/// </summary>
		public const float PieceMargin = 12f;

		/// <summary>
		/// How far from the spot a viking notes as its village the village's generator can stand, in meters - a viking
		/// spawned as its village is generated notes the farm's planned spot, which the generator stands near
		/// </summary>
		internal const float FarmReach = 16f;

		/// <summary>
		/// How far from a house's walls an open spot keeps, how far from a random point one can be found, and how far
		/// past the flames of a fire one keeps, in meters
		/// </summary>
		private const float HouseClearance = 1.5f;
		private const float SpotSnap = 2f;
		private const float FireClearance = 1.5f;

		/// <summary>
		/// How far from the village's fire its anchor stands, in meters, and how many spots around the fire are tried for
		/// one that isn't in a pen
		/// </summary>
		private const float AnchorFromFire = 4f;
		private const int AnchorSides = 8;

		/// <summary>
		/// How many random points are tried for an open spot
		/// </summary>
		private const int SpotTries = 30;

		/// <summary>
		/// How far from a point the open spot nearest it is looked for, how far apart the rings of points tried around
		/// it are, and how far apart the points on each ring are, in meters
		/// </summary>
		private const float NearSpotReach = 20f;
		private const float NearSpotStep = 0.5f;
		private const float NearSpotSpacing = 1f;

		/// <summary>
		/// How far from a house's walls the open spot nearest a point keeps, in meters - closer than a viking's
		/// HouseClearance, since it's for a player to stand on
		/// </summary>
		private const float NearSpotHouseClearance = 0.5f;

		/// <summary>
		/// How far past a house's walls a PC viking spawns or comes back at most, in meters
		/// </summary>
		public const float SpawnReach = 6f;

		/// <summary>
		/// How far past the farm's fence a viking coming to the village starts, in meters - past the cleared ground
		/// around it, among the trees
		/// </summary>
		private const float ArrivalMin = 8f;
		private const float ArrivalMax = 16f;

		/// <summary>
		/// Seconds between looks for the villages that have loaded or unloaded
		/// </summary>
		private const float RefreshInterval = 2f;

		/// <summary>
		/// How a spot is judged fenced in, like a pen - how many level rays are cast around it at what height, how far
		/// they reach outside a village's pens and a city's fields, in meters, and how many have to hit something
		/// </summary>
		internal const int EnclosureRays = 8;
		private const float EnclosureHeight = 0.5f;
		private const float EnclosureReach = 8f;
		internal const int EnclosureHits = 7;

		/// <summary>
		/// How high above a fenced-in spot a roof is looked for from, and how far up, in meters - a spot with a roof is in
		/// a house rather than a pen. The reach clears the highest roof over the ground floor of any village or city
		/// blueprint, like the raised middle of Meadows Workbench 1C and House 1C, about 10 meters up, and the Jarl's
		/// hall, about 20 meters up
		/// </summary>
		internal const float EnclosureRoofFrom = 1f;
		internal const float EnclosureRoofReach = 24f;

		/// <summary>
		/// How far out from a door its doorstep is, and how far past a house's walls its doors can stand, in meters
		/// </summary>
		private const float DoorstepDistance = 2f;
		private const float DoorReach = 3f;

		/// <summary>
		/// How far outside a house's bounds a door can stand and still count toward its floor's height, in meters (see
		/// FloorHeight)
		/// </summary>
		private const float FloorDoorPadding = 1f;

		/// <summary>
		/// How far above or below a house's floor a door can stand and still be on its ground floor, in meters (see
		/// PickDoorsteps)
		/// </summary>
		internal const float GroundDoorHeight = 1f;

		/// <summary>
		/// The layers of what fences a spot in - buildings, fences, trees and rocks
		/// </summary>
		private static int enclosureMask;

		private static readonly Dictionary<ZDOID, Village> loaded = new Dictionary<ZDOID, Village>();

		/// <summary>
		/// The cities with a farm in the Meadows that aren't loaded, by their anchors, for their vikings there (see Unloaded)
		/// </summary>
		private static readonly Dictionary<ZDOID, Village> unloaded = new Dictionary<ZDOID, Village>();
		private static float nextRefresh;

		/// <summary>
		/// The farm's generator
		/// </summary>
		public ZDO Zdo;
		public ZNetView View;

		/// <summary>
		/// Where the generator stands, which the village's vikings note as their village
		/// </summary>
		public Vector3 Farm;

		/// <summary>
		/// The village's houses - the same list until the houses its generator notes change (see ReadHouseLists), so copy
		/// it before changing it
		/// </summary>
		public List<VillagePaths.House> Houses = new List<VillagePaths.House>();

		/// <summary>
		/// The bytes Houses and CoreHouses were last read from - every house's, and the farmhouses' - or null before
		/// they've been read
		/// </summary>
		private byte[] housesOf;
		private byte[] farmhousesOf;

		/// <summary>
		/// The village's pens, as its farm planned them (see FarmPens.Of)
		/// </summary>
		public List<FarmPens.Pen> Pens = new List<FarmPens.Pen>();

		/// <summary>
		/// The middle of its houses, and how far from it the farthest of its zones reaches - a circle around every part of
		/// it, for looking through what's around it, rather than for telling what's in it (see Zones)
		/// </summary>
		public Vector3 Middle;
		public float Radius;

		/// <summary>
		/// A part of the ground a village reaches over - a circle around a farm's fenced ground, a house, a few of its
		/// pieces or a stretch of a path - its middle and how far from it it reaches
		/// </summary>
		public struct Zone
		{
			public Vector3 Center;
			public float Radius;
		}

		/// <summary>
		/// The parts of the ground the village reaches over (see MakeZones), the largest first - a point in any of them
		/// is in the village, so it reaches over what it has built and the paths between, rather than the empty ground
		/// around them - and those of them around what it has built, before its paths. Each list is kept while the zones
		/// stay the same (see KeepSame), so neither is ever changed itself
		/// </summary>
		public List<Zone> Zones = new List<Zone>();
		public List<Zone> BaseZones = new List<Zone>();

		/// <summary>
		/// The zones along the village's paths as last traced on the ground (see VillageGroundPaths), or null before
		/// they have been
		/// </summary>
		private List<Zone> groundPaths;

		/// <summary>
		/// The zones around the village's noted pieces (see PieceZones), and the list of noted pieces they were worked
		/// out from - VillageRecords.All hands back the same list until the pieces noted change, so a city's thousands of
		/// pieces are only gone through again then, whatever else on its generator changes
		/// </summary>
		private List<Zone> pieceZones = new List<Zone>();
		private List<PieceRecord> pieceZonesOf;

		/// <summary>
		/// The houses of the village's core, where its vikings live and keep to at night - its farmhouses and the houses
		/// close by them, leaving out the outposts standing off on their own - with their middle and how far from it
		/// they reach. The list is kept the way Houses is, so copy it before changing it
		/// </summary>
		public List<VillagePaths.House> CoreHouses = new List<VillagePaths.House>();
		public Vector3 CoreMiddle;
		public float CoreRadius;

		/// <summary>
		/// The generator's data revision the houses were last read at
		/// </summary>
		private uint readRevision = uint.MaxValue;

		/// <summary>
		/// The village's fire as last found, and when to look for it again
		/// </summary>
		private Fireplace fire;
		private float nextFireCheck;

		/// <summary>
		/// On a fire in a village, that a player made it one of the village's gathering fires (see VillageArea)
		/// </summary>
		public static readonly int GatherFireKey = "kriona.VikingVillages.gatherFire".GetStableHashCode();

		/// <summary>
		/// The village's fires its vikings gather at as last found - its own fire first - and when to look for them
		/// again
		/// </summary>
		private List<Fireplace> gatherFires = new List<Fireplace>();
		private float nextGatherCheck;

		/// <summary>
		/// The village's other fires that burn wood as last found, like the fire pits and hearths of its houses, and when to
		/// look for them again
		/// </summary>
		private List<Fireplace> otherFires = new List<Fireplace>();
		private float nextOtherFireCheck;

		/// <summary>
		/// The wood fires burn
		/// </summary>
		private const string FireWood = "Wood";

		/// <summary>
		/// On a farm's generator, its village's fire - its prefab, where it stands and which way it faces - so it can be
		/// built back when it's destroyed
		/// </summary>
		public static readonly int FireKey = "kriona.VikingVillages.villageFire".GetStableHashCode();

		/// <summary>
		/// How far from the village's middle its fire can stand, in meters - as far as the paths look for open ground
		/// for it
		/// </summary>
		private const float FireReach = 30f;

		/// <summary>
		/// How near where the village's destroyed fire stood a bonfire or campfire someone built has to be for the
		/// village to take it up as its fire, in meters
		/// </summary>
		private const float AdoptRange = 6f;

		/// <summary>
		/// Seconds between looks for the village's fire
		/// </summary>
		private const float FireCheckInterval = 3f;

		/// <summary>
		/// Lists the villages whose generators are loaded
		/// </summary>
		/// <returns>The villages</returns>
		public static IEnumerable<Village> Loaded()
		{
			Refresh();
			return(loaded.Values);
		}

		/// <summary>
		/// Finds the loaded village a point belongs to - the nearest one it's within FindReach of
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The village, or null</returns>
		public static Village Find(Vector3 point)
		{
			Village nearest = null;
			float nearestOutside = float.MaxValue;
			foreach (Village village in Loaded())
			{
				float outside = village.DistanceOutside(point);
				if (outside <= FindReach && outside < nearestOutside)
				{
					nearest = village;
					nearestOutside = outside;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the loaded village whose generator stands at a point
		/// </summary>
		/// <param name="farm">Where its generator stands, or the farm's planned spot</param>
		/// <returns>The village, or null when it isn't loaded</returns>
		public static Village ForFarm(Vector3 farm)
		{
			foreach (Village village in Loaded())
			{
				if (Utils.DistanceXZ(village.Farm, farm) <= FarmReach)
				{
					return(village);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the village a PC viking belongs to, by what its ZDO notes
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The village, or null when the viking has none or it isn't loaded</returns>
		public static Village Of(ZDO viking)
		{
			if (viking == null)
			{
				return(null);
			}
			Vector3 farm = viking.GetVec3(VillageKey, Vector3.zero);
			return((farm == Vector3.zero) ? null : ForFarm(farm));
		}

		/// <summary>
		/// Forgets a village whose anchor was just taken away, rather than waiting for the next look for the loaded
		/// villages
		/// </summary>
		/// <param name="village">The village</param>
		public static void Drop(Village village)
		{
			loaded.Remove(village.Zdo.m_uid);
		}

		/// <summary>
		/// Notes a PC viking as belonging to a village, calling one of its houses home - one joining it is off the road,
		/// no longer leaving the village it left nor that village's joker (see VillageJoker), and is new to the village
		/// unless it's one of those the village starts with, which all come at once as it's set up (see VillageNewcomers)
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="house">The house it calls home</param>
		public void Adopt(ZDO viking, VillagePaths.House house)
		{
			Vector3 from = viking.GetVec3(VillageKey, Vector3.zero);
			bool joining = (Utils.DistanceXZ(from, Farm) > FarmReach);
			viking.Set(VillageKey, Farm);
			viking.Set(HomeKey, house.Center);
			if (joining)
			{
				// Before it's noted as joining, which leaves out the deaths from before then
				if (from != Vector3.zero)
				{
					FallenMemory.CatchUp(viking, VillageRespawn.FindGenerator(from));
				}
				LeftBehind.NoteJoined(viking, from, this);
				VillageJoker.Joining(viking, from);
				VillageTravel.Clear(viking);
				if (viking.GetBool(VillageFounding.LeavingKey))
				{
					viking.Set(VillageFounding.LeavingKey, false);
				}
				if (IsFounded() || Zdo.GetBool(VillageRespawn.PopulatedKey))
				{
					VillageNewcomers.NoteJoined(viking, VillageNames.Get(this));
				}
			}
			// One coming in with a name it was given that another viking here goes by gets a byname after it - a new
			// viking, not rolled yet, is named as it's rolled (see VikingCore.Generate)
			VikingData data = VikingData.FromBytes(viking.GetByteArray(VikingCore.DataKey));
			if (data != null)
			{
				VikingNames.GiveName(viking, data, true);
			}
		}

		/// <summary>
		/// Notes every house of a village in its generator, once the houses the vikings have taken in are known - leaving
		/// the generator as it is when it already notes them, since a new array always counts as a change and the ZDO
		/// would be sent again
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		public static void RecordHouses(ZDO generator, List<VillagePaths.House> houses)
		{
			byte[] bytes = WriteHouses(houses);
			byte[] old = generator.GetByteArray(AllHousesKey);
			if (old != null && System.Linq.Enumerable.SequenceEqual(old, bytes))
			{
				return;
			}
			generator.Set(AllHousesKey, bytes);
		}

		/// <summary>
		/// Writes a list of houses the way a generator notes them - how many there are, then each one's middle, half
		/// size, half its width and depth, and which way it's turned - which VillagePaths.ReadHouses reads back
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <returns>The houses, written</returns>
		internal static byte[] WriteHouses(List<VillagePaths.House> houses)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(houses.Count);
			foreach (VillagePaths.House house in houses)
			{
				pkg.Write(house.Center);
				pkg.Write(house.HalfSize);
				pkg.Write(house.Half.x);
				pkg.Write(house.Half.y);
				pkg.Write(house.Yaw);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Has the next look for the loaded villages find them again at once, rather than after RefreshInterval - for an
		/// anchor that just loaded, a village whose houses were just noted, and the mod being turned on. Never call it
		/// from a loop over Loaded, which a look inside the loop would change under it
		/// </summary>
		public static void RefreshSoon()
		{
			nextRefresh = 0f;
		}

		/// <summary>
		/// Finds the loaded villages again, every RefreshInterval seconds, reading each one's houses when they've changed
		/// </summary>
		private static void Refresh()
		{
			if (Time.time < nextRefresh)
			{
				return;
			}
			nextRefresh = Time.time + RefreshInterval;
			if (ZNetScene.instance == null)
			{
				loaded.Clear();
				unloaded.Clear();
				return;
			}
			HashSet<ZDOID> seen = new HashSet<ZDOID>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				if (zdo == null || !IsAnchorPrefab(zdo.GetPrefab()) || instance.Value == null)
				{
					continue;
				}
				// A farm with no room for its bonfire stays abandoned
				if (zdo.GetByteArray(VillagePaths.HousesKey) == null || zdo.GetBool(VillagePaths.AbandonedKey))
				{
					continue;
				}
				if (!loaded.TryGetValue(zdo.m_uid, out Village village))
				{
					// The vikings at a city's farm go on with the same village as the city loads
					if (!unloaded.TryGetValue(zdo.m_uid, out village))
					{
						village = new Village();
					}
					unloaded.Remove(zdo.m_uid);
					loaded[zdo.m_uid] = village;
				}
				village.Zdo = zdo;
				village.View = instance.Value;
				village.Read();
				seen.Add(zdo.m_uid);
			}
			List<ZDOID> gone = new List<ZDOID>();
			foreach (ZDOID id in loaded.Keys)
			{
				if (!seen.Contains(id))
				{
					gone.Add(id);
				}
			}
			foreach (ZDOID id in gone)
			{
				Village left = loaded[id];
				loaded.Remove(id);
				VillageLife.ForgetForage(id);
				if (left.Zdo != null && left.Zdo.IsValid() && CityOutpost.SiteOf(left.Zdo) != Vector3.zero)
				{
					unloaded[id] = left;
				}
			}
		}

		/// <summary>
		/// Gets a city by its anchor's ZDO whether or not it's loaded, for its vikings at its farm in the Meadows (see
		/// CityOutpostAnchor) - one that isn't loaded is never among those Loaded lists, and has only what its anchor notes
		/// </summary>
		/// <param name="anchor">The anchor's ZDO</param>
		/// <returns>The city, or null for an anchor with no houses noted</returns>
		internal static Village Unloaded(ZDO anchor)
		{
			Refresh();
			if (loaded.TryGetValue(anchor.m_uid, out Village village))
			{
				return(village);
			}
			if (anchor.GetByteArray(VillagePaths.HousesKey) == null || anchor.GetBool(VillagePaths.AbandonedKey))
			{
				return(null);
			}
			if (!unloaded.TryGetValue(anchor.m_uid, out village))
			{
				village = new Village();
				unloaded[anchor.m_uid] = village;
			}
			village.Zdo = anchor;
			village.View = null;
			village.Read();
			return(village);
		}

		/// <summary>
		/// Checks whether the village is loaded, rather than one got by Unloaded
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool IsLoaded()
		{
			Refresh();
			return(loaded.ContainsKey(Zdo.m_uid));
		}

		/// <summary>
		/// Reads the village's houses from its generator again right away, for houses just noted in it
		/// </summary>
		public void ReadAgain()
		{
			readRevision = uint.MaxValue;
			Read();
		}

		/// <summary>
		/// Reads the village's houses and pens from its generator when they've changed, and works out its zones, and its
		/// middle and the reach around all of them - each read timed for the test log's PerfLog
		/// </summary>
		private void Read()
		{
			Farm = Zdo.GetPosition();
			if (Zdo.DataRevision == readRevision)
			{
				return;
			}
			readRevision = Zdo.DataRevision;
			long start = PerfLog.Start();
			byte[] farmhouses = Zdo.GetByteArray(VillagePaths.HousesKey);
			byte[] bytes = Zdo.GetByteArray(AllHousesKey) ?? farmhouses;
			ReadHouseLists(farmhouses, bytes);
			Pens = FarmPens.Of(Zdo);
			// A village a player started reaches over its fire, where its anchor stands, as well as its houses - which
			// may stand off to one side of it, or not be built yet
			List<VillagePaths.House> reached = new List<VillagePaths.House>(Houses);
			List<VillagePaths.House> coreReached = new List<VillagePaths.House>(CoreHouses);
			VillagePaths.House fireSpot = new VillagePaths.House { Center = Farm, HalfSize = FoundedFireReach };
			if (IsFounded())
			{
				reached.Add(fireSpot);
				coreReached.Add(fireSpot);
			}
			Reach(reached, Farm, out Middle, out float _);
			Reach(coreReached, Middle, out CoreMiddle, out CoreRadius);
			Zones = KeepSame(Zones, MakeZones(fireSpot));
			Radius = 0f;
			foreach (Zone zone in Zones)
			{
				Radius = Mathf.Max(Radius, Utils.DistanceXZ(zone.Center, Middle) + zone.Radius);
			}
			PerfLog.End(PerfLog.FindGroup, "the village's houses and zones", start);
		}

		/// <summary>
		/// Reads the village's houses and its core's, keeping the lists it has while the houses noted are the same -
		/// what's worked out from a list, like which noted pieces are in each house (see VillageRecords.HouseMembers), is
		/// kept for as long as the list is, and the generator's data changes far more often than its houses do
		/// </summary>
		/// <param name="farmhouses">The farmhouses, as the generator notes them</param>
		/// <param name="houses">Every house of the village, as the generator notes them</param>
		internal void ReadHouseLists(byte[] farmhouses, byte[] houses)
		{
			if (SameBytes(farmhouses, farmhousesOf) && SameBytes(houses, housesOf))
			{
				return;
			}
			farmhousesOf = farmhouses;
			housesOf = houses;
			Houses = VillagePaths.ReadHouses(houses);
			CoreHouses = Core(VillagePaths.ReadHouses(farmhouses), Houses);
		}

		/// <summary>
		/// Checks whether two arrays hold the same bytes - by what's in them, since a ZDO sent by another player comes
		/// with new arrays even for what hasn't changed
		/// </summary>
		/// <param name="first">One array, or null</param>
		/// <param name="second">The other, or null</param>
		/// <returns>True when both hold the same bytes, or both are null</returns>
		internal static bool SameBytes(byte[] first, byte[] second)
		{
			if (first == second)
			{
				return(true);
			}
			if (first == null || second == null || first.Length != second.Length)
			{
				return(false);
			}
			// A city's noted pieces take many thousands of bytes, which a loop goes through far faster than SequenceEqual
			for (int i = 0; i < first.Length; i++)
			{
				if (first[i] != second[i])
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out the village's zones - a farm's fenced ground whole, out FenceMargin past its fence when the farm
		/// noted how far its fence stands as it was generated, with its pens and fields; Margin past each house's walls,
		/// and around a village a player started's fire; Margin around each of its own building pieces (see
		/// VillageRecords), a few close together sharing a circle, but for its bridges to places across the water (see
		/// VillagePaths.WithoutPlaceBridges) - all of them its BaseZones; and PathMargin either side
		/// of its paths, as traced on the ground (see VillageGroundPaths), or until they've been, the lines its paths run
		/// between its houses (see VillagePaths.PathLines) - leaving out any that lie wholly inside another, the largest
		/// first
		/// </summary>
		/// <param name="fireSpot">The fire of a village a player started, as though it were a house</param>
		/// <returns>The zones, or one Margin around the generator when the village has none</returns>
		private List<Zone> MakeZones(VillagePaths.House fireSpot)
		{
			bool founded = IsFounded();
			float fence = (founded ? 0f : Zdo.GetFloat(VillageFarmhouses.FenceKey, 0f));
			List<PieceRecord> pieces = VillageRecords.All(this);
			if (!ReferenceEquals(pieces, pieceZonesOf))
			{
				pieceZones = PieceZones(VillagePaths.WithoutPlaceBridges(Zdo, pieces));
				pieceZonesOf = pieces;
			}
			List<Zone> paths = groundPaths;
			if (paths == null)
			{
				paths = new List<Zone>();
				foreach (KeyValuePair<Vector3, Vector3> line in VillagePaths.PathLines(this))
				{
					paths.AddRange(BandZones(line.Key, line.Value, PathMargin, PathStep));
				}
			}
			List<Zone> zones = MakeZones(Farm, fence, (founded ? fireSpot : (VillagePaths.House?)null), Houses, pieceZones, paths, out List<Zone> baseZones);
			BaseZones = KeepSame(BaseZones, baseZones);
			return(zones);
		}

		/// <summary>
		/// Picks which list of zones a village keeps as its zones are worked out again - the list it has when both hold
		/// exactly the same zones, since what's worked out from a list, like how far outside the village each pickable
		/// stands (see VillageLife.OutsideOf), is kept for as long as the list is
		/// </summary>
		/// <param name="had">The list it has</param>
		/// <param name="made">The list just made</param>
		/// <returns>The list to keep</returns>
		internal static List<Zone> KeepSame(List<Zone> had, List<Zone> made)
		{
			return(OutlineArcs.SameZones(had, made) ? had : made);
		}

		/// <summary>
		/// Works out a village's zones from what it has - FenceMargin past its fence, Margin past its fire and each
		/// house's walls and around its pieces, which are its base zones, and its paths' zones - leaving out any that lie
		/// wholly inside another, the largest first
		/// </summary>
		/// <param name="farm">Where its generator stands</param>
		/// <param name="fence">How far its fence stands from the generator, or 0 when it has none noted</param>
		/// <param name="fireSpot">The fire of a village a player started, as though it were a house, or null for a
		/// farm's</param>
		/// <param name="houses">Its houses</param>
		/// <param name="pieces">Its own building pieces</param>
		/// <param name="paths">The zones along its paths</param>
		/// <param name="baseZones">The zones around what it has built, leaving out its paths</param>
		/// <returns>The zones, or one Margin around the generator when the village has none</returns>
		internal static List<Zone> MakeZones(Vector3 farm, float fence, VillagePaths.House? fireSpot, List<VillagePaths.House> houses, List<PieceRecord> pieces, List<Zone> paths, out List<Zone> baseZones)
		{
			return(MakeZones(farm, fence, fireSpot, houses, PieceZones(pieces), paths, out baseZones));
		}

		/// <summary>
		/// Works out a village's zones from what it has (see the MakeZones above), given the zones around its pieces
		/// already worked out (see PieceZones)
		/// </summary>
		/// <param name="farm">Where its generator stands</param>
		/// <param name="fence">How far its fence stands from the generator, or 0 when it has none noted</param>
		/// <param name="fireSpot">The fire of a village a player started, as though it were a house, or null for a
		/// farm's</param>
		/// <param name="houses">Its houses</param>
		/// <param name="pieceZones">The zones around its own building pieces, which aren't changed</param>
		/// <param name="paths">The zones along its paths</param>
		/// <param name="baseZones">The zones around what it has built, leaving out its paths</param>
		/// <returns>The zones, or one Margin around the generator when the village has none</returns>
		internal static List<Zone> MakeZones(Vector3 farm, float fence, VillagePaths.House? fireSpot, List<VillagePaths.House> houses, List<Zone> pieceZones, List<Zone> paths, out List<Zone> baseZones)
		{
			List<Zone> zones = new List<Zone>();
			if (fence > 0f)
			{
				zones.Add(new Zone { Center = farm, Radius = fence + FenceMargin });
			}
			if (fireSpot.HasValue)
			{
				zones.Add(new Zone { Center = fireSpot.Value.Center, Radius = fireSpot.Value.HalfSize + Margin });
			}
			foreach (VillagePaths.House house in houses)
			{
				zones.Add(new Zone { Center = house.Center, Radius = house.HalfSize + Margin });
			}
			zones.AddRange(pieceZones);
			baseZones = Outermost(zones);
			zones.AddRange(paths);
			zones = Outermost(zones);
			if (zones.Count == 0)
			{
				zones.Add(new Zone { Center = farm, Radius = Margin });
			}
			return(zones);
		}

		/// <summary>
		/// Takes the zones along the village's paths as traced on the ground (see VillageGroundPaths), working its zones
		/// out again when they've changed
		/// </summary>
		/// <param name="paths">The zones along its paths</param>
		public void SetGroundPaths(List<Zone> paths)
		{
			if (groundPaths != null && SameZones(groundPaths, paths))
			{
				return;
			}
			groundPaths = paths;
			ReadAgain();
		}

		/// <summary>
		/// Checks whether two lists of zones are the same, to within a meter
		/// </summary>
		/// <param name="a">One list</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		internal static bool SameZones(List<Zone> a, List<Zone> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (FlatDistance(a[i].Center, b[i].Center) > 1f || Mathf.Abs(a[i].Radius - b[i].Radius) > 1f)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out the zones around a village's pieces - Margin around each, with the pieces within PieceMerge of the
		/// first of them sharing its circle, made wide enough to reach Margin around every one of them. A piece shares
		/// the first circle made whose middle is within PieceMerge of it, found among the circles in the squares of
		/// PieceCell around it rather than among all of them, as a city has thousands
		/// </summary>
		/// <param name="pieces">The pieces</param>
		/// <returns>The zones</returns>
		internal static List<Zone> PieceZones(List<PieceRecord> pieces)
		{
			List<Zone> zones = new List<Zone>();
			Dictionary<(int X, int Z), List<int>> cells = new Dictionary<(int X, int Z), List<int>>();
			foreach (PieceRecord piece in pieces)
			{
				int cellX = Mathf.FloorToInt(piece.Position.x / PieceCell);
				int cellZ = Mathf.FloorToInt(piece.Position.z / PieceCell);
				int shared = -1;
				for (int dx = -1; dx <= 1; dx++)
				{
					for (int dz = -1; dz <= 1; dz++)
					{
						if (!cells.TryGetValue((cellX + dx, cellZ + dz), out List<int> inCell))
						{
							continue;
						}
						// Each square lists its circles in the order they were made, so its first within reach is its earliest
						foreach (int index in inCell)
						{
							if (shared >= 0 && index > shared)
							{
								break;
							}
							if (FlatDistance(zones[index].Center, piece.Position) <= PieceMerge)
							{
								shared = index;
								break;
							}
						}
					}
				}
				if (shared < 0)
				{
					if (!cells.TryGetValue((cellX, cellZ), out List<int> own))
					{
						own = new List<int>();
						cells[(cellX, cellZ)] = own;
					}
					own.Add(zones.Count);
					zones.Add(new Zone { Center = piece.Position, Radius = Margin });
					continue;
				}
				Zone grown = zones[shared];
				grown.Radius = Mathf.Max(grown.Radius, FlatDistance(grown.Center, piece.Position) + Margin);
				zones[shared] = grown;
			}
			return(zones);
		}

		/// <summary>
		/// Lays a band either side of a line out as circles along it
		/// </summary>
		/// <param name="from">One end</param>
		/// <param name="to">The other end</param>
		/// <param name="reach">How far the band reaches either side of the line, in meters</param>
		/// <param name="step">How far apart the circles stand, in meters - less than reach, so the band has no gaps</param>
		/// <returns>The circles, one at each end and as many as it takes between</returns>
		internal static List<Zone> BandZones(Vector3 from, Vector3 to, float reach, float step)
		{
			List<Zone> zones = new List<Zone>();
			float length = FlatDistance(from, to);
			int steps = Mathf.Max(1, Mathf.CeilToInt(length / step));
			for (int i = 0; i <= steps; i++)
			{
				zones.Add(new Zone { Center = Vector3.Lerp(from, to, i / (float)steps), Radius = reach });
			}
			return(zones);
		}

		/// <summary>
		/// Leaves out the zones that lie wholly inside another, so the same ground isn't covered twice - keeping the
		/// largest, which go first
		/// </summary>
		/// <param name="zones">The zones</param>
		/// <returns>The zones left, the largest first</returns>
		internal static List<Zone> Outermost(List<Zone> zones)
		{
			List<Zone> sorted = new List<Zone>(zones);
			sorted.Sort((Zone a, Zone b) => b.Radius.CompareTo(a.Radius));
			List<Zone> kept = new List<Zone>();
			foreach (Zone zone in sorted)
			{
				if (!kept.Exists((Zone outer) => FlatDistance(outer.Center, zone.Center) + zone.Radius <= outer.Radius))
				{
					kept.Add(zone);
				}
			}
			return(kept);
		}

		/// <summary>
		/// Works out how far apart two points are across the ground, leaving out how high each is
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		internal static float FlatDistance(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x;
			float z = a.z - b.z;
			return(Mathf.Sqrt(x * x + z * z));
		}

		/// <summary>
		/// Moves each house that stands within NeighborGap of a house of a group, wall to wall, into the group, until no
		/// more do
		/// </summary>
		/// <param name="group">The group, added to</param>
		/// <param name="rest">The houses not in it, taken from</param>
		private static void Gather(List<VillagePaths.House> group, List<VillagePaths.House> rest)
		{
			bool grew = true;
			while (grew)
			{
				grew = false;
				for (int i = rest.Count - 1; i >= 0; i--)
				{
					VillagePaths.House house = rest[i];
					if (group.Exists((VillagePaths.House inner) => Gap(inner, house) <= NeighborGap))
					{
						group.Add(house);
						rest.RemoveAt(i);
						grew = true;
					}
				}
			}
		}

		/// <summary>
		/// Checks whether a player started the village at a bonfire of theirs, rather than it being a farm's (see
		/// VillageFounding)
		/// </summary>
		/// <returns>True when they did</returns>
		public bool IsFounded()
		{
			return(Zdo != null && VillageFounding.IsAnchor(Zdo.GetPrefab()));
		}

		/// <summary>
		/// Checks whether the village is a city (see CityAnchor)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsCity()
		{
			return(Zdo != null && CityAnchor.IsAnchor(Zdo.GetPrefab()));
		}

		/// <summary>
		/// Checks whether a prefab is what a village is kept in - a farm's generator, a village a player started's anchor
		/// or a city's anchor
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		public static bool IsAnchorPrefab(int prefab)
		{
			return(prefab == VillagePaths.GeneratorHash || VillageFounding.IsAnchor(prefab) || CityAnchor.IsAnchor(prefab));
		}

		/// <summary>
		/// Works out the middle of some houses and how far from it they reach, with Margin to spare
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <param name="fallback">The middle when there are no houses</param>
		/// <param name="middle">Their middle</param>
		/// <param name="radius">How far from it they reach</param>
		internal static void Reach(List<VillagePaths.House> houses, Vector3 fallback, out Vector3 middle, out float radius)
		{
			Vector3 sum = Vector3.zero;
			foreach (VillagePaths.House house in houses)
			{
				sum += house.Center;
			}
			middle = ((houses.Count > 0) ? sum / houses.Count : fallback);
			radius = 0f;
			foreach (VillagePaths.House house in houses)
			{
				radius = Mathf.Max(radius, Utils.DistanceXZ(house.Center, middle) + house.HalfSize);
			}
			radius += Margin;
		}

		/// <summary>
		/// Works out a village's core - its farmhouses, and each house that stands within NeighborGap of a house already
		/// in the core, wall to wall - leaving out the outposts, which stand off on their own or with only each other
		/// </summary>
		/// <param name="farmhouses">The village's farmhouses</param>
		/// <param name="houses">Every house of the village, farmhouses included</param>
		/// <returns>The houses in the core - every house when there are no farmhouses among them</returns>
		public static List<VillagePaths.House> Core(List<VillagePaths.House> farmhouses, List<VillagePaths.House> houses)
		{
			List<VillagePaths.House> core = new List<VillagePaths.House>();
			List<VillagePaths.House> rest = new List<VillagePaths.House>();
			foreach (VillagePaths.House house in houses)
			{
				bool farmhouse = farmhouses.Exists((VillagePaths.House own) => Utils.DistanceXZ(own.Center, house.Center) <= HouseMatch);
				if (farmhouse)
				{
					core.Add(house);
				}
				else
				{
					rest.Add(house);
				}
			}
			if (core.Count == 0)
			{
				return(new List<VillagePaths.House>(houses));
			}
			Gather(core, rest);
			return(core);
		}

		/// <summary>
		/// Works out how far apart two houses' walls are
		/// </summary>
		/// <param name="a">One house</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, or 0 when they overlap</returns>
		internal static float Gap(VillagePaths.House a, VillagePaths.House b)
		{
			return(Mathf.Max(0f, Utils.DistanceXZ(a.Center, b.Center) - a.HalfSize - b.HalfSize));
		}

		/// <summary>
		/// Checks whether a house is in the village's core, rather than an outpost - a house the vikings live in and
		/// keep to at night
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>True when it's in the core</returns>
		public bool IsCore(VillagePaths.House house)
		{
			foreach (VillagePaths.House inner in CoreHouses)
			{
				if (Utils.DistanceXZ(inner.Center, house.Center) <= HouseMatch)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is inside one of the houses of the village's core
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <returns>True when it is</returns>
		public bool InCoreHouse(Vector3 point, float padding)
		{
			foreach (VillagePaths.House house in CoreHouses)
			{
				if (InHouse(house, point, padding))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the house of the village's core nearest a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="house">The house</param>
		/// <returns>False when the village has no houses</returns>
		public bool NearestCoreHouse(Vector3 point, out VillagePaths.House house)
		{
			house = new VillagePaths.House();
			if (CoreHouses.Count == 0)
			{
				return(false);
			}
			house = CoreHouses[0];
			foreach (VillagePaths.House candidate in CoreHouses)
			{
				if (Utils.DistanceXZ(candidate.Center, point) < Utils.DistanceXZ(house.Center, point))
				{
					house = candidate;
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether this client owns the village's generator, so it's the one that keeps track of the village
		/// </summary>
		/// <returns>True when it does</returns>
		public bool IsOwner()
		{
			return(View != null && View.IsValid() && View.IsOwner());
		}

		/// <summary>
		/// How high a point has to be to count as out of the world - in a dungeon, which the game puts far above where
		/// its entrance stands - and so never in or near a village below it, in meters, the same as the game judges a
		/// player out of every raid's area (see RandEventSystem.IsInsideRandomEventArea)
		/// </summary>
		internal const float OutOfWorldHeight = 3000f;

		/// <summary>
		/// Works out how far outside the village a point is - past the edge of the zone nearest it (see Zones), seen from
		/// above, or as far as can be for a point out of the world above it, like in a dungeon (see OutOfWorldHeight)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The distance past its edge, or 0 inside it</returns>
		public float DistanceOutside(Vector3 point)
		{
			if (point.y > OutOfWorldHeight)
			{
				return(float.MaxValue);
			}
			float nearest = float.MaxValue;
			foreach (Zone zone in Zones)
			{
				nearest = Mathf.Min(nearest, Utils.DistanceXZ(point, zone.Center) - zone.Radius);
			}
			return((nearest == float.MaxValue) ? Mathf.Max(0f, Utils.DistanceXZ(point, Middle) - Radius) : Mathf.Max(0f, nearest));
		}

		/// <summary>
		/// Works out how far from its middle the village's edge lies in a direction - where a line from the middle leaves
		/// the last of its zones it goes through (see Zones), so everything farther along the line is outside
		/// </summary>
		/// <param name="direction">The direction, level and 1 long</param>
		/// <returns>The distance, in meters, or 0 when no zone lies that way</returns>
		internal float EdgeAlong(Vector3 direction)
		{
			if (Zones.Count == 0)
			{
				return(Radius);
			}
			float edge = 0f;
			foreach (Zone zone in Zones)
			{
				float east = zone.Center.x - Middle.x;
				float north = zone.Center.z - Middle.z;
				float along = east * direction.x + north * direction.z;
				float aside = east * direction.z - north * direction.x;
				float left = zone.Radius * zone.Radius - aside * aside;
				if (left >= 0f)
				{
					edge = Mathf.Max(edge, along + Mathf.Sqrt(left));
				}
			}
			return(edge);
		}

		/// <summary>
		/// Checks whether a point is inside the village
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public bool Contains(Vector3 point)
		{
			// Every zone lies within Radius of Middle, so a point past that is outside without looking through them
			if (Zones.Count > 0 && FlatDistance(point, Middle) > Radius)
			{
				return(false);
			}
			return(DistanceOutside(point) <= 0f);
		}

		/// <summary>
		/// Checks whether a point is no more than some distance outside the village (see DistanceOutside)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far outside still counts, in meters</param>
		/// <returns>True when it is</returns>
		public bool Within(Vector3 point, float reach)
		{
			return(!WellPast(point, reach) && DistanceOutside(point) <= reach);
		}

		/// <summary>
		/// Checks whether a point is so far out that it's more than some distance outside the village without looking
		/// through its zones, as every zone lies within Radius of Middle
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">The distance outside, in meters</param>
		/// <returns>True when it is, false when only its zones can tell (see DistanceOutside)</returns>
		internal bool WellPast(Vector3 point, float reach)
		{
			return(Zones.Count > 0 && FlatDistance(point, Middle) > Radius + reach);
		}

		/// <summary>
		/// Finds the house a point is in - within its bounds or padding past them (see HouseAround)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <param name="house">Given the house</param>
		/// <returns>False when the point is in none of the village's houses</returns>
		public bool HouseAround(Vector3 point, float padding, out VillagePaths.House house)
		{
			return(HouseAround(Houses, point, padding, out house));
		}

		/// <summary>
		/// Finds the house a point is in among some houses - the one the point stands deepest inside (see HouseDepth),
		/// within padding past its walls, rather than the one whose middle is nearest, which beside a big building can be
		/// a smaller house next to it
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <param name="house">Given the house</param>
		/// <returns>False when the point is in none of them</returns>
		internal static bool HouseAround(List<VillagePaths.House> houses, Vector3 point, float padding, out VillagePaths.House house)
		{
			house = new VillagePaths.House();
			bool found = false;
			float deepest = -padding;
			foreach (VillagePaths.House candidate in houses)
			{
				float depth = HouseDepth(candidate, point);
				if (depth > deepest || (!found && depth == deepest))
				{
					house = candidate;
					deepest = depth;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Finds the house whose middle is at a point, or else the house nearest it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="house">The house</param>
		/// <returns>False when the village has no houses</returns>
		public bool NearestHouse(Vector3 point, out VillagePaths.House house)
		{
			house = new VillagePaths.House();
			if (Houses.Count == 0)
			{
				return(false);
			}
			house = Houses[0];
			foreach (VillagePaths.House candidate in Houses)
			{
				if (Utils.DistanceXZ(candidate.Center, point) < Utils.DistanceXZ(house.Center, point))
				{
					house = candidate;
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a building piece at a point belongs to the village, when no player built it - a piece of its
		/// houses, or of the fences, pens and the rest of the village around them. A city's are those on the ground it
		/// cleared and built on (see CityPlan.InSite) - inside its walls out past the moat, and its farms and the banks
		/// around them - since its zones reach out to a circle around its farthest corner, over the wild ground beside its
		/// walls and past its farms, where the world's own pieces still stand
		/// </summary>
		/// <param name="point">Where the piece stands</param>
		/// <returns>True when it does</returns>
		public bool OwnsPiece(Vector3 point)
		{
			CityPlan plan = (IsCity() ? CityBuilder.PlanOf(Zdo) : null);
			if (plan != null)
			{
				return(plan.InSite(new Vector2(point.x - Farm.x, point.z - Farm.z)) || InHouse(point, 1f));
			}
			return(DistanceOutside(point) <= PieceMargin || InHouse(point, 1f));
		}

		/// <summary>
		/// Checks whether a point is inside one of the village's houses
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <returns>True when it is</returns>
		public bool InHouse(Vector3 point, float padding)
		{
			foreach (VillagePaths.House house in Houses)
			{
				if (InHouse(house, point, padding))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is inside a house's walls, as they're turned (see HouseDepth)
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <returns>True when it is</returns>
		public static bool InHouse(VillagePaths.House house, Vector3 point, float padding)
		{
			return(HouseDepth(house, point) >= -padding);
		}

		/// <summary>
		/// Works out how far inside a house's walls a point is, seen from above and turned the way the house is - in
		/// from the nearest wall, or as a negative, out past the wall it's farthest outside of
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		internal static float HouseDepth(VillagePaths.House house, Vector3 point)
		{
			Vector2 half = HouseHalf(house);
			Vector2 local = HouseLocal(house, point);
			return(Mathf.Min(half.x - Mathf.Abs(local.x), half.y - Mathf.Abs(local.y)));
		}

		/// <summary>
		/// Gets how far a house's walls reach from its middle across it and along it - a square of its half size for a
		/// house noted with no width and depth of its own
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>Half its width and depth, in meters</returns>
		internal static Vector2 HouseHalf(VillagePaths.House house)
		{
			return((house.Half.x > 0f && house.Half.y > 0f) ? house.Half : new Vector2(house.HalfSize, house.HalfSize));
		}

		/// <summary>
		/// Works out where a point lies seen from a house's middle, across it and along it, as the house is turned
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="point">The point</param>
		/// <returns>How far the point is across the house (x) and along it (y), in meters</returns>
		internal static Vector2 HouseLocal(VillagePaths.House house, Vector3 point)
		{
			float dx = point.x - house.Center.x;
			float dz = point.z - house.Center.z;
			float yaw = house.Yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(yaw);
			float sin = Mathf.Sin(yaw);
			return(new Vector2(dx * cos - dz * sin, dx * sin + dz * cos));
		}

		/// <summary>
		/// Finds the village's bonfire or campfire, looking again every FireCheckInterval seconds - each look timed for
		/// the test log's PerfLog
		/// </summary>
		/// <returns>The fire, or null when it has none loaded</returns>
		public Fireplace Fire()
		{
			if (Time.time < nextFireCheck)
			{
				return((fire != null) ? fire : null);
			}
			nextFireCheck = Time.time + FireCheckInterval;
			long start = PerfLog.Start();
			fire = FindFire();
			PerfLog.End(PerfLog.FindGroup, "the village's fire", start);
			if (fire == null && IsOwner())
			{
				fire = AdoptFire();
			}
			if (fire != null && IsOwner() && Zdo.GetByteArray(FireKey) == null)
			{
				RecordFire(fire);
			}
			return(fire);
		}

		/// <summary>
		/// Lists the fires the village's vikings gather at - its own fire first, then the loaded fires in it a player
		/// made gathering fires (see LoadedObjects.Fires) - looking again every FireCheckInterval seconds, each look timed
		/// for the test log's PerfLog
		/// </summary>
		/// <returns>The fires, which aren't to be changed</returns>
		public List<Fireplace> GatherFires()
		{
			if (Time.time < nextGatherCheck)
			{
				gatherFires.RemoveAll((Fireplace found) => found == null);
				return(gatherFires);
			}
			nextGatherCheck = Time.time + FireCheckInterval;
			List<Fireplace> fires = new List<Fireplace>();
			Fireplace own = Fire();
			if (own != null)
			{
				fires.Add(own);
			}
			long start = PerfLog.Start();
			foreach (Fireplace found in LoadedObjects.Fires.Loaded())
			{
				ZDO zdo = found.m_nview.GetZDO();
				if (found != own && zdo.GetBool(GatherFireKey) && !zdo.GetBool(VillagePaths.BonfireKey) && Contains(zdo.GetPosition()))
				{
					fires.Add(found);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "the village's gathering fires", start);
			gatherFires = fires;
			return(gatherFires);
		}

		/// <summary>
		/// Lists the village's loaded fires that burn wood other than those its vikings gather at (see GatherFires) - the
		/// fire pits and hearths of its houses and the fires players built in it, in it or inside one of its houses, but for
		/// a city's Player House's and any village's own fire - looking again every FireCheckInterval seconds
		/// </summary>
		/// <returns>The fires, which aren't to be changed</returns>
		public List<Fireplace> OtherFires()
		{
			if (Time.time < nextOtherFireCheck)
			{
				otherFires.RemoveAll((Fireplace found) => found == null);
				return(otherFires);
			}
			nextOtherFireCheck = Time.time + FireCheckInterval;
			List<Fireplace> gathering = GatherFires();
			List<Fireplace> fires = new List<Fireplace>();
			long start = PerfLog.Start();
			foreach (Fireplace found in LoadedObjects.Fires.Loaded())
			{
				ZDO zdo = found.m_nview.GetZDO();
				if (VillageLighting.FuelOf(found) != FireWood || zdo.GetBool(VillagePaths.BonfireKey) || gathering.Contains(found) || CityPlayerHouse.IsPiece(zdo))
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				if (Contains(position) || InHouse(position, 1f))
				{
					fires.Add(found);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "the village's other fires", start);
			otherFires = fires;
			return(otherFires);
		}

		/// <summary>
		/// Looks for the fires the village's vikings gather at again the next time they're wanted, for one just made or
		/// unmade a gathering fire
		/// </summary>
		public void ForgetGatherFires()
		{
			nextGatherCheck = 0f;
		}

		/// <summary>
		/// Notes the village's fire in its generator, so it can be built back where it stood
		/// </summary>
		/// <param name="found">The fire</param>
		private void RecordFire(Fireplace found)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(Utils.GetPrefabName(found.gameObject).GetStableHashCode());
			pkg.Write(found.transform.position);
			pkg.Write(found.transform.rotation);
			Zdo.Set(FireKey, pkg.GetArray());
		}

		/// <summary>
		/// Reads where the village's fire stood and what it was, with the wood the vikings build it back with - they pay
		/// for it as a player does, as it drops what it's built from when it breaks (see PieceDropPatches)
		/// </summary>
		/// <param name="record">The fire</param>
		/// <returns>False when it was never noted</returns>
		public bool FireRecord(out PieceRecord record)
		{
			record = new PieceRecord();
			byte[] bytes = Zdo.GetByteArray(FireKey);
			if (bytes == null)
			{
				return(false);
			}
			ZPackage pkg = new ZPackage(bytes);
			record.Prefab = pkg.ReadInt();
			record.Position = pkg.ReadVector3();
			record.Rotation = pkg.ReadQuaternion();
			record.Wood = Mathf.Max(0, VillageRecords.WoodCost(record.Prefab));
			return(true);
		}

		/// <summary>
		/// Checks whether the village's fire has been destroyed - it was noted, its zone has finished loading and the
		/// village has no fire standing
		/// </summary>
		/// <param name="record">The fire, to build back</param>
		/// <returns>True when it's gone</returns>
		public bool FireMissing(out PieceRecord record)
		{
			if (!FireRecord(out record) || !VillageRespawn.ZoneSettled(record.Position))
			{
				return(false);
			}
			return(Fire() == null);
		}

		/// <summary>
		/// Builds the village's fire back where it stood, as the village's, with its place effect
		/// </summary>
		/// <param name="record">The fire</param>
		/// <returns>False when it couldn't be - its prefab is unknown, its zone hasn't finished loading, it already
		/// stands or an active ward covers it</returns>
		public bool RebuildFire(PieceRecord record)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(record.Prefab) : null);
			// The fire is looked for afresh, and the ZDOs where it stood checked, since a viking owned by another client
			// may have built it back since it was last looked for
			nextFireCheck = 0f;
			if (prefab == null || !FireMissing(out PieceRecord _) || VillageRecords.StandsAt(record) || VillageLife.Warded(record.Position))
			{
				return(false);
			}
			GameObject instance = Object.Instantiate(prefab, record.Position, record.Rotation);
			VillageRecords.MarkBuilt(instance);
			ZNetView view = instance.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(VillagePaths.BonfireKey, true);
			}
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(record.Position, record.Rotation, instance.transform);
			}
			fire = instance.GetComponent<Fireplace>();
			nextFireCheck = Time.time + FireCheckInterval;
			return(true);
		}

		/// <summary>
		/// Makes a bonfire or campfire someone built within AdoptRange of where the village's destroyed fire stood the
		/// village's fire, so the vikings gather at it, cook over it and keep it stacked rather than building their own
		/// back - noting it as the fire to build back if it's destroyed too
		/// </summary>
		/// <returns>The fire, or null when there's none, or the village's fire was never noted or its zone hasn't
		/// finished loading</returns>
		private Fireplace AdoptFire()
		{
			if (!FireRecord(out PieceRecord record) || !VillageRespawn.ZoneSettled(record.Position))
			{
				return(null);
			}
			Fireplace nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value == null)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(instance.Key.GetPosition(), record.Position);
				if (distance > AdoptRange || distance >= nearestDistance)
				{
					continue;
				}
				Fireplace candidate = instance.Value.GetComponent<Fireplace>();
				string prefab = Utils.GetPrefabName(instance.Value.gameObject);
				if (candidate != null && (prefab.StartsWith("bonfire", System.StringComparison.OrdinalIgnoreCase) || prefab.StartsWith("fire_pit", System.StringComparison.OrdinalIgnoreCase)))
				{
					nearest = candidate;
					nearestDistance = distance;
				}
			}
			if (nearest == null)
			{
				return(null);
			}
			ZNetView view = nearest.GetComponent<ZNetView>();
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			view.GetZDO().Set(VillagePaths.BonfireKey, true);
			RecordFire(nearest);
			VillageSeats.FireMoved(this, record.Position);
			Plugin.Log.LogInfo("Village at " + Coords.Of(Farm) + " took up the " + Utils.GetPrefabName(nearest.gameObject) + " at " + Coords.Of(nearest.transform.position, "F1") + " as its fire");
			return(nearest);
		}

		/// <summary>
		/// Looks for the village's bonfire or campfire among the loaded fires (see LoadedObjects.Fires) - the nearest
		/// the village's middle marked as a village's fire, within its reach (see InFireReach)
		/// </summary>
		/// <returns>The fire, or null when it has none loaded</returns>
		private Fireplace FindFire()
		{
			Fireplace nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Fireplace candidate in LoadedObjects.Fires.Loaded())
			{
				ZDO zdo = candidate.m_nview.GetZDO();
				if (!zdo.GetBool(VillagePaths.BonfireKey))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(zdo.GetPosition(), Middle);
				if (InFireReach(zdo.GetPosition(), Middle, Radius) && distance < nearestDistance)
				{
					nearest = candidate;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether a fire stands near enough a village's middle to be its fire - within its radius, or FireReach
		/// of its middle for a village smaller than that
		/// </summary>
		/// <param name="at">Where the fire stands</param>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">The village's radius, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool InFireReach(Vector3 at, Vector3 middle, float radius)
		{
			return(Utils.DistanceXZ(at, middle) <= Mathf.Max(radius, FireReach));
		}

		/// <summary>
		/// The village's vikings as Vikings last listed them, shared by every caller until the time moves on
		/// </summary>
		private readonly List<Character> listedVikings = new List<Character>();

		/// <summary>
		/// The frame and the time the village's vikings were last listed at - a frame runs several fixed updates, each at
		/// a time of its own, and a viking can die in any of them
		/// </summary>
		private int vikingsFrame = -1;
		private float vikingsTime = -1f;

		/// <summary>
		/// Lists the loaded PC and NPC vikings that belong to the village - looking them up once per update and handing
		/// every caller the same list, as each of the vikings' AI updates asks for it, often more than once
		/// </summary>
		/// <returns>The vikings, alive - a list shared with other callers, which isn't to be changed or kept</returns>
		public List<Character> Vikings()
		{
			if (vikingsFrame == Time.frameCount && vikingsTime == Time.time)
			{
				return(listedVikings);
			}
			vikingsFrame = Time.frameCount;
			vikingsTime = Time.time;
			listedVikings.Clear();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !VikingCore.IsPlayerLikeViking(character))
				{
					continue;
				}
				// One leaving a village that was disbanded belongs to none, even a village started where it stood
				ZDO zdo = character.m_nview.GetZDO();
				Vector3 farm = zdo.GetVec3(VillageKey, Vector3.zero);
				if (farm != Vector3.zero && Utils.DistanceXZ(farm, Farm) <= FarmReach && !zdo.GetBool(VillageFounding.LeavingKey))
				{
					listedVikings.Add(character);
				}
			}
			return(listedVikings);
		}

		/// <summary>
		/// Counts the village's loaded vikings its food has to go around - all but the PC and NPC Dvergr, who eat only to
		/// heal
		/// </summary>
		/// <returns>How many</returns>
		public int Eaters()
		{
			int eaters = 0;
			foreach (Character viking in Vikings())
			{
				eaters += (VikingCore.IsVillageDvergr(viking) ? 0 : 1);
			}
			return(eaters);
		}

		/// <summary>
		/// Counts the village's mages its eitr food is for (see MageDiet) - those loaded (see VikingCore.IsMage), or for a
		/// city past the Plains the Viking mages it keeps (see CityMages.StartedVikings), so its Chef cooks for those out on
		/// quests too
		/// </summary>
		/// <returns>How many, none of them Dvergr, who eat only to heal</returns>
		public int Mages()
		{
			int started = ((CityKind.BaseOf(this) != CityKind.Plains) ? CityMages.StartedVikings(this) : 0);
			if (started > 0)
			{
				return(started);
			}
			int mages = 0;
			foreach (Character viking in Vikings())
			{
				mages += ((viking.TryGetComponent(out VikingCore core) && core.IsMage()) ? 1 : 0);
			}
			return(mages);
		}

		/// <summary>
		/// Finds a random spot on open ground in the village's core - outside its houses and pens, out of the water and
		/// where a viking can walk to the rest of the village from
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False when none was found</returns>
		public bool RandomOpenSpot(out Vector3 spot)
		{
			return(RandomOpenSpot(out spot, null));
		}

		/// <summary>
		/// Finds a random spot on open ground in the village's core (see RandomOpenSpot), counting why each point tried
		/// wasn't open
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="misses">Why points tried weren't open, added to, or null</param>
		/// <returns>False when none was found</returns>
		public bool RandomOpenSpot(out Vector3 spot, OpenMisses misses)
		{
			bool hasAnchor = Anchor(out Vector3 anchor);
			if (misses != null)
			{
				misses.Anchor = (hasAnchor ? Coords.Of(anchor) : "none");
				misses.Core = "within " + CoreRadius.ToString("F0") + "m of " + Coords.Of(CoreMiddle);
			}
			for (int i = 0; i < SpotTries; i++)
			{
				Vector2 offset = Random.insideUnitCircle * CoreRadius;
				if (OpenSpotAt(CoreMiddle + new Vector3(offset.x, 0f, offset.y), hasAnchor, anchor, out spot, misses))
				{
					return(true);
				}
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Why points tried for a spot on open ground weren't open (see OpenSpotAt), counted for the log
		/// </summary>
		public class OpenMisses
		{
			public int InHouse;
			public int Water;
			public int Penned;
			public int OffNavmesh;
			public int Fire;
			public int NoWay;

			/// <summary>
			/// Points that couldn't be judged yet - in a zone that hasn't loaded long enough for everything in it to have
			/// arrived (see VillageRespawn.ZoneSettled), off the navmesh where its tile has never been built, or outside
			/// the fence where this game doesn't keep what stands there loaded (see VillageSimulation.KeptHere) - and
			/// points outside the fence whose spot on the navmesh lay back inside it (see ArrivalSpot)
			/// </summary>
			public int Unsettled;
			public int Unbuilt;
			public int Unkept;
			public int Inside;

			/// <summary>
			/// The spot on the village's open ground every viking walks to, which a spot has to have a way to, and where
			/// the points are picked from
			/// </summary>
			public string Anchor = "";
			public string Core = "";

			/// <summary>
			/// Checks whether any point tried couldn't be judged yet, as its zone hadn't settled, its navmesh wasn't built or
			/// what stands there isn't kept loaded, so finding no open spot doesn't yet say there's none
			/// </summary>
			/// <returns>True when one couldn't</returns>
			public bool NotKnownYet()
			{
				return(Unsettled + Unbuilt + Unkept > 0);
			}

			/// <summary>
			/// Describes why the points tried weren't open
			/// </summary>
			/// <returns>The description</returns>
			public string Describe()
			{
				return("points picked " + Core + ": " + InHouse + " in a house, " + Water + " in the water, " + Penned + " fenced in, " + OffNavmesh + " off the navmesh, in a house or on a roof where a viking stands, " + Fire + " by a fire, " + NoWay + " with no way to the anchor at " + Anchor + ((Unsettled > 0) ? ", " + Unsettled + " in a zone that hasn't settled" : "") + ((Unbuilt > 0) ? ", " + Unbuilt + " where the navmesh was never built" : "") + ((Unkept > 0) ? ", " + Unkept + " where nothing is kept loaded" : "") + ((Inside > 0) ? ", " + Inside + " whose spot on the navmesh lay inside the fence" : ""));
			}
		}

		/// <summary>
		/// Finds a random spot on open ground beside one of the houses of the village's core, no more than SpawnReach past
		/// its walls, for a PC viking to come back at - outside its houses and pens, out of the water and where a
		/// viking can walk to the rest of the village from
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="misses">Why points tried weren't open, added to, or null</param>
		/// <returns>False when none was found</returns>
		public bool SpawnSpot(out Vector3 spot, OpenMisses misses = null)
		{
			if (CoreHouses.Count == 0)
			{
				return(RandomOpenSpot(out spot, misses));
			}
			bool hasAnchor = Anchor(out Vector3 anchor);
			if (misses != null)
			{
				misses.Anchor = (hasAnchor ? Coords.Of(anchor) : "none");
				misses.Core = "beside the " + CoreHouses.Count + " houses of the core around " + Coords.Of(CoreMiddle);
			}
			for (int i = 0; i < SpotTries; i++)
			{
				if (OpenSpotAt(PointNearHouse(CoreHouses, HouseClearance), hasAnchor, anchor, out spot, misses))
				{
					return(true);
				}
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Finds a random spot on open ground outside the farm's fence - or the edge of a village a player started, which
		/// has none - ArrivalMin to ArrivalMax past it, for a viking coming to the village to start from and walk in - out
		/// of the water, outside any pen, where its zone has finished loading and with a way into the village. This game
		/// has to keep what stands at the spot loaded too (see VillageSimulation.KeptHere) - around a village the wards
		/// leave out, the ground can stay loaded where a viking would be unloaded as soon as it came
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="misses">Why points tried weren't open, added to, or null</param>
		/// <returns>False when none was found</returns>
		public bool ArrivalSpot(out Vector3 spot, OpenMisses misses = null)
		{
			bool hasAnchor = Anchor(out Vector3 anchor);
			float fence = (IsFounded() ? Utils.DistanceXZ(Middle, Farm) + Radius : Zdo.GetFloat(VillageFarmhouses.FenceKey, VillageFarmhouses.FenceRadiusMax));
			if (misses != null)
			{
				misses.Anchor = (hasAnchor ? Coords.Of(anchor) : "none");
				misses.Core = ArrivalMin.ToString("F0") + "-" + ArrivalMax.ToString("F0") + "m past the fence " + fence.ToString("F0") + "m around " + Coords.Of(Farm);
			}
			for (int i = 0; i < SpotTries; i++)
			{
				Vector3 outward = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
				Vector3 point = Farm + outward * (fence + Random.Range(ArrivalMin, ArrivalMax));
				if (!VillageRespawn.ZoneSettled(point))
				{
					if (misses != null)
					{
						misses.Unsettled++;
					}
					continue;
				}
				if (!OpenSpotAt(point, hasAnchor, anchor, out spot, misses))
				{
					continue;
				}
				if (!VillageSimulation.KeptHere(spot))
				{
					if (misses != null)
					{
						misses.Unkept++;
					}
					continue;
				}
				if (Utils.DistanceXZ(spot, Farm) > fence)
				{
					return(true);
				}
				if (misses != null)
				{
					misses.Inside++;
				}
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Finds the open spot nearest a point for a player to stand on (see OpenSpotAt), keeping NearSpotHouseClearance
		/// from the houses - the point itself when it's open, as the navmesh's nearest to it, or else the open one
		/// closest to it on rings NearSpotStep apart around it, out to NearSpotReach. Each point tried snaps to the
		/// navmesh up to SpotSnap away, so rings are tried until none could come closer than the best found
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="spot">The spot, on the navmesh</param>
		/// <param name="fits">Checks a spot the caller needs more of, like room for a player's body there, or null</param>
		/// <returns>False when none was found, as when the navmesh there isn't built yet</returns>
		public bool OpenSpotNear(Vector3 point, out Vector3 spot, System.Predicate<Vector3> fits = null)
		{
			bool hasAnchor = Anchor(out Vector3 anchor);
			if (OpenSpotAt(point, hasAnchor, anchor, out spot, null, NearSpotHouseClearance) && (fits == null || fits(spot)))
			{
				return(true);
			}
			bool found = false;
			float nearest = float.MaxValue;
			for (float reach = NearSpotStep; reach <= NearSpotReach && reach - SpotSnap < nearest; reach += NearSpotStep)
			{
				int sides = Mathf.Max(4, Mathf.CeilToInt(2f * Mathf.PI * reach / NearSpotSpacing));
				for (int i = 0; i < sides; i++)
				{
					float angle = i * 2f * Mathf.PI / sides;
					Vector3 outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
					if (!OpenSpotAt(point + outward * reach, hasAnchor, anchor, out Vector3 open, null, NearSpotHouseClearance) || (fits != null && !fits(open)))
					{
						continue;
					}
					float distance = Utils.DistanceXZ(open, point);
					if (distance < nearest)
					{
						spot = open;
						nearest = distance;
						found = true;
					}
				}
			}
			if (!found)
			{
				spot = Vector3.zero;
			}
			return(found);
		}

		/// <summary>
		/// Picks a random point beside one of a list of houses, in the band from clearance to SpawnReach past its walls
		/// </summary>
		/// <param name="houses">The houses, at least one</param>
		/// <param name="clearance">How far from the house's walls the point keeps, in meters</param>
		/// <returns>The point, at the house's height</returns>
		public static Vector3 PointNearHouse(List<VillagePaths.House> houses, float clearance)
		{
			VillagePaths.House house = houses[Random.Range(0, houses.Count)];
			float inner = house.HalfSize + clearance;
			float outer = house.HalfSize + Mathf.Max(SpawnReach, clearance + 1f);
			float along = Random.Range(-outer, outer);
			float across = Random.Range(inner, outer) * ((Random.value < 0.5f) ? -1f : 1f);
			Vector3 offset = ((Random.value < 0.5f) ? new Vector3(along, 0f, across) : new Vector3(across, 0f, along));
			return(house.Center + offset);
		}

		/// <summary>
		/// Checks whether a point is on open ground a viking can stand on - outside the village's houses and pens, out of
		/// the water, on the navmesh and not on a roof, clear of the flames of a bonfire or any other fire by
		/// FireClearance, with a way to the village's anchor
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="hasAnchor">Whether the village has an anchor</param>
		/// <param name="anchor">The spot on the village's open ground every viking walks to</param>
		/// <param name="spot">The point on the navmesh</param>
		/// <param name="misses">Why the point wasn't open, added to, or null</param>
		/// <param name="houseClearance">How far from the houses' walls it keeps, in meters</param>
		/// <returns>True when it's open</returns>
		private bool OpenSpotAt(Vector3 point, bool hasAnchor, Vector3 anchor, out Vector3 spot, OpenMisses misses = null, float houseClearance = HouseClearance)
		{
			spot = Vector3.zero;
			if (InHouse(point, houseClearance))
			{
				if (misses != null)
				{
					misses.InHouse++;
				}
				return(false);
			}
			point.y = ZoneSystem.instance.GetSolidHeight(point);
			if (point.y < ZoneSystem.instance.m_waterLevel + 0.3f)
			{
				if (misses != null)
				{
					misses.Water++;
				}
				return(false);
			}
			if (Enclosed(point))
			{
				if (misses != null)
				{
					misses.Penned++;
				}
				return(false);
			}
			Vector3 valid = Vector3.zero;
			bool snapped = (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out valid, point, SpotSnap, Pathfinding.AgentType.Humanoid));
			if (!snapped || InHouse(valid, houseClearance) || NavmeshRoofs.OnRoof(valid))
			{
				if (misses != null && !snapped && Pathfinding.instance != null && NavmeshPoints.TilesNotBuilt(point, SpotSnap, Pathfinding.AgentType.Humanoid) > 0)
				{
					misses.Unbuilt++;
				}
				else if (misses != null)
				{
					misses.OffNavmesh++;
				}
				return(false);
			}
			if (NearFlames(valid))
			{
				if (misses != null)
				{
					misses.Fire++;
				}
				return(false);
			}
			// A spot with no way to the fire or a doorstep is shut in, like a pen
			if (hasAnchor && !Pathfinding.instance.HavePath(valid, anchor, Pathfinding.AgentType.Humanoid))
			{
				if (misses != null)
				{
					misses.NoWay++;
				}
				return(false);
			}
			spot = valid;
			return(true);
		}

		/// <summary>
		/// Checks whether a point is within FireClearance of the flames of a bonfire or any other fire
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool NearFlames(Vector3 point)
		{
			return(EffectArea.IsPointInsideArea(point, EffectArea.Type.Burning, FireClearance) != null);
		}

		/// <summary>
		/// Finds a spot on the village's open ground every viking walks to - beside its fire, or else the doorstep of a
		/// house of its core (see Doorsteps), whichever isn't in a pen - which a spot has to have a way to
		/// </summary>
		/// <param name="anchor">The spot</param>
		/// <returns>False when the village has neither</returns>
		private bool Anchor(out Vector3 anchor)
		{
			return(Anchor(out anchor, false, out string _));
		}

		/// <summary>
		/// Finds a spot on the village's open ground every viking walks to (see Anchor), saying where it was found when
		/// asked to
		/// </summary>
		/// <param name="anchor">The spot</param>
		/// <param name="describe">True to say what the spot is, which is only worked out for the log</param>
		/// <param name="from">What the spot is, like "beside the fire at (10.0, 30.0, 5.0)", or null when not asked</param>
		/// <returns>False when the village has neither</returns>
		private bool Anchor(out Vector3 anchor, bool describe, out string from)
		{
			from = null;
			// A spot in a pen would only lead to more spots in it, so the anchor is somewhere out in the open
			Fireplace found = Fire();
			if (found != null)
			{
				for (int i = 0; i < AnchorSides; i++)
				{
					Vector3 side = found.transform.position + Quaternion.Euler(0f, i * 360f / AnchorSides, 0f) * Vector3.forward * AnchorFromFire;
					side.y = ZoneSystem.instance.GetSolidHeight(side);
					if (!FencedIn(side))
					{
						anchor = side;
						if (describe)
						{
							from = "beside the fire at " + Coords.Of(found.transform.position, "F1");
						}
						return(true);
					}
				}
			}
			foreach (VillagePaths.House house in CoreHouses)
			{
				foreach (Vector3 step in Doorsteps(house))
				{
					if (!FencedIn(step))
					{
						anchor = step;
						if (describe)
						{
							from = "a doorstep of the house at " + Coords.Of(house.Center) + ((found != null) ? ", the fire fenced in" : ", no fire loaded");
						}
						return(true);
					}
				}
			}
			anchor = CoreMiddle;
			if (describe)
			{
				from = "the core's middle, with no fire or doorstep out of a pen";
			}
			return(false);
		}

		/// <summary>
		/// Finds where the village's vikings run to for help and walk back to - the spot on its open ground every viking
		/// walks to, out of any pen, or else the middle of its core
		/// </summary>
		/// <returns>The spot</returns>
		public Vector3 RallyPoint()
		{
			Anchor(out Vector3 rally);
			return(rally);
		}

		/// <summary>
		/// Finds where the village's vikings run to for help and walk back to (see RallyPoint), saying where it was
		/// found
		/// </summary>
		/// <param name="from">What the spot is, for the log</param>
		/// <returns>The spot</returns>
		public Vector3 RallyPoint(out string from)
		{
			Anchor(out Vector3 rally, true, out from);
			return(rally);
		}

		/// <summary>
		/// Checks whether a spot on the ground is fenced in on nearly every side, like a pen, by casting level rays
		/// around it at knee height - reaching EnclosureReach, or inside a loaded village's pen or a loaded city's field
		/// as far as it takes to reach its fence from anywhere in it (see PenReach), so a big pen or field is fenced in
		/// all the way across without open ground among houses counting as fenced in
		/// </summary>
		/// <remarks>
		/// It uses the colliders that are there, so it works as a village is generated, before it has a navmesh
		/// </remarks>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when it's fenced in</returns>
		public static bool Enclosed(Vector3 ground)
		{
			return(EnclosedHits(ground, out float _) >= EnclosureHits);
		}

		/// <summary>
		/// Counts the level rays around a spot on the ground that meet something within the reach Enclosed casts them to,
		/// for Enclosed and the log
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <param name="reach">Set to how far the rays reach, in meters</param>
		/// <returns>How many of the EnclosureRays meet something</returns>
		public static int EnclosedHits(Vector3 ground, out float reach)
		{
			reach = Mathf.Max(EnclosureReach, PenReach(ground));
			return(EnclosedHits(ground, reach));
		}

		/// <summary>
		/// Counts the level rays cast around a spot on the ground at knee height that meet something within a given
		/// distance
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <param name="reach">How far the rays reach, in meters</param>
		/// <returns>How many of the EnclosureRays meet something</returns>
		private static int EnclosedHits(Vector3 ground, float reach)
		{
			if (enclosureMask == 0)
			{
				enclosureMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			Vector3 origin = ground + Vector3.up * EnclosureHeight;
			int hits = 0;
			for (int i = 0; i < EnclosureRays; i++)
			{
				Vector3 direction = Quaternion.Euler(0f, i * 360f / EnclosureRays, 0f) * Vector3.forward;
				if (Physics.Raycast(origin, direction, reach, enclosureMask, QueryTriggerInteraction.Ignore))
				{
					hits++;
				}
			}
			return(hits);
		}

		/// <summary>
		/// Checks whether a spot on the ground is in a fenced-in area open to the sky, like a pen - fenced in on nearly
		/// every side (see Enclosed) with nothing overhead, which tells it from the inside of a house
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when it's in a pen</returns>
		public static bool FencedIn(Vector3 ground)
		{
			if (!Enclosed(ground))
			{
				return(false);
			}
			return(!Roofed(ground));
		}

		/// <summary>
		/// Works out how far the rays that tell whether a spot is fenced in reach inside the pen of a loaded village or
		/// the field of a loaded city the spot is in (see FarmPens.EnclosureReach and CityFields.FenceReach)
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>The reach in meters, or 0 when the spot is in no pen or field</returns>
		internal static float PenReach(Vector3 ground)
		{
			float reach = 0f;
			foreach (Village village in Loaded())
			{
				foreach (FarmPens.Pen pen in village.Pens)
				{
					reach = Mathf.Max(reach, FarmPens.EnclosureReach(pen, ground));
				}
				foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
				{
					reach = Mathf.Max(reach, CityFields.FenceReach(field, ground));
				}
			}
			return(reach);
		}

		/// <summary>
		/// Checks whether a spot on the ground lies inside the fence of a loaded village's pen or a loaded city's field,
		/// as they were laid out - which tells a pen or field from a narrow gap between farm plots that its rays alone
		/// would take for fenced in (see FencedIn)
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when it does</returns>
		public static bool InFarmPlot(Vector3 ground)
		{
			return(PenReach(ground) > 0f);
		}

		/// <summary>
		/// Checks whether livestock stands in a pen - inside the fence of a loaded village's pen or a loaded city's field
		/// as they were laid out (see InFarmPlot), or fenced in by the rays (see FencedIn). An animal standing up on top of
		/// its pen's wall is inside the pen as it was laid out, while the rays, cast at knee height from its feet, pass
		/// over every wall of the pen
		/// </summary>
		/// <param name="animal">Where the animal stands</param>
		/// <returns>True when it's in a pen</returns>
		public static bool Penned(Vector3 animal)
		{
			return(InFarmPlot(animal) || FencedIn(animal));
		}

		/// <summary>
		/// Checks whether a spot on the ground has a roof or anything else over it, like the inside of a house, rather
		/// than lying open to the sky, like a pen
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when something is overhead</returns>
		public static bool Roofed(Vector3 ground)
		{
			if (enclosureMask == 0)
			{
				enclosureMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			return(Physics.Raycast(ground + Vector3.up * EnclosureRoofFrom, Vector3.up, EnclosureRoofReach, enclosureMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// A door around a house, as PickDoorsteps reads it - where it stands, the way it faces and whether it's one of a
		/// house's outer doors (see VikingDoors.IsOuterDoor)
		/// </summary>
		internal struct DoorSpot
		{
			public Vector3 Position;
			public Vector3 Facing;
			public bool Outer;
		}

		/// <summary>
		/// Finds the doorsteps of a house's doors - a little outside the middle of each of its outer doors' doorways on
		/// its ground floor (see PickDoorsteps and VikingDoors.DoorwayMiddle)
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The doorsteps</returns>
		public static List<Vector3> Doorsteps(VillagePaths.House house)
		{
			List<DoorSpot> doors = new List<DoorSpot>();
			foreach (ZNetView view in DoorPieces(house))
			{
				Door door = view.GetComponent<Door>();
				doors.Add(new DoorSpot { Position = VikingDoors.DoorwayMiddle(door), Facing = view.transform.forward, Outer = VikingDoors.IsOuterDoor(door) });
			}
			return(PickDoorsteps(house, doors));
		}

		/// <summary>
		/// Picks a house's doorsteps from the doors around it - DoorstepDistance out from each outer door on its ground
		/// floor, within GroundDoorHeight of the floor's height (see FloorHeight), away from the house's middle - so a
		/// door upstairs or between two rooms inside isn't taken for the way in. A house with no outer door found on its
		/// ground floor has the doorsteps of every door there, and one with no door there those of all its doors
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="doors">The doors around it</param>
		/// <returns>The doorsteps</returns>
		internal static List<Vector3> PickDoorsteps(VillagePaths.House house, List<DoorSpot> doors)
		{
			float floor = FloorHeight(house, doors.ConvertAll((DoorSpot door) => door.Position));
			List<DoorSpot> ground = doors.FindAll((DoorSpot door) => Mathf.Abs(door.Position.y - floor) <= GroundDoorHeight);
			List<DoorSpot> picked = ground.FindAll((DoorSpot door) => door.Outer);
			if (picked.Count == 0)
			{
				picked = ((ground.Count > 0) ? ground : doors);
			}
			List<Vector3> steps = new List<Vector3>();
			foreach (DoorSpot door in picked)
			{
				Vector3 outward = door.Facing;
				outward.y = 0f;
				if (Vector3.Dot(outward, door.Position - house.Center) < 0f)
				{
					outward = -outward;
				}
				steps.Add(door.Position + outward.normalized * DoorstepDistance);
			}
			return(steps);
		}

		/// <summary>
		/// Works out the height of a house's ground floor - where the lowest of its doors within FloorDoorPadding of its
		/// bounds stands, since a door stands on the floor it opens onto, so a floor raised above the ground the house's
		/// middle stands on, as a city building's is, counts - or the height of its middle when none of them does. Only
		/// a door less than VillageLife.UpstairsRise above the middle counts, since one higher is upstairs, as all of a
		/// city Tavern's are, its ground floor opening through arches with no door
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="doors">Where the doors around it stand (see Doors)</param>
		/// <returns>The floor's height</returns>
		internal static float FloorHeight(VillagePaths.House house, List<Vector3> doors)
		{
			float floor = float.MaxValue;
			foreach (Vector3 door in doors)
			{
				if (door.y < floor && DownstairsDoor(house, door) && InHouse(house, door, FloorDoorPadding))
				{
					floor = door.y;
				}
			}
			return((floor == float.MaxValue) ? house.Center.y : floor);
		}

		/// <summary>
		/// Checks whether a door of a house stands downstairs - less than VillageLife.UpstairsRise above the house's
		/// middle - rather than upstairs, as all of a city Tavern's do
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="door">Where the door stands</param>
		/// <returns>True when it does</returns>
		internal static bool DownstairsDoor(VillagePaths.House house, Vector3 door)
		{
			return(door.y < house.Center.y + VillageLife.UpstairsRise);
		}

		/// <summary>
		/// Checks whether any of a house's doors stands downstairs (see DownstairsDoor), so its ground floor has rooms
		/// behind doors - a house whose doors are all upstairs, like a city Tavern, whose ground floor opens through
		/// arches with no door, has its ground floor indoors wherever it's under the roof
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="doors">Where the doors around it stand (see Doors)</param>
		/// <returns>True when one does</returns>
		internal static bool HasDownstairsDoor(VillagePaths.House house, List<Vector3> doors)
		{
			return(doors.Exists((Vector3 door) => DownstairsDoor(house, door)));
		}

		/// <summary>
		/// Finds where a house's doors stand, each by the middle of its doorway (see VikingDoors.DoorwayMiddle)
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The middles of the doors' doorways</returns>
		public static List<Vector3> Doors(VillagePaths.House house)
		{
			return(DoorPieces(house).ConvertAll((ZNetView view) => VikingDoors.DoorwayMiddle(view.GetComponent<Door>())));
		}

		/// <summary>
		/// Finds a house's doors - the doors loaded whose doorways' middles stand within its walls or just outside them
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The doors' pieces</returns>
		internal static List<ZNetView> DoorPieces(VillagePaths.House house)
		{
			List<ZNetView> doors = new List<ZNetView>();
			foreach (Door door in VikingDoors.Loaded())
			{
				if (!door || door.m_nview == null || !door.m_nview.IsValid())
				{
					continue;
				}
				if (Utils.DistanceXZ(VikingDoors.DoorwayMiddle(door), house.Center) <= house.HalfSize + DoorReach)
				{
					doors.Add(door.m_nview);
				}
			}
			return(doors);
		}

		/// <summary>
		/// Checks whether any enemy of the PC vikings - a zombie or a monster - is within a distance of the village's
		/// edge
		/// </summary>
		/// <param name="reach">How far past the edge to look, in meters</param>
		/// <returns>True when one is</returns>
		public bool EnemyNear(float reach)
		{
			return(FindEnemy(reach) != null);
		}

		/// <summary>
		/// Finds a hostile creature within a reach of the village (see EnemyNear)
		/// </summary>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>The creature, or null when there's none</returns>
		public Character FindEnemy(float reach)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsHostile(character) && DistanceOutside(character.transform.position) <= reach)
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds every hostile creature within a reach of the village (see EnemyNear)
		/// </summary>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>The creatures</returns>
		public List<Character> FindEnemies(float reach)
		{
			List<Character> enemies = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsHostile(character) && DistanceOutside(character.transform.position) <= reach)
				{
					enemies.Add(character);
				}
			}
			return(enemies);
		}

		/// <summary>
		/// Finds every enemy within a reach of the village that holds back its quests and the vikings due to come to it -
		/// a hostile creature (see IsHostile) the PC vikings would fight (see VillageLife.HoldsVillageBack), so none waits
		/// on one that no viking ever goes after. In a city only one inside its walls counts, as one outside holds back
		/// only the way through the gate it's near (see CityGates.WayInHeldBy)
		/// </summary>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>The enemies</returns>
		public List<Character> FindHoldingEnemies(float reach)
		{
			return(FindHoldingEnemies((Vector3 at) => HoldsFrom(at, reach)));
		}

		/// <summary>
		/// Finds an enemy within a reach of the village that holds back the vikings due to come to it (see
		/// FindHoldingEnemies)
		/// </summary>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>The enemy, or null when there's none</returns>
		public Character FindHoldingEnemy(float reach)
		{
			return(FindHoldingEnemy((Vector3 at) => HoldsFrom(at, reach)));
		}

		/// <summary>
		/// Finds every enemy that would hold the village back (see FindHoldingEnemies) standing where a check says
		/// </summary>
		/// <param name="where">Checks where it stands</param>
		/// <returns>The enemies</returns>
		public List<Character> FindHoldingEnemies(System.Predicate<Vector3> where)
		{
			List<Character> enemies = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsHostile(character) && where(character.transform.position) && VillageLife.HoldsVillageBack(character))
				{
					enemies.Add(character);
				}
			}
			return(enemies);
		}

		/// <summary>
		/// Finds an enemy that would hold the village back (see FindHoldingEnemies) standing where a check says
		/// </summary>
		/// <param name="where">Checks where it stands</param>
		/// <returns>The enemy, or null when there's none</returns>
		public Character FindHoldingEnemy(System.Predicate<Vector3> where)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsHostile(character) && where(character.transform.position) && VillageLife.HoldsVillageBack(character))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether an enemy standing at a point is near enough to hold back the village's quests and the vikings
		/// due to come to it - within a reach of its edge, or for a city, inside its walls, since a city's ground reaches
		/// far past them and its vikings come and go by whichever gate no enemy holds (see CityGates.WayInHeldBy)
		/// </summary>
		/// <param name="point">Where the enemy stands</param>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>True when it is</returns>
		private bool HoldsFrom(Vector3 point, float reach)
		{
			return(IsCity() ? CityBounds.Inside(this, point) : DistanceOutside(point) <= reach);
		}

		/// <summary>
		/// Counts the hostile creatures within a reach of the village (see EnemyNear)
		/// </summary>
		/// <param name="reach">How far outside the village counts, in meters</param>
		/// <returns>How many there are</returns>
		public int CountEnemies(float reach)
		{
			return(FindEnemies(reach).Count);
		}

		/// <summary>
		/// Finds a hostile creature within a range of a point (see IsHostile) - one that fights back (see
		/// VillageLife.FightsBack), or any when prey counts too, like a deer or a boar that isn't alerted
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The range, in meters</param>
		/// <param name="preyToo">Whether one that doesn't fight back counts too</param>
		/// <returns>The creature, or null when there's none</returns>
		public static Character FindEnemyNear(Vector3 point, float range, bool preyToo = false)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsHostile(character) && Vector3.Distance(character.transform.position, point) <= range && (preyToo || VillageLife.FightsBack(character)))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a creature is hostile to a village - alive, and not a player, tamed, an animal, a PC viking,
		/// one of the dvergr or a training dummy, the village's own (see VillageTraining) or one a player built - and run
		/// by a game, not standing frozen out of every player's simulated area (see VillageLife.RunByNobody)
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsHostile(Character character)
		{
			if (character == null || character.IsDead() || character.IsPlayer() || character.IsTamed() || VillageTraining.IsDummy(character) || VillageLife.RunByNobody(character))
			{
				return(false);
			}
			Character.Faction faction = character.GetFaction();
			return(faction != Character.Faction.Dverger && faction != Character.Faction.AnimalsVeg && faction != Character.Faction.PlayerSpawned && faction != Character.Faction.TrainingDummy);
		}

		/// <summary>
		/// Checks whether the village's houses still need noting with the houses the vikings took in
		/// </summary>
		/// <returns>True when only its farmhouses are noted</returns>
		public bool NeedsAllHouses()
		{
			return(Zdo.GetByteArray(AllHousesKey) == null);
		}
	}
}
