using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Plans a Sailing ship's way across the sea over the world's map - to the edge of the world, or to the nearest
	/// water that meets a test, like water off a shore a player can be let off at - keeping to the sea, and out of water
	/// that boils and burns a ship not made for it (see Ship.m_ashlandsReady)
	/// </summary>
	/// <remarks>
	/// The map is the travel planner's grid of TravelRoute.CellSize squares, each read once (see TravelPlanner.Sample).
	/// The search is A* - toward the edge, how far a square still is from it is the guess of what's left - and Dijkstra's
	/// for any other goal, so the first square that meets it is the nearest by sea. A step to a corner neighbor needs
	/// both squares beside it open, so the way never cuts across a point of land. It runs a little at a time (see Step),
	/// and its way is straightened into legs no longer than LegMax, each across nothing but open sea
	/// </remarks>
	internal class SailingRoute
	{
		/// <summary>
		/// How wide a square of the map is, in meters
		/// </summary>
		internal const float CellSize = TravelRoute.CellSize;

		/// <summary>
		/// How far from the middle of the world a square counts as at the edge, in meters - short of where the travel
		/// planner's map ends (see TravelPlanner.WorldEdge)
		/// </summary>
		internal const float EdgeGoal = 10300f;

		/// <summary>
		/// How far from the middle of the world the last point of a way to the edge is, in meters - past where the game
		/// takes a ship over it (see SailingRules.EdgeKill)
		/// </summary>
		internal const float EdgeOut = 10560f;

		/// <summary>
		/// The most squares a search looks at before it gives up
		/// </summary>
		internal const int MaxCells = 300000;

		/// <summary>
		/// The longest leg of a way, in meters
		/// </summary>
		internal const float LegMax = 100f;

		/// <summary>
		/// How many squares out from the start an open square is looked for, when the start's own isn't open sea
		/// </summary>
		private const int StartSearch = 3;

		/// <summary>
		/// The eight steps to a square's neighbors, the four straight ones first
		/// </summary>
		private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
		private static readonly int[] StepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

		/// <summary>
		/// Whether the search has finished, and whether it found a way
		/// </summary>
		public bool Done { get; private set; }
		public bool Found { get; private set; }

		/// <summary>
		/// The way found, from the start, or empty
		/// </summary>
		public List<Vector3> Points { get; private set; } = new List<Vector3>();

		/// <summary>
		/// How many squares the search has looked at
		/// </summary>
		public int Looked { get; private set; }

		/// <summary>
		/// Where the search started, whether the ship holds up in water that boils, the map, the goal, what's left to its
		/// goal from a point, and whether a way to the edge goes on past it at the end
		/// </summary>
		private readonly Vector3 from;
		private readonly bool fireproof;
		private readonly System.Func<float, float, TravelRoute.Cell> map;
		private readonly System.Func<Vector3, bool> goal;
		private readonly System.Func<Vector3, float> guess;
		private readonly bool toEdge;

		/// <summary>
		/// The squares read from the map, the best cost to each so far, the square each was reached from, the squares done
		/// with, and those still to look at
		/// </summary>
		private readonly Dictionary<long, TravelRoute.Cell> cells = new Dictionary<long, TravelRoute.Cell>();
		private readonly Dictionary<long, float> costs = new Dictionary<long, float>();
		private readonly Dictionary<long, long> cameFrom = new Dictionary<long, long>();
		private readonly HashSet<long> closed = new HashSet<long>();
		private readonly Heap open = new Heap();

		/// <summary>
		/// Starts a search for a way from a point to the edge of the world
		/// </summary>
		/// <param name="from">The point, out on the sea</param>
		/// <param name="fireproof">Whether the ship holds up in water that boils</param>
		/// <param name="map">Reads a square of the map at a point's x and z</param>
		/// <returns>The search</returns>
		public static SailingRoute ToEdge(Vector3 from, bool fireproof, System.Func<float, float, TravelRoute.Cell> map)
		{
			return(new SailingRoute(from, fireproof, map, AtEdge, EdgeLeft, true));
		}

		/// <summary>
		/// Starts a search for a way from a point to the nearest water that meets a test
		/// </summary>
		/// <param name="from">The point, out on the sea</param>
		/// <param name="fireproof">Whether the ship holds up in water that boils</param>
		/// <param name="map">Reads a square of the map at a point's x and z</param>
		/// <param name="goal">Checks whether the middle of a square of open sea is somewhere the way can end</param>
		/// <returns>The search</returns>
		public static SailingRoute ToNearest(Vector3 from, bool fireproof, System.Func<float, float, TravelRoute.Cell> map, System.Func<Vector3, bool> goal)
		{
			return(new SailingRoute(from, fireproof, map, goal, (Vector3 _) => 0f, false));
		}

		/// <summary>
		/// Starts a search
		/// </summary>
		/// <param name="from">The point, out on the sea</param>
		/// <param name="fireproof">Whether the ship holds up in water that boils</param>
		/// <param name="map">Reads a square of the map at a point's x and z</param>
		/// <param name="goal">Checks whether the middle of a square of open sea is somewhere the way can end</param>
		/// <param name="guess">Guesses how far a point still is from the goal, never more than it is, in meters</param>
		/// <param name="toEdge">Whether the way goes on past the edge at the end</param>
		private SailingRoute(Vector3 from, bool fireproof, System.Func<float, float, TravelRoute.Cell> map, System.Func<Vector3, bool> goal, System.Func<Vector3, float> guess, bool toEdge)
		{
			this.from = from;
			this.fireproof = fireproof;
			this.map = map;
			this.goal = goal;
			this.guess = guess;
			this.toEdge = toEdge;
			if (!FindStart(out long start))
			{
				Done = true;
				return;
			}
			costs[start] = 0f;
			open.Push(guess(Middle(start)), start);
		}

		/// <summary>
		/// Checks whether a point is at the edge of the world, for a way's end
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it's EdgeGoal or farther from the middle of the world</returns>
		internal static bool AtEdge(Vector3 point)
		{
			return(point.x * point.x + point.z * point.z >= EdgeGoal * EdgeGoal);
		}

		/// <summary>
		/// Measures how far a point still is from the edge of the world, straight out
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters, never less than 0</returns>
		private static float EdgeLeft(Vector3 point)
		{
			return(Mathf.Max(0f, EdgeGoal - Mathf.Sqrt(point.x * point.x + point.z * point.z)));
		}

		/// <summary>
		/// Finds the open square the search starts from - the start's own, or the nearest within StartSearch squares
		/// </summary>
		/// <param name="start">Set to its key</param>
		/// <returns>False when there's none</returns>
		private bool FindStart(out long start)
		{
			int cx = Mathf.RoundToInt(from.x / CellSize);
			int cz = Mathf.RoundToInt(from.z / CellSize);
			start = 0L;
			float best = float.MaxValue;
			for (int dx = -StartSearch; dx <= StartSearch; dx++)
			{
				for (int dz = -StartSearch; dz <= StartSearch; dz++)
				{
					long key = Key(cx + dx, cz + dz);
					if (!Open(key))
					{
						continue;
					}
					float distance = Flat(Middle(key), from);
					if (distance < best)
					{
						best = distance;
						start = key;
					}
				}
			}
			return(best < float.MaxValue);
		}

		/// <summary>
		/// Looks at up to a number of squares, ending the search once a square meets the goal, every square it can reach
		/// has been looked at, or it has looked at MaxCells
		/// </summary>
		/// <param name="budget">How many squares to look at this time</param>
		/// <returns>True once the search is done</returns>
		public bool Step(int budget)
		{
			for (int i = 0; i < budget && !Done; i++)
			{
				if (open.Count == 0 || Looked >= MaxCells)
				{
					Done = true;
					break;
				}
				open.Pop(out long key);
				if (closed.Contains(key))
				{
					continue;
				}
				closed.Add(key);
				Looked++;
				Vector3 middle = Middle(key);
				if (goal(middle))
				{
					Finish(key);
					break;
				}
				Unpack(key, out int x, out int z);
				float cost = costs[key];
				for (int s = 0; s < StepX.Length; s++)
				{
					int nx = x + StepX[s];
					int nz = z + StepZ[s];
					long next = Key(nx, nz);
					if (closed.Contains(next) || !Open(next))
					{
						continue;
					}
					// A corner step needs both squares beside it open, so it never cuts across a point of land
					if (s >= 4 && (!Open(Key(nx, z)) || !Open(Key(x, nz))))
					{
						continue;
					}
					float step = ((s >= 4) ? CellSize * 1.41421356f : CellSize);
					float reached = cost + step;
					if (costs.TryGetValue(next, out float known) && known <= reached)
					{
						continue;
					}
					costs[next] = reached;
					cameFrom[next] = key;
					open.Push(reached + guess(Middle(next)), next);
				}
			}
			return(Done);
		}

		/// <summary>
		/// Ends the search at a square that meets the goal, laying out the way to it - straightened, from the start, with a
		/// point past the edge at the end of a way to it
		/// </summary>
		/// <param name="end">The square's key</param>
		private void Finish(long end)
		{
			List<Vector3> squares = new List<Vector3>();
			long at = end;
			squares.Add(Middle(at));
			while (cameFrom.TryGetValue(at, out long before))
			{
				at = before;
				squares.Add(Middle(at));
			}
			squares.Reverse();
			squares[0] = new Vector3(from.x, 0f, from.z);
			Points = Straighten(squares);
			if (toEdge)
			{
				Vector3 last = Points[Points.Count - 1];
				Vector3 outward = new Vector3(last.x, 0f, last.z);
				outward = ((outward.sqrMagnitude > 0.01f) ? outward.normalized : Vector3.forward);
				Points.Add(outward * EdgeOut);
			}
			Found = true;
			Done = true;
		}

		/// <summary>
		/// Straightens a way square by square into legs of up to LegMax, each across nothing but open sea
		/// </summary>
		/// <param name="squares">The middle of each square along the way, from the start</param>
		/// <returns>The way's points</returns>
		private List<Vector3> Straighten(List<Vector3> squares)
		{
			List<Vector3> points = new List<Vector3> { squares[0] };
			int at = 0;
			while (at < squares.Count - 1)
			{
				int next = at + 1;
				for (int ahead = squares.Count - 1; ahead > at + 1; ahead--)
				{
					if (Flat(squares[at], squares[ahead]) <= LegMax && Clear(squares[at], squares[ahead]))
					{
						next = ahead;
						break;
					}
				}
				points.Add(squares[next]);
				at = next;
			}
			return(points);
		}

		/// <summary>
		/// Checks whether a straight leg crosses nothing but open sea, looking at a point every half square along it
		/// </summary>
		/// <param name="a">Where it starts</param>
		/// <param name="b">Where it ends</param>
		/// <returns>True when it does</returns>
		internal bool Clear(Vector3 a, Vector3 b)
		{
			float length = Flat(a, b);
			int samples = Mathf.Max(1, Mathf.CeilToInt(length / (CellSize / 2f)));
			for (int i = 0; i <= samples; i++)
			{
				Vector3 point = Vector3.Lerp(a, b, (float)i / samples);
				if (!Open(Key(Mathf.RoundToInt(point.x / CellSize), Mathf.RoundToInt(point.z / CellSize))))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a square is open sea a ship can sail - sea, and not water that boils unless the ship holds up in it
		/// </summary>
		/// <param name="key">The square's key</param>
		/// <returns>True when it is</returns>
		private bool Open(long key)
		{
			TravelRoute.Cell cell = CellOf(key);
			return(cell.Open && cell.Sea && (fireproof || !cell.Burning));
		}

		/// <summary>
		/// Reads a square of the map, once
		/// </summary>
		/// <param name="key">The square's key</param>
		/// <returns>The square</returns>
		private TravelRoute.Cell CellOf(long key)
		{
			if (!cells.TryGetValue(key, out TravelRoute.Cell cell))
			{
				Vector3 middle = Middle(key);
				cell = map(middle.x, middle.z);
				cells[key] = cell;
			}
			return(cell);
		}

		/// <summary>
		/// Makes a square's key from its place on the grid
		/// </summary>
		/// <param name="x">Its column</param>
		/// <param name="z">Its row</param>
		/// <returns>The key</returns>
		internal static long Key(int x, int z)
		{
			return(((long)x << 32) | (uint)z);
		}

		/// <summary>
		/// Reads a square's place on the grid from its key
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="x">Set to its column</param>
		/// <param name="z">Set to its row</param>
		private static void Unpack(long key, out int x, out int z)
		{
			x = (int)(key >> 32);
			z = (int)(key & 0xFFFFFFFFL);
		}

		/// <summary>
		/// Finds the middle of a square
		/// </summary>
		/// <param name="key">The square's key</param>
		/// <returns>Its middle, at height 0</returns>
		private static Vector3 Middle(long key)
		{
			Unpack(key, out int x, out int z);
			return(new Vector3(x * CellSize, 0f, z * CellSize));
		}

		/// <summary>
		/// Measures the distance between two points across the ground, leaving out height
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Flat(Vector3 a, Vector3 b)
		{
			float dx = a.x - b.x;
			float dz = a.z - b.z;
			return(Mathf.Sqrt(dx * dx + dz * dz));
		}

		/// <summary>
		/// The squares still to look at, the one with the least cost and guess first - a binary heap
		/// </summary>
		private class Heap
		{
			private readonly List<float> scores = new List<float>();
			private readonly List<long> keys = new List<long>();

			/// <summary>
			/// How many squares it holds
			/// </summary>
			public int Count
			{
				get
				{
					return(scores.Count);
				}
			}

			/// <summary>
			/// Adds a square
			/// </summary>
			/// <param name="score">The cost of the way to it and the guess of what's left</param>
			/// <param name="key">The square's key</param>
			public void Push(float score, long key)
			{
				scores.Add(score);
				keys.Add(key);
				int at = scores.Count - 1;
				while (at > 0)
				{
					int parent = (at - 1) / 2;
					if (scores[parent] <= scores[at])
					{
						break;
					}
					Swap(at, parent);
					at = parent;
				}
			}

			/// <summary>
			/// Takes out the square with the least score
			/// </summary>
			/// <param name="key">Set to its key</param>
			public void Pop(out long key)
			{
				key = keys[0];
				int last = scores.Count - 1;
				Swap(0, last);
				scores.RemoveAt(last);
				keys.RemoveAt(last);
				int at = 0;
				while (true)
				{
					int left = at * 2 + 1;
					int right = left + 1;
					int least = at;
					if (left < scores.Count && scores[left] < scores[least])
					{
						least = left;
					}
					if (right < scores.Count && scores[right] < scores[least])
					{
						least = right;
					}
					if (least == at)
					{
						break;
					}
					Swap(at, least);
					at = least;
				}
			}

			/// <summary>
			/// Swaps two entries
			/// </summary>
			/// <param name="a">One entry's index</param>
			/// <param name="b">The other's</param>
			private void Swap(int a, int b)
			{
				float score = scores[a];
				scores[a] = scores[b];
				scores[b] = score;
				long key = keys[a];
				keys[a] = keys[b];
				keys[b] = key;
			}
		}
	}
}
