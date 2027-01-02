using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Everything a city is built from, worked out from its designs and seed - its layout and walls, every piece in the
	/// order it's built, the trees its designs mark, the stakes along its walls, and where its ground is leveled, dug out
	/// for the moat and painted - in the city's own coordinates, x east and z north from its plaza's middle and up from
	/// the height its ground is leveled to
	/// </summary>
	/// <remarks>
	/// PlanBuild doesn't save trees or wild plants, so a design marks where one goes with a sign naming it on a wooden
	/// pole (see TreeKinds and WildPlants). Neither is built - the tree or plant grows there instead. A sign reading
	/// T.W.I.G. on a pole is the game's training dummy, put up at the pole's foot facing the way the sign does (see
	/// DummySign). A sign reading Idle on a pole marks a spot where a viking stands minding its shop or keeping watch,
	/// and one reading Bed marks the nearest bed as the bed of the viking who works in the building (see IdleSign and
	/// BedSign) - neither is built. One reading Music and a kind of music, like "Music: Tavern", marks where that music
	/// plays from (see MusicSign), and isn't built either. One reading Chest and a job, like "Chest: Pantry", gives the
	/// nearest chest that job, and isn't built (see ChestSigns). Every other sign is built with its text. Pieces the wall
	/// pieces, gates and towers share where they meet, like the poles at their ends, are built once
	/// </remarks>
	internal class CityPlan
	{
		/// <summary>
		/// The ground outside the walls, from the walls' outer face - a strip set with sharp stakes, then the moat, dug
		/// MoatDepth meters below the city's ground, then ground banking back to the world's own over Blend meters, or
		/// farther the farther it has to climb or drop, up to BankMax (see BankWidth) - in meters
		/// </summary>
		internal const float StakeStrip = 3f;
		internal const float MoatWidth = 4.5f;
		internal const float MoatDepth = 8f;
		internal const float Blend = 20f;
		internal const float BankMax = 36f;

		/// <summary>
		/// How many meters a bank runs out for each meter it climbs or drops, until it reaches its widest - so its
		/// steepest, at its middle, is half again as steep, 1 in 2 (see Smooth)
		/// </summary>
		internal const float BankRun = 3f;

		/// <summary>
		/// The least distance each way from a point that the ground loads around it before the city is built - the zones
		/// within two of the point's own - in meters, so every one of the city's Areas lies within it of a load point,
		/// and every load point within it of the city's middle (see LoadPoints)
		/// </summary>
		internal const float LoadReach = 128f;

		/// <summary>
		/// The sharp stakes' size, from the prefab - how far its frame reaches behind its spot, how far its spikes reach
		/// out in front, toward its back, how far it reaches either side and how high it stands, in meters
		/// </summary>
		internal const float StakeBack = 0.55f;
		internal const float StakeFront = 1.75f;
		internal const float StakeHalfWidth = 0.9f;
		internal const float StakeHeight = 1.2f;

		/// <summary>
		/// How far either side of a gate's opening its drawbridge reaches along the wall, from the prefab, and how far
		/// from it the stakes stop, so the way in stays open, in meters
		/// </summary>
		internal const float DrawbridgeHalf = 2.3f;
		internal const float StakeBridgeGap = 2f;

		/// <summary>
		/// How far apart the stakes along the walls stand, and how far the middle of the nearest stands from a gate's
		/// opening along its wall, in meters
		/// </summary>
		internal const float StakeSpacing = 2f;
		internal const float StakeGateClear = DrawbridgeHalf + StakeBridgeGap + StakeHalfWidth;

		/// <summary>
		/// The sharp stakes set along the walls
		/// </summary>
		internal const string StakePrefab = "piece_sharpstakes";

		/// <summary>
		/// How far out past the moat's far side a farm's roundpole fence along it stands - clear of the cell the moat's
		/// sheer side slopes across (see CityMoat.GroundCell), on the level ground before the farm starts - and how far
		/// past a gate's drawbridge it stops either way, so the way in stays open, in meters
		/// </summary>
		internal const float MoatFenceOut = 1.2f;
		internal const float MoatFenceBridgeGap = 0.5f;
		internal const float MoatFenceClear = DrawbridgeHalf + MoatFenceBridgeGap;

		/// <summary>
		/// How far apart the Dvergr pole lanterns along each side of a gate's road stand, the two sides' staggered by half
		/// of it, how far past the road's edge they stand, how far short of the road around the plaza, which has lanterns
		/// of its own, and of the ring road they start and stop, how far one keeps from anything else the city has there
		/// and from a building's ground, and how far from the middle of a path into a building, which keeps them out from
		/// in front of its entrances, whose blueprints light them, in meters
		/// </summary>
		internal const float RoadLanternSpacing = 10f;
		internal const float RoadLanternOut = 0.5f;
		internal const float RoadLanternEndGap = 2f;
		internal const float RoadLanternClear = 1.5f;
		internal const float RoadLanternBuildingClear = 0.3f;
		internal const float RoadLanternEntranceClear = 4f;

		/// <summary>
		/// How far a lantern by a gate's road keeps from any Dvergr lantern the city already has - a design's, or another
		/// by the road - in meters, so it lights a stretch none of them does
		/// </summary>
		internal const float RoadLanternApart = 6f;

		/// <summary>
		/// The Dvergr lanterns a lantern by a gate's road keeps RoadLanternApart from
		/// </summary>
		internal static readonly string[] LanternPrefabs = { CityColors.PoleLanternPrefab, "piece_dvergr_lantern" };

		/// <summary>
		/// How high above the ground a Dvergr pole lantern's position stands, in meters - the prefab's position is near the
		/// top of its pole, whose foot is 3 meters below it (the plaza's blueprint stands its lanterns a meter higher, on
		/// top of its stone fences)
		/// </summary>
		internal const float RoadLanternHeight = 3f;

		/// <summary>
		/// How far a fire standing on no floor is set into the ground, so it touches it, in meters
		/// </summary>
		private const float FireSink = 0.1f;

		/// <summary>
		/// How near two pieces have to be to be the same piece built twice where designs meet, in meters
		/// </summary>
		private const float SameSpot = 0.1f;

		/// <summary>
		/// The trees a design can mark by the text of a sign on a pole, and the prefab of the sign and the start of the
		/// pole's
		/// </summary>
		internal static readonly string[] TreeKinds = { "Birch", "Oak", "Beech", "Pine", "Fir", "Timberwood" };
		internal const string SignPrefab = "sign";
		internal const string PolePrefab = "wood_pole";

		/// <summary>
		/// The text of a sign on a pole that marks where the game's training dummy, T.W.I.G., stands and which way it
		/// faces - the way the sign's text does
		/// </summary>
		internal const string DummySign = "T.W.I.G.";

		/// <summary>
		/// The text of a sign on a pole that marks a spot where a viking stands idle at its pole's foot, facing the way
		/// the sign's text does - a shopkeeper or Tavernkeeper minding its building, or a lookout of the watch in a tower
		/// or at a gate (see IdleSpots)
		/// </summary>
		internal const string IdleSign = "Idle";

		/// <summary>
		/// The text of a sign on a pole that marks the bed nearest its pole's foot, in the same building, as the bed of
		/// the viking who works there - the Tavernkeeper in a tavern, the shopkeeper in a shop (see BedMarks)
		/// </summary>
		internal const string BedSign = "Bed";

		/// <summary>
		/// The start of the text of a sign on a pole that marks where a kind of music plays from, at its pole's foot - the
		/// sign reads it, a colon and the kind, like "Music: Tavern" (see MusicKind and CityMusic)
		/// </summary>
		internal const string MusicSign = "Music";

		/// <summary>
		/// How tall the poles a marking sign, like a T.W.I.G.'s, can stand on are, from the prefabs, whose middles their
		/// positions are - so the dummy stands where the pole's foot does, in meters
		/// </summary>
		internal static readonly Dictionary<string, float> PoleHeights = new Dictionary<string, float>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "wood_pole", 1f },
			{ "wood_pole2", 2f }
		};

		/// <summary>
		/// The wild plants a design can mark by the text of a sign on a pole, the way it marks a tree - each name, as the
		/// game calls the plant or what's picked from it, with the prefab grown there
		/// </summary>
		internal static readonly Dictionary<string, string> WildPlants = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Raspberry", "RaspberryBush" },
			{ "Raspberries", "RaspberryBush" },
			{ "Blueberry", "BlueberryBush" },
			{ "Blueberries", "BlueberryBush" },
			{ "Cloudberry", "CloudberryBush" },
			{ "Cloudberries", "CloudberryBush" },
			{ "Mushroom", "Pickable_Mushroom" },
			{ "Yellow Mushroom", "Pickable_Mushroom_yellow" },
			{ "Blue Mushroom", "Pickable_Mushroom_blue" },
			{ "Jotun Puffs", "Pickable_Mushroom_JotunPuffs" },
			{ "Magecap", "Pickable_Mushroom_Magecap" },
			{ "Dandelion", "Pickable_Dandelion" },
			{ "Thistle", "Pickable_Thistle" },
			{ "Fiddlehead", "Pickable_Fiddlehead" },
			{ "Smoke Puff", "Pickable_SmokePuff" },
			{ "Flax", "Pickable_Flax_Wild" },
			{ "Barley", "Pickable_Barley_Wild" },
			{ "Carrot Seeds", "Pickable_SeedCarrot" },
			{ "Turnip Seeds", "Pickable_SeedTurnip" },
			{ "Onion Seeds", "Pickable_SeedOnion" }
		};

		/// <summary>
		/// What's built for an item
		/// </summary>
		public enum ItemKind
		{
			Piece,
			Tree,
			Stake,
			Prefab,
			Plant,
			Wild,
			Rock,
			Bush
		}

		/// <summary>
		/// The prefabs of the farms' things that are a single piece - a cart, and the blank signpost the village names
		/// (see VillageSigns)
		/// </summary>
		internal const string CartPrefab = "Cart";
		internal const string SignpostPrefab = "sign_notext";

		/// <summary>
		/// One thing to build - a design's piece, a tree or wild plant a design marks, a stake, a farm's single piece, the
		/// city's standing stone (see CityStone), a bush in an open space (see CityBushes), a field's plant or a rock on a
		/// farm's bank (see CityBanks) - where it stands and which way it's turned, the building it's part of (an index
		/// into Buildings, or -1), for a tree which kind, for a wild plant, a farm's piece, the standing stone, a bush or a
		/// rock its prefab, for a plant its crop's key, whether it grows the crop's seeds and its field's quarter (see
		/// CityFields), for a chest what it starts with (see CityStock), or null, for one of the Brewery's fermenters its
		/// place among them, from 1, or 0 (see CityBrewing), for a rock or a bush its size, as a share of its prefab's,
		/// and for a building's music the kind it plays (see CityMusic), or null
		/// </summary>
		public struct Item
		{
			public ItemKind Kind;
			public VillageBlueprints.Part Part;
			public Vector3 Position;
			public Quaternion Rotation;
			public int Building;
			public string Tree;
			public string Prefab;
			public bool Seed;
			public int Quarter;
			public CityStock.Chest Stock;
			public int Fermenter;
			public float Scale;
			public string Music;
		}

		/// <summary>
		/// One of the city's buildings laid out - its design, how it was laid out, and where the middles of its doors'
		/// doorways stand
		/// </summary>
		public class Building
		{
			public VillageBlueprints.Design Design;
			public CityLayout.Placed Placed;
			public List<Vector3> Doors = new List<Vector3>();
		}

		/// <summary>
		/// A spot a design marks with a sign on a pole (see IdleSign, BedSign and DummySign) - where the pole's
		/// foot stands, which way the sign's text faces, in degrees about the vertical, the way Unity measures it, and the
		/// building it's in (an index into Buildings) or the piece of the walls it's in (an index into Walls.Pieces), each
		/// -1 when it's in none
		/// </summary>
		public struct Mark
		{
			public Vector3 Position;
			public float Yaw;
			public int Building;
			public int Wall;
		}

		/// <summary>
		/// A spot a design marks for music to play from, in the design - its pole's foot, how its sign is turned, and the
		/// kind of music the sign names (see MusicSign)
		/// </summary>
		internal struct MusicMark
		{
			public Vector3 Position;
			public Quaternion Rotation;
			public string Kind;
		}

		/// <summary>
		/// The spots the designs mark for vikings to stand idle at (see IdleSign), those marking a bed as the bed of the
		/// viking who works in its building (see BedSign), those the training dummies stand at (see DummySign), and those
		/// a viking stands at to play the music a crowd gathers for (see MusicSign and CityMusicCrowd.Needed)
		/// </summary>
		public List<Mark> IdleSpots = new List<Mark>();
		public List<Mark> BedMarks = new List<Mark>();
		public List<Mark> DummySpots = new List<Mark>();
		public List<Mark> MusicianSpots = new List<Mark>();

		public CityLayout.Plan Layout;
		public CityWalls.Plan Walls;

		/// <summary>
		/// Where a harbor's Watch stand and walk, or null for a city with walls
		/// </summary>
		internal HarborWatch Harbor;

		/// <summary>
		/// Each side's rating for a gate, by its index into CityLayout.Sides (see CityGateSides), or null when they were
		/// all rated the same
		/// </summary>
		public int[] GateRatings;

		/// <summary>
		/// Whether each side has a way out for a gate with no farm, by its index into CityLayout.Sides (see
		/// CityGateSides.RateWays), or null when the sides rated open were given one
		/// </summary>
		public bool[] GateWays;
		public List<Item> Items = new List<Item>();
		public List<Building> Buildings = new List<Building>();

		/// <summary>
		/// Where the plaza's bonfire stands, or the plaza's middle when it has none
		/// </summary>
		public Vector3 Fire;

		/// <summary>
		/// How far from the walls' line the stakes' strip, the moat and its far side start - the strip at the walls' outer
		/// face
		/// </summary>
		public float StakesFrom;
		public float MoatFrom;
		public float MoatTo;

		/// <summary>
		/// The ground leveled to the city's height, the box around all the ground the city's building reaches - its walls,
		/// moat, farms and the ground banking back past them - and the parts of that box it reaches: the walls out to
		/// Blend past the moat, a strip along each side out to BankMax past it, for where the bank runs farther, and each
		/// farm with the ground banking back past it, leaving the corners between them as the world made them
		/// </summary>
		public CityLayout.Box Flat;
		public CityLayout.Box Site;
		public List<CityLayout.Box> Areas = new List<CityLayout.Box>();

		/// <summary>
		/// How far it may reach, which its site is picked for
		/// </summary>
		public CitySize Size = CitySize.Usual;

		/// <summary>
		/// Whether its ground and walls reach no farther than its site is picked for (see CitySize)
		/// </summary>
		public bool FitsSite
		{
			get
			{
				return(ReachOf(Site) <= Size.Site + 0.001f && WallsReach <= Size.Walls + 0.001f);
			}
		}

		/// <summary>
		/// How far its walls reach from its middle, along either side, in meters
		/// </summary>
		public float WallsReach
		{
			get
			{
				return(ReachOf(Walls.Line));
			}
		}

		/// <summary>
		/// Measures how far a box reaches from the city's middle, along either side
		/// </summary>
		/// <param name="box">The box</param>
		/// <returns>The distance, in meters</returns>
		private static float ReachOf(CityLayout.Box box)
		{
			return(Mathf.Max(Mathf.Max(-box.Min.x, box.Max.x), Mathf.Max(-box.Min.y, box.Max.y)));
		}

		/// <summary>
		/// The farm outside each of the first two gates (see CityFarms), whose ground starts at the city's height by the
		/// moat and steps up or down in terraces with the world's ground farther out
		/// </summary>
		public List<CityFarms.Farm> Farms = new List<CityFarms.Farm>();

		/// <summary>
		/// The landing past each gate after the first two, which have no farm - ground as wide as the gate's road held at
		/// the city's height out past the moat, where its drawbridge comes down (see CityFarms.Landings)
		/// </summary>
		public List<CityFarms.Farm> Landings = new List<CityFarms.Farm>();

		/// <summary>
		/// The stone trail out from each gate after the first two, which have no farm, running on past its landing into the
		/// wilds (see CityFarms.Trails)
		/// </summary>
		public List<CityLayout.Box> Trails = new List<CityLayout.Box>();

		/// <summary>
		/// The height the city's ground is leveled to, in the world - the middle of the heights the world made inside
		/// where its moat goes, so as much is raised as dug - or NaN for a plan made without the world's ground
		/// </summary>
		public float Level = float.NaN;

		/// <summary>
		/// The seed of the bumps across the farms' banks (see CityBanks.Bump), from the city's own
		/// </summary>
		public int BumpSeed;

		/// <summary>
		/// How far apart the world's heights are read for the city's height, in meters
		/// </summary>
		private const float LevelStep = 4f;

		/// <summary>
		/// Works out the middle of the world's heights across a stretch of ground, read every LevelStep
		/// </summary>
		/// <param name="area">The ground, in the city's coordinates</param>
		/// <param name="worldHeight">The world's own height at a point in the city's coordinates</param>
		/// <returns>The height</returns>
		internal static float MiddleHeight(CityLayout.Box area, System.Func<Vector2, float> worldHeight)
		{
			List<float> heights = new List<float>();
			for (float x = area.Min.x; x <= area.Max.x; x += LevelStep)
			{
				for (float z = area.Min.y; z <= area.Max.y; z += LevelStep)
				{
					heights.Add(worldHeight(new Vector2(x, z)));
				}
			}
			if (heights.Count == 0)
			{
				return(worldHeight(area.Center));
			}
			heights.Sort();
			return(heights[heights.Count / 2]);
		}

		/// <summary>
		/// How far past the farms' ground is leveled, so their fences stand on level ground, and how far past that it
		/// banks back to the world's own, in meters - FarmBlend, or farther the farther it has to climb or drop, up to
		/// FarmBankMax (see BankWidth) - less far than past the moat, so a farm's ground loads around a player standing in
		/// its middle
		/// </summary>
		internal const float FarmMargin = 2f;
		internal const float FarmBlend = 10f;
		internal const float FarmBankMax = 20f;

		/// <summary>
		/// The stone paths from the roads to the buildings' doors, each from the door to where it meets the road
		/// </summary>
		public List<KeyValuePair<Vector2, Vector2>> DoorPaths = new List<KeyValuePair<Vector2, Vector2>>();

		/// <summary>
		/// A stone path from a floor or stair at a design's edge out to the road past it (see AddEdgePaths) - where it
		/// starts, at the piece, where it ends, EdgePathInto onto the road, and how far each side of its line it reaches,
		/// as wide as the piece
		/// </summary>
		public struct EdgePath
		{
			public Vector2 From;
			public Vector2 To;
			public float Half;
		}

		/// <summary>
		/// The stone paths from the floors and stairs at the designs' edges out to the roads past them
		/// </summary>
		public List<EdgePath> EdgePaths = new List<EdgePath>();

		/// <summary>
		/// The pieces a stone path joins to a road past the edge of their design, by prefab, with half their width in
		/// meters - the 1x1 wooden floor, a meter across, and the stone and wooden stairs, two
		/// </summary>
		private static readonly Dictionary<string, float> EdgePieces = new Dictionary<string, float>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "wood_floor_1x1", 0.5f },
			{ "stone_stair", 1f },
			{ "wood_stair", 1f }
		};

		/// <summary>
		/// How far in from a design's edge on a side (see EdgeOuters) a piece's own spot can be and still be at that edge,
		/// how near its design's ground its spot has to be, how high above the ground a wall's spot can be and still bound
		/// its design's edges, how far apart the spots looked at out from it for a road are, the farthest out that's
		/// looked, and how far onto the road its path goes, in meters
		/// </summary>
		internal const float EdgeReach = 0.6f;
		internal const float EdgeGround = 0.5f;
		internal const float EdgeWallHeight = 1.5f;
		private const float EdgePathStep = 0.25f;
		internal const float EdgePathFarthest = 4.5f;
		private const float EdgePathInto = 0.5f;

		/// <summary>
		/// The farthest past a building's front its door paths look for a road, in meters
		/// </summary>
		private const float DoorPathFarthest = 8f;

		/// <summary>
		/// A square of ground a design marks to be painted dirt or paved (see CityDesigns.DirtMarker and PavedMarker) -
		/// its middle and the directions of its sides, in the city's coordinates
		/// </summary>
		public struct GroundSquare
		{
			public Vector2 Center;
			public Vector2 Right;
			public Vector2 Forward;
		}

		/// <summary>
		/// The squares of ground the city's designs mark to be painted dirt, and those they mark to be paved
		/// </summary>
		public List<GroundSquare> DirtSquares = new List<GroundSquare>();
		public List<GroundSquare> PavedSquares = new List<GroundSquare>();

		/// <summary>
		/// What the city's seed is mixed with for the random that picks which of its buildings are mirrored (see
		/// BlueprintMirror) and where the stairs up a wall without a gate stand
		/// </summary>
		private const int MirrorSalt = 0x4d1a7e05;

		/// <summary>
		/// Gets the design a piece of the walls is built from, as drawn
		/// </summary>
		/// <param name="designs">The city's designs</param>
		/// <param name="kind">What the piece is</param>
		/// <returns>The design</returns>
		internal static VillageBlueprints.Design WallDesign(CityDesigns designs, CityWalls.Kind kind)
		{
			switch (kind)
			{
				case CityWalls.Kind.Tower:
				{
					return(designs.Tower);
				}
				case CityWalls.Kind.Gate:
				{
					return(designs.Gate);
				}
				case CityWalls.Kind.Stairs:
				{
					return(designs.Stairs);
				}
				default:
				{
					return(designs.Wall);
				}
			}
		}

		/// <summary>
		/// Lays out what's inside a city's moat - its plaza, roads and buildings, and its walls around them - with its
		/// gates by the plan's GateRatings and GateWays
		/// </summary>
		/// <param name="plan">The city's plan, whose Layout and Walls are set</param>
		/// <param name="designs">The city's designs, measured</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="toLayOut">The buildings to lay out (see CityDesigns.ToLayOut), whose doors and hives are turned
		/// about on those mirrored</param>
		/// <returns>The buildings that are mirrored</returns>
		private static HashSet<CityLayout.Building> LayInside(CityPlan plan, CityDesigns designs, int seed, List<KeyValuePair<int, CityLayout.Building>> toLayOut)
		{
			System.Random random = new System.Random(seed);
			System.Func<int, int> pick = (int count) => random.Next(count);
			// Which buildings are mirrored and which side of a gateless wall's gate spot its stairs stand on, from a
			// separate random, so they leave the layout's picks as they are
			System.Random mirrors = new System.Random(seed ^ MirrorSalt);
			HashSet<CityLayout.Building> mirrored = new HashSet<CityLayout.Building>();
			foreach (KeyValuePair<int, CityLayout.Building> entry in toLayOut)
			{
				if (mirrors.Next(2) == 1)
				{
					mirrored.Add(entry.Value);
					entry.Value.Door = BlueprintMirror.Flip(entry.Value.Door);
					entry.Value.Hives = BlueprintMirror.Flip(entry.Value.Hives);
				}
			}
			bool[] stairsHigh = new bool[4];
			for (int side = 0; side < stairsHigh.Length; side++)
			{
				stairsHigh[side] = (mirrors.Next(2) == 1);
			}
			List<CityLayout.Building> buildings = toLayOut.ConvertAll((KeyValuePair<int, CityLayout.Building> entry) => entry.Value);
			plan.Layout = CityLayout.LaySmallest(designs.Plaza.Half, buildings, pick, plan.GateRatings, plan.GateWays);
			plan.Walls = CityWalls.Lay(plan.Layout, designs.WallPiece, designs.GatePiece, designs.TowerPiece, designs.StairsPiece, stairsHigh);
			CityWalls.BuildingsUpToRing(plan.Layout, plan.Walls);
			return(mirrored);
		}

		/// <summary>
		/// Works out how far a city's walls would reach, without the rest of its plan
		/// </summary>
		/// <param name="designs">The city's designs, measured</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="gateRatings">Each side's rating for a gate, with a way out only on the sides rated open</param>
		/// <returns>How far, in meters (see WallsReach)</returns>
		internal static float WallsReachOf(CityDesigns designs, int seed, int[] gateRatings)
		{
			CityPlan plan = new CityPlan { GateRatings = gateRatings };
			LayInside(plan, designs, seed, designs.ToLayOut());
			return(plan.WallsReach);
		}

		/// <summary>
		/// Works a city out from its designs and seed, and the world's ground around it
		/// </summary>
		/// <param name="designs">The city's designs, measured</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="isDoor">Checks whether a design's piece is a door</param>
		/// <param name="spacing">The spacing of a crop's plants, in meters, by its key</param>
		/// <param name="gateRatings">Each side's rating for a gate by the world's ground past it (see CityGateSides), or
		/// null to rate them all the same</param>
		/// <param name="worldHeight">The world's own height at a point in the city's coordinates, for the city's height
		/// and its farms' terraces, or null to take the world as flat</param>
		/// <param name="gateWays">Whether each side has a way out for a gate with no farm (see CityGateSides.RateWays), or
		/// null to give one to the sides rated open</param>
		/// <param name="water">The water's height - the farms' terraces take ground less than CitySites.AboveWater over it
		/// as standing that high, so a farm by the water or in it is raised out of it</param>
		/// <param name="size">How far the city may reach, or null for the usual size</param>
		/// <returns>The plan</returns>
		public static CityPlan Make(CityDesigns designs, int seed, System.Predicate<VillageBlueprints.Part> isDoor, System.Func<string, float> spacing, int[] gateRatings = null, System.Func<Vector2, float> worldHeight = null, bool[] gateWays = null, float water = float.NegativeInfinity, CitySize size = null)
		{
			CityPlan plan = new CityPlan();
			plan.Size = (size ?? CitySize.Usual);
			plan.GateRatings = gateRatings;
			plan.GateWays = gateWays;
			plan.BumpSeed = seed ^ CityBanks.BumpSalt;
			List<KeyValuePair<int, CityLayout.Building>> toLayOut = designs.ToLayOut();
			HashSet<CityLayout.Building> mirrored = LayInside(plan, designs, seed, toLayOut);
			plan.StakesFrom = CityParts.WallFace;
			plan.MoatFrom = plan.StakesFrom + StakeStrip;
			plan.MoatTo = plan.MoatFrom + MoatWidth;
			plan.Flat = plan.Walls.Line.Grow(plan.MoatFrom);
			System.Func<Vector2, float> fromLevel = null;
			System.Func<Vector2, float> dryFromLevel = null;
			if (worldHeight != null)
			{
				plan.Level = MiddleHeight(plan.Flat, worldHeight);
				float level = plan.Level;
				float driest = water + CitySites.AboveWater - level;
				fromLevel = (Vector2 point) => worldHeight(point) - level;
				dryFromLevel = (Vector2 point) => Mathf.Max(fromLevel(point), driest);
			}
			plan.Areas.Add(plan.Walls.Line.Grow(plan.MoatTo + Blend));
			plan.Areas.AddRange(BankStrips(plan.Walls.Line, plan.MoatTo));
			plan.Site = plan.Walls.Line.Grow(plan.MoatTo + BankMax);
			VillageBlueprints.Design farmhouse = designs.Farmhouse;
			Vector2 farmhouseHalf = ((farmhouse != null) ? farmhouse.Half : Vector2.zero);
			Vector2 farmhouseDoor = ((farmhouse != null) ? new Vector2(farmhouse.DoorDirection.x, farmhouse.DoorDirection.z) : new Vector2(0f, 1f));
			Vector2 apiaryHalf = ((designs.Apiary != null) ? designs.Apiary.Half : Vector2.zero);
			plan.Farms = CityFarms.Lay(plan.Walls, plan.MoatTo + CityFarms.StartPastMoat, farmhouseHalf, farmhouseDoor, apiaryHalf, spacing, CityFarms.Measure(designs), dryFromLevel, plan.Size);
			// Inside the ground the walls' Areas already take in, so they add none of their own
			plan.Landings = CityFarms.Landings(plan.Walls, plan.MoatTo + CityFarms.StartPastMoat);
			plan.Trails = CityFarms.Trails(plan.Walls, plan.MoatTo);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				CityLayout.Box area = farm.Box.Grow(FarmMargin + FarmBankMax);
				plan.Areas.Add(area);
				plan.Site = plan.Site.Union(area);
			}
			Dictionary<string, List<Item>> shared = new Dictionary<string, List<Item>>();
			// The plaza first, then the buildings and the walls
			plan.Fire = Vector3.zero;
			plan.AddDesign(designs.Plaza, Vector2.zero, plan.Layout.PlazaYaw, 0f, -1, null);
			foreach (Item item in plan.Items)
			{
				if (item.Kind == ItemKind.Piece && item.Part.IsFire)
				{
					plan.Fire = item.Position;
					break;
				}
			}
			foreach (CityLayout.Placed placed in plan.Layout.Buildings)
			{
				int index = toLayOut.FindIndex((KeyValuePair<int, CityLayout.Building> entry) => entry.Value == placed.Building);
				VillageBlueprints.Design design = designs.Buildings[toLayOut[index].Key];
				if (mirrored.Contains(placed.Building))
				{
					design = BlueprintMirror.Mirrored(design);
				}
				Building building = new Building { Design = design, Placed = placed };
				plan.Buildings.Add(building);
				plan.AddDesign(design, placed.Center, placed.Yaw, 0f, plan.Buildings.Count - 1, null);
				foreach (VillageBlueprints.Part part in design.Parts)
				{
					if (isDoor(part))
					{
						building.Doors.Add(Place(DoorwayMiddle(part), placed.Center, placed.Yaw, 0f));
					}
				}
				plan.AddDoorPaths(building);
			}
			for (int wall = 0; wall < plan.Walls.Pieces.Count; wall++)
			{
				CityWalls.Placed placed = plan.Walls.Pieces[wall];
				VillageBlueprints.Design design = WallDesign(designs, placed.Kind);
				if (placed.Mirrored)
				{
					design = BlueprintMirror.Mirrored(design);
				}
				// On its ground markers like every design, its lowest stones sunk into the ground below them
				plan.AddDesign(design, placed.Position, placed.Yaw, 0f, -1, shared, wall);
			}
			plan.AddStakes();
			plan.AddRoadLanterns();
			CityStone.Add(plan, new System.Random(seed ^ CityStone.Salt));
			CityBushes.Add(plan, new System.Random(seed ^ CityBushes.Salt));
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				plan.AddFarm(farm, farmhouse, designs.Apiary);
				plan.AddFarmPaths(farm);
				plan.AddMoatFence(farm);
			}
			if (fromLevel != null)
			{
				CityBanks.AddRocks(plan, fromLevel, new System.Random(seed ^ CityBanks.RockSalt));
			}
			return(plan);
		}

		/// <summary>
		/// The kinds of a farm's things a dirt path leads to from its stone path out
		/// </summary>
		internal static readonly CityFarms.Kind[] FarmPathKinds ={ CityFarms.Kind.Farmhouse, CityFarms.Kind.Field, CityFarms.Kind.Pen, CityFarms.Kind.Apiary, CityFarms.Kind.Windmill };

		/// <summary>
		/// How far each side of its line a farm's dirt path reaches, in meters - wide enough to take in a field's or pen's
		/// gate, which stands GateAlong off the middle of the side facing the path
		/// </summary>
		internal const float FarmPathReach = 1.5f;

		/// <summary>
		/// The farms' dirt paths, each from the middle of a thing to the nearest point of its farm's stone path
		/// </summary>
		public List<KeyValuePair<Vector2, Vector2>> FarmPaths = new List<KeyValuePair<Vector2, Vector2>>();

		/// <summary>
		/// Lays a dirt path from each of a farm's farmhouse, fields, pen, apiary and windmills directly to its stone path out
		/// </summary>
		/// <param name="farm">The farm</param>
		private void AddFarmPaths(CityFarms.Farm farm)
		{
			foreach (CityFarms.Thing thing in farm.Things)
			{
				if (System.Array.IndexOf(FarmPathKinds, thing.Kind) < 0)
				{
					continue;
				}
				FarmPaths.Add(new KeyValuePair<Vector2, Vector2>(thing.Center, CityFarms.PathEnd(farm, thing.Center)));
			}
		}

		/// <summary>
		/// Checks whether a point is on one of the farms' dirt paths, outside the fields and pens they lead to
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool OnFarmPath(Vector2 point)
		{
			return(NearFarmPath(point) && OffFieldsAndPens(point));
		}

		/// <summary>
		/// Checks whether a point is within FarmPathReach of one of the farms' dirt paths' lines, fields and pens included
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal bool NearFarmPath(Vector2 point)
		{
			foreach (KeyValuePair<Vector2, Vector2> path in FarmPaths)
			{
				if (NearSegment(point, path.Key, path.Value, FarmPathReach))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is outside the farms' fields and pens, within their fences, where their dirt paths stop
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal bool OffFieldsAndPens(Vector2 point)
		{
			foreach (CityFarms.Farm farm in Farms)
			{
				foreach (CityFarms.Thing thing in farm.Things)
				{
					if ((thing.Kind == CityFarms.Kind.Field || thing.Kind == CityFarms.Kind.Pen) && thing.Box.Grow(-FarmPlots.FenceReach * 2f).Contains(point))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Adds the pieces of a farm built along with the city - its farmhouse's and apiary's designs, its carts, its
		/// signpost and its fields' plants. Its fields' fences, its pen and its windmill are built once its pieces are up
		/// (see CityBuilder)
		/// </summary>
		/// <param name="farm">The farm</param>
		/// <param name="farmhouse">The farmhouse's design, or null</param>
		/// <param name="apiary">The apiary's design, or null</param>
		private void AddFarm(CityFarms.Farm farm, VillageBlueprints.Design farmhouse, VillageBlueprints.Design apiary)
		{
			foreach (CityFarms.Thing thing in farm.Things)
			{
				string prefab = null;
				switch (thing.Kind)
				{
					case CityFarms.Kind.Field:
						AddPlants(thing);
						break;
					case CityFarms.Kind.Farmhouse:
						if (farmhouse != null)
						{
							AddDesign(farmhouse, thing.Center, thing.Yaw, thing.Level, -1, null);
						}
						break;
					case CityFarms.Kind.Apiary:
						if (apiary != null)
						{
							AddDesign(apiary, thing.Center, thing.Yaw, thing.Level, -1, null);
						}
						break;
					case CityFarms.Kind.Cart:
						prefab = CartPrefab;
						break;
					case CityFarms.Kind.Signpost:
						prefab = SignpostPrefab;
						break;
				}
				if (prefab != null)
				{
					Items.Add(new Item { Kind = ItemKind.Prefab, Prefab = prefab, Position = new Vector3(thing.Center.x, thing.Level, thing.Center.y), Rotation = Yaw(thing.Yaw), Building = -1 });
				}
			}
		}

		/// <summary>
		/// Adds a field's plants - its columns across and rows along at its crop's spacing, around its middle, on its
		/// terrace - some growing seeds for a crop grown from seeds, the way a village's beds do (see
		/// Crops.IsSeedSpot)
		/// </summary>
		/// <param name="field">The field</param>
		internal void AddPlants(CityFarms.Thing field)
		{
			Crops.Crop crop = Crops.Find(field.Field.Crop);
			bool seeds = (crop != null && crop.SeedSapling != null);
			float startX = -(field.Field.Columns - 1) * field.Spacing / 2f;
			float startZ = -(field.Field.Rows - 1) * field.Spacing / 2f;
			for (int row = 0; row < field.Field.Rows; row++)
			{
				for (int column = 0; column < field.Field.Columns; column++)
				{
					Vector3 local = new Vector3(startX + column * field.Spacing, 0f, startZ + row * field.Spacing);
					Items.Add(new Item { Kind = ItemKind.Plant, Prefab = field.Field.Crop, Position = Place(local, field.Center, field.Yaw, field.Level), Rotation = Quaternion.identity, Building = -1, Seed = seeds && Crops.IsSeedSpot(crop, column, row), Quarter = CityFields.QuarterOfRow(row, field.Field.Rows) });
				}
			}
		}

		/// <summary>
		/// Checks whether a point is inside one of the farms' fields, within its fence, where the ground is tilled
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool InField(Vector2 point)
		{
			foreach (CityFarms.Farm farm in Farms)
			{
				foreach (CityFarms.Thing thing in farm.Things)
				{
					if (thing.Kind == CityFarms.Kind.Field && thing.Box.Grow(-FarmPlots.FenceReach * 2f).Contains(point))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out where a design's piece stands once the design is placed
		/// </summary>
		/// <param name="local">Where the piece stands in the design</param>
		/// <param name="at">Where the design's middle stands on the ground</param>
		/// <param name="yaw">How the design is turned, in degrees</param>
		/// <param name="up">How far the design is raised from its own ground</param>
		/// <returns>Where the piece stands</returns>
		internal static Vector3 Place(Vector3 local, Vector2 at, float yaw, float up)
		{
			Vector2 turned = CityLayout.Turn(new Vector2(local.x, local.z), yaw);
			return(new Vector3(at.x + turned.x, local.y + up, at.y + turned.y));
		}

		/// <summary>
		/// Works out where the middle of a design's door's doorway stands in the design - its position, moved along its
		/// width for a door whose position stands at an end of its frame, like the ashwood door (see
		/// VikingDoors.MiddleOffset), when its prefab is known
		/// </summary>
		/// <param name="door">The door piece</param>
		/// <returns>Where its doorway's middle stands in the design</returns>
		private static Vector3 DoorwayMiddle(VillageBlueprints.Part door)
		{
			if (door.Resolved == null)
			{
				return(door.Position);
			}
			return(door.Position + door.Rotation * new Vector3(VikingDoors.MiddleOffset(door.Resolved), 0f, 0f));
		}

		/// <summary>
		/// Makes the rotation of a yaw about the vertical, the way Quaternion.Euler(0, yaw, 0) does
		/// </summary>
		/// <param name="yaw">The yaw, in degrees</param>
		/// <returns>The rotation</returns>
		internal static Quaternion Yaw(float yaw)
		{
			float half = yaw * Mathf.Deg2Rad / 2f;
			return(new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half)));
		}

		/// <summary>
		/// Adds a design's pieces to the items, turning a tree's, wild plant's or training dummy's marker into it, leaving
		/// out a piece another design already put in the same spot when they share their pieces, and setting a fire on no
		/// floor on the ground, adds the squares of ground it marks to be painted dirt and paved, and notes the spots it
		/// marks to stand idle at, the beds it marks, where its training dummies stand and where its musician does (see
		/// IdleSpots, BedMarks, DummySpots and MusicianSpots)
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="at">Where its middle stands on the ground</param>
		/// <param name="yaw">How it's turned, in degrees</param>
		/// <param name="up">How far it's raised from the city's height - the height of a farm's terrace for a farm's
		/// design</param>
		/// <param name="building">The building it is, an index into Buildings, or -1</param>
		/// <param name="shared">The pieces already put where designs meet, by prefab and rounded spot, or null when the
		/// design shares none</param>
		/// <param name="wall">The piece of the walls it is, an index into Walls.Pieces, or -1</param>
		/// <returns>How many items it added</returns>
		internal int AddDesign(VillageBlueprints.Design design, Vector2 at, float yaw, float up, int building, Dictionary<string, List<Item>> shared, int wall = -1)
		{
			Quaternion turn = Yaw(yaw);
			HashSet<VillageBlueprints.Part> markers = GrowthMarkers(design.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> grown);
			ChestSigns.TakeMarkers(design.Parts, markers);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(design);
			Dictionary<VillageBlueprints.Part, int> fermenters = CityBrewing.FermentersOf(design);
			int added = 0;
			foreach (KeyValuePair<Vector3, Quaternion> dummy in DummyMarkers(design.Parts, markers))
			{
				Mark spot = new Mark { Position = Place(dummy.Key, at, yaw, up), Yaw = SignYaw(dummy.Value, yaw), Building = building, Wall = wall };
				DummySpots.Add(spot);
				Items.Add(new Item { Kind = ItemKind.Prefab, Prefab = VillageTraining.DummyPrefab, Position = spot.Position, Rotation = Yaw(spot.Yaw), Building = building });
				added++;
			}
			foreach (KeyValuePair<Vector3, Quaternion> idle in SignMarkers(design.Parts, markers, IdleSign))
			{
				IdleSpots.Add(new Mark { Position = Place(idle.Key, at, yaw, up), Yaw = SignYaw(idle.Value, yaw), Building = building, Wall = wall });
			}
			foreach (KeyValuePair<Vector3, Quaternion> bed in SignMarkers(design.Parts, markers, BedSign))
			{
				BedMarks.Add(new Mark { Position = Place(bed.Key, at, yaw, up), Yaw = SignYaw(bed.Value, yaw), Building = building, Wall = wall });
			}
			foreach (MusicMark music in MusicMarkers(design.Parts, markers))
			{
				Vector3 spot = Place(music.Position, at, yaw, up);
				Items.Add(new Item { Kind = ItemKind.Prefab, Prefab = CityMusic.PrefabName, Position = spot, Rotation = Quaternion.identity, Building = building, Music = music.Kind });
				added++;
				if (CityMusicCrowd.Needed(music.Kind) > 0)
				{
					MusicianSpots.Add(new Mark { Position = spot, Yaw = SignYaw(music.Rotation, yaw), Building = building, Wall = wall });
				}
			}
			foreach (KeyValuePair<VillageBlueprints.Part, string> growth in grown)
			{
				Vector3 spot = Place(growth.Key.Position, at, yaw, 0f);
				spot.y = up;
				if (WildPlants.TryGetValue(growth.Value, out string wild))
				{
					Items.Add(new Item { Kind = ItemKind.Wild, Position = spot, Rotation = Quaternion.identity, Building = building, Prefab = wild });
				}
				else
				{
					Items.Add(new Item { Kind = ItemKind.Tree, Position = spot, Rotation = Quaternion.identity, Building = building, Tree = growth.Value });
				}
				added++;
			}
			AddSquares(design.DirtMarkers, DirtSquares, at, yaw);
			AddSquares(design.PavedMarkers, PavedSquares, at, yaw);
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (markers.Contains(part))
				{
					continue;
				}
				Vector3 position = Place(part.Position, at, yaw, up);
				if (part.IsFire && !part.OnFloor)
				{
					position.y = up - FireSink;
				}
				Quaternion rotation = turn * part.Rotation;
				if (shared != null && !Share(shared, part, position, rotation))
				{
					continue;
				}
				chests.TryGetValue(part, out CityStock.Chest stock);
				int fermenter = (fermenters.TryGetValue(part, out int place) ? place + 1 : 0);
				Items.Add(new Item { Kind = ItemKind.Piece, Part = part, Position = position, Rotation = rotation, Building = building, Stock = stock, Fermenter = fermenter });
				added++;
			}
			AddEdgePaths(design, at, yaw);
			return(added);
		}

		/// <summary>
		/// Adds the squares of ground a design's markers mark, placed where the design stands
		/// </summary>
		/// <param name="markers">The design's dirt or paved markers (see CityDesigns.TakeGroundMarkers)</param>
		/// <param name="squares">The city's squares of that kind, added to</param>
		/// <param name="at">Where the design's middle stands on the ground</param>
		/// <param name="yaw">How it's turned, in degrees</param>
		private void AddSquares(List<VillageBlueprints.Part> markers, List<GroundSquare> squares, Vector2 at, float yaw)
		{
			foreach (VillageBlueprints.Part marker in markers)
			{
				Vector3 center = Place(marker.Position, at, yaw, 0f);
				Vector3 right = marker.Rotation * Vector3.right;
				Vector3 forward = marker.Rotation * Vector3.forward;
				squares.Add(new GroundSquare { Center = new Vector2(center.x, center.z), Right = CityLayout.Turn(new Vector2(right.x, right.z), yaw), Forward = CityLayout.Turn(new Vector2(forward.x, forward.z), yaw) });
			}
		}

		/// <summary>
		/// Adds a stone path from each 1x1 wooden floor and stone or wooden stair on a design's ground at one of its edges
		/// (see AtEdge) straight out to a road past that edge, when there's one within EdgePathFarthest, so the road and
		/// the piece meet - as wide as the piece, and only once where designs share their pieces. The 1x1 floors include
		/// those marking ground to paint dirt or pave (see CityDesigns.DirtMarker and PavedMarker), which aren't built. A
		/// plan not laid out yet, with no roads, gets none
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="at">Where its middle stands on the ground</param>
		/// <param name="yaw">How it's turned, in degrees</param>
		private void AddEdgePaths(VillageBlueprints.Design design, Vector2 at, float yaw)
		{
			if (Layout == null || Walls == null)
			{
				return;
			}
			List<VillageBlueprints.Part> parts = new List<VillageBlueprints.Part>(design.Parts);
			parts.AddRange(design.DirtMarkers);
			parts.AddRange(design.PavedMarkers);
			float[] outers = EdgeOuters(parts, design.Half);
			foreach (VillageBlueprints.Part part in parts)
			{
				float half = EdgeHalf(part.Prefab);
				if (half <= 0f)
				{
					continue;
				}
				Vector3 placed = Place(part.Position, at, yaw, 0f);
				Vector2 start = new Vector2(placed.x, placed.z);
				for (int index = 0; index < CityLayout.Sides.Length; index++)
				{
					Vector2 side = CityLayout.Sides[index];
					if (!AtEdge(part.Position, outers[index], side) || !RoadPast(start, CityLayout.Turn(side, yaw), out Vector2 end))
					{
						continue;
					}
					if (!EdgePaths.Exists((EdgePath path) => Vector2.Distance(path.From, start) <= SameSpot && Vector2.Distance(path.To, end) <= SameSpot))
					{
						EdgePaths.Add(new EdgePath { From = start, To = end, Half = half });
					}
				}
			}
		}

		/// <summary>
		/// Gets half the width of a piece a stone path joins to a road past its design's edge (see EdgePieces)
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>Half its width, in meters, or 0 for a piece no path joins</returns>
		internal static float EdgeHalf(string prefab)
		{
			return(EdgePieces.TryGetValue(prefab, out float half) ? half : 0f);
		}

		/// <summary>
		/// Finds how far out a design's edge stands on each side - the outermost spot there of the pieces a viking can't
		/// walk past on its ground: its floors and stairs on the ground, and its walls up to EdgeWallHeight above it. A
		/// roof, beam or arch overhead, and a pole, sign or lantern standing out in front, don't move the edge, so a stair
		/// under the eaves or behind a signpost is still at it. A side with none of those pieces goes by the design's
		/// footprint, VillageBlueprints.FootprintMargin in from its edge
		/// </summary>
		/// <param name="parts">The design's pieces, its ground markers included</param>
		/// <param name="half">Half the design's footprint across (x) and deep (z)</param>
		/// <returns>How far out the edge stands on each side, in meters from the design's middle, by its index into
		/// CityLayout.Sides</returns>
		internal static float[] EdgeOuters(List<VillageBlueprints.Part> parts, Vector2 half)
		{
			float[] outers = new float[CityLayout.Sides.Length];
			bool[] found = new bool[CityLayout.Sides.Length];
			foreach (VillageBlueprints.Part part in parts)
			{
				if (!BoundsEdge(part))
				{
					continue;
				}
				Vector2 spot = new Vector2(part.Position.x, part.Position.z);
				for (int index = 0; index < outers.Length; index++)
				{
					float reach = Vector2.Dot(spot, CityLayout.Sides[index]);
					if (!found[index] || reach > outers[index])
					{
						outers[index] = reach;
						found[index] = true;
					}
				}
			}
			for (int index = 0; index < outers.Length; index++)
			{
				if (!found[index])
				{
					outers[index] = Mathf.Abs(Vector2.Dot(half, CityLayout.Sides[index])) - VillageBlueprints.FootprintMargin;
				}
			}
			return(outers);
		}

		/// <summary>
		/// Checks whether a design's piece bounds its edges (see EdgeOuters) - a floor or stair on its ground, or a wall,
		/// but for a torch hung on one, up to EdgeWallHeight above it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it does</returns>
		internal static bool BoundsEdge(VillageBlueprints.Part part)
		{
			string prefab = part.Prefab;
			if ((BlueprintPlan.IsFloor(prefab) || EdgeHalf(prefab) > 0f) && Mathf.Abs(part.Position.y) <= EdgeGround)
			{
				return(true);
			}
			bool wall = (prefab.IndexOf("wall", System.StringComparison.OrdinalIgnoreCase) >= 0 && prefab.IndexOf("torch", System.StringComparison.OrdinalIgnoreCase) < 0);
			return(wall && part.Position.y >= -EdgeGround && part.Position.y <= EdgeWallHeight);
		}

		/// <summary>
		/// Checks whether a design's piece stands on its ground at one of its edges - its spot within EdgeGround of the
		/// design's ground, and within EdgeReach of how far out the design's edge stands on that side (see EdgeOuters)
		/// </summary>
		/// <param name="local">Where the piece stands in the design</param>
		/// <param name="outer">How far out the design's edge stands on that side, in meters from its middle</param>
		/// <param name="side">The side, as a direction in the design (see CityLayout.Sides)</param>
		/// <returns>True when it does</returns>
		internal static bool AtEdge(Vector3 local, float outer, Vector2 side)
		{
			return(Mathf.Abs(local.y) <= EdgeGround && Vector2.Dot(new Vector2(local.x, local.z), side) >= outer - EdgeReach);
		}

		/// <summary>
		/// Looks straight out from a piece for a road, up to EdgePathFarthest, stopping at another building's ground
		/// </summary>
		/// <param name="start">Where the piece stands</param>
		/// <param name="outward">The way out from it</param>
		/// <param name="end">Set to EdgePathInto onto the road, where its path ends</param>
		/// <returns>False when there's no road that near</returns>
		private bool RoadPast(Vector2 start, Vector2 outward, out Vector2 end)
		{
			end = start;
			for (float along = EdgePathStep; along <= EdgePathFarthest; along += EdgePathStep)
			{
				Vector2 point = start + outward * along;
				if (Layout.Buildings.Exists((CityLayout.Placed placed) => placed.Box.Contains(point) && !placed.Box.Contains(start)))
				{
					return(false);
				}
				if (OnStoneRoad(point))
				{
					end = point + outward * EdgePathInto;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Notes a piece put where designs meet, unless the same piece is there already
		/// </summary>
		/// <param name="shared">The pieces already put, by prefab and rounded spot</param>
		/// <param name="part">The piece</param>
		/// <param name="position">Where it stands</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <returns>False when it's there already</returns>
		internal static bool Share(Dictionary<string, List<Item>> shared, VillageBlueprints.Part part, Vector3 position, Quaternion rotation)
		{
			string key = part.Prefab + "@" + Mathf.RoundToInt(position.x) + "," + Mathf.RoundToInt(position.y) + "," + Mathf.RoundToInt(position.z);
			if (!shared.TryGetValue(key, out List<Item> there))
			{
				there = new List<Item>();
				shared[key] = there;
			}
			foreach (Item item in there)
			{
				if (Vector3.Distance(item.Position, position) <= SameSpot && Mathf.Abs(Quaternion.Dot(item.Rotation, rotation)) > 0.999f)
				{
					return(false);
				}
			}
			there.Add(new Item { Part = part, Position = position, Rotation = rotation });
			return(true);
		}

		/// <summary>
		/// Finds the trees and wild plants a design marks - each sign naming a tree or wild plant, and the wooden pole it
		/// stands on, under it
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="trees">Set to the pole each tree or plant grows from, or the sign when it has no pole, and what
		/// grows there - a tree's kind from TreeKinds, or a wild plant's name from WildPlants</param>
		/// <returns>The signs and poles that mark trees and plants, which aren't built</returns>
		internal static HashSet<VillageBlueprints.Part> GrowthMarkers(List<VillageBlueprints.Part> parts, out List<KeyValuePair<VillageBlueprints.Part, string>> trees)
		{
			HashSet<VillageBlueprints.Part> markers = new HashSet<VillageBlueprints.Part>();
			trees = new List<KeyValuePair<VillageBlueprints.Part, string>>();
			foreach (VillageBlueprints.Part sign in parts)
			{
				string kind = TreeKind(sign) ?? WildPlantName(sign);
				if (kind == null)
				{
					continue;
				}
				markers.Add(sign);
				VillageBlueprints.Part pole = PoleUnder(parts, sign, markers);
				trees.Add(new KeyValuePair<VillageBlueprints.Part, string>(pole ?? sign, kind));
			}
			return(markers);
		}

		/// <summary>
		/// How far across from a sign the middle of the pole it stands on can be, in meters
		/// </summary>
		private const float PoleReach = 0.8f;

		/// <summary>
		/// Finds the wooden pole a marking sign stands on - the one nearest across, under it, not already taken as a
		/// marker - and takes it as one
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="sign">The sign</param>
		/// <param name="markers">The signs and poles taken as markers, the pole added to</param>
		/// <returns>The pole, or null when the sign stands on none</returns>
		internal static VillageBlueprints.Part PoleUnder(List<VillageBlueprints.Part> parts, VillageBlueprints.Part sign, HashSet<VillageBlueprints.Part> markers)
		{
			VillageBlueprints.Part pole = null;
			foreach (VillageBlueprints.Part part in parts)
			{
				if (markers.Contains(part) || !part.Prefab.StartsWith(PolePrefab, System.StringComparison.OrdinalIgnoreCase) || part.Position.y > sign.Position.y)
				{
					continue;
				}
				float across = new Vector2(part.Position.x - sign.Position.x, part.Position.z - sign.Position.z).magnitude;
				if (across <= PoleReach && (pole == null || across < new Vector2(pole.Position.x - sign.Position.x, pole.Position.z - sign.Position.z).magnitude))
				{
					pole = part;
				}
			}
			if (pole != null)
			{
				markers.Add(pole);
			}
			return(pole);
		}

		/// <summary>
		/// Finds the training dummies a design marks - each sign reading T.W.I.G. (see DummySign) and the pole it stands
		/// on, taken as markers, which aren't built
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="markers">The signs and poles taken as markers, added to</param>
		/// <returns>Where each dummy stands in the design - at its pole's foot, or on the design's ground under its sign
		/// when it has no pole or one of a height not in PoleHeights - and its sign's rotation, whose front, where its
		/// text is, the dummy faces</returns>
		internal static List<KeyValuePair<Vector3, Quaternion>> DummyMarkers(List<VillageBlueprints.Part> parts, HashSet<VillageBlueprints.Part> markers)
		{
			return(SignMarkers(parts, markers, DummySign));
		}

		/// <summary>
		/// Finds the spots a design marks with signs reading a text on poles - each sign and the pole it stands on, taken
		/// as markers, which aren't built
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="markers">The signs and poles taken as markers, added to</param>
		/// <param name="text">The signs' text (see MarksSign)</param>
		/// <returns>Each spot in the design - its pole's foot, or the design's ground under its sign when it has no pole or
		/// one of a height not in PoleHeights - and its sign's rotation, whose front is where its text is</returns>
		internal static List<KeyValuePair<Vector3, Quaternion>> SignMarkers(List<VillageBlueprints.Part> parts, HashSet<VillageBlueprints.Part> markers, string text)
		{
			List<KeyValuePair<Vector3, Quaternion>> spots = new List<KeyValuePair<Vector3, Quaternion>>();
			foreach (VillageBlueprints.Part sign in parts)
			{
				if (markers.Contains(sign) || !MarksSign(sign, text))
				{
					continue;
				}
				spots.Add(new KeyValuePair<Vector3, Quaternion>(TakeMarker(parts, sign, markers), sign.Rotation));
			}
			return(spots);
		}

		/// <summary>
		/// Finds the spots a design marks for music to play from - each sign reading Music and a kind of music on a pole
		/// (see MusicSign), and the pole it stands on, taken as markers, which aren't built
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="markers">The signs and poles taken as markers, added to</param>
		/// <returns>Each spot in the design - its pole's foot, or the design's ground under its sign when it has no pole or
		/// one of a height not in PoleHeights - with its sign's rotation and the kind of music it names</returns>
		internal static List<MusicMark> MusicMarkers(List<VillageBlueprints.Part> parts, HashSet<VillageBlueprints.Part> markers)
		{
			List<MusicMark> spots = new List<MusicMark>();
			foreach (VillageBlueprints.Part sign in parts)
			{
				string kind = (string.Equals(sign.Prefab, SignPrefab, System.StringComparison.OrdinalIgnoreCase) ? MusicKind(sign.Text) : null);
				if (markers.Contains(sign) || kind == null)
				{
					continue;
				}
				spots.Add(new MusicMark { Position = TakeMarker(parts, sign, markers), Rotation = sign.Rotation, Kind = kind });
			}
			return(spots);
		}

		/// <summary>
		/// Takes a marking sign and the pole it stands on as markers, which aren't built, and finds the spot it marks
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="sign">The sign</param>
		/// <param name="markers">The signs and poles taken as markers, added to</param>
		/// <returns>Its pole's foot, or the design's ground under the sign when it has no pole or one of a height not in
		/// PoleHeights</returns>
		private static Vector3 TakeMarker(List<VillageBlueprints.Part> parts, VillageBlueprints.Part sign, HashSet<VillageBlueprints.Part> markers)
		{
			markers.Add(sign);
			VillageBlueprints.Part pole = PoleUnder(parts, sign, markers);
			Vector3 foot = new Vector3(sign.Position.x, 0f, sign.Position.z);
			if (pole != null)
			{
				foot = new Vector3(pole.Position.x, 0f, pole.Position.z);
				if (PoleHeights.TryGetValue(pole.Prefab, out float height))
				{
					foot.y = pole.Position.y - height / 2f;
				}
			}
			return(foot);
		}

		/// <summary>
		/// Reads the kind of music a sign's text names - Music, a colon and the kind, like "Music: Tavern", ignoring case
		/// and the spaces around each
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <returns>The kind, or null when the text doesn't name one</returns>
		internal static string MusicKind(string text)
		{
			return(AfterColon(text, MusicSign));
		}

		/// <summary>
		/// Reads what a sign's text says after its start and a colon, ignoring the start's case and the spaces around each
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <param name="start">What it starts with, like Music</param>
		/// <returns>What follows the colon, or null when the text doesn't start that way or nothing follows</returns>
		internal static string AfterColon(string text, string start)
		{
			int colon = ((text != null) ? text.IndexOf(':') : -1);
			if (colon < 0 || !string.Equals(text.Substring(0, colon).Trim(), start, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			string rest = text.Substring(colon + 1).Trim();
			return((rest.Length > 0) ? rest : null);
		}

		/// <summary>
		/// Checks whether a piece marks a training dummy - a sign reading T.W.I.G., ignoring case and the spaces around it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it does</returns>
		internal static bool MarksDummy(VillageBlueprints.Part part)
		{
			return(MarksSign(part, DummySign));
		}

		/// <summary>
		/// Checks whether a piece is a sign reading a text, ignoring case and the spaces around it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="text">The text</param>
		/// <returns>True when it is</returns>
		internal static bool MarksSign(VillageBlueprints.Part part, string text)
		{
			return(string.Equals(part.Prefab, SignPrefab, System.StringComparison.OrdinalIgnoreCase) && string.Equals(part.Text.Trim(), text, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Works out which way a sign's front, where its text is, faces once its design is placed, kept level - the way a
		/// training dummy or a viking idle at a spot a design marks faces
		/// </summary>
		/// <param name="sign">The sign's rotation in the design</param>
		/// <param name="yaw">How the design is turned, in degrees</param>
		/// <returns>The yaw, in degrees about the vertical, the way Unity measures it</returns>
		internal static float SignYaw(Quaternion sign, float yaw)
		{
			Vector3 front = sign * Vector3.forward;
			return(Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg + yaw);
		}

		/// <summary>
		/// Gets the tree a piece marks - a sign whose text names a tree
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The tree's kind, from TreeKinds, or null when it marks none</returns>
		internal static string TreeKind(VillageBlueprints.Part part)
		{
			if (!string.Equals(part.Prefab, SignPrefab, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			string text = part.Text.Trim();
			foreach (string kind in TreeKinds)
			{
				if (string.Equals(text, kind, System.StringComparison.OrdinalIgnoreCase))
				{
					return(kind);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets the wild plant a piece marks - a sign whose text names one in WildPlants, its words separated by any run
		/// of spaces
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The plant's name, as WildPlants has it, or null when it marks none</returns>
		internal static string WildPlantName(VillageBlueprints.Part part)
		{
			if (!string.Equals(part.Prefab, SignPrefab, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			string text = string.Join(" ", part.Text.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries));
			foreach (string name in WildPlants.Keys)
			{
				if (string.Equals(text, name, System.StringComparison.OrdinalIgnoreCase))
				{
					return(name);
				}
			}
			return(null);
		}

		/// <summary>
		/// Adds the stone paths from a building's doors on the side facing its road out to the road - the nearest stone
		/// road straight out from its front, up to DoorPathFarthest past it, like the walls' ring road for a building at the
		/// city's edge, or else Gap past its front
		/// </summary>
		/// <param name="building">The building, with its doors</param>
		private void AddDoorPaths(Building building)
		{
			Vector2 facing = CityLayout.Sides[building.Placed.Facing];
			Vector2 center = building.Placed.Center;
			float front = CityLayout.Reach(new CityLayout.Box { Min = building.Placed.Box.Min - center, Max = building.Placed.Box.Max - center }, building.Placed.Facing);
			foreach (Vector3 door in building.Doors)
			{
				Vector2 spot = new Vector2(door.x, door.z);
				float forward = Vector2.Dot(spot - center, facing);
				// Only the doors on the side it faces, near its front
				if (forward < front - 3f)
				{
					continue;
				}
				Vector2 end = spot + facing * (front - forward + CityLayout.Gap + EdgePathInto);
				for (float along = EdgePathStep; along <= DoorPathFarthest; along += EdgePathStep)
				{
					Vector2 point = spot + facing * (front - forward + along);
					if (OnStoneRoad(point))
					{
						end = point + facing * EdgePathInto;
						break;
					}
				}
				DoorPaths.Add(new KeyValuePair<Vector2, Vector2>(spot, end));
			}
		}

		/// <summary>
		/// Adds the sharp stakes along each side of the walls, their frames flush against the walls' outer face and their
		/// spikes pointing out - from StakeBridgeGap either side of a gate's drawbridge, and between the towers on a side
		/// with no gate - leaving out any that would stand in the walls' own stones, like a tower's jutting out past them
		/// </summary>
		private void AddStakes()
		{
			List<CityLayout.Box> stones = LowStones();
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				Vector2 axis = CityWalls.AxisOf(side);
				float line = CityLayout.Reach(Walls.Line, side);
				float? gateAt = null;
				foreach (Vector2 gate in Walls.Gates)
				{
					if (Mathf.Abs(Vector2.Dot(gate, outward) - line) < 1f)
					{
						gateAt = Vector2.Dot(gate, axis);
					}
				}
				// The prefab's spikes point back along its forward
				float yaw = CityLayout.YawToFace(new Vector2(0f, 1f), -outward);
				foreach (float at in StakeSpots(Vector2.Dot(Walls.Line.Min, axis), Vector2.Dot(Walls.Line.Max, axis), gateAt))
				{
					Vector2 back = outward * (line + StakesFrom) + axis * (at - StakeHalfWidth);
					Vector2 front = outward * (line + StakesFrom + StakeBack + StakeFront) + axis * (at + StakeHalfWidth);
					CityLayout.Box footprint = CityLayout.Box.Of(back, front);
					if (stones.Exists((CityLayout.Box stone) => stone.Overlaps(footprint)))
					{
						continue;
					}
					Vector2 spot = outward * (line + StakesFrom + StakeBack) + axis * at;
					Items.Add(new Item { Kind = ItemKind.Stake, Position = new Vector3(spot.x, 0f, spot.y), Rotation = Yaw(yaw), Building = -1 });
				}
			}
		}

		/// <summary>
		/// Works out where along a side of the walls its stakes stand, StakeSpacing apart and none past the side's
		/// corners - out from its gate's drawbridge both ways, the nearest StakeBridgeGap from it, or with no gate
		/// centered between the corners
		/// </summary>
		/// <param name="low">Where the side's low corner stands along it</param>
		/// <param name="high">Where its high corner stands</param>
		/// <param name="gate">Where its gate's opening stands along it, or null when it has none</param>
		/// <returns>Where each stake's middle stands along the side</returns>
		internal static List<float> StakeSpots(float low, float high, float? gate)
		{
			List<float> spots = new List<float>();
			float first = low + StakeHalfWidth;
			float last = high - StakeHalfWidth;
			if (gate.HasValue)
			{
				for (float at = gate.Value + StakeGateClear; at <= last; at += StakeSpacing)
				{
					spots.Add(at);
				}
				for (float at = gate.Value - StakeGateClear; at >= first; at -= StakeSpacing)
				{
					spots.Add(at);
				}
				return(spots);
			}
			if (last < first)
			{
				return(spots);
			}
			int count = Mathf.FloorToInt((last - first) / StakeSpacing) + 1;
			float start = (first + last) / 2f - (count - 1) * StakeSpacing / 2f;
			for (int i = 0; i < count; i++)
			{
				spots.Add(start + i * StakeSpacing);
			}
			return(spots);
		}

		/// <summary>
		/// Adds a farm's roundpole fence along the moat's far side, MoatFenceOut past it - out each way from MoatFenceClear
		/// beside its gate's opening, as far as the farthest of its fields and pens reaches along the walls, and no
		/// farther than the moat's far corner
		/// </summary>
		/// <param name="farm">The farm</param>
		private void AddMoatFence(CityFarms.Farm farm)
		{
			Vector2 along = CityWalls.AxisOf(farm.Side);
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (CityFarms.Thing thing in farm.Things)
			{
				if (thing.Kind != CityFarms.Kind.Field && thing.Kind != CityFarms.Kind.Pen)
				{
					continue;
				}
				low = Mathf.Min(low, Vector2.Dot(thing.Box.Min, along));
				high = Mathf.Max(high, Vector2.Dot(thing.Box.Max, along));
			}
			if (low > high)
			{
				return;
			}
			low = Mathf.Max(low, Vector2.Dot(Walls.Line.Min, along) - MoatTo);
			high = Mathf.Min(high, Vector2.Dot(Walls.Line.Max, along) + MoatTo);
			float outAt = CityLayout.Reach(Walls.Line, farm.Side) + MoatTo + MoatFenceOut;
			// The fence runs along its own x
			Quaternion rotation = Yaw(CityLayout.YawToFace(new Vector2(1f, 0f), along));
			Vector3 shift = rotation * Vector3.right * FarmPens.WoodFenceShift;
			foreach (float at in MoatFenceSpots(Vector2.Dot(farm.Gate, along), low, high))
			{
				Vector2 spot = along * at + farm.Out * outAt;
				Items.Add(new Item { Kind = ItemKind.Prefab, Prefab = FarmPens.WoodFencePrefab, Position = new Vector3(spot.x, farm.LevelAt(spot), spot.y) + shift, Rotation = rotation, Building = -1 });
			}
		}

		/// <summary>
		/// Works out where along a side of the walls the sections of a farm's fence along the moat stand - whole sections
		/// out each way from MoatFenceClear beside its gate's opening, none reaching past the farthest it goes either way
		/// </summary>
		/// <param name="gate">Where the gate's opening stands along the side</param>
		/// <param name="low">The farthest the fence reaches toward the side's low end</param>
		/// <param name="high">The farthest it reaches toward its high end</param>
		/// <returns>Where each section's middle stands along the side</returns>
		internal static List<float> MoatFenceSpots(float gate, float low, float high)
		{
			List<float> spots = new List<float>();
			float length = FarmPlots.SegmentLength;
			for (float from = gate + MoatFenceClear; from + length <= high + 0.001f; from += length)
			{
				spots.Add(from + length / 2f);
			}
			for (float from = gate - MoatFenceClear; from - length >= low - 0.001f; from -= length)
			{
				spots.Add(from - length / 2f);
			}
			return(spots);
		}

		/// <summary>
		/// Adds Dvergr pole lanterns along both sides of each gate's road, from the ring road inside the walls in to the
		/// road around the plaza (see RoadLanternSpots), RoadLanternOut past the road's edge and facing it, leaving out a
		/// spot in a building, on another road, in front of a building's entrance, near anything else the city has there or near a Dvergr
		/// lantern it already has (see
		/// RoadLanternBlocked). Each is lit at PoleLanternLight as it's built (see CityColors.Tint), as the plaza's are
		/// </summary>
		private void AddRoadLanterns()
		{
			foreach (CityLayout.Road road in Walls.Roads)
			{
				if (!road.Gate || road.Side < 0)
				{
					continue;
				}
				Vector2 direction = CityLayout.Sides[road.Side];
				Vector2 across = new Vector2(Mathf.Abs(direction.y), Mathf.Abs(direction.x));
				float from = CityLayout.Reach(Layout.PlazaRoad, road.Side) + RoadLanternEndGap;
				float to = CityLayout.Reach(Walls.RingInner, road.Side) - RoadLanternEndGap;
				foreach (int sign in new[] { 1, -1 })
				{
					Vector2 offset = across * (sign * (road.Width / 2f + RoadLanternOut));
					Quaternion rotation = Yaw(CityLayout.YawToFace(new Vector2(0f, 1f), -across * sign));
					foreach (float at in RoadLanternSpots(from, to, RoadLanternSpacing, (sign > 0) ? 0f : RoadLanternSpacing / 2f))
					{
						Vector2 spot = direction * at + offset;
						if (RoadLanternBlocked(spot, road))
						{
							continue;
						}
						Items.Add(new Item { Kind = ItemKind.Prefab, Prefab = CityColors.PoleLanternPrefab, Position = new Vector3(spot.x, RoadLanternHeight, spot.y), Rotation = rotation, Building = -1 });
					}
				}
			}
		}

		/// <summary>
		/// Works out how far out along a road its lanterns on one side stand - every spacing from a start, staggered by an
		/// offset, as far as the end
		/// </summary>
		/// <param name="from">How far out the first may stand, in meters from the city's middle</param>
		/// <param name="to">How far out the last may stand</param>
		/// <param name="spacing">How far apart they stand</param>
		/// <param name="offset">How far past the start the first stands</param>
		/// <returns>How far out each stands, nearest the middle first, or none when the road is too short</returns>
		internal static List<float> RoadLanternSpots(float from, float to, float spacing, float offset)
		{
			List<float> spots = new List<float>();
			if (spacing <= 0f)
			{
				return(spots);
			}
			for (float at = from + offset; at <= to + 0.001f; at += spacing)
			{
				spots.Add(at);
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a lantern by a gate's road can't stand at a spot - in a building's ground, on another of the
		/// city's roads, in front of a building's entrance, within RoadLanternEntranceClear of the middle of its path to a
		/// door or from a floor or stair at its edge, within RoadLanternClear of anything else the
		/// city has there, or within RoadLanternApart of a Dvergr lantern, a design's or another by the road (see
		/// IsLantern)
		/// </summary>
		/// <param name="spot">The spot, in the city's coordinates</param>
		/// <param name="road">The road it lights</param>
		/// <returns>True when it can't</returns>
		private bool RoadLanternBlocked(Vector2 spot, CityLayout.Road road)
		{
			foreach (Building building in Buildings)
			{
				if (building.Placed.Box.Grow(RoadLanternBuildingClear).Contains(spot))
				{
					return(true);
				}
			}
			foreach (CityLayout.Road other in Walls.Roads)
			{
				if (other != road && other.Box.Grow(RoadLanternOut).Contains(spot))
				{
					return(true);
				}
			}
			foreach (KeyValuePair<Vector2, Vector2> path in DoorPaths)
			{
				if (NearSegment(spot, path.Key, path.Value, RoadLanternEntranceClear))
				{
					return(true);
				}
			}
			foreach (EdgePath path in EdgePaths)
			{
				if (NearSegment(spot, path.From, path.To, Mathf.Max(RoadLanternEntranceClear, path.Half + RoadLanternClear)))
				{
					return(true);
				}
			}
			float clearSquared = RoadLanternClear * RoadLanternClear;
			float apartSquared = RoadLanternApart * RoadLanternApart;
			foreach (Item item in Items)
			{
				float distance = (new Vector2(item.Position.x, item.Position.z) - spot).sqrMagnitude;
				if (distance < clearSquared || (distance < apartSquared && IsLantern(item)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether one of the city's items is a Dvergr lantern (see LanternPrefabs) - a design's piece or one placed
		/// by a gate's road
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		internal static bool IsLantern(Item item)
		{
			string prefab = ((item.Kind == ItemKind.Piece && item.Part != null) ? item.Part.Prefab : item.Prefab);
			return(prefab != null && System.Array.IndexOf(LanternPrefabs, prefab) >= 0);
		}

		/// <summary>
		/// Lists the ground taken by the walls' stones low enough to meet a stake - each stone of the walls, gates and
		/// towers reaching below StakeHeight, seen from above
		/// </summary>
		/// <returns>The boxes they take, in the city's coordinates</returns>
		internal List<CityLayout.Box> LowStones()
		{
			List<CityLayout.Box> stones = new List<CityLayout.Box>();
			foreach (Item item in Items)
			{
				if (item.Kind != ItemKind.Piece || item.Building >= 0 || item.Part == null || !CityParts.StoneSize(item.Part.Prefab, out float length, out float height))
				{
					continue;
				}
				if (item.Position.y + height / 2f <= 0f || item.Position.y - height / 2f >= StakeHeight)
				{
					continue;
				}
				// A stone runs along its own x, so turned by a quarter it runs along the city's z
				Vector3 along = item.Rotation * Vector3.right;
				float halfX = Mathf.Abs(along.x) * length / 2f + Mathf.Abs(along.z) * CityParts.StoneThickness / 2f;
				float halfZ = Mathf.Abs(along.z) * length / 2f + Mathf.Abs(along.x) * CityParts.StoneThickness / 2f;
				stones.Add(CityLayout.Box.Around(new Vector2(item.Position.x, item.Position.z), new Vector2(halfX, halfZ)));
			}
			return(stones);
		}

		/// <summary>
		/// Checks whether a point is on the ground the city's building reaches - inside one of its Areas
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool InSite(Vector2 point)
		{
			return(Areas.Exists((CityLayout.Box area) => area.Contains(point)));
		}

		/// <summary>
		/// Checks whether a circle reaches onto the ground the city's building reaches - into one of its Areas
		/// </summary>
		/// <param name="point">The circle's middle, in the city's coordinates</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <returns>True when it does</returns>
		public bool Reaches(Vector2 point, float radius)
		{
			return(Areas.Exists((CityLayout.Box area) => area.DistanceTo(point) <= radius));
		}

		/// <summary>
		/// Lists the points the ground of the city's Areas loads around before it's built - the city's middle for its
		/// walls, since a player arriving goes there, each farm's middle, and the middle of each bank strip that reaches
		/// past LoadReach of the city's middle, brought in to within LoadReach of it
		/// </summary>
		/// <returns>The points, in the city's coordinates</returns>
		public List<Vector2> LoadPoints()
		{
			List<Vector2> points = new List<Vector2> { Vector2.zero };
			foreach (CityFarms.Farm farm in Farms)
			{
				points.Add((farm.Box.Min + farm.Box.Max) / 2f);
			}
			foreach (CityLayout.Box strip in BankStrips(Walls.Line, MoatTo))
			{
				if (!Loads(Vector2.zero, strip))
				{
					points.Add(new Vector2(Mathf.Clamp(strip.Center.x, -LoadReach, LoadReach), Mathf.Clamp(strip.Center.y, -LoadReach, LoadReach)));
				}
			}
			return(points);
		}

		/// <summary>
		/// Checks whether an area's ground all loads around a point - lying within LoadReach of it each way
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="area">The area</param>
		/// <returns>True when it does</returns>
		internal static bool Loads(Vector2 point, CityLayout.Box area)
		{
			return(area.Min.x >= point.x - LoadReach && area.Max.x <= point.x + LoadReach && area.Min.y >= point.y - LoadReach && area.Max.y <= point.y + LoadReach);
		}

		/// <summary>
		/// Gets how high the city's ground is to be at a point, from its own height - level inside the moat, dug down
		/// MoatDepth in the moat, its farms' terraces across the ground each farm levels (see CityFarms.GroundOf and
		/// CityFarms.Farm.LevelAt), level across the landing past each gate without a farm, and banking back to the
		/// ground as it was over Blend past the moat and FarmBlend past the farms' ground and landings
		/// </summary>
		/// <remarks>
		/// The bank past the moat starts at the city's height, or where the world lies lower than that, like toward the
		/// sea, at the world's height, down to no lower than the moat's floor - so the moat opens out onto lower ground
		/// rather than being walled off by ground raised only to drop away again. A farm's or landing's bank runs from
		/// its terraces back to the ground the moat's bank leaves, the nearest one's last, so the ground always meets a
		/// farm's or landing's edge at its terrace's height, and every drawbridge comes down on ground at the city's
		/// height. A farm's bank is bumped up and down across its slope (see CityBanks.Bumped), so it isn't one smooth
		/// sheet, while still starting and ending flat and staying between the heights it runs between - a landing's
		/// stays smooth, so the way in from its gate never climbs steeper than 1 in 2
		/// </remarks>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="ground">How high the ground there stands as the world made it, from the city's height</param>
		/// <param name="dug">Whether the moat is dug - false for the heightmap's own ground, which leaves the moat at the
		/// city's height for the building to dig (see InMoat)</param>
		/// <returns>How high it's to be, from the city's height</returns>
		public float GroundAt(Vector2 point, float ground, bool dug = true)
		{
			if (Flat.Contains(point))
			{
				return(0f);
			}
			if (Walls.Line.Grow(MoatTo).Contains(point))
			{
				return(dug ? -MoatDepth : 0f);
			}
			int count = Farms.Count + Landings.Count;
			System.Span<float> distances = stackalloc float[count];
			for (int i = 0; i < count; i++)
			{
				CityFarms.Farm farm = LeveledGround(i);
				distances[i] = farm.DistanceFrom(point, FarmMargin);
				if (distances[i] <= 0f)
				{
					return(farm.LevelAt(point));
				}
			}
			float start = Mathf.Clamp(ground, -MoatDepth, 0f);
			float pastMoat = Smooth(DistanceOutside(Walls.Line.Grow(MoatTo), point) / BankWidth(ground - start, Blend, BankMax));
			float height = Mathf.Lerp(start, ground, pastMoat);
			float bump = ((Farms.Count > 0) ? CityBanks.Bump(point, BumpSeed) : 0f);
			// The farthest farm's or landing's bank first, so the nearest one's has the last word
			int banked = 0;
			for (int round = 0; round < count; round++)
			{
				int farthest = -1;
				float farthestPast = 0f;
				float farthestLevel = 0f;
				for (int i = 0; i < count; i++)
				{
					if ((banked & (1 << i)) != 0)
					{
						continue;
					}
					CityFarms.Farm farm = LeveledGround(i);
					float level = farm.LevelAt(point);
					float past = Smooth(distances[i] / BankWidth(ground - level, FarmBlend, FarmBankMax));
					if (farthest < 0 || past > farthestPast)
					{
						farthest = i;
						farthestPast = past;
						farthestLevel = level;
					}
				}
				banked |= 1 << farthest;
				height = Mathf.Lerp(farthestLevel, height, CityBanks.Bumped(farthestPast, ((farthest < Farms.Count) ? bump : 0f)));
			}
			return(height);
		}

		/// <summary>
		/// Gets one of the stretches of ground outside the moat held to terraces - the farms first, then the landings
		/// </summary>
		/// <param name="index">Its index, counting the farms then the landings</param>
		/// <returns>The farm or landing</returns>
		private CityFarms.Farm LeveledGround(int index)
		{
			return((index < Farms.Count) ? Farms[index] : Landings[index - Farms.Count]);
		}

		/// <summary>
		/// Checks whether a point is in the city's moat, from its near bank to its far bank, drawbridges and all - where
		/// the building digs the ground MoatDepth down, the most the game lets the ground be dug, so no one can dig it
		/// deeper
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool InMoat(Vector2 point)
		{
			return(!Flat.Contains(point) && Walls.Line.Grow(MoatTo).Contains(point));
		}

		/// <summary>
		/// How far the ground can move up or down under a tree, rock or plant the world grew on a bank before it's cleared
		/// away, in meters
		/// </summary>
		private const float GrowthShift = 0.3f;

		/// <summary>
		/// Checks whether what the world grew at a point of the city's ground is left standing as the city is built -
		/// out past where the banks always reach, Blend past the moat and FarmBlend past the ground the farms level (see
		/// CityFarms.GroundOf), off the roads, where
		/// the ground hardly moves, so a bank that runs no farther than it has to leaves the land past it as it was
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="ground">How high the ground there stands as the world made it, from the city's height</param>
		/// <returns>True when it's left</returns>
		internal bool KeepsGrowth(Vector2 point, float ground)
		{
			if (Walls.Line.Grow(MoatTo + Blend).Contains(point) || Farms.Exists((CityFarms.Farm farm) => farm.DistanceFrom(point, FarmMargin) <= FarmBlend) || OnRoad(point))
			{
				return(false);
			}
			return(Mathf.Abs(GroundAt(point, ground) - ground) <= GrowthShift);
		}

		/// <summary>
		/// Works out how far a bank runs out to climb or drop a height - BankRun meters for each meter, no less than its
		/// least and no more than its most
		/// </summary>
		/// <param name="rise">How far it climbs or drops, in meters</param>
		/// <param name="least">The least it runs out</param>
		/// <param name="most">The most it runs out</param>
		/// <returns>How far it runs out, in meters</returns>
		internal static float BankWidth(float rise, float least, float most)
		{
			return(Mathf.Clamp(Mathf.Abs(rise) * BankRun, least, most));
		}

		/// <summary>
		/// Lays out the strips along each side of the walls where the bank past the moat runs farther than Blend, out to
		/// BankMax - each its own area, so it loads around a point of its own (see LoadPoints)
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatTo">How far past the line the moat ends</param>
		/// <returns>The strips - north, east, south and west, the north and south reaching to the corners</returns>
		internal static List<CityLayout.Box> BankStrips(CityLayout.Box line, float moatTo)
		{
			CityLayout.Box inner = line.Grow(moatTo + Blend);
			CityLayout.Box outer = line.Grow(moatTo + BankMax);
			return(new List<CityLayout.Box>
			{
				new CityLayout.Box { Min = new Vector2(outer.Min.x, inner.Max.y), Max = outer.Max },
				new CityLayout.Box { Min = new Vector2(inner.Max.x, inner.Min.y), Max = new Vector2(outer.Max.x, inner.Max.y) },
				new CityLayout.Box { Min = outer.Min, Max = new Vector2(outer.Max.x, inner.Min.y) },
				new CityLayout.Box { Min = new Vector2(outer.Min.x, inner.Min.y), Max = new Vector2(inner.Min.x, inner.Max.y) }
			});
		}

		/// <summary>
		/// How far past the moat and the ground the farms level a city in the Ashlands has no lava at all, in meters -
		/// past the landings outside its gates - and how far past them the world's lava is back in full, within the
		/// ground its Areas take in
		/// </summary>
		internal const float LavaClear = 8f;
		internal const float LavaFull = Blend;

		/// <summary>
		/// Gets how much of the world's lava a city leaves at a point - none out to LavaClear past its moat and the
		/// ground its farms level, and all of it from LavaFull on, easing from one to the other
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>The share of the lava left, from 0 to 1</returns>
		internal float LavaLeft(Vector2 point)
		{
			float distance = DistanceOutside(Walls.Line.Grow(MoatTo), point);
			foreach (CityFarms.Farm farm in Farms)
			{
				distance = Mathf.Min(distance, farm.DistanceFrom(point, FarmMargin));
			}
			return(Smooth((distance - LavaClear) / (LavaFull - LavaClear)));
		}

		/// <summary>
		/// Eases how far across a bank a point lies, so the bank starts and ends flat
		/// </summary>
		/// <param name="t">How far across it the point lies, 0 at its foot and 1 at its top, clamped to that</param>
		/// <returns>The eased fraction</returns>
		private static float Smooth(float t)
		{
			t = Mathf.Clamp01(t);
			return(t * t * (3f - 2f * t));
		}

		/// <summary>
		/// Gets how far a point lies outside a box, or 0 inside it
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		internal static float DistanceOutside(CityLayout.Box box, Vector2 point)
		{
			float dx = Mathf.Max(box.Min.x - point.x, 0f, point.x - box.Max.x);
			float dz = Mathf.Max(box.Min.y - point.y, 0f, point.y - box.Max.y);
			return(Mathf.Sqrt(dx * dx + dz * dz));
		}

		/// <summary>
		/// Checks whether a point is on one of the city's stone roads or paths - its roads (see OnStoneRoad), a path to a
		/// door, or a path from a floor or stair at a design's edge (see EdgePaths)
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool OnRoad(Vector2 point)
		{
			if (OnStoneRoad(point))
			{
				return(true);
			}
			foreach (KeyValuePair<Vector2, Vector2> path in DoorPaths)
			{
				if (NearSegment(point, path.Key, path.Value, 1f))
				{
					return(true);
				}
			}
			foreach (EdgePath path in EdgePaths)
			{
				if (NearSegment(point, path.From, path.To, path.Half))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is on one of the city's stone roads - the road around the plaza, the roads from it toward
		/// the walls, the ring road inside the walls, or a farm's path or a trail out from its gate where it runs past the
		/// walls' outer face and off the moat (see OnFarmStonePath and OnTrail) - leaving out the paths to its doors and
		/// from the designs' edges
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool OnStoneRoad(Vector2 point)
		{
			if (Layout.PlazaRoad.Contains(point) && !Layout.Plaza.Contains(point))
			{
				return(true);
			}
			if (Walls.RingOuter.Contains(point) && !Walls.RingInner.Contains(point))
			{
				return(true);
			}
			foreach (CityLayout.Road road in Walls.Roads)
			{
				if ((road.Side >= 0 || road.Lane) && road.Box.Contains(point))
				{
					return(true);
				}
			}
			return(OnFarmStonePath(point) || OnTrail(point));
		}

		/// <summary>
		/// Checks whether a point is on a farm's stone path out from its gate - its path's box starts at the walls' line,
		/// but the walls and the moat's sides and floor it crosses aren't paved, leaving the way through the gate to the
		/// gate's road
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal bool OnFarmStonePath(Vector2 point)
		{
			if (Walls.Line.Grow(StakesFrom).Contains(point) || InMoat(point))
			{
				return(false);
			}
			return(Farms.Exists((CityFarms.Farm farm) => farm.Path.Contains(point)));
		}

		/// <summary>
		/// Checks whether a point is on the stone trail out from a gate with no farm - leaving out the walls and the
		/// moat's sides and floor it crosses, as a farm's path does (see OnFarmStonePath)
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal bool OnTrail(Vector2 point)
		{
			if (Walls.Line.Grow(StakesFrom).Contains(point) || InMoat(point))
			{
				return(false);
			}
			return(Trails.Exists((CityLayout.Box trail) => trail.Contains(point)));
		}

		/// <summary>
		/// Checks whether a point is on one of the squares of ground the city's designs mark to be painted dirt
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool OnDirtSquare(Vector2 point)
		{
			return(OnAnySquare(point, DirtSquares));
		}

		/// <summary>
		/// Checks whether a point is on one of the squares of ground the city's designs mark to be paved
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		public bool OnPavedSquare(Vector2 point)
		{
			return(OnAnySquare(point, PavedSquares));
		}

		/// <summary>
		/// Checks whether a point is on one of a list of squares of ground
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="squares">The squares</param>
		/// <returns>True when it is</returns>
		private static bool OnAnySquare(Vector2 point, List<GroundSquare> squares)
		{
			float half = BlueprintPlan.FloorHalf(CityDesigns.DirtMarker);
			// Past the square's corners, it's off it whichever way it's turned
			float corner = half * half * 2f;
			foreach (GroundSquare square in squares)
			{
				if (OnSquare(point, square, half, corner))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is on a square of ground marked to be painted dirt or paved
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="square">The square</param>
		/// <param name="half">Half its width, in meters</param>
		/// <param name="corner">How far its corners are from its middle, squared</param>
		/// <returns>True when it is</returns>
		private static bool OnSquare(Vector2 point, GroundSquare square, float half, float corner)
		{
			Vector2 offset = point - square.Center;
			return(offset.sqrMagnitude <= corner && Mathf.Abs(Vector2.Dot(offset, square.Right)) <= half && Mathf.Abs(Vector2.Dot(offset, square.Forward)) <= half);
		}

		/// <summary>
		/// Marks the paint cells of a zone whose middles are on one of the dirt squares (see OnDirtSquare), checking
		/// only the cells around each square rather than every square at every cell
		/// </summary>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <returns>Whether each cell is marked, a row at a time, or null when none is</returns>
		internal bool[] MarkDirtSquares(Vector3 origin, Vector3 anchor, int half, float scale, int size)
		{
			return(MarkSquares(DirtSquares, origin, anchor, half, scale, size));
		}

		/// <summary>
		/// Marks the paint cells of a zone whose middles are on one of the paved squares (see OnPavedSquare), the way
		/// MarkDirtSquares marks the dirt squares'
		/// </summary>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <returns>Whether each cell is marked, a row at a time, or null when none is</returns>
		internal bool[] MarkPavedSquares(Vector3 origin, Vector3 anchor, int half, float scale, int size)
		{
			return(MarkSquares(PavedSquares, origin, anchor, half, scale, size));
		}

		/// <summary>
		/// Marks the paint cells of a zone whose middles are on one of a list of squares of ground, checking only the
		/// cells around each square rather than every square at every cell
		/// </summary>
		/// <param name="squares">The squares</param>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <returns>Whether each cell is marked, a row at a time, or null when none is</returns>
		private bool[] MarkSquares(List<GroundSquare> squares, Vector3 origin, Vector3 anchor, int half, float scale, int size)
		{
			float squareHalf = BlueprintPlan.FloorHalf(CityDesigns.DirtMarker);
			float corner = squareHalf * squareHalf * 2f;
			bool[] marked = null;
			foreach (GroundSquare square in squares)
			{
				// However it's turned, the square reaches no further along each direction than its sides do together
				Vector2 reach = new Vector2(squareHalf * (Mathf.Abs(square.Right.x) + Mathf.Abs(square.Forward.x)), squareHalf * (Mathf.Abs(square.Right.y) + Mathf.Abs(square.Forward.y)));
				GroundSquare on = square;
				marked = MarkCells(marked, square.Center - reach, square.Center + reach, origin, anchor, half, scale, size, (Vector2 spot) => OnSquare(spot, on, squareHalf, corner));
			}
			return(marked);
		}

		/// <summary>
		/// Marks the paint cells of a zone whose middles are within FarmPathReach of one of the farms' dirt paths' lines
		/// (see NearFarmPath), checking only the cells around each path rather than every path at every cell
		/// </summary>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down (see Heightmap.WorldToVertexMask)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <returns>Whether each cell is marked, a row at a time, or null when none is</returns>
		internal bool[] MarkFarmPaths(Vector3 origin, Vector3 anchor, int half, float scale, int size)
		{
			Vector2 reach = new Vector2(FarmPathReach, FarmPathReach);
			bool[] marked = null;
			foreach (KeyValuePair<Vector2, Vector2> path in FarmPaths)
			{
				KeyValuePair<Vector2, Vector2> on = path;
				marked = MarkCells(marked, Vector2.Min(path.Key, path.Value) - reach, Vector2.Max(path.Key, path.Value) + reach, origin, anchor, half, scale, size, (Vector2 spot) => NearSegment(spot, on.Key, on.Value, FarmPathReach));
			}
			return(marked);
		}

		/// <summary>
		/// Marks the paint cells of a zone around a box that pass a check - the cells whose middles lie in the box with
		/// a cell to spare each way, so float rounding between the box and the cells' spots can't leave one out, each
		/// checked at its spot (see CellSpot)
		/// </summary>
		/// <param name="marked">The cells marked so far, or null when none is</param>
		/// <param name="min">The box's lowest corner, in the city's coordinates</param>
		/// <param name="max">Its highest corner</param>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <param name="check">Checks a cell's spot</param>
		/// <returns>The cells marked, made when the first is, or null when none is</returns>
		private static bool[] MarkCells(bool[] marked, Vector2 min, Vector2 max, Vector3 origin, Vector3 anchor, int half, float scale, int size, System.Predicate<Vector2> check)
		{
			if (!GroundRules.MaskCellSpan(anchor.x + min.x - scale, anchor.x + max.x + scale, origin.x, half, scale, size, out int west, out int east) || !GroundRules.MaskCellSpan(anchor.z + min.y - scale, anchor.z + max.y + scale, origin.z, half, scale, size, out int south, out int north))
			{
				return(marked);
			}
			for (int i = south; i <= north; i++)
			{
				for (int j = west; j <= east; j++)
				{
					if (check(CellSpot(origin, anchor, half, scale, i, j)))
					{
						marked = (marked ?? new bool[size * size]);
						marked[i * size + j] = true;
					}
				}
			}
			return(marked);
		}

		/// <summary>
		/// Gets the middle of a zone's paint cell in the city's coordinates (see GroundRules.MaskCellOffset)
		/// </summary>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="half">Half the zone's paint width, rounded down</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="row">The cell's row</param>
		/// <param name="column">The cell's column</param>
		/// <returns>The spot</returns>
		internal static Vector2 CellSpot(Vector3 origin, Vector3 anchor, int half, float scale, int row, int column)
		{
			Vector3 cell = origin + new Vector3(GroundRules.MaskCellOffset(column, half, scale), 0f, GroundRules.MaskCellOffset(row, half, scale));
			return(new Vector2(cell.x - anchor.x, cell.z - anchor.z));
		}

		/// <summary>
		/// Checks whether a point is within a distance of a line between two points
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="a">One end of the line</param>
		/// <param name="b">The other end</param>
		/// <param name="reach">The distance, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool NearSegment(Vector2 point, Vector2 a, Vector2 b, float reach)
		{
			Vector2 along = b - a;
			float length = along.sqrMagnitude;
			float t = ((length > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(point - a, along) / length) : 0f);
			return((a + along * t - point).sqrMagnitude <= reach * reach);
		}
	}
}
