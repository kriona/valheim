using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays a city out on north/east/south/west grid lines around its plaza - the plaza and the stone road around it,
	/// the gates' sides, a road from the plaza toward each wall, and the buildings snapped to plots along the roads,
	/// their doors facing a road - all in the city's own flat coordinates, x east and z north from the plaza's middle
	/// </summary>
	/// <remarks>
	/// Each building takes the free plot nearest the plaza: first the inside corners where a road meets the plaza's
	/// road, leaving Gap meters between the building's corner and the corner of the two roads, then along the roads,
	/// closest to the plaza first, so the city comes out as a rectangle or square. One tavern takes a corner by the
	/// plaza ahead of the rest, and the other tavern and the barracks take plots along the first two gates' roads after
	/// them, out toward the gates. The walls are laid around what this lays out (see CityWalls)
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
		/// How far a building keeps from a road and from another building, in meters - the 2x2-meter space between a
		/// building's corner and the corner of two roads
		/// </summary>
		public const float Gap = 2f;

		/// <summary>
		/// How far apart the plots tried along a road are, and how many are tried along each, in meters
		/// </summary>
		private const float Step = 1f;
		private const int MostSteps = 120;

		/// <summary>
		/// How many gates a city has, the most it can have, and the odds of each gate past GateCount, one time in
		/// ExtraGateOdds, on open ground
		/// </summary>
		internal const int GateCount = 2;
		internal const int MostGates = 4;
		internal const int ExtraGateOdds = 2;

		/// <summary>
		/// The four sides, by their index - north, east, south and west, as the directions out from the plaza
		/// </summary>
		public static readonly Vector2[] Sides = { new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(-1f, 0f) };
		public static readonly string[] SideNames = { "north", "east", "south", "west" };

		/// <summary>
		/// What a building is to the layout - most go wherever there's room, the first tavern by the plaza, the second by
		/// one gate and the barracks by the other
		/// </summary>
		public enum Kind
		{
			Building,
			Tavern,
			Barracks
		}

		/// <summary>
		/// A building to lay out - its design's name, half its footprint across (x) and deep (z) before it's turned, and
		/// which way its doors face out from its middle before it's turned
		/// </summary>
		public class Building
		{
			public string Name;
			public Vector2 Half;
			public Vector2 Door = new Vector2(0f, 1f);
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
		/// and whether it took a corner by the plaza
		/// </summary>
		public class Placed
		{
			public Building Building;
			public Vector2 Center;
			public float Yaw;
			public Box Box;
			public int Facing;
			public bool AtCorner;
		}

		/// <summary>
		/// A road - the ground it takes, its width, which side of the plaza it runs out toward (an index into Sides, or
		/// -1 for the road around the plaza) and whether it leads to a gate
		/// </summary>
		public class Road
		{
			public Box Box;
			public float Width;
			public int Side;
			public bool Gate;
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
			/// Gets the first gate's side, which has the second tavern by it, and the second's, which has the barracks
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
		/// start, which side the road runs toward (an index into Sides) and whether it's a gate's road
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
		}

		/// <summary>
		/// Picks the gates' sides - the best rated first (see CityGateSides), at random among sides rated the same, so with
		/// every side rated the same any pair is as likely as the others, and either of the pair can be the first. A city
		/// has GateCount gates, and then a gate on each next side whose ground is open, one time in ExtraGateOdds each,
		/// stopping at the first it doesn't get - so with all four sides open, 2 gates half the time, 3 a quarter of the
		/// time and 4 a quarter
		/// </summary>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="ratings">Each side's rating, by its index into Sides, or null to rate them all the same</param>
		/// <returns>The gates' sides, as indexes into Sides, best first</returns>
		internal static List<int> PickGates(System.Func<int, int> pick, int[] ratings)
		{
			List<int> shuffled = new List<int>();
			for (int side = 0; side < Sides.Length; side++)
			{
				shuffled.Add(side);
			}
			Shuffle(shuffled, pick);
			List<int> sides = new List<int>();
			for (int rating = CityGateSides.Open; rating >= CityGateSides.Water; rating--)
			{
				foreach (int side in shuffled)
				{
					if (RatingOf(ratings, side) == rating)
					{
						sides.Add(side);
					}
				}
			}
			int count = GateCount;
			while (count < MostGates && RatingOf(ratings, sides[count]) == CityGateSides.Open && pick(ExtraGateOdds) == 0)
			{
				count++;
			}
			return(sides.GetRange(0, count));
		}

		/// <summary>
		/// Gets a side's rating for a gate
		/// </summary>
		/// <param name="ratings">Each side's rating, or null when they're all rated the same</param>
		/// <param name="side">The side, an index into Sides</param>
		/// <returns>The rating, open when there are none</returns>
		private static int RatingOf(int[] ratings, int side)
		{
			return((ratings != null) ? Mathf.Clamp(ratings[side], CityGateSides.Water, CityGateSides.Open) : CityGateSides.Open);
		}

		/// <summary>
		/// Lays a city out around its plaza
		/// </summary>
		/// <param name="plazaHalf">Half the plaza's footprint across and deep, before it's turned</param>
		/// <param name="buildings">The buildings to lay out</param>
		/// <param name="pick">Picks a number from 0 up to but not including the one given</param>
		/// <param name="ratings">Each side's rating for a gate (see CityGateSides), or null to rate them all the
		/// same</param>
		/// <returns>The layout</returns>
		public static Plan Lay(Vector2 plazaHalf, List<Building> buildings, System.Func<int, int> pick, int[] ratings = null)
		{
			Plan plan = new Plan();
			plan.PlazaYaw = pick(4) * 90f;
			plan.Plaza = Box.Around(Vector2.zero, Turned(plazaHalf, plan.PlazaYaw));
			plan.PlazaRoad = plan.Plaza.Grow(PlazaRoadWidth);
			plan.Gates = PickGates(pick, ratings);
			List<Frontage> frontages = Frontages(plan);
			List<Box> taken = new List<Box>();
			taken.Add(plan.PlazaRoad);
			foreach (Road road in RadialRoads(plan, 1000f))
			{
				taken.Add(road.Box.Grow(Gap));
			}
			// The first tavern by the plaza, then the rest in a random order, then the second tavern and the barracks by
			// the gates, once the rest show how far out the city reaches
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
				else if (building.Kind == Kind.Building)
				{
					rest.Add(building);
				}
				else
				{
					byGates.Add(building);
				}
			}
			Shuffle(rest, pick);
			foreach (Building building in first)
			{
				Place(plan, building, frontages, taken, (Frontage frontage, float offset) => offset == 0f);
			}
			foreach (Building building in rest)
			{
				Place(plan, building, frontages, taken, null);
			}
			bool tavernPlaced = false;
			foreach (Building building in byGates)
			{
				int side = ((building.Kind == Kind.Tavern && !tavernPlaced) ? plan.GateA : plan.GateB);
				if (building.Kind == Kind.Tavern)
				{
					tavernPlaced = true;
				}
				PlaceByGate(plan, building, side, frontages, taken);
			}
			plan.Inside = plan.PlazaRoad;
			foreach (Placed placed in plan.Buildings)
			{
				plan.Inside = plan.Inside.Union(placed.Box);
			}
			plan.Inside = plan.Inside.Grow(Gap);
			plan.Roads.Add(new Road { Box = plan.PlazaRoad, Width = PlazaRoadWidth, Side = -1, Gate = false });
			plan.Roads.AddRange(RadialRoads(plan, 0f));
			return(plan);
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
			return(new Placed { Building = building, Center = center, Yaw = yaw, Box = Box.Around(center, half), Facing = facing, AtCorner = (offset == 0f) });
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
		/// Lays a building out at the free plot nearest the plaza - a corner by the plaza first, then along the roads,
		/// nearest the plaza's middle first - among those a rule allows
		/// </summary>
		/// <param name="plan">The layout, added to</param>
		/// <param name="building">The building</param>
		/// <param name="frontages">The stretches of road edge</param>
		/// <param name="taken">The ground the plaza's road and the roads take, grown by Gap</param>
		/// <param name="allowed">Which plots it may take, by stretch and how far along it, or null for any</param>
		/// <returns>False when there's no room for it, when it's noted as left out</returns>
		internal static bool Place(Plan plan, Building building, List<Frontage> frontages, List<Box> taken, System.Func<Frontage, float, bool> allowed)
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
					float cost = (placed.AtCorner ? 0f : 100000f) + placed.Center.magnitude;
					if (cost >= bestCost || !Fits(placed, taken, plan))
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
		/// Lays a building out by a gate - along its road, at the plot farthest out that keeps within how far the rest of
		/// the city reaches toward it, or else the nearest free plot past that
		/// </summary>
		/// <param name="plan">The layout, added to</param>
		/// <param name="building">The building</param>
		/// <param name="side">The gate's side, an index into Sides</param>
		/// <param name="frontages">The stretches of road edge</param>
		/// <param name="taken">The ground the plaza's road and the roads take, grown by Gap</param>
		/// <returns>False when there's no room for it, when it's noted as left out</returns>
		internal static bool PlaceByGate(Plan plan, Building building, int side, List<Frontage> frontages, List<Box> taken)
		{
			Box reach = plan.PlazaRoad;
			foreach (Placed placed in plan.Buildings)
			{
				reach = reach.Union(placed.Box);
			}
			float limit = Reach(reach, side);
			Placed inside = null;
			Placed outside = null;
			foreach (Frontage frontage in frontages)
			{
				if (frontage.Side != side || frontage.PlazaSide)
				{
					continue;
				}
				for (int step = 0; step <= MostSteps; step++)
				{
					Placed placed = At(building, frontage, step * Step);
					if (!Fits(placed, taken, plan))
					{
						continue;
					}
					float outward = Reach(placed.Box, side);
					if (outward <= limit + 0.001f)
					{
						if (inside == null || outward > Reach(inside.Box, side))
						{
							inside = placed;
						}
					}
					else if (outside == null || outward < Reach(outside.Box, side))
					{
						outside = placed;
					}
				}
			}
			Placed chosen = (inside ?? outside);
			if (chosen == null)
			{
				plan.Unplaced.Add(building);
				return(false);
			}
			plan.Buildings.Add(chosen);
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
