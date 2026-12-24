using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Ground;
using UnityEngine;
using UnityEngine.AI;

namespace KrionaDevTools
{
	/// <summary>
	/// One look at the navmesh the humanoids walk on around a spot, for zz_navmesh to draw (see NavmeshView), done a
	/// few milliseconds at a time so following the player doesn't stall the game. The game keeps a navmesh for each size
	/// of creature and Unity only gives them all together, so the humanoids' is found point by point on a grid (see
	/// NavmeshGrid) with the game's own query filter for them, each point linked to its neighbors where the way between
	/// them stays on it, and then the points joined to the spot are found. The points found in each column are kept for
	/// ColumnLife seconds, so the next look, a few steps on, only searches the columns it hasn't seen
	/// </summary>
	internal class NavmeshScan
	{
		/// <summary>
		/// How far apart the grid's columns are, in meters
		/// </summary>
		private const float Step = 0.5f;

		/// <summary>
		/// How tall the bands of heights a column is searched over are, in meters, and how far below a band and above it
		/// the search reaches - so it reaches at least that far from the spot, and stays the same while the spot moves
		/// within its band
		/// </summary>
		private const float BandHeight = 4f;
		private const float Below = 6f;
		private const float Above = 10f;

		/// <summary>
		/// How far apart the heights a column is searched from are, in meters, and how far from each one a point on the
		/// navmesh is taken - a little more than half the gap, so no floor falls between them
		/// </summary>
		private const float HeightStep = 0.5f;
		private const float SampleReach = 0.3f;

		/// <summary>
		/// How far apart in height two points of a column have to be to be two floors of navmesh, in meters
		/// </summary>
		private const float FloorGap = 1f;

		/// <summary>
		/// How far up or down a neighbor's point can be for the two to be linked, in meters - a stair's rise over a step
		/// of the grid, with room to spare
		/// </summary>
		private const float MostRise = 1.2f;

		/// <summary>
		/// How long the way between two neighbors either side of a tile edge can be, through the links along it, for the
		/// two to be linked, in meters - a link up stairs starts a little back from the edge and climbs as it crosses,
		/// so the way through it is longer than the gap
		/// </summary>
		private const float SeamDetour = 5f;

		/// <summary>
		/// How many columns on a point looks past empty ones for the next with navmesh - each tile's navmesh stops a
		/// little short of its edge, leaving a column or two between two tiles with none, which only the game's links
		/// along the edge cross
		/// </summary>
		private const int GapColumns = 3;

		/// <summary>
		/// How far from the spot the point it stands on can be, and how far from a ladder's foot or head the point it
		/// joins, in meters
		/// </summary>
		private const float StandReach = 2f;
		private const float LadderReach = 1.5f;

		/// <summary>
		/// How long the points found in a column are kept, in seconds, so the navmesh the game builds again since shows
		/// </summary>
		private const float ColumnLife = 10f;

		/// <summary>
		/// The points found in a column over a band of heights, and when, by Time.time
		/// </summary>
		private class Column
		{
			public List<Vector3> Points;
			public float Found;
		}

		/// <summary>
		/// The columns searched, by their place on the world's columns and their band of heights
		/// </summary>
		private static readonly Dictionary<Vector3Int, Column> columns = new Dictionary<Vector3Int, Column>();

		/// <summary>
		/// What the look is doing - searching the columns, linking their points, or done
		/// </summary>
		private enum Phase
		{
			Search,
			Link,
			Done
		}

		/// <summary>
		/// The spot looked around and how far out, in meters, and the grid of what's found
		/// </summary>
		public readonly Vector3 At;
		public readonly float Radius;
		public readonly NavmeshGrid Grid;

		/// <summary>
		/// Whether the game had built every navmesh tile within reach when the look started
		/// </summary>
		public readonly bool AllBuilt;

		/// <summary>
		/// The indices of the links made across a tile edge, through the links the game lays along it, and of the first
		/// ladder link, which come after the rest
		/// </summary>
		public readonly HashSet<int> Seams = new HashSet<int>();
		public int FirstLadder { get; private set; }

		/// <summary>
		/// How many ladder links were linked, the point the spot stands on (-1 for none), and for each point whether
		/// it's joined to that one - set once the look is done
		/// </summary>
		public int Ladders { get; private set; }
		public int Start { get; private set; } = -1;
		public bool[] Joined { get; private set; }

		/// <summary>
		/// How long the look has worked, over every frame, in milliseconds
		/// </summary>
		public long Milliseconds => worked.ElapsedMilliseconds;

		/// <summary>
		/// The humanoids' query filter, how wide a navmesh tile is in meters, the path a way across a tile edge is worked
		/// out in, and the band of heights searched
		/// </summary>
		private readonly NavMeshQueryFilter filter;
		private readonly float tileSize;
		private readonly NavMeshPath path = new NavMeshPath();
		private readonly int band;

		/// <summary>
		/// What the look is doing, the next column it does it for, and the time it's worked
		/// </summary>
		private Phase phase = Phase.Search;
		private int next;
		private readonly Stopwatch worked = new Stopwatch();

		/// <summary>
		/// Starts a look around a spot, poking the navmesh tiles there that the game hasn't built yet so it builds them
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		public NavmeshScan(Vector3 at, float radius)
		{
			At = at;
			Radius = radius;
			Grid = new NavmeshGrid(at, radius, Step);
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			tileSize = Pathfinding.instance.m_tileSize;
			band = NavmeshGrid.Band(at.y, BandHeight);
			AllBuilt = NavmeshPoints.TilesBuiltSince(at, radius, 0f, Pathfinding.AgentType.Humanoid);
		}

		/// <summary>
		/// Forgets the columns searched - all of them, or those found more than ColumnLife seconds ago
		/// </summary>
		/// <param name="all">Whether to forget all of them</param>
		public static void Forget(bool all)
		{
			if (all)
			{
				columns.Clear();
				return;
			}
			List<Vector3Int> old = new List<Vector3Int>();
			foreach (KeyValuePair<Vector3Int, Column> each in columns)
			{
				if (Time.time - each.Value.Found > ColumnLife)
				{
					old.Add(each.Key);
				}
			}
			foreach (Vector3Int key in old)
			{
				columns.Remove(key);
			}
		}

		/// <summary>
		/// Carries the look on for up to a time, a column at a time
		/// </summary>
		/// <param name="budget">How long it can work for, in milliseconds</param>
		/// <returns>True when it's done</returns>
		public bool Work(double budget)
		{
			Stopwatch watch = Stopwatch.StartNew();
			worked.Start();
			int count = Grid.Size * Grid.Size;
			while (phase != Phase.Done && watch.Elapsed.TotalMilliseconds < budget)
			{
				int x = next % Grid.Size;
				int z = next / Grid.Size;
				if (phase == Phase.Search)
				{
					Search(x, z);
				}
				else
				{
					foreach (int point in Grid.PointsIn(x, z))
					{
						LinkTo(point, NextPoints(x, z, 1, 0));
						LinkTo(point, NextPoints(x, z, 0, 1));
					}
				}
				next++;
				if (next < count)
				{
					continue;
				}
				next = 0;
				if (phase == Phase.Search)
				{
					phase = Phase.Link;
				}
				else
				{
					Finish();
				}
			}
			worked.Stop();
			return(phase == Phase.Done);
		}

		/// <summary>
		/// Adds a column's points on the navmesh to the grid, searching it down through its band of heights unless it
		/// was searched in the last ColumnLife seconds
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		private void Search(int x, int z)
		{
			Vector2Int place = Grid.WorldColumn(x, z);
			Vector3Int key = new Vector3Int(place.x, place.y, band);
			if (!columns.TryGetValue(key, out Column column) || Time.time - column.Found > ColumnLife)
			{
				column = new Column { Points = new List<Vector3>(), Found = Time.time };
				float bottom = band * BandHeight;
				for (float y = bottom + BandHeight + Above; y >= bottom - Below; y -= HeightStep)
				{
					Vector3 middle = Grid.ColumnMiddle(x, z, y);
					if (NavMesh.SamplePosition(middle, out NavMeshHit hit, SampleReach, filter) && NavmeshGrid.InColumn(middle, hit.position, Step))
					{
						column.Points.Add(hit.position);
					}
				}
				columns[key] = column;
			}
			foreach (Vector3 point in column.Points)
			{
				Grid.Add(x, z, point, FloorGap);
			}
		}

		/// <summary>
		/// Finds the points of the next column on from a column along x or z that has any, looking up to GapColumns on -
		/// one past an empty column is linked to only across a tile edge, since LinkTo's straight look along the
		/// navmesh fails across a gap in it
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <param name="stepX">1 to look along x, else 0</param>
		/// <param name="stepZ">1 to look along z, else 0</param>
		/// <returns>The points, empty when the next GapColumns columns have none</returns>
		private IList<int> NextPoints(int x, int z, int stepX, int stepZ)
		{
			for (int k = 1; k <= GapColumns; k++)
			{
				IList<int> points = Grid.PointsIn(x + stepX * k, z + stepZ * k);
				if (points.Count > 0)
				{
					return(points);
				}
			}
			return(System.Array.Empty<int>());
		}

		/// <summary>
		/// Links a point to each point of a neighboring column within MostRise of its height for each column between them
		/// that the navmesh joins it to - straight along it, or for two either side of a tile edge, by a way no longer
		/// than SeamDetour through the links the game lays along the edge (see Pathfinding.ConnectAlongEdge), since a
		/// straight look along the navmesh stops at every tile's edge. The rise allowed grows with the columns crossed,
		/// so stairs stay joined across the empty columns at a tile edge
		/// </summary>
		/// <param name="point">The point's index into the grid's points</param>
		/// <param name="others">The neighboring column's points</param>
		private void LinkTo(int point, IList<int> others)
		{
			Vector3 from = Grid.Points[point];
			foreach (int other in others)
			{
				Vector3 to = Grid.Points[other];
				float columns = Mathf.Max(1f, Mathf.Round(Utils.DistanceXZ(from, to) / Step));
				if (Mathf.Abs(to.y - from.y) > MostRise * columns)
				{
					continue;
				}
				if (!NavMesh.Raycast(from, to, out NavMeshHit _, filter))
				{
					Grid.Links.Add(new Vector2Int(point, other));
				}
				else if (NavmeshPoints.AcrossTileEdge(from, to, tileSize) && NavMesh.CalculatePath(from, to, filter, path) && path.status == NavMeshPathStatus.PathComplete && NavmeshPoints.PathLength(path.corners) <= SeamDetour)
				{
					Seams.Add(Grid.Links.Count);
					Grid.Links.Add(new Vector2Int(point, other));
				}
			}
		}

		/// <summary>
		/// Ends the look - linking the points at the foot and head of each ladder link, and finding the points joined to
		/// the one the spot stands on
		/// </summary>
		private void Finish()
		{
			FirstLadder = Grid.Links.Count;
			Ladders = LinkLadders();
			Start = Grid.Nearest(At, StandReach);
			Joined = Grid.JoinedTo(Start);
			phase = Phase.Done;
		}

		/// <summary>
		/// Links the points at the foot and head of each ladder link within the grid, so a floor Viking Villages' Vikings
		/// reach by a ladder counts as joined (see VikingNavmesh)
		/// </summary>
		/// <returns>How many ladder links were linked</returns>
		private int LinkLadders()
		{
			int count = 0;
			Vector3[] ends = VikingNavmesh.LadderEnds();
			for (int i = 0; i + 1 < ends.Length; i += 2)
			{
				if (Utils.DistanceXZ(ends[i], At) > Radius + LadderReach && Utils.DistanceXZ(ends[i + 1], At) > Radius + LadderReach)
				{
					continue;
				}
				int foot = Grid.Nearest(ends[i], LadderReach);
				int head = Grid.Nearest(ends[i + 1], LadderReach);
				if (foot >= 0 && head >= 0 && foot != head)
				{
					Grid.Links.Add(new Vector2Int(foot, head));
					count++;
				}
			}
			return(count);
		}
	}
}
