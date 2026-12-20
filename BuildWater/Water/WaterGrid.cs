using System.Collections.Generic;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// A shape cut into small square cells, on the ground plane, so the part of a piece that pokes out past a wall can be
	/// told apart from the part the walls hold in, and left out (see WaterSeal)
	/// </summary>
	/// <remarks>
	/// The cells follow the piece's square, CellsPerMeter to a meter, and a cell the shape's curve cuts through holds
	/// only the shape's part of it. The stretches of the shape's sides, one per cell they run along, each belong to the
	/// cell just inside them
	/// </remarks>
	internal class WaterGrid
	{
		/// <summary>
		/// How many cells to a meter
		/// </summary>
		public const int CellsPerMeter = 6;

		/// <summary>
		/// A cell's size, in meters
		/// </summary>
		public const float CellSize = 1f / CellsPerMeter;

		/// <summary>
		/// How small a share of a cell the shape may hold before the cell is left out of it
		/// </summary>
		private const float LeastShare = 0.001f;

		/// <summary>
		/// The cells' middles, their column and row, and the shape's part of each, as convex polygons running
		/// counterclockwise
		/// </summary>
		public readonly List<Vector2> Centers = new List<Vector2>();
		public readonly List<Vector2Int> Places = new List<Vector2Int>();
		public readonly List<List<List<Vector2>>> Parts = new List<List<List<Vector2>>>();

		/// <summary>
		/// The pairs of cells beside each other, across or along
		/// </summary>
		public readonly List<Vector2Int> Links = new List<Vector2Int>();

		/// <summary>
		/// The stretches of the shape's sides, and the cell each belongs to
		/// </summary>
		public readonly List<EdgeSample> Edges;
		public readonly List<int> EdgeCells = new List<int>();

		/// <summary>
		/// How many cells across the square is, half its width, and each cell's number by column and row, or -1 where the
		/// square has no cell of the shape
		/// </summary>
		public readonly int Across;
		public readonly float Half;
		private readonly int[,] numbers;

		/// <summary>
		/// Each shape's grid, made the first time it's asked for
		/// </summary>
		private static readonly Dictionary<WaterShape, WaterGrid> grids = new Dictionary<WaterShape, WaterGrid>();

		/// <summary>
		/// How many cells the grid has
		/// </summary>
		public int Count => Centers.Count;

		/// <summary>
		/// Finds a shape's grid
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <returns>The grid</returns>
		public static WaterGrid For(WaterShape shape)
		{
			if (!grids.TryGetValue(shape, out WaterGrid grid))
			{
				grid = new WaterGrid(shape);
				grids[shape] = grid;
			}
			return(grid);
		}

		/// <summary>
		/// Cuts a shape into cells
		/// </summary>
		/// <param name="shape">The shape</param>
		private WaterGrid(WaterShape shape)
		{
			Half = WaterShapes.HalfSize(shape);
			Across = Mathf.RoundToInt(Half * 2f * CellsPerMeter);
			numbers = new int[Across, Across];
			List<List<Vector2>> convex = WaterShapes.ConvexParts(shape, WaterShapes.ArcSegments);
			for (int row = 0; row < Across; row++)
			{
				for (int column = 0; column < Across; column++)
				{
					numbers[column, row] = -1;
					List<Vector2> square = Square(column, row);
					List<List<Vector2>> parts = new List<List<Vector2>>();
					float area = 0f;
					foreach (List<Vector2> part in convex)
					{
						List<Vector2> clipped = Clip(square, part);
						float partArea = ((clipped.Count >= 3) ? WaterShapes.SignedArea(clipped) : 0f);
						if (partArea > 0f)
						{
							parts.Add(clipped);
							area += partArea;
						}
					}
					if (area < LeastShare * CellSize * CellSize)
					{
						continue;
					}
					numbers[column, row] = Centers.Count;
					Centers.Add(new Vector2(-Half + ((column + 0.5f) * CellSize), -Half + ((row + 0.5f) * CellSize)));
					Places.Add(new Vector2Int(column, row));
					Parts.Add(parts);
				}
			}
			for (int i = 0; i < Count; i++)
			{
				Vector2Int place = Places[i];
				int right = At(place.x + 1, place.y);
				int up = At(place.x, place.y + 1);
				if (right >= 0)
				{
					Links.Add(new Vector2Int(i, right));
				}
				if (up >= 0)
				{
					Links.Add(new Vector2Int(i, up));
				}
			}
			Edges = WaterShapes.EdgeSamples(shape, CellSize);
			foreach (EdgeSample edge in Edges)
			{
				EdgeCells.Add(Nearest(edge.Point - (edge.Normal * 0.001f)));
			}
		}

		/// <summary>
		/// Finds the cell at a column and row
		/// </summary>
		/// <param name="column">The column</param>
		/// <param name="row">The row</param>
		/// <returns>The cell's number, or -1 when there's none there</returns>
		public int At(int column, int row)
		{
			if (column < 0 || row < 0 || column >= Across || row >= Across)
			{
				return(-1);
			}
			return(numbers[column, row]);
		}

		/// <summary>
		/// Finds the cell a point is in, or the nearest cell when it's in none, as a point just outside the shape is
		/// </summary>
		/// <param name="point">The point, on the piece's ground plane</param>
		/// <returns>The cell's number</returns>
		public int Nearest(Vector2 point)
		{
			int column = Mathf.Clamp(Mathf.FloorToInt((point.x + Half) / CellSize), 0, Across - 1);
			int row = Mathf.Clamp(Mathf.FloorToInt((point.y + Half) / CellSize), 0, Across - 1);
			int found = At(column, row);
			if (found >= 0)
			{
				return(found);
			}
			float nearest = float.MaxValue;
			for (int i = 0; i < Count; i++)
			{
				float distance = (Centers[i] - point).sqrMagnitude;
				if (distance < nearest)
				{
					nearest = distance;
					found = i;
				}
			}
			return(found);
		}

		/// <summary>
		/// Groups the cells that join up - beside each other, neither of them blocked, with nothing between them
		/// </summary>
		/// <param name="blocked">Whether each cell is blocked, as inside a wall</param>
		/// <param name="open">Whether each of the Links is open, with nothing between its two cells</param>
		/// <param name="groups">Set to how many groups there are</param>
		/// <returns>Each cell's group, numbered from 0, or -1 for a blocked cell</returns>
		public int[] Group(bool[] blocked, bool[] open, out int groups)
		{
			int[] group = new int[Count];
			List<int>[] beside = new List<int>[Count];
			for (int i = 0; i < Count; i++)
			{
				group[i] = -1;
				beside[i] = new List<int>();
			}
			for (int i = 0; i < Links.Count; i++)
			{
				if (open[i])
				{
					beside[Links[i].x].Add(Links[i].y);
					beside[Links[i].y].Add(Links[i].x);
				}
			}
			groups = 0;
			Stack<int> pending = new Stack<int>();
			for (int i = 0; i < Count; i++)
			{
				if (blocked[i] || group[i] >= 0)
				{
					continue;
				}
				group[i] = groups;
				pending.Push(i);
				while (pending.Count > 0)
				{
					int cell = pending.Pop();
					foreach (int next in beside[cell])
					{
						if (!blocked[next] && group[next] < 0)
						{
							group[next] = groups;
							pending.Push(next);
						}
					}
				}
				groups++;
			}
			return(group);
		}

		/// <summary>
		/// Covers the cells kept with as few rectangles as rows of them allow - each row's runs of kept cells side by
		/// side, joined with the same run in the rows after it
		/// </summary>
		/// <param name="kept">Whether each cell is kept</param>
		/// <returns>The rectangles, on the piece's ground plane</returns>
		public List<Rect> Cover(bool[] kept)
		{
			List<Rect> rectangles = new List<Rect>();
			bool[] covered = new bool[Count];
			for (int row = 0; row < Across; row++)
			{
				int column = 0;
				while (column < Across)
				{
					int first = At(column, row);
					if (first < 0 || !kept[first] || covered[first])
					{
						column++;
						continue;
					}
					int end = column;
					while (end + 1 < Across && Kept(kept, covered, end + 1, row))
					{
						end++;
					}
					int last = row;
					while (last + 1 < Across && RunKept(kept, covered, column, end, last + 1))
					{
						last++;
					}
					for (int r = row; r <= last; r++)
					{
						for (int c = column; c <= end; c++)
						{
							covered[At(c, r)] = true;
						}
					}
					rectangles.Add(new Rect(-Half + (column * CellSize), -Half + (row * CellSize), (end - column + 1) * CellSize, (last - row + 1) * CellSize));
					column = end + 1;
				}
			}
			return(rectangles);
		}

		/// <summary>
		/// Whether the cell at a column and row is kept and not yet covered
		/// </summary>
		/// <param name="kept">Whether each cell is kept</param>
		/// <param name="covered">Whether each cell is covered</param>
		/// <param name="column">The column</param>
		/// <param name="row">The row</param>
		/// <returns>True when it is</returns>
		private bool Kept(bool[] kept, bool[] covered, int column, int row)
		{
			int cell = At(column, row);
			return(cell >= 0 && kept[cell] && !covered[cell]);
		}

		/// <summary>
		/// Whether every cell of a row from one column to another is kept and not yet covered
		/// </summary>
		/// <param name="kept">Whether each cell is kept</param>
		/// <param name="covered">Whether each cell is covered</param>
		/// <param name="first">The first column</param>
		/// <param name="last">The last column</param>
		/// <param name="row">The row</param>
		/// <returns>True when they are</returns>
		private bool RunKept(bool[] kept, bool[] covered, int first, int last, int row)
		{
			for (int column = first; column <= last; column++)
			{
				if (!Kept(kept, covered, column, row))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Packs which cells are left out into bytes for a ZDO, a bit a cell
		/// </summary>
		/// <param name="removed">Whether each cell is left out, or null when none is</param>
		/// <returns>The bytes, none when no cell is left out</returns>
		public static byte[] Pack(bool[] removed)
		{
			if (removed == null)
			{
				return(new byte[0]);
			}
			byte[] bytes = new byte[(removed.Length + 7) / 8];
			bool any = false;
			for (int i = 0; i < removed.Length; i++)
			{
				if (removed[i])
				{
					bytes[i / 8] |= (byte)(1 << (i % 8));
					any = true;
				}
			}
			return((any ? bytes : new byte[0]));
		}

		/// <summary>
		/// Unpacks which cells are left out from a ZDO's bytes
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <param name="count">How many cells the piece has</param>
		/// <returns>Whether each cell is left out, or null when none is or the bytes don't fit the piece</returns>
		public static bool[] Unpack(byte[] bytes, int count)
		{
			if (bytes == null || bytes.Length == 0 || bytes.Length != (count + 7) / 8)
			{
				return(null);
			}
			bool[] removed = new bool[count];
			bool any = false;
			for (int i = 0; i < count; i++)
			{
				removed[i] = ((bytes[i / 8] & (1 << (i % 8))) != 0);
				any = (any || removed[i]);
			}
			return((any ? removed : null));
		}

		/// <summary>
		/// Whether two byte arrays hold the same bytes
		/// </summary>
		/// <param name="a">The first</param>
		/// <param name="b">The second</param>
		/// <returns>True when they do</returns>
		public static bool SameBytes(byte[] a, byte[] b)
		{
			if (a.Length != b.Length)
			{
				return(false);
			}
			for (int i = 0; i < a.Length; i++)
			{
				if (a[i] != b[i])
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// A cell's square, running counterclockwise
		/// </summary>
		/// <param name="column">The cell's column</param>
		/// <param name="row">The cell's row</param>
		/// <returns>Its corners</returns>
		private List<Vector2> Square(int column, int row)
		{
			float x = -Half + (column * CellSize);
			float y = -Half + (row * CellSize);
			return(new List<Vector2>
			{
				new Vector2(x, y),
				new Vector2(x + CellSize, y),
				new Vector2(x + CellSize, y + CellSize),
				new Vector2(x, y + CellSize)
			});
		}

		/// <summary>
		/// Cuts a polygon down to the part of it inside a convex polygon, both running counterclockwise
		/// (Sutherland-Hodgman)
		/// </summary>
		/// <param name="subject">The polygon cut</param>
		/// <param name="clip">The convex polygon it's cut to</param>
		/// <returns>The part inside, running counterclockwise, with fewer than 3 corners when there's none</returns>
		internal static List<Vector2> Clip(List<Vector2> subject, List<Vector2> clip)
		{
			List<Vector2> output = new List<Vector2>(subject);
			for (int i = 0; i < clip.Count && output.Count > 0; i++)
			{
				Vector2 a = clip[i];
				Vector2 b = clip[(i + 1) % clip.Count];
				List<Vector2> input = output;
				output = new List<Vector2>();
				for (int j = 0; j < input.Count; j++)
				{
					Vector2 current = input[j];
					Vector2 previous = input[(j + input.Count - 1) % input.Count];
					bool currentIn = Side(a, b, current) >= 0f;
					bool previousIn = Side(a, b, previous) >= 0f;
					if (currentIn)
					{
						if (!previousIn)
						{
							output.Add(Cross(a, b, previous, current));
						}
						output.Add(current);
					}
					else if (previousIn)
					{
						output.Add(Cross(a, b, previous, current));
					}
				}
			}
			return(output);
		}

		/// <summary>
		/// Which side of a line a point is on
		/// </summary>
		/// <param name="a">Where the line starts</param>
		/// <param name="b">Where it runs to</param>
		/// <param name="point">The point</param>
		/// <returns>Above 0 to the left of the line, below 0 to its right</returns>
		private static float Side(Vector2 a, Vector2 b, Vector2 point)
		{
			return(((b.x - a.x) * (point.y - a.y)) - ((b.y - a.y) * (point.x - a.x)));
		}

		/// <summary>
		/// Where a segment crosses a line
		/// </summary>
		/// <param name="a">Where the line starts</param>
		/// <param name="b">Where it runs to</param>
		/// <param name="from">Where the segment starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>The point</returns>
		private static Vector2 Cross(Vector2 a, Vector2 b, Vector2 from, Vector2 to)
		{
			float fromSide = Side(a, b, from);
			float toSide = Side(a, b, to);
			float share = fromSide / (fromSide - toSide);
			return(from + ((to - from) * share));
		}
	}
}
