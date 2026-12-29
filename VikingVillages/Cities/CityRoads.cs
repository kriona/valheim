using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's roads as a network its vikings walk along rather than cutting between the buildings (see PLAINS_CITIES.md's
	/// Layout) - the middle of the road around the plaza, of each road from it out to the ring road, of the ring road
	/// inside the walls, of each gate's stretch from the ring road to the gate and of each farm's path out from it, and
	/// each building's paths from its doors and from the floors and stairs at its design's edges out to a road
	/// </summary>
	/// <remarks>
	/// Everything is in the city's coordinates, meters east and north of its anchor. A walk from inside a building
	/// starts out of whichever of its ways in starts nearest and along its path to the road, and a walk outside the
	/// walls joins the network on a farm's path, so it leaves and comes in by a gate
	/// </remarks>
	internal class CityRoads
	{
		/// <summary>
		/// A stretch of road between two of the network's points, by their index, and whether it's outside the walls
		/// </summary>
		private struct Edge
		{
			public int A;
			public int B;
			public bool Outside;
		}

		/// <summary>
		/// A building's way in - its path from one of its doors, or from a floor or stair at its design's edge, out to a
		/// road - and the building's ground
		/// </summary>
		private struct Spur
		{
			public Vector2 Door;
			public Vector2 Road;
			public CityLayout.Box Building;
		}

		/// <summary>
		/// How near two points of the network have to be to be taken as one, and how far past a building's ground a
		/// point still counts as inside it, in meters
		/// </summary>
		internal const float Merge = 0.5f;
		internal const float BuildingPadding = 0.5f;

		private readonly List<Vector2> nodes = new List<Vector2>();
		private readonly List<Edge> edges = new List<Edge>();
		private readonly List<Spur> spurs = new List<Spur>();
		private CityLayout.Box line;

		/// <summary>
		/// Gets how many points and stretches the network has
		/// </summary>
		internal int NodeCount => nodes.Count;
		internal int EdgeCount => edges.Count;

		/// <summary>
		/// Lays out a city's road network from its plan
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The network</returns>
		internal static CityRoads Of(CityPlan plan)
		{
			CityRoads roads = new CityRoads();
			roads.line = plan.Walls.Line;
			CityLayout.Box plaza = plan.Layout.PlazaRoad.Grow(-CityLayout.PlazaRoadWidth / 2f);
			CityLayout.Box ring = plan.Walls.RingInner.Grow(CityWalls.RingRoadWidth / 2f);
			Vector2[] plazaJoins = new Vector2[4];
			Vector2[] ringJoins = new Vector2[4];
			List<Vector2>[] ringSides = new List<Vector2>[4];
			List<Vector2>[] roadPoints = new List<Vector2>[4];
			for (int side = 0; side < 4; side++)
			{
				plazaJoins[side] = CityLayout.Sides[side] * CityLayout.Reach(plaza, side);
				ringJoins[side] = CityLayout.Sides[side] * CityLayout.Reach(ring, side);
				ringSides[side] = new List<Vector2> { ringJoins[side] };
				roadPoints[side] = new List<Vector2> { plazaJoins[side], ringJoins[side] };
			}
			// Each lane runs from the ring road on one side to the ring road on the other, crossing the road out toward
			// the side it's on along the way
			foreach (CityLayout.Road lane in plan.Walls.Roads)
			{
				if (!lane.Lane)
				{
					continue;
				}
				Vector2 middle = lane.Box.Center;
				bool northSouth = (lane.Box.Max.y - lane.Box.Min.y > lane.Box.Max.x - lane.Box.Min.x);
				int toward = (northSouth ? 0 : 1);
				int crossed = (northSouth ? ((middle.x >= 0f) ? 1 : 3) : ((middle.y >= 0f) ? 0 : 2));
				Vector2 crossing = CityLayout.Sides[crossed] * Mathf.Abs(Vector2.Dot(middle, CityLayout.Sides[crossed]));
				List<Vector2> points = new List<Vector2>();
				foreach (int end in new[] { toward, toward + 2 })
				{
					Vector2 at = crossing + CityLayout.Sides[end] * CityLayout.Reach(ring, end);
					ringSides[end].Add(at);
					points.Add(at);
				}
				roadPoints[crossed].Add(crossing);
				roads.AddEdge(roads.Node(points[0]), roads.Node(crossing), false);
				roads.AddEdge(roads.Node(crossing), roads.Node(points[1]), false);
			}
			roads.AddLoop(plaza, System.Array.ConvertAll(plazaJoins, (Vector2 join) => new List<Vector2> { join }));
			roads.AddLoop(ring, ringSides);
			for (int side = 0; side < 4; side++)
			{
				roads.AddChain(roadPoints[side], CityLayout.Sides[side]);
			}
			foreach (int side in plan.Layout.Gates)
			{
				Vector2 gate = CityLayout.Sides[side] * CityLayout.Reach(plan.Walls.Line, side);
				int gateNode = roads.Node(gate);
				roads.AddEdge(roads.Node(ringJoins[side]), gateNode, false);
				CityFarms.Farm farm = plan.Farms.Find((CityFarms.Farm found) => found.Side == side);
				if (farm != null)
				{
					roads.AddEdge(gateNode, roads.Node(FarmPathEnd(farm)), true);
				}
			}
			foreach (KeyValuePair<Vector2, Vector2> path in plan.DoorPaths)
			{
				roads.AddSpur(plan, path.Key, path.Value);
			}
			foreach (CityPlan.EdgePath path in plan.EdgePaths)
			{
				roads.AddSpur(plan, path.From, path.To);
			}
			return(roads);
		}

		/// <summary>
		/// Adds a building's way in - a path from a door, or from a floor or stair at its design's edge, out to a road -
		/// when it starts in one of the city's buildings
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="door">Where the path starts, at the building</param>
		/// <param name="road">Where it ends, on the road</param>
		private void AddSpur(CityPlan plan, Vector2 door, Vector2 road)
		{
			foreach (CityPlan.Building building in plan.Buildings)
			{
				CityLayout.Box box = building.Placed.Box.Grow(BuildingPadding);
				if (box.Contains(door))
				{
					spurs.Add(new Spur { Door = door, Road = road, Building = box });
					return;
				}
			}
		}

		/// <summary>
		/// Finds the far end of a farm's path out from its gate, along its middle
		/// </summary>
		/// <param name="farm">The farm</param>
		/// <returns>The end</returns>
		internal static Vector2 FarmPathEnd(CityFarms.Farm farm)
		{
			float far = 0f;
			foreach (Vector2 corner in new[] { farm.Path.Min, farm.Path.Max, new Vector2(farm.Path.Min.x, farm.Path.Max.y), new Vector2(farm.Path.Max.x, farm.Path.Min.y) })
			{
				far = Mathf.Max(far, Vector2.Dot(corner - farm.Gate, farm.Out));
			}
			return(farm.Gate + farm.Out * far);
		}

		/// <summary>
		/// Adds the road around a box's edge, joined at its corners and at the given points on its sides
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="joins">The points on each side, by its index into CityLayout.Sides</param>
		private void AddLoop(CityLayout.Box box, List<Vector2>[] joins)
		{
			for (int side = 0; side < 4; side++)
			{
				Vector2 axis = CityWalls.AxisOf(side);
				Vector2 across = CityLayout.Sides[side] * CityLayout.Reach(box, side);
				// The side's two corners, from the low end of its axis to the high end, with the joins between
				List<Vector2> points = new List<Vector2>(joins[side]);
				points.Add(across + axis * Vector2.Dot(box.Min, axis));
				points.Add(across + axis * Vector2.Dot(box.Max, axis));
				AddChain(points, axis);
			}
		}

		/// <summary>
		/// Adds a straight road through points, each joined to the next along a direction
		/// </summary>
		/// <param name="points">The points, in any order</param>
		/// <param name="along">The way the road runs</param>
		private void AddChain(List<Vector2> points, Vector2 along)
		{
			List<Vector2> sorted = new List<Vector2>(points);
			sorted.Sort((Vector2 a, Vector2 b) => Vector2.Dot(a, along).CompareTo(Vector2.Dot(b, along)));
			for (int i = 1; i < sorted.Count; i++)
			{
				AddEdge(Node(sorted[i - 1]), Node(sorted[i]), false);
			}
		}

		/// <summary>
		/// Finds the network's point at a spot, adding it when there's none within Merge
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The point's index</returns>
		private int Node(Vector2 point)
		{
			for (int i = 0; i < nodes.Count; i++)
			{
				if ((nodes[i] - point).sqrMagnitude <= Merge * Merge)
				{
					return(i);
				}
			}
			nodes.Add(point);
			return(nodes.Count - 1);
		}

		/// <summary>
		/// Adds a stretch of road between two of the network's points, unless they're the same one
		/// </summary>
		/// <param name="a">One point's index</param>
		/// <param name="b">The other's</param>
		/// <param name="outside">Whether it's outside the walls</param>
		private void AddEdge(int a, int b, bool outside)
		{
			if (a != b && !edges.Exists((Edge edge) => (edge.A == a && edge.B == b) || (edge.A == b && edge.B == a)))
			{
				edges.Add(new Edge { A = a, B = b, Outside = outside });
			}
		}

		/// <summary>
		/// Works out where a walk's end counts as being for its way along the roads (see Route) - a spot up on the walls
		/// or in a tower, where they jut out past the walls' line, counts as the nearest spot CityGates.GatewayIn inside
		/// the line, clear of the gateways, since the way down from it and up to it is inside the walls. Any other spot
		/// counts as where it is
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="point">The spot, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it is, in meters</param>
		/// <returns>Where it counts as being, in the city's coordinates</returns>
		internal static Vector2 WalkEnd(CityLayout.Box line, float moatFrom, Vector2 point, float rise)
		{
			if (line.Contains(point) || CityGates.ShutOut(line, moatFrom, point, rise))
			{
				return(point);
			}
			CityLayout.Box inner = line.Grow(-CityGates.GatewayIn);
			return(Vector2.Max(inner.Min, Vector2.Min(inner.Max, point)));
		}

		/// <summary>
		/// Works out the way along the roads from one spot to another, at least one of them inside the walls - out of a
		/// building by its door and path, along the roads by the shortest way, and in by the other's path and door. A
		/// spot past the walls' line counts as outside them, so one up on the walls or in a tower goes through WalkEnd
		/// first
		/// </summary>
		/// <param name="from">Where the walk starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>The points to walk through, ending at the spot it's going to, or null when there's no way along the
		/// roads - both spots outside the walls, or outside with no farm path to join</returns>
		internal List<Vector2> Route(Vector2 from, Vector2 to)
		{
			bool fromInside = line.Contains(from);
			bool toInside = line.Contains(to);
			if ((!fromInside && !toInside) || !Join(from, fromInside, out List<Vector2> fromChain, out int fromEdge, out Vector2 fromAt) || !Join(to, toInside, out List<Vector2> toChain, out int toEdge, out Vector2 toAt))
			{
				return(null);
			}
			List<Vector2> points = new List<Vector2>(nodes) { fromAt, toAt };
			int start = nodes.Count;
			int end = nodes.Count + 1;
			List<KeyValuePair<int, int>> links = new List<KeyValuePair<int, int>>();
			foreach (Edge edge in edges)
			{
				links.Add(new KeyValuePair<int, int>(edge.A, edge.B));
			}
			links.Add(new KeyValuePair<int, int>(edges[fromEdge].A, start));
			links.Add(new KeyValuePair<int, int>(start, edges[fromEdge].B));
			links.Add(new KeyValuePair<int, int>(edges[toEdge].A, end));
			links.Add(new KeyValuePair<int, int>(end, edges[toEdge].B));
			if (fromEdge == toEdge)
			{
				links.Add(new KeyValuePair<int, int>(start, end));
			}
			List<int> path = Shortest(points, links, start, end);
			if (path == null)
			{
				return(null);
			}
			List<Vector2> route = new List<Vector2>(fromChain);
			foreach (int index in path)
			{
				route.Add(points[index]);
			}
			toChain.Reverse();
			route.AddRange(toChain);
			route.Add(to);
			return(Simplify(from, route));
		}

		/// <summary>
		/// Works out how a spot joins the network - by its building's path when it's inside one, onto the nearest stretch
		/// inside the walls for a spot inside them, or onto the nearest farm path for one outside
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="inside">Whether it's inside the walls</param>
		/// <param name="chain">The points from the spot to where it joins, the door and the end of its path, or none</param>
		/// <param name="edge">The stretch it joins</param>
		/// <param name="at">Where on the stretch it joins</param>
		/// <returns>False when there's no stretch for it to join</returns>
		private bool Join(Vector2 point, bool inside, out List<Vector2> chain, out int edge, out Vector2 at)
		{
			chain = new List<Vector2>();
			Vector2 entry = point;
			if (inside)
			{
				Spur best = default(Spur);
				float nearest = float.MaxValue;
				foreach (Spur spur in spurs)
				{
					float distance = (spur.Door - point).sqrMagnitude;
					if (spur.Building.Contains(point) && distance < nearest)
					{
						best = spur;
						nearest = distance;
					}
				}
				if (nearest < float.MaxValue)
				{
					chain.Add(best.Door);
					chain.Add(best.Road);
					entry = best.Road;
				}
			}
			edge = -1;
			at = entry;
			float closest = float.MaxValue;
			for (int i = 0; i < edges.Count; i++)
			{
				if (edges[i].Outside == inside)
				{
					continue;
				}
				Vector2 on = Closest(entry, nodes[edges[i].A], nodes[edges[i].B]);
				float distance = (on - entry).sqrMagnitude;
				if (distance < closest)
				{
					closest = distance;
					edge = i;
					at = on;
				}
			}
			return(edge >= 0);
		}

		/// <summary>
		/// Finds the point on a line between two points nearest a spot
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="a">One end of the line</param>
		/// <param name="b">The other end</param>
		/// <returns>The point</returns>
		internal static Vector2 Closest(Vector2 point, Vector2 a, Vector2 b)
		{
			Vector2 along = b - a;
			float length = along.sqrMagnitude;
			float t = ((length > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(point - a, along) / length) : 0f);
			return(a + along * t);
		}

		/// <summary>
		/// Finds the shortest way between two points of a network
		/// </summary>
		/// <param name="points">Its points</param>
		/// <param name="links">The stretches between them, by their indexes, each walked either way</param>
		/// <param name="start">The index of the point it starts at</param>
		/// <param name="end">The index of the point it ends at</param>
		/// <returns>The indexes of the points along the way, both ends included, or null when there's none</returns>
		private static List<int> Shortest(List<Vector2> points, List<KeyValuePair<int, int>> links, int start, int end)
		{
			float[] distance = new float[points.Count];
			int[] previous = new int[points.Count];
			bool[] done = new bool[points.Count];
			for (int i = 0; i < points.Count; i++)
			{
				distance[i] = float.MaxValue;
				previous[i] = -1;
			}
			distance[start] = 0f;
			while (true)
			{
				int current = -1;
				for (int i = 0; i < points.Count; i++)
				{
					if (!done[i] && distance[i] < float.MaxValue && (current < 0 || distance[i] < distance[current]))
					{
						current = i;
					}
				}
				if (current < 0 || current == end)
				{
					break;
				}
				done[current] = true;
				foreach (KeyValuePair<int, int> link in links)
				{
					int other = ((link.Key == current) ? link.Value : ((link.Value == current) ? link.Key : -1));
					if (other < 0 || done[other])
					{
						continue;
					}
					float through = distance[current] + Vector2.Distance(points[current], points[other]);
					if (through < distance[other])
					{
						distance[other] = through;
						previous[other] = current;
					}
				}
			}
			if (distance[end] == float.MaxValue)
			{
				return(null);
			}
			List<int> path = new List<int>();
			for (int at = end; at >= 0; at = previous[at])
			{
				path.Add(at);
			}
			path.Reverse();
			return(path);
		}

		/// <summary>
		/// Leaves out of a way the points within Merge of the one before, the start included
		/// </summary>
		/// <param name="from">Where the walk starts</param>
		/// <param name="route">The points to walk through</param>
		/// <returns>The points left</returns>
		private static List<Vector2> Simplify(Vector2 from, List<Vector2> route)
		{
			List<Vector2> kept = new List<Vector2>();
			Vector2 last = from;
			for (int i = 0; i < route.Count; i++)
			{
				bool final = (i == route.Count - 1);
				if (!final && (route[i] - last).sqrMagnitude <= Merge * Merge)
				{
					continue;
				}
				kept.Add(route[i]);
				last = route[i];
			}
			return(kept);
		}
	}
}
