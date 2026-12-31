using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out harbor buildings for the vv_tryharbor command - one alone as it's drawn, two joined by a bridge, the
	/// second turned so the side its bridge joins faces the first's (see HarborDeck), or several on a harbor's grid with
	/// bridges between them all (see HarborPlot)
	/// </summary>
	/// <remarks>
	/// Heights count from the decks' tops. The first building's first beam is at x and z 0, or on the grid, its low tile is
	/// where it's put
	/// </remarks>
	internal class HarborTryLayout
	{
		/// <summary>
		/// How many tiles the bridge between the buildings has, and how many the start of a bridge at each other marked
		/// place does
		/// </summary>
		internal const int BridgeTiles = 3;
		private const int StartTiles = 1;

		/// <summary>
		/// The marble pillar's prefab, Dvergr Build Pieces' copy of it, and how far below its middle it ends, in meters
		/// </summary>
		internal const string PillarPrefab = "blackmarble_column_3";
		private const string PillarCopy = "DvergrMarbleColumnTall";
		internal const float HalfPillar = 4f;

		/// <summary>
		/// How far past the middles of a building's outer pieces, and around a pillar's, the ground is raised level, and
		/// how far up the pillars it comes, in meters
		/// </summary>
		private const float MoundRadius = 2.5f;
		private const float MoundOver = 0.5f;

		/// <summary>
		/// How far around the middles of a layout's outer pieces nothing else's middle can be, in meters - half as thick as
		/// a large pole, so the poles at two buildings' corners never stand in the same spot
		/// </summary>
		private const float Clearance = 0.4f;

		/// <summary>
		/// The side of the squares the pieces take as the boats' lanes are looked for, and how far a large beam reaches from
		/// its middle there, in meters. The squares divide both a tile and HarborPlot.Overhang evenly, so a lane left as the
		/// bridges are planned is found here too
		/// </summary>
		private const float LaneCell = 0.4f;
		private const float LaneBeam = 2.5f;

		/// <summary>
		/// How far toward its stern a boat's lane has to leave for the boat to be turned around, in meters
		/// </summary>
		private const float BowTurn = 1f;

		/// <summary>
		/// A boat to moor - the boat its sign names, where its sign stood moved out to the deck's edge, the way out from
		/// the deck there, and which way along the edge its bow points
		/// </summary>
		internal struct Berth
		{
			public string Boat;
			public Vector3 Edge;
			public Vector3 Outward;
			public Vector3 Bow;
		}

		/// <summary>
		/// The pieces to build, the boats', fishing spots', perches' and bridges' signs and their poles left out
		/// </summary>
		public readonly List<VillageBlueprints.Part> Parts = new List<VillageBlueprints.Part>();

		/// <summary>
		/// The middle of each marble pillar's foot
		/// </summary>
		public readonly List<Vector3> Feet = new List<Vector3>();

		public readonly List<Berth> Berths = new List<Berth>();

		/// <summary>
		/// A fishing spot a sign marks (see FishingSpots) - where the Fisher stands on the deck, and the way out from it
		/// </summary>
		internal struct FishingSpot
		{
			public Vector3 Stand;
			public Vector3 Outward;
		}

		public readonly List<FishingSpot> Fishing = new List<FishingSpot>();

		/// <summary>
		/// The perches of the Valkyrie Roosts and where their valkyries come down for their riders, as their signs mark
		/// them (see HarborPerches)
		/// </summary>
		public readonly List<DeckSpots.Spot> Perches = new List<DeckSpots.Spot>();
		public readonly List<DeckSpots.Spot> Landings = new List<DeckSpots.Spot>();

		/// <summary>
		/// The water a boat lies in at its berth - the corners of its box and how deep it has to be, in meters
		/// </summary>
		internal struct Hull
		{
			public Vector3 Min;
			public Vector3 Max;
			public float Draft;
		}

		/// <summary>
		/// The boats' water, in the order of Berths, filled in by the command, which knows the boats' sizes, so a shore is
		/// found with room for them (see HarborSite)
		/// </summary>
		public readonly List<Hull> Moored = new List<Hull>();

		/// <summary>
		/// The corners of the box the middles of the pieces lie in
		/// </summary>
		public Vector3 Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		public Vector3 Max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

		/// <summary>
		/// How far along z the deck reaches in a building with stairs down to land (see HarborStairs), what's past it
		/// standing on the shore - or float.MaxValue when the whole layout stands in the water
		/// </summary>
		public float Shore = float.MaxValue;

		/// <summary>
		/// The box the middles of the pieces of a building or a tile of a bridge lie in, and how high its lowest marble
		/// pillar's foot is, or null when it has no pillars
		/// </summary>
		internal struct Box
		{
			public Vector3 Min;
			public Vector3 Max;
			public float? Foot;
		}

		/// <summary>
		/// The box of each building and tile of a bridge that stands in the water, up to the shore, and of the part past
		/// the shore, when there is one. What's between them can be anything, so a harbor with room between its buildings
		/// fits a shore that isn't a line
		/// </summary>
		public readonly List<Box> InWater = new List<Box>();
		public readonly List<Box> OnLand = new List<Box>();

		/// <summary>
		/// Lays out two buildings with the bridge between them - joining the first place each marks for one, or the middle
		/// of a side of one that marks none - and the start of a bridge at each other place marked. The first is turned so
		/// any stairs down to land come down along z
		/// </summary>
		/// <param name="first">The pieces of the first building, as its blueprint has them</param>
		/// <param name="second">The pieces of the second</param>
		/// <param name="tile">The pieces of a tile of the bridge</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		/// <returns>The layout, or null when a blueprint has none of the large beams that hold a deck up</returns>
		internal static HarborTryLayout Make(List<VillageBlueprints.Part> first, List<VillageBlueprints.Part> second, List<VillageBlueprints.Part> tile, System.Func<string, bool> isBoat)
		{
			HarborDeck firstDeck = HarborDeck.Find(first);
			HarborDeck secondDeck = HarborDeck.Find(second);
			HarborDeck tileDeck = HarborDeck.Find(tile);
			if (firstDeck == null || secondDeck == null || tileDeck == null)
			{
				return(null);
			}
			HarborTryLayout layout = new HarborTryLayout();
			Vector3 corner = new Vector3(firstDeck.Low.x, firstDeck.Top, firstDeck.Low.z);
			List<VillageBlueprints.Part> firstPlaced = layout.AddFirst(firstDeck, corner, out Quaternion firstTurn);
			List<HarborDeck.Joint> firstJoints = Placed(firstDeck, Vector3.right, corner, firstTurn, Vector3.zero);
			HarborDeck.Joint from = firstJoints[0];
			HarborDeck.Joint to = ((secondDeck.Joints.Count > 0) ? secondDeck.Joints[0] : secondDeck.MiddleOf(Vector3.left));
			Quaternion turn = Turn(to.Outward, -from.Outward);
			Vector3 far = from.Spot + from.Outward * (BridgeTiles * HarborDeck.Tile);
			List<VillageBlueprints.Part> secondPlaced = layout.Add(secondDeck.Parts, to.Spot, turn, far);
			List<HarborDeck.Joint> secondJoints = Placed(secondDeck, Vector3.left, to.Spot, turn, far);
			layout.AddBridge(tileDeck, from, BridgeTiles);
			for (int i = 1; i < firstJoints.Count; i++)
			{
				layout.AddBridge(tileDeck, firstJoints[i], StartTiles);
			}
			for (int i = 1; i < secondJoints.Count; i++)
			{
				layout.AddBridge(tileDeck, secondJoints[i], StartTiles);
			}
			layout.TakeBoats(firstPlaced, isBoat);
			layout.TakeBoats(secondPlaced, isBoat);
			return(layout);
		}

		/// <summary>
		/// Lays out one building with the start of a bridge at each place it marks for one, turned so any stairs down to
		/// land come down along z. One that marks none gets the start of one at the middle of each side, but for a side
		/// with stairs down to land or a boat
		/// </summary>
		/// <param name="building">The pieces of the building, as its blueprint has them</param>
		/// <param name="tile">The pieces of a tile of the bridge, or null to start no bridges</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		/// <returns>The layout, or null when a blueprint has none of the large beams that hold a deck up</returns>
		internal static HarborTryLayout Alone(List<VillageBlueprints.Part> building, List<VillageBlueprints.Part> tile, System.Func<string, bool> isBoat)
		{
			HarborDeck deck = HarborDeck.Find(building);
			HarborDeck tileDeck = ((tile != null) ? HarborDeck.Find(tile) : null);
			if (deck == null || (tile != null && tileDeck == null))
			{
				return(null);
			}
			HarborTryLayout layout = new HarborTryLayout();
			Vector3 corner = new Vector3(deck.Low.x, deck.Top, deck.Low.z);
			List<VillageBlueprints.Part> placed = layout.AddFirst(deck, corner, out Quaternion turn);
			layout.TakeBoats(placed, isBoat);
			if (tileDeck == null)
			{
				return(layout);
			}
			List<HarborStairs> stairs = HarborStairs.Find(placed);
			foreach (HarborDeck.Joint joint in deck.Connections)
			{
				Vector3 outward = turn * joint.Outward;
				if (deck.Joints.Count > 0 || !(stairs.Exists((HarborStairs stair) => SameWay(stair.Outward, outward)) || layout.Berths.Exists((Berth berth) => SameWay(berth.Outward, outward))))
				{
					layout.AddBridge(tileDeck, new HarborDeck.Joint { Spot = turn * (joint.Spot - corner), Outward = outward }, StartTiles);
				}
			}
			return(layout);
		}

		/// <summary>
		/// Adds the first building, turned so any stairs down to land come down along z, and notes where its deck ends
		/// there
		/// </summary>
		/// <param name="deck">The building's deck</param>
		/// <param name="corner">The spot in the blueprint that goes at the layout's 0</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>The pieces added</returns>
		private List<VillageBlueprints.Part> AddFirst(HarborDeck deck, Vector3 corner, out Quaternion turn)
		{
			List<HarborStairs> stairs = HarborStairs.Find(deck.Parts);
			turn = ((stairs.Count > 0) ? Turn(stairs[0].Outward, Vector3.forward) : Quaternion.identity);
			List<VillageBlueprints.Part> placed = Add(deck.Parts, corner, turn, Vector3.zero);
			if (stairs.Count > 0)
			{
				SplitAtShore(placed);
			}
			return(placed);
		}

		/// <summary>
		/// Notes where the deck of the building with stairs down to land ends, the last one added, and which part of it is
		/// past the shore
		/// </summary>
		/// <param name="placed">Its pieces</param>
		private void SplitAtShore(List<VillageBlueprints.Part> placed)
		{
			Shore = HarborDeck.Edge(placed, Vector3.forward, 0f);
			Box water = InWater[InWater.Count - 1];
			if (water.Max.z > Shore)
			{
				Box land = water;
				land.Min.z = Shore;
				OnLand.Add(land);
				water.Max.z = Shore;
				InWater[InWater.Count - 1] = water;
			}
		}

		/// <summary>
		/// Lays out several buildings on a harbor's grid with the bridges that join them all (see HarborBridges). The first
		/// has to be turned so any stairs down to land come down along z
		/// </summary>
		/// <param name="plots">The buildings, the first the one the rest are reached from</param>
		/// <param name="tile">The pieces of a tile of a bridge</param>
		/// <param name="crossroads">The pieces of a crossroads, a tile on pillars where bridges meet</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		/// <param name="bridges">Set to the bridges' plan</param>
		/// <returns>The layout, or null when the tiles have none of the large beams that hold a deck up</returns>
		internal static HarborTryLayout Joined(List<HarborPlot> plots, List<VillageBlueprints.Part> tile, List<VillageBlueprints.Part> crossroads, System.Func<string, bool> isBoat, out HarborBridges bridges)
		{
			bridges = null;
			HarborDeck tileDeck = HarborDeck.Find(tile);
			HarborDeck crossDeck = HarborDeck.Find(crossroads);
			if (tileDeck == null || crossDeck == null)
			{
				return(null);
			}
			HarborTryLayout layout = new HarborTryLayout();
			List<List<VillageBlueprints.Part>> placed = new List<List<VillageBlueprints.Part>>();
			foreach (HarborPlot plot in plots)
			{
				placed.Add(layout.Add(plot.Deck.Parts, plot.Pivot, plot.Turn, plot.Spot));
				if (placed.Count == 1 && HarborStairs.Find(plot.Deck.Parts).Count > 0)
				{
					layout.SplitAtShore(placed[0]);
				}
			}
			bridges = HarborPlot.Bridges(plots);
			foreach (HarborBridges.Tile spot in bridges.Tiles)
			{
				Vector3 way = HarborPlot.WayOf(spot.Way);
				Vector3 middle = new Vector3(spot.Spot.x + 0.5f, 0f, spot.Spot.y + 0.5f) * HarborDeck.Tile;
				layout.AddBridge((spot.Post ? crossDeck : tileDeck), new HarborDeck.Joint { Spot = middle - way * (HarborDeck.Tile / 2f), Outward = way }, 1);
			}
			foreach (List<VillageBlueprints.Part> building in placed)
			{
				layout.TakeBoats(building, isBoat);
			}
			return(layout);
		}

		/// <summary>
		/// Finds the lanes of the layout's boats out to open water, between the pieces themselves
		/// </summary>
		/// <param name="room">Gives how much water a boat a sign names needs, out from the deck by x and along it either
		/// way by y</param>
		/// <param name="deep">Whether the water is deep enough for the boats at a spot in the layout</param>
		/// <returns>The lanes, a berth's number being its place in Berths</returns>
		internal HarborLanes Lanes(System.Func<string, Vector2?> room, System.Predicate<Vector3> deep)
		{
			HashSet<Vector2Int> solid = new HashSet<Vector2Int>();
			foreach (VillageBlueprints.Part part in Parts)
			{
				Vector3 along = (HarborDeck.IsLargeBeam(part) ? part.Rotation * Vector3.right : Vector3.zero);
				for (float reach = -LaneBeam; reach <= LaneBeam; reach += LaneCell / 2f)
				{
					Vector3 spot = part.Position + along * reach;
					solid.Add(new Vector2Int(Mathf.FloorToInt(spot.x / LaneCell), Mathf.FloorToInt(spot.z / LaneCell)));
				}
			}
			List<HarborLanes.Berth> berths = Berths.ConvertAll((Berth berth) => HarborLanes.BerthAt(berth.Boat, berth.Edge, berth.Outward, room(berth.Boat).Value));
			return(new HarborLanes(LaneCell, solid, berths, (Vector2 at) => at.y < Shore && deep(new Vector3(at.x, 0f, at.y))));
		}

		/// <summary>
		/// Works out how much water the layout takes up, with its boats (see Moored)
		/// </summary>
		/// <returns>How far it reaches along the shore, by x, and out from it, by y, in meters</returns>
		internal Vector2 Room()
		{
			Corners(out Vector3 low, out Vector3 high);
			return(new Vector2(high.x - low.x, high.z - low.z));
		}

		/// <summary>
		/// Finds the middle of the water the layout takes up, with its boats
		/// </summary>
		/// <returns>The spot in the layout</returns>
		internal Vector3 Middle()
		{
			Corners(out Vector3 low, out Vector3 high);
			return(new Vector3((low.x + high.x) / 2f, 0f, (low.z + high.z) / 2f));
		}

		/// <summary>
		/// Finds the corners of the water the layout takes up, with its boats, up to the shore
		/// </summary>
		/// <param name="low">Set to the low corner</param>
		/// <param name="high">Set to the high corner</param>
		private void Corners(out Vector3 low, out Vector3 high)
		{
			low = Min;
			high = Max;
			foreach (Hull hull in Moored)
			{
				low = Vector3.Min(low, hull.Min);
				high = Vector3.Max(high, hull.Max);
			}
			high.z = Mathf.Min(high.z, Shore);
		}

		/// <summary>
		/// Finds how deep the water has to be for the boat that lies deepest in it
		/// </summary>
		/// <returns>How deep, in meters, 0 with no boats</returns>
		internal float Deepest()
		{
			float deepest = 0f;
			foreach (Hull hull in Moored)
			{
				deepest = Mathf.Max(deepest, hull.Draft);
			}
			return(deepest);
		}

		/// <summary>
		/// Lists the corners of the buildings and bridges in the water and of the boats' water, those farthest from a spot
		/// first, for turning down a place on land after looking at as little of it as possible
		/// </summary>
		/// <param name="from">The spot in the layout</param>
		/// <returns>Each corner, with how deep the water has to be there, in meters</returns>
		internal List<KeyValuePair<Vector3, float>> Probes(Vector3 from)
		{
			List<KeyValuePair<Vector3, float>> probes = new List<KeyValuePair<Vector3, float>>();
			void Add(Vector3 low, Vector3 high, float depth)
			{
				foreach (Vector3 corner in new[] { new Vector3(low.x, 0f, low.z), new Vector3(high.x, 0f, low.z), new Vector3(low.x, 0f, high.z), new Vector3(high.x, 0f, high.z) })
				{
					probes.Add(new KeyValuePair<Vector3, float>(corner, depth));
				}
			}
			foreach (Hull hull in Moored)
			{
				Add(hull.Min, hull.Max, hull.Draft);
			}
			foreach (Box box in InWater)
			{
				Add(box.Min, box.Max, 0f);
			}
			from.y = 0f;
			probes.Sort((KeyValuePair<Vector3, float> a, KeyValuePair<Vector3, float> b) => (b.Key - from).sqrMagnitude.CompareTo((a.Key - from).sqrMagnitude));
			return(probes);
		}

		/// <summary>
		/// Finds the ground from the shore to the end of the way inland past the layout's stairs (see HarborLanding), as
		/// wide as that is
		/// </summary>
		/// <returns>Its box, or null when the layout has no stairs down to land</returns>
		internal Box? Landing()
		{
			List<HarborStairs> stairs = HarborStairs.Find(Parts);
			if (stairs.Count == 0)
			{
				return(null);
			}
			float middle = 0f;
			float end = float.MinValue;
			foreach (HarborStairs stair in stairs)
			{
				middle += stair.Next.x / stairs.Count;
				end = Mathf.Max(end, stair.Next.z - HarborStairs.HalfRun);
			}
			return(new Box { Min = new Vector3(middle - HarborLanding.HalfWidth, 0f, Shore), Max = new Vector3(middle + HarborLanding.HalfWidth, 0f, end + HarborLanding.Inland) });
		}

		/// <summary>
		/// Turns each boat along its deck so its bow points the way its lane leaves
		/// </summary>
		/// <param name="lanes">The boats' lanes</param>
		internal void PointBows(HarborLanes lanes)
		{
			for (int i = 0; i < Berths.Count; i++)
			{
				Berth berth = Berths[i];
				Vector2 way = lanes.WayOut(i);
				if (berth.Bow.x * way.x + berth.Bow.z * way.y < -BowTurn)
				{
					berth.Bow = -berth.Bow;
					Berths[i] = berth;
				}
			}
		}

		/// <summary>
		/// Checks whether two ways out from a deck leave by the same side
		/// </summary>
		/// <param name="first">One way, level and 1 long</param>
		/// <param name="second">The other</param>
		/// <returns>True when they do</returns>
		private static bool SameWay(Vector3 first, Vector3 second)
		{
			return(Vector3.Dot(first, second) > 0.75f);
		}

		/// <summary>
		/// Carries the layout's stairs on down into the ground, each on its pillar (see HarborStairs). The box of Min and
		/// Max stays as it is
		/// </summary>
		/// <param name="ground">Gives the ground's height at a spot in the layout, or null where it isn't known</param>
		/// <param name="added">The stairs and pillars added to the layout</param>
		/// <returns>Null once the ground covers them all, or the spot where one had to stop before it did, with nothing
		/// added to the layout</returns>
		internal Vector3? CarryStairsOn(System.Func<Vector3, float?> ground, out List<VillageBlueprints.Part> added)
		{
			Vector3? stopped = StairsDown(ground, out added);
			if (stopped != null)
			{
				return(stopped);
			}
			Parts.AddRange(added);
			foreach (VillageBlueprints.Part pillar in added.FindAll(IsPillar))
			{
				Feet.Add(Foot(pillar));
			}
			return(null);
		}

		/// <summary>
		/// Works out the stairs and pillars that carry the layout's stairs on down into the ground, leaving the layout as
		/// it is
		/// </summary>
		/// <param name="ground">Gives the ground's height at a spot in the layout, or null where it isn't known</param>
		/// <param name="added">The stairs and pillars</param>
		/// <returns>Null when the ground covers them all in the end, or the spot where one had to stop before it did</returns>
		internal Vector3? StairsDown(System.Func<Vector3, float?> ground, out List<VillageBlueprints.Part> added)
		{
			added = new List<VillageBlueprints.Part>();
			foreach (HarborStairs stairs in HarborStairs.Find(Parts))
			{
				Vector3? stopped = stairs.CarryOn(ground, added);
				if (stopped != null)
				{
					return(stopped);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a piece is a tall marble pillar, the game's or Dvergr Build Pieces' copy
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsPillar(VillageBlueprints.Part part)
		{
			return(part.Prefab == PillarPrefab || part.Prefab == PillarCopy);
		}

		/// <summary>
		/// Finds the middle of a pillar's foot
		/// </summary>
		/// <param name="pillar">The pillar</param>
		/// <returns>The spot</returns>
		private static Vector3 Foot(VillageBlueprints.Part pillar)
		{
			return(pillar.Position - Vector3.up * HalfPillar);
		}

		/// <summary>
		/// Works out the ground to raise under the layout - level under each whole building that stands on pillars in the
		/// water, up to the foot of its lowest one, and higher around each pillar that ends higher, like those under stairs
		/// down to land. Under a bridge with no pillars it stays as it is
		/// </summary>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>The mounds</returns>
		internal List<RaisedGround.Mound> Mounds(Vector3 origin, Quaternion turn)
		{
			List<RaisedGround.Mound> mounds = new List<RaisedGround.Mound>();
			Vector3 along = turn * Vector3.right;
			foreach (Box box in InWater)
			{
				if (box.Foot != null)
				{
					Vector3 center = origin + turn * ((box.Min + box.Max) / 2f);
					mounds.Add(new RaisedGround.Mound { Center = center, Along = along, Half = new Vector2(box.Max.x - box.Min.x, box.Max.z - box.Min.z) / 2f, Radius = MoundRadius, Height = origin.y + box.Foot.Value + MoundOver });
				}
			}
			foreach (Vector3 foot in Feet)
			{
				Vector3 spot = origin + turn * foot;
				mounds.Add(new RaisedGround.Mound { Center = spot, Along = along, Radius = MoundRadius, Height = spot.y + MoundOver });
			}
			return(mounds);
		}

		/// <summary>
		/// Lists where bridges join a building once it's placed
		/// </summary>
		/// <param name="deck">The building's deck</param>
		/// <param name="side">The side whose middle one joins when the building marks no places</param>
		/// <param name="pivot">The spot in the blueprint it's placed by</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="spot">Where the pivot goes</param>
		/// <returns>The places, at least one</returns>
		private static List<HarborDeck.Joint> Placed(HarborDeck deck, Vector3 side, Vector3 pivot, Quaternion turn, Vector3 spot)
		{
			List<HarborDeck.Joint> joints = ((deck.Joints.Count > 0) ? deck.Joints : new List<HarborDeck.Joint> { deck.MiddleOf(side) });
			return(joints.ConvertAll((HarborDeck.Joint joint) => new HarborDeck.Joint { Spot = spot + turn * (joint.Spot - pivot), Outward = turn * joint.Outward }));
		}

		/// <summary>
		/// Works out the turn about the vertical that points one way another
		/// </summary>
		/// <param name="from">The way, level</param>
		/// <param name="to">The way it ends up pointing, level</param>
		/// <returns>The turn</returns>
		internal static Quaternion Turn(Vector3 from, Vector3 to)
		{
			float half = (Mathf.Atan2(to.x, to.z) - Mathf.Atan2(from.x, from.z)) / 2f;
			return(new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half)));
		}

		/// <summary>
		/// Checks whether something stands where part of a layout goes, seen from above
		/// </summary>
		/// <param name="point">Where it stands</param>
		/// <param name="origin">Where the layout goes</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="min">The part's low corner in the layout</param>
		/// <param name="max">Its high corner</param>
		/// <returns>True when it does</returns>
		internal static bool Covers(Vector3 point, Vector3 origin, Quaternion turn, Vector3 min, Vector3 max)
		{
			float x = Vector3.Dot(point - origin, turn * Vector3.right);
			float z = Vector3.Dot(point - origin, turn * Vector3.forward);
			return(x >= min.x - Clearance && x <= max.x + Clearance && z >= min.z - Clearance && z <= max.z + Clearance);
		}

		/// <summary>
		/// Finds the way nearest to another that a player can turn a piece to as they build (see VillageLayout.BuildStep),
		/// so what they build on the decks lines up with them
		/// </summary>
		/// <param name="way">The way</param>
		/// <returns>The nearest, level and 1 long - along z for one pointing up or down</returns>
		internal static Vector3 HammerWay(Vector3 way)
		{
			float yaw = Mathf.Round(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg / VillageLayout.BuildStep) * VillageLayout.BuildStep * Mathf.Deg2Rad;
			return(new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)));
		}

		/// <summary>
		/// Adds tiles of a bridge leaving a place on a deck, turned so the beams under its planks run along it
		/// </summary>
		/// <param name="tile">A tile</param>
		/// <param name="joint">The place</param>
		/// <param name="count">How many tiles</param>
		private void AddBridge(HarborDeck tile, HarborDeck.Joint joint, int count)
		{
			HarborDeck.Joint start = tile.MiddleOf(-tile.Along);
			Quaternion turn = Turn(start.Outward, -joint.Outward);
			for (int i = 0; i < count; i++)
			{
				Add(tile.Parts, start.Spot, turn, joint.Spot + joint.Outward * (i * HarborDeck.Tile));
			}
		}

		/// <summary>
		/// Adds a blueprint's pieces
		/// </summary>
		/// <param name="parts">The blueprint's pieces</param>
		/// <param name="pivot">The spot in the blueprint they're placed by</param>
		/// <param name="turn">How they're turned around it</param>
		/// <param name="spot">Where it goes</param>
		/// <returns>The pieces added</returns>
		private List<VillageBlueprints.Part> Add(List<VillageBlueprints.Part> parts, Vector3 pivot, Quaternion turn, Vector3 spot)
		{
			List<VillageBlueprints.Part> added = new List<VillageBlueprints.Part>();
			Box box = new Box { Min = Vector3.one * float.MaxValue, Max = Vector3.one * float.MinValue };
			foreach (VillageBlueprints.Part part in parts)
			{
				Vector3 position = spot + turn * (part.Position - pivot);
				VillageBlueprints.Part placed = new VillageBlueprints.Part { Prefab = part.Prefab, Position = position, Rotation = turn * part.Rotation, Text = part.Text };
				added.Add(placed);
				box.Min = Vector3.Min(box.Min, position);
				box.Max = Vector3.Max(box.Max, position);
				if (IsPillar(placed))
				{
					Vector3 foot = Foot(placed);
					Feet.Add(foot);
					box.Foot = Mathf.Min(box.Foot ?? foot.y, foot.y);
				}
			}
			Min = Vector3.Min(Min, box.Min);
			Max = Vector3.Max(Max, box.Max);
			InWater.Add(box);
			Parts.AddRange(added);
			return(added);
		}

		/// <summary>
		/// Takes the signs that name boats or mark a fishing spot, a perch or a landing spot and the poles they stand on out
		/// of a building. A boat's leaves a berth at the edge of the deck it faces out from, the boat's bow pointing away
		/// from the middle of the layout, a fishing spot's a place to stand by that edge, and a perch's or landing spot's
		/// the foot of its pole
		/// </summary>
		/// <param name="building">The building's pieces, already added</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		private void TakeBoats(List<VillageBlueprints.Part> building, System.Func<string, bool> isBoat)
		{
			Vector3 middle = (Min + Max) / 2f;
			HashSet<VillageBlueprints.Part> markers = new HashSet<VillageBlueprints.Part>();
			foreach (VillageBlueprints.Part sign in building)
			{
				bool fishing = (sign.Prefab == HarborDeck.SignPrefab && FishingSpots.IsSign(sign.Text));
				if (sign.Prefab != HarborDeck.SignPrefab || (!fishing && !isBoat(sign.Text)))
				{
					continue;
				}
				markers.Add(sign);
				CityPlan.PoleUnder(building, sign, markers);
				Vector3 outward = sign.Rotation * Vector3.forward;
				outward.y = 0f;
				outward = outward.normalized;
				Vector3 spot = sign.Position + outward * (HarborDeck.Edge(building, outward, 0f) - Vector3.Dot(sign.Position, outward));
				spot.y = 0f;
				if (fishing)
				{
					Fishing.Add(new FishingSpot { Stand = spot - outward * FishingSpots.Inset, Outward = outward });
					continue;
				}
				Vector3 bow = Vector3.Cross(Vector3.up, outward);
				if (Vector3.Dot(bow, spot - middle) < 0f)
				{
					bow = -bow;
				}
				Berths.Add(new Berth { Boat = sign.Text, Edge = spot, Outward = outward, Bow = bow });
			}
			Perches.AddRange(CityPlan.SignMarkers(building, markers, HarborPerches.PerchSign).ConvertAll(SpotAt));
			Landings.AddRange(CityPlan.SignMarkers(building, markers, HarborPerches.LandingSign).ConvertAll(SpotAt));
			Parts.RemoveAll(markers.Contains);
		}

		/// <summary>
		/// Reads a sign on a pole as a spot to stand, facing the way its text does
		/// </summary>
		/// <param name="marker">Its pole's foot and the sign's rotation (see CityPlan.SignMarkers)</param>
		/// <returns>The spot</returns>
		private static DeckSpots.Spot SpotAt(KeyValuePair<Vector3, Quaternion> marker)
		{
			Vector3 way = marker.Value * Vector3.forward;
			way.y = 0f;
			return(new DeckSpots.Spot { Stand = marker.Key, Way = way.normalized });
		}
	}
}
