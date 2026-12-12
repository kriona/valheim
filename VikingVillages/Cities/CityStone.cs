using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Plains' huge standing stone a city gets in the roomiest spot inside its walls, when it has a spot with room
	/// for one - the stone and the dirt the game paints around its foot kept Clearance clear of the buildings, roads,
	/// paths, the plaza and everything else the designs put up, and inside the walls' ring road. The game breaks it into
	/// rock to mine with one pickaxe hit, but the city's can't be mined (see CityStonePatches)
	/// </summary>
	internal static class CityStone
	{
		/// <summary>
		/// The stone's prefab - the Plains' rock pillar, about 44 meters tall
		/// </summary>
		internal const string Prefab = "HeathRockPillar";

		/// <summary>
		/// On the stone, marks it as a city's, which can't be mined
		/// </summary>
		internal static readonly int StoneKey = "kriona.VikingVillages.cityStone".GetStableHashCode();

		/// <summary>
		/// Half the ground the stone takes across (x) and deep (z) before it's turned, in meters - its mesh's widest
		/// reach, taking in how far its middle stands off its prefab's
		/// </summary>
		internal static readonly Vector2 Half = new Vector2(5.1f, 6.42f);

		/// <summary>
		/// How far from its middle the game paints the ground around the stone's foot dirt, in meters - its terrain
		/// modifier's paint radius
		/// </summary>
		internal const float PaintRadius = 6f;

		/// <summary>
		/// How far the stone and its dirt keep from everything else in the city, in meters, so there's room to walk
		/// around it
		/// </summary>
		internal const float Clearance = 2f;

		/// <summary>
		/// How far the stone is sunk into the ground, in meters, so no gap shows under the edges of its foot
		/// </summary>
		internal const float Sink = 0.5f;

		/// <summary>
		/// How far apart the spots tried for the stone are, and the points along a path checked for how near it comes,
		/// in meters
		/// </summary>
		private const float Step = 1f;
		private const float PathStep = 0.5f;

		/// <summary>
		/// What the city's seed is mixed with for the random that picks which way round the stone stands, so it leaves
		/// the layout's picks as they are
		/// </summary>
		internal const int Salt = 0x3c6ef372;

		/// <summary>
		/// A stretch of path - its two ends and how far each side of its line it reaches
		/// </summary>
		internal struct Path
		{
			public Vector2 From;
			public Vector2 To;
			public float Half;
		}

		/// <summary>
		/// What the stone keeps clear of - the ground inside the walls' ring road it has to stay inside, the ground the
		/// buildings, the plaza and the roads take, the paths, and the spots everything else stands at
		/// </summary>
		internal class Obstacles
		{
			public CityLayout.Box Inside;
			public List<CityLayout.Box> Boxes = new List<CityLayout.Box>();
			public List<Path> Paths = new List<Path>();
			public List<Vector2> Points = new List<Vector2>();
		}

		/// <summary>
		/// A spot the stone fits - its middle, whether it's turned a quarter, and how far its ground is from the nearest
		/// thing it keeps clear of
		/// </summary>
		internal struct Spot
		{
			public Vector2 Center;
			public bool Turned;
			public float Room;
		}

		/// <summary>
		/// Adds the city's standing stone to its plan at the roomiest spot it fits, when there is one - turned either way
		/// round at random
		/// </summary>
		/// <param name="plan">The city's plan, with its buildings, walls, paths and lanterns</param>
		/// <param name="random">The stone's random</param>
		/// <returns>True when it has a stone</returns>
		internal static bool Add(CityPlan plan, System.Random random)
		{
			if (!Find(Of(plan), out Spot spot))
			{
				return(false);
			}
			float yaw = (spot.Turned ? 90f : 0f) + random.Next(2) * 180f;
			plan.Items.Add(new CityPlan.Item { Kind = CityPlan.ItemKind.Prefab, Prefab = Prefab, Position = new Vector3(spot.Center.x, -Sink, spot.Center.y), Rotation = CityPlan.Yaw(yaw), Building = -1 });
			return(true);
		}

		/// <summary>
		/// Gathers what the stone keeps clear of in a city - the buildings, the plaza and its road, every road and lane,
		/// the paths to the doors and from the designs' edges, and every piece, tree or plant not already inside a
		/// building's or the plaza's ground, like the lanterns along the gates' roads
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>What it keeps clear of</returns>
		internal static Obstacles Of(CityPlan plan)
		{
			Obstacles obstacles = new Obstacles();
			obstacles.Inside = plan.Walls.RingInner;
			obstacles.Boxes.Add(plan.Layout.PlazaRoad);
			foreach (CityPlan.Building building in plan.Buildings)
			{
				obstacles.Boxes.Add(building.Placed.Box);
			}
			foreach (CityLayout.Road road in plan.Walls.Roads)
			{
				obstacles.Boxes.Add(road.Box);
			}
			foreach (KeyValuePair<Vector2, Vector2> path in plan.DoorPaths)
			{
				obstacles.Paths.Add(new Path { From = path.Key, To = path.Value, Half = 1f });
			}
			foreach (CityPlan.EdgePath path in plan.EdgePaths)
			{
				obstacles.Paths.Add(new Path { From = path.From, To = path.To, Half = path.Half });
			}
			foreach (CityPlan.Item item in plan.Items)
			{
				Vector2 point = new Vector2(item.Position.x, item.Position.z);
				if (obstacles.Inside.Contains(point) && !obstacles.Boxes.Exists((CityLayout.Box box) => box.Contains(point)))
				{
					obstacles.Points.Add(point);
				}
			}
			return(obstacles);
		}

		/// <summary>
		/// Finds the roomiest spot the stone fits - the one whose ground, with the dirt around its foot, lies farthest
		/// from the nearest thing it keeps clear of, at least Clearance, trying spots Step apart either way round
		/// </summary>
		/// <param name="obstacles">What it keeps clear of</param>
		/// <param name="spot">The spot, when there is one</param>
		/// <returns>True when it fits anywhere</returns>
		internal static bool Find(Obstacles obstacles, out Spot spot)
		{
			spot = new Spot();
			bool found = false;
			foreach (bool turned in new[] { false, true })
			{
				Vector2 half = ClearHalf(turned);
				for (float x = obstacles.Inside.Min.x + half.x; x <= obstacles.Inside.Max.x - half.x; x += Step)
				{
					for (float z = obstacles.Inside.Min.y + half.y; z <= obstacles.Inside.Max.y - half.y; z += Step)
					{
						Vector2 center = new Vector2(x, z);
						float room = Room(obstacles, CityLayout.Box.Around(center, half), (found ? spot.Room : Clearance));
						if (room < Clearance || (found && room <= spot.Room))
						{
							continue;
						}
						spot = new Spot { Center = center, Turned = turned, Room = room };
						found = true;
					}
				}
			}
			return(found);
		}

		/// <summary>
		/// Gets half the ground the stone and the dirt around its foot take, either way round
		/// </summary>
		/// <param name="turned">Whether it's turned a quarter</param>
		/// <returns>Half its ground across (x) and deep (z)</returns>
		internal static Vector2 ClearHalf(bool turned)
		{
			Vector2 half = new Vector2(Mathf.Max(Half.x, PaintRadius), Mathf.Max(Half.y, PaintRadius));
			return(turned ? new Vector2(half.y, half.x) : half);
		}

		/// <summary>
		/// Works out how far a stretch of ground lies from the nearest thing the stone keeps clear of, and from the edges
		/// of the ground it has to stay inside - stopping once it's nearer than enough, since the spot is no use then
		/// </summary>
		/// <param name="obstacles">What it keeps clear of</param>
		/// <param name="ground">The ground</param>
		/// <param name="enough">The least room that's any use, in meters</param>
		/// <returns>The room, in meters, below enough when it stopped early, and below 0 when the ground runs outside what
		/// it has to stay inside</returns>
		internal static float Room(Obstacles obstacles, CityLayout.Box ground, float enough)
		{
			CityLayout.Box inside = obstacles.Inside;
			float room = Mathf.Min(Mathf.Min(ground.Min.x - inside.Min.x, inside.Max.x - ground.Max.x), Mathf.Min(ground.Min.y - inside.Min.y, inside.Max.y - ground.Max.y));
			for (int i = 0; i < obstacles.Boxes.Count && room >= enough; i++)
			{
				room = Mathf.Min(room, Between(ground, obstacles.Boxes[i]));
			}
			for (int i = 0; i < obstacles.Paths.Count && room >= enough; i++)
			{
				Path path = obstacles.Paths[i];
				float length = Vector2.Distance(path.From, path.To);
				int steps = Mathf.Max(1, Mathf.CeilToInt(length / PathStep));
				for (int s = 0; s <= steps; s++)
				{
					room = Mathf.Min(room, ground.DistanceTo(Vector2.Lerp(path.From, path.To, s / (float)steps)) - path.Half);
				}
			}
			for (int i = 0; i < obstacles.Points.Count && room >= enough; i++)
			{
				room = Mathf.Min(room, ground.DistanceTo(obstacles.Points[i]));
			}
			return(room);
		}

		/// <summary>
		/// Gets how far apart two boxes are, 0 when they touch or overlap
		/// </summary>
		/// <param name="a">One box</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		internal static float Between(CityLayout.Box a, CityLayout.Box b)
		{
			float x = Mathf.Max(Mathf.Max(b.Min.x - a.Max.x, a.Min.x - b.Max.x), 0f);
			float y = Mathf.Max(Mathf.Max(b.Min.y - a.Max.y, a.Min.y - b.Max.y), 0f);
			return(Mathf.Sqrt(x * x + y * y));
		}
	}
}
