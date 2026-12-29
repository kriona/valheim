using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds a boat's way over a harbor's water, between its pillars and decks and the boats moored there
	/// </summary>
	internal static class HarborRoute
	{
		/// <summary>
		/// The ways from a square to those around it, the four beside it first
		/// </summary>
		private static readonly Vector2Int[] Ways =
		{
			new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
			new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1)
		};

		/// <summary>
		/// Finds the shortest way from one point to within reach of another, a square at a time, never cutting the corner
		/// of a square that isn't clear
		/// </summary>
		/// <param name="from">Where it starts, clear or not, x east and y north</param>
		/// <param name="to">Where it goes</param>
		/// <param name="reach">How near that it has to come, in meters</param>
		/// <param name="step">The side of a square, in meters</param>
		/// <param name="most">How many squares are looked at before it gives up</param>
		/// <param name="clear">Checks whether the boat has room at a point</param>
		/// <returns>The points it turns at, from the start to the end, or null when there's no way</returns>
		internal static List<Vector2> Find(Vector2 from, Vector2 to, float reach, float step, int most, System.Func<Vector2, bool> clear)
		{
			return(Find(from, step, most, clear, (Vector2 at) => Vector2.Distance(at, to) <= reach, (Vector2 at) => Vector2.Distance(at, to)));
		}

		/// <summary>
		/// Finds the shortest way from a point to anywhere that counts as there, the same way
		/// </summary>
		/// <param name="from">Where it starts, clear or not, x east and y north</param>
		/// <param name="step">The side of a square, in meters</param>
		/// <param name="most">How many squares are looked at before it gives up</param>
		/// <param name="clear">Checks whether the boat has room at a point</param>
		/// <param name="there">Checks whether a point is there</param>
		/// <param name="left">Gives how far a point has left to go at least, in meters</param>
		/// <returns>The points it turns at, from the start to the end, or null when there's no way</returns>
		internal static List<Vector2> Find(Vector2 from, float step, int most, System.Func<Vector2, bool> clear, System.Func<Vector2, bool> there, System.Func<Vector2, float> left)
		{
			Dictionary<Vector2Int, bool> looked = new Dictionary<Vector2Int, bool> { { Vector2Int.zero, true } };
			Dictionary<Vector2Int, float> costs = new Dictionary<Vector2Int, float> { { Vector2Int.zero, 0f } };
			Dictionary<Vector2Int, Vector2Int> before = new Dictionary<Vector2Int, Vector2Int>();
			HashSet<Vector2Int> done = new HashSet<Vector2Int>();
			SortedSet<(float Cost, int Order, int X, int Y)> open = new SortedSet<(float Cost, int Order, int X, int Y)>();
			int order = 0;
			open.Add((left(from), order, 0, 0));
			bool Open(Vector2Int square)
			{
				if (!looked.TryGetValue(square, out bool room))
				{
					room = clear(from + new Vector2(square.x, square.y) * step);
					looked[square] = room;
				}
				return(room);
			}
			while (open.Count > 0 && done.Count < most)
			{
				(float Cost, int Order, int X, int Y) next = open.Min;
				open.Remove(next);
				Vector2Int at = new Vector2Int(next.X, next.Y);
				if (!done.Add(at))
				{
					continue;
				}
				Vector2 point = from + new Vector2(at.x, at.y) * step;
				if (there(point))
				{
					List<Vector2> way = new List<Vector2> { point };
					while (before.TryGetValue(at, out Vector2Int last))
					{
						at = last;
						way.Add(from + new Vector2(at.x, at.y) * step);
					}
					way.Reverse();
					return(Straighten(way, step / 2f, clear));
				}
				foreach (Vector2Int turn in Ways)
				{
					Vector2Int square = at + turn;
					if (done.Contains(square) || !Open(square) || (turn.x != 0 && turn.y != 0 && (!Open(new Vector2Int(square.x, at.y)) || !Open(new Vector2Int(at.x, square.y)))))
					{
						continue;
					}
					float cost = costs[at] + new Vector2(turn.x, turn.y).magnitude * step;
					if (costs.TryGetValue(square, out float known) && known <= cost)
					{
						continue;
					}
					costs[square] = cost;
					before[square] = at;
					order++;
					open.Add((cost + left(from + new Vector2(square.x, square.y) * step), order, square.x, square.y));
				}
			}
			return(null);
		}

		/// <summary>
		/// Leaves out the points of a way that it can sail past in a line
		/// </summary>
		/// <param name="way">The way</param>
		/// <param name="step">How far apart a line is checked, in meters</param>
		/// <param name="clear">Checks whether the boat has room at a point</param>
		/// <returns>The points left</returns>
		private static List<Vector2> Straighten(List<Vector2> way, float step, System.Func<Vector2, bool> clear)
		{
			List<Vector2> kept = new List<Vector2> { way[0] };
			int at = 0;
			while (at < way.Count - 1)
			{
				int next = at + 1;
				while (next + 1 < way.Count && ClearLine(way[at], way[next + 1], step, clear))
				{
					next++;
				}
				kept.Add(way[next]);
				at = next;
			}
			return(kept);
		}

		/// <summary>
		/// Checks whether the boat has room all along a line, past its start
		/// </summary>
		/// <param name="from">The line's start</param>
		/// <param name="to">Its end</param>
		/// <param name="step">How far apart it's checked, in meters</param>
		/// <param name="clear">Checks whether the boat has room at a point</param>
		/// <returns>True when it does</returns>
		private static bool ClearLine(Vector2 from, Vector2 to, float step, System.Func<Vector2, bool> clear)
		{
			int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / step));
			for (int i = 1; i <= steps; i++)
			{
				if (!clear(Vector2.Lerp(from, to, (float)i / steps)))
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
