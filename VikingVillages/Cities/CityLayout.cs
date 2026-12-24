using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays a city out on north/east/south/west grid lines around its plaza - the plaza and the stone road around it,
	/// the gates' sides, a road from the plaza toward each wall, lanes alongside one pair of those roads, and the
	/// buildings snapped to plots along the roads and lanes, their doors facing one - all in the city's own flat
	/// coordinates, x east and z north from the plaza's middle
	/// </summary>
	/// <remarks>
	/// Each building takes the free plot that keeps the city smallest: first the inside corners where a road meets the
	/// plaza's road, leaving Gap meters between the building's corner and the corner of the two roads, then along the
	/// roads and lanes, reaching least far from the plaza along the grid lines first, so the city fills out a square
	/// rather than a circle inside its walls, and its quarters between the roads come out of different sizes, filled
	/// to their corners. The lanes run alongside the roads toward one pair of opposite sides, as far apart as two rows
	/// of the deepest building going wherever there's room back to back, so the corners between the roads fill with a
	/// row facing each road and a row behind it facing the lane. One tavern takes a corner
	/// by the plaza ahead of the rest, then the other tavern and the barracks take the plots nearest the plaza along the
	/// first two gates' roads, and once every building is laid out the Player House trades plots with the building
	/// farthest from the barracks it can (see AwayFromBarracks), and a building with beehives on one side, like the
	/// Brewery, trades plots with the one leaving the most open ground on that side (see TowardOpenGround). Of the
	/// Cookhouse and the Bakery, the one laid out second
	/// goes right after the first, at the plot that keeps the city smallest with the ground between them counting against
	/// it (see KitchensInTurn). A lane with buildings only on the plaza's side of it isn't laid, and those buildings face
	/// the walls' ring road instead. A city is laid out several times, keeping the one reaching least far from the
	/// plaza (see LaySmallest). The walls are laid around what this lays out (see CityWalls)
	/// </remarks>
	internal static class CityLayout
	{
		/// <summary>
		/// How wide the road around the plaza, a gate's road and the other roads from the plaza toward the walls are, in
		/// meters
		/// </summary>
		public const float PlazaRoadWidth = 4f;
		public const float GateRoadWidth = 6f;
		public const float SideRoadWidth = 4f;

		/// <summary>
		/// How far a building keeps from a road and from another building, in meters - the 1x1-meter space between a
		/// building's corner and the corner of two roads
		/// </summary>
		public const float Gap = 1f;

		/// <summary>
		/// How wide a lane is, and how many there are on each side of the roads they run alongside, at most
		/// </summary>
		public const float LaneWidth = 4f;
		private const int LanesEachSide = 2;

		/// <summary>
		/// How far short of the plaza's road's corner the middle of a building's front along it stands at least, in
		/// meters (see FacesItsRoad)
		/// </summary>
		private const float FrontOnRoad = 1f;

		/// <summary>
		/// How many layouts a city tries, keeping the smallest (see LaySmallest)
		/// </summary>
		public const int LayoutTries = 12;

		/// <summary>
		/// How far apart the plots tried along a road are, and how many are tried along each, in meters
		/// </summary>
		private const float Step = 1f;
		private const int MostSteps = 120;

		/// <summary>
		/// How much a meter farther a plot reaches from the plaza along the grid lines counts against it, against a
		/// meter farther its middle stands from the plaza's - the walls are a rectangle, so plots taken by how far they
		/// reach fill out its corners, where plots taken by distance alone would fill a circle inside it (see Place)
		/// </summary>
		private const float ReachCost = 10f;

		/// <summary>
		/// How much a meter more ground between a building and the one it's to stand by counts against a plot, against a
		/// meter farther its middle stands from the plaza's (see Place)
		/// </summary>
		private const float NearCost = 10f;

		/// <summary>
		/// How many gates a city has at least, and the most it can have, with each side past the first GateCount whose
		/// ground is open getting one
		/// </summary>
		internal const int GateCount = 2;
		internal const int MostGates = 4;

		/// <summary>
		/// The designs of the city's two kitchens, which the layout puts by each other (see KitchensInTurn)
		/// </summary>
		internal const string BakeryName = "Bakery";
		internal const string CookhouseName = "Cookhouse";

		/// <summary>
		/// The four sides, by their index - north, east, south and west, as the directions out from the plaza
		/// </summary>
		public static readonly Vector2[] Sides = { new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(-1f, 0f) };
		public static readonly string[] SideNames = { "north", "east", "south", "west" };

		/// <summary>
		/// What a building is to the layout - most go wherever there's room, the first tavern by the plaza, the second by
		/// one gate, the barracks by the other, and the Player House on the plot of those going wherever there's room that's
		/// farthest from the barracks (see AwayFromBarracks)
		/// </summary>
		public enum Kind
		{
			Building,
			Tavern,
			Barracks,
			PlayerHouse
		}

		/// <summary>
		/// A building to lay out - its design's name, half its footprint across (x) and deep (z) before it's turned, which
		/// way its doors face out from its middle before it's turned, and which way its beehives lie from its middle before
		/// it's turned, or zero when it has none on one side (see TowardOpenGround)
		/// </summary>
		public class Building
		{
			public string Name;
			public Vector2 Half;
			public Vector2 Door = new Vector2(0f, 1f);
			public Vector2 Hives;
			public Kind Kind;
		}

		/// <summary>
		/// A rectangle lined up with the grid, from its lowest corner to its highest
		/// </summary>
		public struct Box
		{
			public Vector2 Min;
			public Vector2 Max;

			/// <summary>
			/// Makes a box from two corners in any order
			/// </summary>
			/// <param name="a">One corner</param>
			/// <param name="b">The opposite corner</param>
			/// <returns>The box</returns>
			public static Box Of(Vector2 a, Vector2 b)
			{
				return(new Box { Min = Vector2.Min(a, b), Max = Vector2.Max(a, b) });
			}

			/// <summary>
			/// Makes a box around a middle
			/// </summary>
			/// <param name="center">Its middle</param>
			/// <param name="half">Half its size each way</param>
			/// <returns>The box</returns>
			public static Box Around(Vector2 center, Vector2 half)
			{
				return(new Box { Min = center - half, Max = center + half });
			}

			/// <summary>
			/// Gets the middle of the box
			/// </summary>
			public Vector2 Center => ((Min + Max) / 2f);

			/// <summary>
			/// Gets the box grown by a distance on every side, or shrunk by a negative one
			/// </summary>
			/// <param name="by">How far, in meters</param>
			/// <returns>The grown box</returns>
			public Box Grow(float by)
			{
				return(new Box { Min = Min - new Vector2(by, by), Max = Max + new Vector2(by, by) });
			}

			/// <summary>
			/// Gets the smallest box holding this one and another
			/// </summary>
			/// <param name="other">The other box</param>
			/// <returns>The box around both</returns>
			public Box Union(Box other)
			{
				return(new Box { Min = Vector2.Min(Min, other.Min), Max = Vector2.Max(Max, other.Max) });
			}

			/// <summary>
			/// Checks whether this box and another share any ground, touching edges aside
			/// </summary>
			/// <param name="other">The other box</param>
			/// <returns>True when they overlap</returns>
			public bool Overlaps(Box other)
			{
				const float slack = 0.001f;
				return(Min.x < other.Max.x - slack && other.Min.x < Max.x - slack && Min.y < other.Max.y - slack && other.Min.y < Max.y - slack);
			}

			/// <summary>
			/// Checks whether a point is in the box, its edges included
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when it is</returns>
			public bool Contains(Vector2 point)
			{
				return(point.x >= Min.x && point.x <= Max.x && point.y >= Min.y && point.y <= Max.y);
			}

			/// <summary>
			/// Checks whether another box lies wholly inside this one
			/// </summary>
			/// <param name="other">The other box</param>
			/// <returns>True when it does</returns>
			public bool Contains(Box other)
			{
				return(Contains(other.Min) && Contains(other.Max));
			}

			/// <summary>
			/// Gets how far a point is from the box, 0 when it's in it
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>The distance</returns>
			public float DistanceTo(Vector2 point)
			{
				float x = Mathf.Max(Mathf.Max(Min.x - point.x, point.x - Max.x), 0f);
				float y = Mathf.Max(Mathf.Max(Min.y - point.y, point.y - Max.y), 0f);
				return(Mathf.Sqrt(x * x + y * y));
			}
		}

		/// <summary>
		/// A building laid out - where its middle stands, which way it's turned in degrees about the vertical (a multiple
		/// of 90, the way Unity measures it), the ground it takes, the side of it its doors face, as an index into Sides,
		/// whether it took a corner by the plaza, and its plot - the stretch of road edge and how far along it the plot
		/// starts
		/// </summary>
		public class Placed
		{
			public Building Building;
			public Vector2 Center;
			public float Yaw;
			public Box Box;
			public int Facing;
			public bool AtCorner;
			internal Frontage Frontage;
			internal float Offset;
		}

		/// <summary>
		/// A road - the ground it takes, its width, which side of the plaza it runs out toward (an index into Sides, or
		/// -1 for the road around the plaza and the lanes), whether it leads to a gate, and whether it's a lane, which runs
		/// across the whole city alongside the roads toward one pair of sides
		/// </summary>
		public class Road
		{
			public Box Box;
			public float Width;
			public int Side;
			public bool Gate;
			public bool Lane;
		}

		/// <summary>
		/// A city laid out - its plaza and the road around it, which way the plaza is turned, the gates' sides, best
		/// first, the roads from the plaza toward the walls (laid out as far as the buildings reach, and run on to the
		/// walls once they're placed), its buildings, those there was no room for, and the ground its buildings and roads
		/// take
		/// </summary>
		public class Plan
		{
			public Box Plaza;
			public Box PlazaRoad;
			public float PlazaYaw;
			public List<int> Gates = new List<int>();
			public List<Road> Roads = new List<Road>();
			public List<Placed> Buildings = new List<Placed>();
			public List<Building> Unplaced = new List<Building>();
			public Box Inside;

			/// <summary>
			/// Gets the first gate's side, which has the second tavern on its road, and the second's, which has the barracks
			/// </summary>
			public int GateA => Gates[0];
			public int GateB => Gates[1];

			/// <summary>
			/// Checks whether a side has a gate
			/// </summary>
			/// <param name="side">The side, an index into Sides</param>
			/// <returns>True when it has</returns>
			public bool IsGate(int side)
			{
				return(Gates.Contains(side));
			}
		}

		/// <summary>
		/// A straight stretch of road edge buildings can stand along - where it starts, at the corner nearest the plaza,
		/// the way along it away from the plaza, the way from the road out into the plots, how far along it a plot can
		/// start, which side the road runs toward (an index into Sides), whether it's a gate's road, whether it runs
		/// along the plaza's road and whether it's a lane's, starting where the lane crosses a road
		/// </summary>
		internal struct Frontage
		{
			public Vector2 Start;
			public Vector2 Along;
			public Vector2 Out;
			public float Length;
			public int Side;
			public bool Gate;
			public bool PlazaSide;
			public bool Lane;
		}

		/// <summary>
		/// Picks the gates' sides - the best rated first (see CityGateSides), at random among sides rated the same, so with
		/// every side rated the same any pair is as likely as the others, and either of the pair can be the first. A city
		/// has GateCount gates, which get the farms, and then a gate on every other side with a way out, which needs no
		/// room for a farm (see CityGateSides.RateWays) - so with a way out on all four sides, 4 gates
		/// </summary>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="ratings">Each side's rating, by its index into Sides, or null to rate them all the same</param>
		/// <param name="ways">Whether each side has a way out for a gate with no farm, by its index into Sides, or null
		/// to give a way out to the sides rated open</param>
		/// <returns>The gates' sides, as indexes into Sides, best first</returns>
		internal static List<int> PickGates(System.Func<int, int> pick, int[] ratings, bool[] ways = null)
		{
			List<int> shuffled = new List<int>();
			for (int side = 0; side < Sides.Length; side++)
			{
				shuffled.Add(side);
			}
			Shuffle(shuffled, pick);
			List<int> sides = new List<int>();
			for (int rating = CityGateSides.Open; rating >= CityGateSides.NoFarm; rating--)
			{
				foreach (int side in shuffled)
				{
					if (RatingOf(ratings, side) == rating)
					{
						sides.Add(side);
					}
				}
			}
			List<int> gates = sides.GetRange(0, GateCount);
			for (int i = GateCount; i < sides.Count && gates.Count < MostGates; i++)
			{
				if ((ways != null) ? ways[sides[i]] : RatingOf(ratings, sides[i]) == CityGateSides.Open)
				{
					gates.Add(sides[i]);
				}
			}
			return(gates);
		}

		/// <summary>
		/// Gets a side's rating for a gate
		/// </summary>
		/// <param name="ratings">Each side's rating, or null when they're all rated the same</param>
		/// <param name="side">The side, an index into Sides</param>
		/// <returns>The rating, open when there are none</returns>
		private static int RatingOf(int[] ratings, int side)
		{
			return((ratings != null) ? Mathf.Clamp(ratings[side], CityGateSides.NoFarm, CityGateSides.Open) : CityGateSides.Open);
		}

		/// <summary>
		/// Lays a city out around its plaza
		/// </summary>
		/// <param name="plazaHalf">Half the plaza's footprint across and deep, before it's turned</param>
		/// <param name="buildings">The buildings to lay out</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="ratings">Each side's rating for a gate (see CityGateSides), or null to rate them all the
		/// same</param>
		/// <param name="ways">Whether each side has a way out for a gate with no farm (see PickGates), or null to give
		/// one to the sides rated open</param>
		/// <returns>The layout</returns>
		public static Plan Lay(Vector2 plazaHalf, List<Building> buildings, System.Func<int, int> pick, int[] ratings = null, bool[] ways = null)
		{
			Plan plan = new Plan();
			plan.PlazaYaw = pick(4) * 90f;
			plan.Plaza = Box.Around(Vector2.zero, Turned(plazaHalf, plan.PlazaYaw));
			plan.PlazaRoad = plan.Plaza.Grow(PlazaRoadWidth);
			plan.Gates = PickGates(pick, ratings, ways);
			// The lanes run alongside the first two gates' roads when those run toward opposite sides, so the long
			// buildings on them never have a lane crossing their plot
			int laneSide = (((plan.GateA % 2) == (plan.GateB % 2)) ? plan.GateA % 2 : pick(2));
			List<Road> lanes = Lanes(plan, laneSide, RowDepth(Wherever(buildings, true)), RowDepth(Wherever(buildings, false)), GateRoadLength(buildings));
			List<Frontage> frontages = Frontages(plan);
			frontages.AddRange(LaneFrontages(plan, lanes, laneSide));
			List<Box> taken = new List<Box>();
			taken.Add(plan.PlazaRoad);
			foreach (Road road in RadialRoads(plan, 1000f))
			{
				taken.Add(road.Box.Grow(Gap));
			}
			foreach (Road lane in lanes)
			{
				taken.Add(lane.Box.Grow(Gap));
			}
			// The first tavern by the plaza, then the second tavern and the barracks on the gates' roads, then the rest in
			// a random order
			List<Building> first = new List<Building>();
			List<Building> rest = new List<Building>();
			List<Building> byGates = new List<Building>();
			bool plazaTavern = false;
			foreach (Building building in buildings)
			{
				if (building.Kind == Kind.Tavern && !plazaTavern)
				{
					first.Add(building);
					plazaTavern = true;
				}
				else if (building.Kind == Kind.Building || building.Kind == Kind.PlayerHouse)
				{
					rest.Add(building);
				}
				else
				{
					byGates.Add(building);
				}
			}
			Shuffle(rest, pick);
			KitchensInTurn(rest);
			foreach (Building building in first)
			{
				Place(plan, building, frontages, taken, (Frontage frontage, float offset) => offset == 0f && !frontage.Lane);
			}
			PlaceByGates(plan, byGates, frontages, taken);
			// The second kitchen is laid out by the first
			Placed kitchen = null;
			foreach (Building building in rest)
			{
				bool isKitchen = IsKitchen(building);
				if (Place(plan, building, frontages, taken, null, (isKitchen ? kitchen : null)) && isKitchen)
				{
					kitchen = plan.Buildings[plan.Buildings.Count - 1];
				}
			}
			AwayFromBarracks(plan, taken);
			TowardOpenGround(plan, taken);
			plan.Inside = plan.PlazaRoad;
			foreach (Placed placed in plan.Buildings)
			{
				plan.Inside = plan.Inside.Union(placed.Box);
			}
			plan.Inside = plan.Inside.Grow(Gap);
			plan.Roads.Add(new Road { Box = plan.PlazaRoad, Width = PlazaRoadWidth, Side = -1, Gate = false });
			plan.Roads.AddRange(RadialRoads(plan, 0f));
			plan.Roads.AddRange(UsedLanes(plan, lanes, laneSide));
			return(plan);
		}

		/// <summary>
		/// Lays out the second tavern on the first gate's road and the barracks on the second's, each at the free plot
		/// nearest the plaza - in the order listed, or the other way round when that leaves one of them away from the
		/// corners by the plaza, since the first laid out can take the corner between the two roads that the other needs
		/// </summary>
		/// <param name="plan">The layout, added to</param>
		/// <param name="byGates">The second tavern and the barracks, in either order</param>
		/// <param name="frontages">The stretches of road edge</param>
		/// <param name="taken">The ground the plaza's road, the roads and the lanes take, grown by Gap</param>
		internal static void PlaceByGates(Plan plan, List<Building> byGates, List<Frontage> frontages, List<Box> taken)
		{
			int before = plan.Buildings.Count;
			if (PlaceInOrder(plan, byGates, frontages, taken))
			{
				return;
			}
			plan.Buildings.RemoveRange(before, plan.Buildings.Count - before);
			plan.Unplaced.RemoveAll((Building building) => byGates.Contains(building));
			List<Building> reversed = new List<Building>(byGates);
			reversed.Reverse();
			PlaceInOrder(plan, reversed, frontages, taken);
		}

		/// <summary>
		/// Lays out the second tavern on the first gate's road and the barracks on the second's, in the order given, each
		/// at the free plot nearest the plaza
		/// </summary>
		/// <param name="plan">The layout, added to</param>
		/// <param name="order">The second tavern and the barracks, in the order to lay them out</param>
		/// <param name="frontages">The stretches of road edge</param>
		/// <param name="taken">The ground the plaza's road, the roads and the lanes take, grown by Gap</param>
		/// <returns>True when every one of them is at a corner by the plaza</returns>
		private static bool PlaceInOrder(Plan plan, List<Building> order, List<Frontage> frontages, List<Box> taken)
		{
			bool tavernPlaced = false;
			bool allAtCorners = true;
			foreach (Building building in order)
			{
				int side = ((building.Kind == Kind.Tavern && !tavernPlaced) ? plan.GateA : plan.GateB);
				if (building.Kind == Kind.Tavern)
				{
					tavernPlaced = true;
				}
				if (!Place(plan, building, frontages, taken, (Frontage frontage, float offset) => frontage.Side == side && !frontage.PlazaSide && !frontage.Lane) || !plan.Buildings[plan.Buildings.Count - 1].AtCorner)
				{
					allAtCorners = false;
				}
			}
			return(allAtCorners);
		}

		/// <summary>
		/// Moves the Player House as far from the barracks as the plots laid out allow - swapping it with the building
		/// going wherever there's room whose plot puts it farthest from the barracks, measured between their middles,
		/// when each fits the other's plot - so the city takes the same plots it would have. The kitchens keep their plots
		/// by each other (see KitchensInTurn)
		/// </summary>
		/// <param name="plan">The layout, with every building laid out</param>
		/// <param name="taken">The ground the plaza's road, the roads and the lanes take, grown by Gap</param>
		internal static void AwayFromBarracks(Plan plan, List<Box> taken)
		{
			int house = plan.Buildings.FindIndex((Placed placed) => placed.Building.Kind == Kind.PlayerHouse);
			Placed barracks = plan.Buildings.Find((Placed placed) => placed.Building.Kind == Kind.Barracks);
			if (house < 0 || barracks == null)
			{
				return;
			}
			Placed standing = plan.Buildings[house];
			float farthest = Vector2.Distance(standing.Center, barracks.Center);
			int swapWith = -1;
			Placed movedHouse = null;
			Placed movedOther = null;
			for (int i = 0; i < plan.Buildings.Count; i++)
			{
				Placed other = plan.Buildings[i];
				if (other.Building.Kind != Kind.Building || IsKitchen(other.Building))
				{
					continue;
				}
				Placed houseThere = At(standing.Building, other.Frontage, other.Offset);
				float distance = Vector2.Distance(houseThere.Center, barracks.Center);
				if (distance <= farthest)
				{
					continue;
				}
				Placed otherHere = At(other.Building, standing.Frontage, standing.Offset);
				if (!Swaps(plan, standing, other, houseThere, otherHere, taken))
				{
					continue;
				}
				farthest = distance;
				swapWith = i;
				movedHouse = houseThere;
				movedOther = otherHere;
			}
			if (swapWith >= 0)
			{
				plan.Buildings[house] = movedHouse;
				plan.Buildings[swapWith] = movedOther;
			}
		}

		/// <summary>
		/// How far past a building with beehives the ground on their side is looked over for other buildings, in meters -
		/// the 30 the game's cover rays reach to each side, those slanting between two reaching farther (see
		/// Cover.GetCoverForPoint)
		/// </summary>
		internal const float HiveReach = 30f;

		/// <summary>
		/// Moves each building with beehives on one side to the plot leaving the most open ground on that side (see
		/// OpenGround), since buildings standing close there can leave its hives too covered for their bees (see
		/// Beehive.HaveFreeSpace) - swapping it with another building going wherever there's room, when each fits the
		/// other's plot, so the city takes the same plots it would have. The Player House keeps its plot far from the
		/// barracks, the kitchens theirs by each other, and a building with beehives is never moved for another's
		/// </summary>
		/// <param name="plan">The layout, with every building laid out</param>
		/// <param name="taken">The ground the plaza's road, the roads and the lanes take, grown by Gap</param>
		internal static void TowardOpenGround(Plan plan, List<Box> taken)
		{
			for (int i = 0; i < plan.Buildings.Count; i++)
			{
				Placed standing = plan.Buildings[i];
				if (!Tradable(standing.Building) || standing.Building.Hives == Vector2.zero)
				{
					continue;
				}
				float most = OpenGround(plan.PlazaRoad, plan.Buildings, standing);
				int swapWith = -1;
				Placed movedHives = null;
				Placed movedOther = null;
				for (int j = 0; j < plan.Buildings.Count; j++)
				{
					Placed other = plan.Buildings[j];
					if (j == i || !Tradable(other.Building) || other.Building.Hives != Vector2.zero)
					{
						continue;
					}
					Placed hivesThere = At(standing.Building, other.Frontage, other.Offset);
					Placed otherHere = At(other.Building, standing.Frontage, standing.Offset);
					if (!Swaps(plan, standing, other, hivesThere, otherHere, taken))
					{
						continue;
					}
					List<Placed> swapped = new List<Placed>(plan.Buildings);
					swapped[i] = otherHere;
					swapped[j] = hivesThere;
					float open = OpenGround(plan.PlazaRoad, swapped, hivesThere);
					if (open <= most + 0.01f)
					{
						continue;
					}
					most = open;
					swapWith = j;
					movedHives = hivesThere;
					movedOther = otherHere;
				}
				if (swapWith >= 0)
				{
					plan.Buildings[i] = movedHives;
					plan.Buildings[swapWith] = movedOther;
				}
			}
		}

		/// <summary>
		/// Checks whether a building may trade plots to give another building's beehives open ground - one going wherever
		/// there's room, but for the kitchens, which keep their plots by each other (see TowardOpenGround)
		/// </summary>
		/// <param name="building">The building</param>
		/// <returns>True when it may</returns>
		internal static bool Tradable(Building building)
		{
			return(building.Kind == Kind.Building && !IsKitchen(building));
		}

		/// <summary>
		/// Gets the side of a building its beehives lie on, once it's turned
		/// </summary>
		/// <param name="placed">The building as it stands</param>
		/// <returns>The side, an index into Sides</returns>
		internal static int HiveSide(Placed placed)
		{
			Vector2 hives = Turn(placed.Building.Hives, placed.Yaw);
			int side = 0;
			for (int i = 1; i < Sides.Length; i++)
			{
				if (Vector2.Dot(hives, Sides[i]) > Vector2.Dot(hives, Sides[side]))
				{
					side = i;
				}
			}
			return(side);
		}

		/// <summary>
		/// Measures the open ground on the side of a building its beehives lie on - out to the nearest other building in
		/// line with it on that side within HiveReach, or with none, out past the city's edge and across the walls' ring
		/// road, at most HiveReach
		/// </summary>
		/// <param name="plazaRoad">The plaza's road</param>
		/// <param name="buildings">The buildings laid out, the one measured among them</param>
		/// <param name="hives">The building with beehives, as it stands</param>
		/// <returns>The open ground, in meters</returns>
		internal static float OpenGround(Box plazaRoad, List<Placed> buildings, Placed hives)
		{
			int side = HiveSide(hives);
			Box edge = plazaRoad;
			foreach (Placed placed in buildings)
			{
				edge = edge.Union(placed.Box);
			}
			float open = Mathf.Min(HiveReach, Reach(edge, side) - Reach(hives.Box, side) + Gap + CityWalls.RingRoadWidth);
			Box behind = CityWalls.Stretched(hives.Box, side, HiveReach);
			foreach (Placed other in buildings)
			{
				if (other != hives && other.Box.Overlaps(behind))
				{
					open = Mathf.Min(open, Apart(hives.Box, other.Box));
				}
			}
			return(open);
		}

		/// <summary>
		/// Checks whether a building is one of the city's two kitchens, the Cookhouse or the Bakery
		/// </summary>
		/// <param name="building">The building</param>
		/// <returns>True when it is</returns>
		internal static bool IsKitchen(Building building)
		{
			return(building.Kind == Kind.Building && (building.Name == BakeryName || building.Name == CookhouseName));
		}

		/// <summary>
		/// Moves the second of the city's kitchens in a list of buildings to lay out to just after the first, so it's laid
		/// out next and can take a plot by it (see Place)
		/// </summary>
		/// <param name="buildings">The buildings, in the order they're laid out, changed in place</param>
		internal static void KitchensInTurn(List<Building> buildings)
		{
			int first = buildings.FindIndex(IsKitchen);
			int second = ((first >= 0) ? buildings.FindIndex(first + 1, IsKitchen) : -1);
			if (second < 0)
			{
				return;
			}
			Building kitchen = buildings[second];
			buildings.RemoveAt(second);
			buildings.Insert(first + 1, kitchen);
		}

		/// <summary>
		/// Measures the ground between two boxes, from the nearest point of one to the nearest of the other
		/// </summary>
		/// <param name="a">One box</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters, or 0 when they touch or overlap</returns>
		internal static float Apart(Box a, Box b)
		{
			float x = Mathf.Max(0f, Mathf.Max(a.Min.x - b.Max.x, b.Min.x - a.Max.x));
			float y = Mathf.Max(0f, Mathf.Max(a.Min.y - b.Max.y, b.Min.y - a.Max.y));
			return(Mathf.Sqrt(x * x + y * y));
		}

		/// <summary>
		/// Checks whether two buildings can trade plots - each facing its road and clear of the roads, the other buildings
		/// and each other at its new plot
		/// </summary>
		/// <param name="plan">The layout</param>
		/// <param name="first">One of the buildings, where it stands</param>
		/// <param name="second">The other, where it stands</param>
		/// <param name="firstMoved">The first at the second's plot</param>
		/// <param name="secondMoved">The second at the first's plot</param>
		/// <param name="taken">The ground the plaza's road, the roads and the lanes take, grown by Gap</param>
		/// <returns>True when they can</returns>
		internal static bool Swaps(Plan plan, Placed first, Placed second, Placed firstMoved, Placed secondMoved, List<Box> taken)
		{
			if (!FacesItsRoad(firstMoved, firstMoved.Frontage, firstMoved.Offset) || !FacesItsRoad(secondMoved, secondMoved.Frontage, secondMoved.Offset) || firstMoved.Box.Overlaps(secondMoved.Box.Grow(Gap)))
			{
				return(false);
			}
			Plan others = new Plan();
			others.Buildings = plan.Buildings.FindAll((Placed placed) => placed != first && placed != second);
			return(Fits(firstMoved, taken, others) && Fits(secondMoved, taken, others));
		}

		/// <summary>
		/// Lays a city out LayoutTries times, each with picks of its own, and keeps the smallest - the one leaving out the
		/// fewest buildings, then reaching least far from the plaza, since the city's ground has to load from its middle,
		/// then taking the least ground
		/// </summary>
		/// <param name="plazaHalf">Half the plaza's footprint across and deep, before it's turned</param>
		/// <param name="buildings">The buildings to lay out</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="ratings">Each side's rating for a gate (see CityGateSides), or null to rate them all the
		/// same</param>
		/// <param name="ways">Whether each side has a way out for a gate with no farm (see PickGates), or null to give
		/// one to the sides rated open</param>
		/// <returns>The layout</returns>
		public static Plan LaySmallest(Vector2 plazaHalf, List<Building> buildings, System.Func<int, int> pick, int[] ratings = null, bool[] ways = null)
		{
			Plan best = null;
			for (int i = 0; i < LayoutTries; i++)
			{
				Plan plan = Lay(plazaHalf, buildings, pick, ratings, ways);
				if (best == null || Smaller(plan, best))
				{
					best = plan;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a layout is smaller than another - leaving out fewer buildings, then reaching less far from the
		/// plaza, then taking less ground
		/// </summary>
		/// <param name="plan">The layout</param>
		/// <param name="other">The layout it's set against</param>
		/// <returns>True when it is</returns>
		internal static bool Smaller(Plan plan, Plan other)
		{
			if (plan.Unplaced.Count != other.Unplaced.Count)
			{
				return(plan.Unplaced.Count < other.Unplaced.Count);
			}
			float reach = Farthest(plan.Inside);
			float otherReach = Farthest(other.Inside);
			if (Mathf.Abs(reach - otherReach) > 0.01f)
			{
				return(reach < otherReach);
			}
			return(Area(plan.Inside) < Area(other.Inside));
		}

		/// <summary>
		/// Gets how far a box reaches from the plaza's middle along the grid lines, on its farthest side
		/// </summary>
		/// <param name="box">The box</param>
		/// <returns>The reach, in meters</returns>
		internal static float Farthest(Box box)
		{
			return(Mathf.Max(Mathf.Max(Reach(box, 0), Reach(box, 1)), Mathf.Max(Reach(box, 2), Reach(box, 3))));
		}

		/// <summary>
		/// Gets the ground a box takes
		/// </summary>
		/// <param name="box">The box</param>
		/// <returns>Its area, in square meters</returns>
		private static float Area(Box box)
		{
			return((box.Max.x - box.Min.x) * (box.Max.y - box.Min.y));
		}

		/// <summary>
		/// Works out how deep a row of buildings is - the deepest of them, measured away from the road its doors face
		/// </summary>
		/// <param name="buildings">The buildings</param>
		/// <returns>The depth, in meters</returns>
		internal static float RowDepth(List<Building> buildings)
		{
			float deepest = 0f;
			foreach (Building building in buildings)
			{
				float deep = ((Mathf.Abs(building.Door.x) > Mathf.Abs(building.Door.y)) ? building.Half.x : building.Half.y) * 2f;
				deepest = Mathf.Max(deepest, deep);
			}
			return(deepest);
		}

		/// <summary>
		/// Picks out the buildings that go wherever there's room, or the others - the taverns and the barracks
		/// </summary>
		/// <param name="buildings">The buildings</param>
		/// <param name="wherever">True for those that go wherever there's room, false for the others</param>
		/// <returns>The buildings picked out</returns>
		internal static List<Building> Wherever(List<Building> buildings, bool wherever)
		{
			return(buildings.FindAll((Building building) => (building.Kind == Kind.Building || building.Kind == Kind.PlayerHouse) == wherever));
		}

		/// <summary>
		/// Works out how long the buildings that stand on the first two gates' roads - the second tavern and the barracks
		/// - are along their road, the longest of them
		/// </summary>
		/// <param name="buildings">The buildings</param>
		/// <returns>The length, in meters, or 0 with none</returns>
		internal static float GateRoadLength(List<Building> buildings)
		{
			float longest = 0f;
			bool plazaTavern = false;
			foreach (Building building in buildings)
			{
				if (building.Kind == Kind.Building || (building.Kind == Kind.Tavern && !plazaTavern))
				{
					plazaTavern |= (building.Kind == Kind.Tavern);
					continue;
				}
				float length = ((Mathf.Abs(building.Door.x) > Mathf.Abs(building.Door.y)) ? building.Half.y : building.Half.x) * 2f;
				longest = Mathf.Max(longest, length);
			}
			return(longest);
		}

		/// <summary>
		/// Lays out the lanes - running the whole way alongside the roads toward one pair of opposite sides, LanesEachSide
		/// on either side of them, each as far out as a row facing the road before it and a row back to back with that
		/// facing the lane, never through the plaza's road, the first past the deepest tavern or barracks facing the road
		/// it runs alongside, and past the plot nearest the plaza along a gate's road it crosses, so the taverns and the
		/// barracks fit by the plaza and the gates
		/// </summary>
		/// <param name="plan">The layout, with its plaza and gates</param>
		/// <param name="laneSide">The side the lanes run toward, 0 for north and south or 1 for east and west</param>
		/// <param name="depth">How deep a row of the buildings that go wherever there's room is (see RowDepth)</param>
		/// <param name="firstDepth">How deep the deepest of the taverns and the barracks is</param>
		/// <param name="gateRoadLength">How long the buildings on the first two gates' roads are along them (see
		/// GateRoadLength)</param>
		/// <returns>The lanes, each running 1000 meters either way</returns>
		internal static List<Road> Lanes(Plan plan, int laneSide, float depth, float firstDepth, float gateRoadLength)
		{
			List<Road> lanes = new List<Road>();
			Vector2 along = Sides[laneSide];
			float roadHalf = Mathf.Max(RoadWidth(plan, laneSide), RoadWidth(plan, laneSide + 2)) / 2f;
			foreach (int across in new[] { laneSide + 1, (laneSide + 3) % 4 })
			{
				Vector2 outward = Sides[across];
				float rows = Mathf.Max(roadHalf + 3f * Gap + 2f * depth, roadHalf + 2f * Gap + firstDepth);
				float edge = Mathf.Max(rows, Reach(plan.PlazaRoad, across) + Gap);
				if (plan.Gates.Count >= 2 && (across == plan.GateA || across == plan.GateB))
				{
					edge = Mathf.Max(edge, Reach(plan.PlazaRoad, across) + 2f * Gap + gateRoadLength);
				}
				for (int i = 0; i < LanesEachSide; i++)
				{
					Vector2 middle = outward * (edge + LaneWidth / 2f);
					Vector2 half = new Vector2(Mathf.Abs(outward.x), Mathf.Abs(outward.y)) * (LaneWidth / 2f) + new Vector2(Mathf.Abs(along.x), Mathf.Abs(along.y)) * 1000f;
					lanes.Add(new Road { Box = Box.Around(middle, half), Width = LaneWidth, Side = -1, Gate = false, Lane = true });
					edge += LaneWidth + 3f * Gap + 2f * depth;
				}
			}
			return(lanes);
		}

		/// <summary>
		/// Lists the stretches of lane edge buildings can stand along - both edges of each lane, both ways from where it
		/// crosses the road out toward its side
		/// </summary>
		/// <param name="plan">The layout, with its plaza and gates</param>
		/// <param name="lanes">The lanes (see Lanes)</param>
		/// <param name="laneSide">The side the lanes run toward, 0 for north and south or 1 for east and west</param>
		/// <returns>The stretches, each starting where its lane meets the road it crosses</returns>
		internal static List<Frontage> LaneFrontages(Plan plan, List<Road> lanes, int laneSide)
		{
			List<Frontage> frontages = new List<Frontage>();
			foreach (Road lane in lanes)
			{
				Vector2 middle = lane.Box.Center;
				Vector2 outward = ((Mathf.Abs(Sides[laneSide].x) > 0.5f) ? new Vector2(0f, Mathf.Sign(middle.y)) : new Vector2(Mathf.Sign(middle.x), 0f));
				int crossed = System.Array.IndexOf(Sides, outward);
				Vector2 at = outward * Vector2.Dot(middle, outward);
				foreach (int alongSide in new[] { laneSide, laneSide + 2 })
				{
					Vector2 along = Sides[alongSide];
					Vector2 start = at + along * (RoadWidth(plan, crossed) / 2f);
					foreach (Vector2 away in new[] { outward, -outward })
					{
						frontages.Add(new Frontage { Start = start + away * (LaneWidth / 2f), Along = along, Out = away, Length = MostSteps * Step, Side = alongSide, Gate = false, PlazaSide = false, Lane = true });
					}
				}
			}
			return(frontages);
		}

		/// <summary>
		/// Lays out the lanes with a building beside them farther out, running across the ground the city's buildings
		/// take - a lane with buildings only on the plaza's side of it would run along the walls' ring road, which the
		/// buildings face instead
		/// </summary>
		/// <param name="plan">The layout, with its buildings and the ground they take</param>
		/// <param name="lanes">The lanes (see Lanes)</param>
		/// <param name="laneSide">The side the lanes run toward, 0 for north and south or 1 for east and west</param>
		/// <returns>The lanes laid out</returns>
		internal static List<Road> UsedLanes(Plan plan, List<Road> lanes, int laneSide)
		{
			List<Road> used = new List<Road>();
			bool northSouth = (laneSide == 0);
			foreach (Road lane in lanes)
			{
				Box beside = lane.Box.Grow(Gap + 0.01f);
				Vector2 outward = (northSouth ? new Vector2(Mathf.Sign(lane.Box.Center.x), 0f) : new Vector2(0f, Mathf.Sign(lane.Box.Center.y)));
				float middle = Vector2.Dot(lane.Box.Center, outward);
				if (!plan.Buildings.Exists((Placed placed) => placed.Box.Overlaps(beside) && Vector2.Dot(placed.Center, outward) > middle))
				{
					continue;
				}
				Box box = (northSouth ? new Box { Min = new Vector2(lane.Box.Min.x, plan.Inside.Min.y), Max = new Vector2(lane.Box.Max.x, plan.Inside.Max.y) } : new Box { Min = new Vector2(plan.Inside.Min.x, lane.Box.Min.y), Max = new Vector2(plan.Inside.Max.x, lane.Box.Max.y) });
				used.Add(new Road { Box = box, Width = LaneWidth, Side = -1, Gate = false, Lane = true });
			}
			return(used);
		}

		/// <summary>
		/// Gets half of a footprint as it lies once turned by a multiple of 90 degrees
		/// </summary>
		/// <param name="half">Half the footprint across and deep, before it's turned</param>
		/// <param name="yaw">How far it's turned, in degrees</param>
		/// <returns>Half of it across and deep once turned</returns>
		internal static Vector2 Turned(Vector2 half, float yaw)
		{
			int quarter = Mathf.RoundToInt(yaw / 90f);
			return(((quarter % 2 + 2) % 2 == 1) ? new Vector2(half.y, half.x) : half);
		}

		/// <summary>
		/// Turns a direction on the ground about the vertical, the way Unity turns by a yaw - forward (0, 1) turned by 90
		/// degrees faces east (1, 0)
		/// </summary>
		/// <param name="direction">The direction, x east and y north</param>
		/// <param name="yaw">How far it's turned, in degrees</param>
		/// <returns>The turned direction</returns>
		internal static Vector2 Turn(Vector2 direction, float yaw)
		{
			float radians = yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(radians);
			float sin = Mathf.Sin(radians);
			return(new Vector2(direction.x * cos + direction.y * sin, -direction.x * sin + direction.y * cos));
		}

		/// <summary>
		/// Gets which way a direction on the ground points, in degrees clockwise from north, the way Unity measures a yaw
		/// </summary>
		/// <param name="direction">The direction, x east and y north</param>
		/// <returns>The heading, from -180 to 180</returns>
		internal static float Heading(Vector2 direction)
		{
			return(Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Works out the yaw that turns a direction to face another, rounded to the nearest multiple of 90 degrees, so
		/// what's turned stays on the grid
		/// </summary>
		/// <param name="from">The direction before it's turned</param>
		/// <param name="to">The direction it should face</param>
		/// <returns>The yaw, from 0 up to but not including 360</returns>
		internal static float YawToFace(Vector2 from, Vector2 to)
		{
			float yaw = Heading(to) - Heading(from);
			float quarters = Mathf.Round(yaw / 90f);
			return(((quarters % 4f) + 4f) % 4f * 90f);
		}

		/// <summary>
		/// Gets the width of the road out toward a side - a gate's road is wider
		/// </summary>
		/// <param name="plan">The layout, with its gates picked</param>
		/// <param name="side">The side, an index into Sides</param>
		/// <returns>The width, in meters</returns>
		internal static float RoadWidth(Plan plan, int side)
		{
			return(plan.IsGate(side) ? GateRoadWidth : SideRoadWidth);
		}

		/// <summary>
		/// Gets how far the road around the plaza reaches out toward a side from the plaza's middle
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="side">The side, an index into Sides</param>
		/// <returns>How far its edge on that side is from the middle along it, in meters</returns>
		internal static float Reach(Box box, int side)
		{
			switch (side)
			{
				case 0:
					return(box.Max.y);
				case 1:
					return(box.Max.x);
				case 2:
					return(-box.Min.y);
				default:
					return(-box.Min.x);
			}
		}

		/// <summary>
		/// Lays out the roads from the plaza's road out toward each side, as far as the buildings and the extra length
		/// given reach
		/// </summary>
		/// <param name="plan">The layout, with its plaza and gates</param>
		/// <param name="extra">How far past the buildings, or the plaza's road when there are none, each runs, in
		/// meters</param>
		/// <returns>The roads</returns>
		internal static List<Road> RadialRoads(Plan plan, float extra)
		{
			List<Road> roads = new List<Road>();
			Box reach = plan.PlazaRoad;
			foreach (Placed placed in plan.Buildings)
			{
				reach = reach.Union(placed.Box);
			}
			reach = reach.Grow(Gap);
			for (int side = 0; side < 4; side++)
			{
				float width = RoadWidth(plan, side);
				Vector2 direction = Sides[side];
				Vector2 across = new Vector2(Mathf.Abs(direction.y), Mathf.Abs(direction.x)) * (width / 2f);
				Vector2 start = direction * Reach(plan.PlazaRoad, side);
				Vector2 end = direction * (Reach(reach, side) + extra);
				roads.Add(new Road { Box = Box.Of(start - across, end + across), Width = width, Side = side, Gate = plan.IsGate(side) });
			}
			return(roads);
		}

		/// <summary>
		/// Lists the stretches of road edge buildings can stand along - both edges of each road from the plaza toward a
		/// side, and the outer edge of the plaza's road on each side either side of the road meeting it
		/// </summary>
		/// <param name="plan">The layout, with its plaza and gates</param>
		/// <returns>The stretches, each starting at its corner by the plaza</returns>
		internal static List<Frontage> Frontages(Plan plan)
		{
			List<Frontage> frontages = new List<Frontage>();
			for (int side = 0; side < 4; side++)
			{
				float half = RoadWidth(plan, side) / 2f;
				Vector2 direction = Sides[side];
				bool gate = plan.IsGate(side);
				foreach (int turn in new[] { 1, 3 })
				{
					Vector2 across = Sides[(side + turn) % 4];
					Vector2 corner = direction * Reach(plan.PlazaRoad, side) + across * half;
					// Along the road out from the plaza
					frontages.Add(new Frontage { Start = corner, Along = direction, Out = across, Length = MostSteps * Step, Side = side, Gate = gate, PlazaSide = false });
					// Along the plaza's road, out to its corner
					float length = Reach(plan.PlazaRoad, (side + turn) % 4) - half;
					frontages.Add(new Frontage { Start = corner, Along = across, Out = direction, Length = Mathf.Max(0f, length - Gap), Side = side, Gate = gate, PlazaSide = true });
				}
			}
			return(frontages);
		}

		/// <summary>
		/// Works out where a building stands at a plot along a stretch of road edge - Gap from the road, and Gap past the
		/// spot along it - turned so its doors face the road
		/// </summary>
		/// <param name="building">The building</param>
		/// <param name="frontage">The stretch of road edge</param>
		/// <param name="offset">How far along the stretch the plot starts, in meters</param>
		/// <returns>The building as it would stand</returns>
		internal static Placed At(Building building, Frontage frontage, float offset)
		{
			float yaw = YawToFace(building.Door, -frontage.Out);
			Vector2 half = Turned(building.Half, yaw);
			// How wide the building is along the road and how deep away from it
			float along = Mathf.Abs(frontage.Along.x) * half.x + Mathf.Abs(frontage.Along.y) * half.y;
			float deep = Mathf.Abs(frontage.Out.x) * half.x + Mathf.Abs(frontage.Out.y) * half.y;
			Vector2 center = frontage.Start + frontage.Along * (offset + Gap + along) + frontage.Out * (Gap + deep);
			int facing = System.Array.IndexOf(Sides, -frontage.Out);
			return(new Placed { Building = building, Center = center, Yaw = yaw, Box = Box.Around(center, half), Facing = facing, AtCorner = (offset == 0f && !frontage.Lane), Frontage = frontage, Offset = offset });
		}

		/// <summary>
		/// Checks whether a building at a plot along the plaza's road has the middle of its front facing that road, at
		/// least FrontOnRoad short of the road's corner, so a door in the middle has the road to lead out to - a road or
		/// lane runs on as far as the buildings along it
		/// </summary>
		/// <param name="placed">The building as it would stand</param>
		/// <param name="frontage">The stretch of road edge</param>
		/// <param name="offset">How far along the stretch the plot starts, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool FacesItsRoad(Placed placed, Frontage frontage, float offset)
		{
			if (!frontage.PlazaSide)
			{
				return(true);
			}
			Vector2 half = (placed.Box.Max - placed.Box.Min) / 2f;
			float along = Mathf.Abs(frontage.Along.x) * half.x + Mathf.Abs(frontage.Along.y) * half.y;
			return(offset + along + FrontOnRoad <= frontage.Length);
		}

		/// <summary>
		/// Checks whether a building can stand where it would - clear of every road by Gap, the plaza and its road, and
		/// every building already laid out by Gap
		/// </summary>
		/// <param name="placed">The building as it would stand</param>
		/// <param name="taken">The ground the plaza's road and the roads take, grown by Gap</param>
		/// <param name="plan">The layout so far</param>
		/// <returns>True when it can</returns>
		internal static bool Fits(Placed placed, List<Box> taken, Plan plan)
		{
			foreach (Box box in taken)
			{
				if (placed.Box.Overlaps(box))
				{
					return(false);
				}
			}
			foreach (Placed other in plan.Buildings)
			{
				if (placed.Box.Overlaps(other.Box.Grow(Gap)))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lays a building out at the free plot that keeps the city smallest - a corner by the plaza first, then along the
		/// roads and lanes, reaching least far from the plaza along the grid lines and then nearest the plaza's middle
		/// (see ReachCost) - among those a rule allows, and when it's to stand by another building, with the ground
		/// between them counting against a plot too (see NearCost)
		/// </summary>
		/// <param name="plan">The layout, added to</param>
		/// <param name="building">The building</param>
		/// <param name="frontages">The stretches of road edge</param>
		/// <param name="taken">The ground the plaza's road and the roads take, grown by Gap</param>
		/// <param name="allowed">Which plots it may take, by stretch and how far along it, or null for any</param>
		/// <param name="near">The building it's to stand by, or null for none</param>
		/// <returns>False when there's no room for it, when it's noted as left out</returns>
		internal static bool Place(Plan plan, Building building, List<Frontage> frontages, List<Box> taken, System.Func<Frontage, float, bool> allowed, Placed near = null)
		{
			Placed best = null;
			float bestCost = float.MaxValue;
			foreach (Frontage frontage in frontages)
			{
				for (int step = 0; step * Step <= frontage.Length && step <= MostSteps; step++)
				{
					float offset = step * Step;
					if (allowed != null && !allowed(frontage, offset))
					{
						continue;
					}
					Placed placed = At(building, frontage, offset);
					// A corner by the plaza comes ahead of any plot along a road
					float cost = (placed.AtCorner ? 0f : 100000f) + Farthest(placed.Box) * ReachCost + placed.Center.magnitude + ((near != null) ? Apart(placed.Box, near.Box) * NearCost : 0f);
					if (cost >= bestCost || !FacesItsRoad(placed, frontage, offset) || !Fits(placed, taken, plan))
					{
						continue;
					}
					best = placed;
					bestCost = cost;
				}
			}
			if (best == null)
			{
				plan.Unplaced.Add(building);
				return(false);
			}
			plan.Buildings.Add(best);
			return(true);
		}

		/// <summary>
		/// Shuffles a list in place
		/// </summary>
		/// <param name="list">The list</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		internal static void Shuffle<T>(List<T> list, System.Func<int, int> pick)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = pick(i + 1);
				T swap = list[i];
				list[i] = list[j];
				list[j] = swap;
			}
		}
	}
}
