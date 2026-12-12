using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The points the kri_vv_navmesh command finds on the navmesh, a grid of columns with a point for each floor of
	/// navmesh in a column, the links between them, and which of them join a starting point (see NavmeshView)
	/// </summary>
	internal class NavmeshGrid
	{
		/// <summary>
		/// The grid's columns across x and z, and how far apart they are, in meters
		/// </summary>
		public readonly int Size;
		public readonly float Step;

		/// <summary>
		/// The grid's corner, the middle of its first column
		/// </summary>
		public readonly Vector3 Corner;

		/// <summary>
		/// Every point found, and the points of each column, by the column's index (see ColumnOf)
		/// </summary>
		public readonly List<Vector3> Points = new List<Vector3>();
		private readonly List<int>[] columns;

		/// <summary>
		/// The links between points, as pairs of their indices into Points
		/// </summary>
		public readonly List<Vector2Int> Links = new List<Vector2Int>();

		/// <summary>
		/// Makes an empty grid of columns around a middle, its columns on the world's multiples of the step, so the
		/// columns of grids made around different spots line up and what's found in one can be kept for the next (see
		/// WorldColumn)
		/// </summary>
		/// <param name="middle">The grid's middle</param>
		/// <param name="radius">How far it reaches out from its middle along x and z, in meters</param>
		/// <param name="step">How far apart its columns are, in meters</param>
		public NavmeshGrid(Vector3 middle, float radius, float step)
		{
			Step = step;
			int half = Mathf.CeilToInt(radius / step);
			Size = half * 2 + 1;
			Corner = new Vector3((Mathf.Round(middle.x / step) - half) * step, middle.y, (Mathf.Round(middle.z / step) - half) * step);
			columns = new List<int>[Size * Size];
		}

		/// <summary>
		/// Gets a column's place on the world's columns, the multiples of the step its middle lies on along x and z
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <returns>Its place</returns>
		public Vector2Int WorldColumn(int x, int z)
		{
			return(new Vector2Int(Mathf.RoundToInt(Corner.x / Step) + x, Mathf.RoundToInt(Corner.z / Step) + z));
		}

		/// <summary>
		/// Finds which band of heights a height falls in, the bands a height apart starting at 0
		/// </summary>
		/// <param name="y">The height</param>
		/// <param name="height">How tall a band is, in meters</param>
		/// <returns>The band's index</returns>
		internal static int Band(float y, float height)
		{
			return(Mathf.FloorToInt(y / height));
		}

		/// <summary>
		/// Gets the middle of a column, at a height
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <param name="y">The height</param>
		/// <returns>The point</returns>
		public Vector3 ColumnMiddle(int x, int z, float y)
		{
			return(new Vector3(Corner.x + x * Step, y, Corner.z + z * Step));
		}

		/// <summary>
		/// Gets a column's index into the grid's columns
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <returns>The index, or -1 when it's outside the grid</returns>
		public int ColumnOf(int x, int z)
		{
			return((x < 0 || z < 0 || x >= Size || z >= Size) ? -1 : (z * Size + x));
		}

		/// <summary>
		/// Checks whether a point found on the navmesh from the middle of a column lies in that column, seen from above -
		/// within half a step of its middle along x and z, so a point on a neighbor's floor isn't counted twice
		/// </summary>
		/// <param name="middle">The column's middle</param>
		/// <param name="found">The point found</param>
		/// <param name="step">How far apart the columns are, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool InColumn(Vector3 middle, Vector3 found, float step)
		{
			float half = step / 2f;
			return(Mathf.Abs(found.x - middle.x) <= half && Mathf.Abs(found.z - middle.z) <= half);
		}

		/// <summary>
		/// Adds a point found on the navmesh to a column, unless the column has one within a gap of its height already
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <param name="point">The point</param>
		/// <param name="gap">How far apart in height two points of a column have to be to both count, in meters</param>
		/// <returns>True when it was added</returns>
		public bool Add(int x, int z, Vector3 point, float gap)
		{
			int column = ColumnOf(x, z);
			if (column < 0)
			{
				return(false);
			}
			List<int> found = columns[column];
			if (found == null)
			{
				found = new List<int>();
				columns[column] = found;
			}
			foreach (int each in found)
			{
				if (Mathf.Abs(Points[each].y - point.y) < gap)
				{
					return(false);
				}
			}
			found.Add(Points.Count);
			Points.Add(point);
			return(true);
		}

		/// <summary>
		/// Gets the indices of a column's points into Points
		/// </summary>
		/// <param name="x">The column's index along x</param>
		/// <param name="z">The column's index along z</param>
		/// <returns>The indices, empty for a column with none or outside the grid</returns>
		public IList<int> PointsIn(int x, int z)
		{
			int column = ColumnOf(x, z);
			return((column >= 0 && columns[column] != null) ? (IList<int>)columns[column] : System.Array.Empty<int>());
		}

		/// <summary>
		/// Finds the point nearest a spot, within a reach of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How far from it the point can be, in meters</param>
		/// <returns>The point's index into Points, or -1 when there's none that near</returns>
		public int Nearest(Vector3 spot, float reach)
		{
			int nearest = -1;
			float nearestDistance = reach;
			for (int i = 0; i < Points.Count; i++)
			{
				float distance = Vector3.Distance(Points[i], spot);
				if (distance <= nearestDistance)
				{
					nearest = i;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the points joined to a starting point by the links, through any number of them
		/// </summary>
		/// <param name="start">The starting point's index into Points, or -1 for none</param>
		/// <returns>For each point, whether it's joined to the start - the start itself included</returns>
		public bool[] JoinedTo(int start)
		{
			bool[] joined = new bool[Points.Count];
			if (start < 0 || start >= Points.Count)
			{
				return(joined);
			}
			List<int>[] next = new List<int>[Points.Count];
			foreach (Vector2Int link in Links)
			{
				(next[link.x] ?? (next[link.x] = new List<int>())).Add(link.y);
				(next[link.y] ?? (next[link.y] = new List<int>())).Add(link.x);
			}
			Stack<int> open = new Stack<int>();
			joined[start] = true;
			open.Push(start);
			while (open.Count > 0)
			{
				int point = open.Pop();
				if (next[point] == null)
				{
					continue;
				}
				foreach (int other in next[point])
				{
					if (!joined[other])
					{
						joined[other] = true;
						open.Push(other);
					}
				}
			}
			return(joined);
		}

		/// <summary>
		/// Checks whether two points lie in different navmesh tiles, seen from above (see NavmeshPoints.TileIndex)
		/// </summary>
		/// <param name="from">One point</param>
		/// <param name="to">The other</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>True when they do</returns>
		internal static bool AcrossTileEdge(Vector3 from, Vector3 to, float tileSize)
		{
			return(Kriona.Ground.NavmeshPoints.TileIndex(from.x, tileSize) != Kriona.Ground.NavmeshPoints.TileIndex(to.x, tileSize) || Kriona.Ground.NavmeshPoints.TileIndex(from.z, tileSize) != Kriona.Ground.NavmeshPoints.TileIndex(to.z, tileSize));
		}

		/// <summary>
		/// Finds the edges between navmesh tiles along one axis within a stretch of it
		/// </summary>
		/// <param name="from">Where the stretch starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>The edges' coordinates, lowest first</returns>
		internal static List<float> TileEdges(float from, float to, float tileSize)
		{
			List<float> edges = new List<float>();
			for (int tile = Kriona.Ground.NavmeshPoints.TileIndex(from, tileSize) + 1; tile <= Kriona.Ground.NavmeshPoints.TileIndex(to, tileSize); tile++)
			{
				edges.Add(tile * tileSize - tileSize / 2f);
			}
			return(edges);
		}

		/// <summary>
		/// Measures a path along its corners
		/// </summary>
		/// <param name="corners">The path's corners, in order</param>
		/// <returns>Its length, in meters</returns>
		internal static float PathLength(Vector3[] corners)
		{
			float length = 0f;
			for (int i = 1; i < corners.Length; i++)
			{
				length += Vector3.Distance(corners[i - 1], corners[i]);
			}
			return(length);
		}

		/// <summary>
		/// Counts the links each point has
		/// </summary>
		/// <returns>For each point, how many links it has</returns>
		public int[] LinkCounts()
		{
			int[] counts = new int[Points.Count];
			foreach (Vector2Int link in Links)
			{
				counts[link.x]++;
				counts[link.y]++;
			}
			return(counts);
		}
	}
}
