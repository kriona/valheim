using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a harbor's moored boats a way out to open water - finds each a lane between the buildings, bridges and other
	/// boats, wide enough to turn in, and tells whether something new would shut one in
	/// </summary>
	/// <remarks>
	/// A boat never passes under a deck or bridge, whose tops are only HarborDeck.DeckAbove over the water, lower than a
	/// mast. What's in the way is kept as squares of a grid - a harbor's tiles as it's planned (see For), or smaller ones
	/// around the pieces themselves once it's laid out (see HarborTryLayout.Lanes)
	/// </remarks>
	internal class HarborLanes
	{
		/// <summary>
		/// How far past everything in the harbor a boat has to get to be out in open water, in meters - farther than bridges
		/// can go (see HarborBridges)
		/// </summary>
		internal const float OpenWater = 30f;

		/// <summary>
		/// The side of a square a lane is looked for by, in meters, and how many squares are looked at before giving up
		/// </summary>
		private const float Step = 2f;
		private const int MostSquares = 40000;

		/// <summary>
		/// How much of the water it lies in a boat needs right by its berth, where it lies against the deck, and how far
		/// past its ends that goes, in meters
		/// </summary>
		private const float BerthShare = 0.5f;
		private const float PastEnds = 2f;

		/// <summary>
		/// How much room a boat's hull keeps to what stands in the harbor as it sails, in meters
		/// </summary>
		private const float HullRoom = 0.3f;

		/// <summary>
		/// The sides a lane can leave the harbor by, low x, high x, low z and high z, and any of them
		/// </summary>
		private const int Sides = 4;
		private const int AnySide = -1;

		/// <summary>
		/// A boat's berth, x east and y north - the boat's name, the middle of the water it lies in and how far that
		/// reaches each way, how far around the middle counts as by the berth, and the room the boat needs to every side
		/// there and past it
		/// </summary>
		internal struct Berth
		{
			public string Boat;
			public Vector2 Middle;
			public Vector2 Half;
			public float Near;
			public float NearRoom;
			public float Room;
		}

		private readonly float cell;
		private readonly HashSet<Vector2Int> solid;
		private readonly List<Berth> berths;
		private readonly Predicate<Vector2> water;
		private readonly Vector2 low;
		private readonly Vector2 high;

		/// <summary>
		/// Each berth's lane, from the berth to open water, or null for a boat that's shut in
		/// </summary>
		private readonly List<List<Vector2>> lanes = new List<List<Vector2>>();

		/// <summary>
		/// Finds the lanes of a harbor's boats
		/// </summary>
		/// <param name="cell">The side of a square of the grid, in meters</param>
		/// <param name="solid">The squares something stands on, a square's low corner being at its spot times its side</param>
		/// <param name="berths">The boats' berths</param>
		/// <param name="water">Whether there's water deep enough at a point, whatever stands there</param>
		internal HarborLanes(float cell, IEnumerable<Vector2Int> solid, List<Berth> berths, Predicate<Vector2> water)
		{
			this.cell = cell;
			this.solid = new HashSet<Vector2Int>(solid);
			this.berths = berths;
			this.water = water;
			low = Vector2.one * float.MaxValue;
			high = Vector2.one * float.MinValue;
			foreach (Vector2Int spot in this.solid)
			{
				low = Vector2.Min(low, new Vector2(spot.x, spot.y) * cell);
				high = Vector2.Max(high, new Vector2(spot.x + 1, spot.y + 1) * cell);
			}
			foreach (Berth berth in berths)
			{
				low = Vector2.Min(low, berth.Middle - berth.Half);
				high = Vector2.Max(high, berth.Middle + berth.Half);
			}
			low -= Vector2.one * OpenWater;
			high += Vector2.one * OpenWater;
			for (int i = 0; i < berths.Count; i++)
			{
				lanes.Add(Find(i, this.solid, AnySide));
			}
		}

		/// <summary>
		/// Finds the lanes of the boats at a harbor's buildings, before there are bridges between them. With stairs down to
		/// land at the first one, everything past its deck on that side, high z, is land
		/// </summary>
		/// <param name="plots">The buildings</param>
		/// <returns>The lanes</returns>
		internal static HarborLanes For(List<HarborPlot> plots)
		{
			HashSet<Vector2Int> solid = new HashSet<Vector2Int>();
			List<Berth> berths = new List<Berth>();
			foreach (HarborPlot plot in plots)
			{
				solid.UnionWith(plot.Solid);
				berths.AddRange(plot.Berths);
			}
			float shore = ((plots.Count > 0 && HarborStairs.Find(plots[0].Deck.Parts).Count > 0) ? (plots[0].Low.y + plots[0].Size.y) * HarborDeck.Tile : float.MaxValue);
			return(new HarborLanes(HarborDeck.Tile, solid, berths, (Vector2 at) => at.y < shore));
		}

		/// <summary>
		/// Describes a boat's berth. Past it, the boat gets a lane it can turn a corner in, which for a boat of length l and
		/// width w is (l + 2w) / 2.83 wide, and room for what can reach over the edges of the squares
		/// </summary>
		/// <param name="boat">The boat's name</param>
		/// <param name="edge">Where it lies along the deck's edge</param>
		/// <param name="outward">The way out from the deck there</param>
		/// <param name="room">How much water it needs, out from the deck by x and along it either way by y, in meters</param>
		/// <param name="over">How far pieces can reach over the edge of a square that counts as free, in meters</param>
		/// <returns>The berth</returns>
		internal static Berth BerthAt(string boat, Vector3 edge, Vector3 outward, Vector2 room, float over = 0f)
		{
			Vector3 middle = edge + outward * (room.x / 2f);
			Vector2 half = new Vector2(Mathf.Abs(outward.x) * room.x / 2f + Mathf.Abs(outward.z) * room.y, Mathf.Abs(outward.z) * room.x / 2f + Mathf.Abs(outward.x) * room.y);
			return(new Berth { Boat = boat, Middle = new Vector2(middle.x, middle.z), Half = half, Near = room.y + PastEnds, NearRoom = room.x / 2f * BerthShare, Room = (room.x + room.y) / (2f * Mathf.Sqrt(2f)) + over });
		}

		/// <summary>
		/// Lists the berths whose boats have no way out
		/// </summary>
		/// <returns>The berths' numbers</returns>
		internal List<int> ShutIn()
		{
			List<int> shut = new List<int>();
			for (int i = 0; i < lanes.Count; i++)
			{
				if (lanes[i] == null)
				{
					shut.Add(i);
				}
			}
			return(shut);
		}

		/// <summary>
		/// A stretch of a boat's lane between two of its turns, and the room the boat needs to either side of it, in meters
		/// </summary>
		internal struct Stretch
		{
			public Vector2 From;
			public Vector2 To;
			public float Room;
		}

		/// <summary>
		/// Lists the stretches of all the boats' lanes
		/// </summary>
		/// <returns>The stretches</returns>
		internal List<Stretch> Stretches()
		{
			List<Stretch> stretches = new List<Stretch>();
			for (int i = 0; i < lanes.Count; i++)
			{
				for (int j = 1; lanes[i] != null && j < lanes[i].Count; j++)
				{
					stretches.Add(new Stretch { From = lanes[i][j - 1], To = lanes[i][j], Room = berths[i].Room });
				}
			}
			return(stretches);
		}

		/// <summary>
		/// Checks whether every boat could leave by its lane with other water around the harbor than the lanes were found
		/// in, which takes far less time than finding them again. When it can't, another lane may still do
		/// </summary>
		/// <param name="other">Whether there's water deep enough at a point</param>
		/// <returns>True when all of each lane is deep enough</returns>
		internal bool Open(Predicate<Vector2> other)
		{
			foreach (List<Vector2> lane in lanes)
			{
				if (lane == null)
				{
					return(false);
				}
				foreach (Vector2 at in Along(lane))
				{
					if (!other(at))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the way a boat leaves its berth
		/// </summary>
		/// <param name="berth">The berth's number</param>
		/// <returns>The way from its middle to where its lane leaves the berth, or zero for one that's shut in</returns>
		internal Vector2 WayOut(int berth)
		{
			foreach (Vector2 point in Along(lanes[berth]))
			{
				if (Vector2.Distance(point, berths[berth].Middle) >= berths[berth].Near)
				{
					return(point - berths[berth].Middle);
				}
			}
			return(Vector2.zero);
		}

		/// <summary>
		/// Checks where all the boats' lanes end
		/// </summary>
		/// <param name="sea">Whether the water at a point runs on to the sea</param>
		/// <returns>True when every boat has a lane, and each ends in water that does</returns>
		internal bool EndAtSea(Predicate<Vector2> sea)
		{
			return(lanes.TrueForAll((List<Vector2> lane) => lane != null && sea(lane[lane.Count - 1])));
		}

		/// <summary>
		/// Plans how a boat sails along its lane (see HarborSail), its whole hull over deep water, clear of what stands in
		/// the harbor and of the other boats' berths. What's already within its hull where it's moored, like a ladder
		/// reaching over the deck's edge, doesn't count
		/// </summary>
		/// <param name="berth">The berth's number</param>
		/// <param name="moored">Where the boat lies in it</param>
		/// <param name="outward">The way out from the deck there, 1 long</param>
		/// <param name="halfBeam">How far it reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <returns>The way, or null when it's shut in or has no room to sail its lane</returns>
		internal HarborSail Sail(int berth, HarborSail.Pose moored, Vector2 outward, float halfBeam, float halfLength)
		{
			if (lanes[berth] == null)
			{
				return(null);
			}
			HashSet<Vector2Int> beside = new HashSet<Vector2Int>(Under(moored, halfBeam + HullRoom, halfLength + HullRoom));
			return(HarborSail.Plan(lanes[berth], moored, outward, halfLength, (HarborSail.Pose pose) => HullClear(berth, pose, halfBeam, halfLength, beside)));
		}

		/// <summary>
		/// Checks whether a boat's hull has room at a place
		/// </summary>
		/// <param name="berth">Its berth's number</param>
		/// <param name="pose">The place</param>
		/// <param name="halfBeam">How far it reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="beside">The squares that don't count</param>
		/// <returns>True when it has</returns>
		private bool HullClear(int berth, HarborSail.Pose pose, float halfBeam, float halfLength, HashSet<Vector2Int> beside)
		{
			Vector2 forward = HarborSail.Forward(pose.Yaw);
			Vector2 right = new Vector2(forward.y, -forward.x);
			for (int i = 0; i < berths.Count; i++)
			{
				if (i != berth && Overlaps(pose.At, forward, right, halfBeam, halfLength, berths[i]))
				{
					return(false);
				}
			}
			foreach (Vector2Int square in Under(pose, halfBeam + HullRoom, halfLength + HullRoom))
			{
				if (solid.Contains(square) && !beside.Contains(square))
				{
					return(false);
				}
			}
			int steps = Mathf.CeilToInt(halfLength * 2f / Step);
			for (int i = 0; i <= steps; i++)
			{
				Vector2 middle = pose.At + forward * Mathf.Lerp(-halfLength, halfLength, (float)i / steps);
				if (!water(middle) || !water(middle + right * halfBeam) || !water(middle - right * halfBeam))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists the squares whose middles a boat's hull covers
		/// </summary>
		/// <param name="pose">Where the boat lies</param>
		/// <param name="halfBeam">How far it reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <returns>The squares</returns>
		private IEnumerable<Vector2Int> Under(HarborSail.Pose pose, float halfBeam, float halfLength)
		{
			Vector2 forward = HarborSail.Forward(pose.Yaw);
			Vector2 reach = new Vector2(Mathf.Abs(forward.x) * halfLength + Mathf.Abs(forward.y) * halfBeam, Mathf.Abs(forward.y) * halfLength + Mathf.Abs(forward.x) * halfBeam);
			Vector2Int from = SquareAt(pose.At - reach);
			Vector2Int to = SquareAt(pose.At + reach);
			for (int x = from.x; x <= to.x; x++)
			{
				for (int y = from.y; y <= to.y; y++)
				{
					Vector2 off = new Vector2(x + 0.5f, y + 0.5f) * cell - pose.At;
					if (Mathf.Abs(Vector2.Dot(off, forward)) <= halfLength && Mathf.Abs(off.x * forward.y - off.y * forward.x) <= halfBeam)
					{
						yield return(new Vector2Int(x, y));
					}
				}
			}
		}

		/// <summary>
		/// Checks whether a boat's hull reaches into another boat's berth, by whether any line of either's sides parts them
		/// </summary>
		/// <param name="at">The hull's middle</param>
		/// <param name="forward">The way it faces</param>
		/// <param name="right">The way to its right</param>
		/// <param name="halfBeam">How far it reaches from its middle to either side, in meters</param>
		/// <param name="halfLength">How far it reaches from its middle to its bow, in meters</param>
		/// <param name="other">The other boat's berth</param>
		/// <returns>True when it does</returns>
		private static bool Overlaps(Vector2 at, Vector2 forward, Vector2 right, float halfBeam, float halfLength, Berth other)
		{
			Vector2 apart = other.Middle - at;
			return(Mathf.Abs(apart.x) < other.Half.x + Mathf.Abs(forward.x) * halfLength + Mathf.Abs(right.x) * halfBeam
				&& Mathf.Abs(apart.y) < other.Half.y + Mathf.Abs(forward.y) * halfLength + Mathf.Abs(right.y) * halfBeam
				&& Mathf.Abs(Vector2.Dot(apart, forward)) < halfLength + Mathf.Abs(forward.x) * other.Half.x + Mathf.Abs(forward.y) * other.Half.y
				&& Mathf.Abs(Vector2.Dot(apart, right)) < halfBeam + Mathf.Abs(right.x) * other.Half.x + Mathf.Abs(right.y) * other.Half.y);
		}

		/// <summary>
		/// Checks whether every boat with a way out still has one once more squares are taken
		/// </summary>
		/// <param name="more">The squares</param>
		/// <returns>False when they'd shut one in</returns>
		internal bool Allows(List<Vector2Int> more)
		{
			return(Without(more) != null);
		}

		/// <summary>
		/// Takes more squares, finding new lanes for the boats whose way they're in
		/// </summary>
		/// <param name="more">The squares</param>
		internal void Take(List<Vector2Int> more)
		{
			List<List<Vector2>> next = Without(more);
			solid.UnionWith(more);
			for (int i = 0; i < lanes.Count; i++)
			{
				lanes[i] = ((next != null) ? next[i] : Find(i, solid, AnySide));
			}
		}

		/// <summary>
		/// Lists choices of squares to leave free for the boats to get out - each boat's own lane, and for each side of the
		/// harbor, lanes that leave by it where they can
		/// </summary>
		/// <returns>The squares of each choice</returns>
		internal List<HashSet<Vector2Int>> Choices()
		{
			List<HashSet<Vector2Int>> choices = new List<HashSet<Vector2Int>>();
			for (int side = AnySide; side < Sides; side++)
			{
				HashSet<Vector2Int> free = new HashSet<Vector2Int>();
				bool any = false;
				for (int i = 0; i < berths.Count; i++)
				{
					List<Vector2> lane = ((side == AnySide || lanes[i] == null) ? null : Find(i, solid, side));
					any = any || lane != null;
					AddSquares(i, lane ?? lanes[i], free);
				}
				if (any || side == AnySide)
				{
					choices.Add(free);
				}
			}
			return(choices);
		}

		/// <summary>
		/// Works out the lanes there'd be once more squares are taken
		/// </summary>
		/// <param name="more">The squares</param>
		/// <returns>The lanes, or null when a boat with a way out would have none</returns>
		private List<List<Vector2>> Without(List<Vector2Int> more)
		{
			HashSet<Vector2Int> taken = null;
			List<List<Vector2>> next = new List<List<Vector2>>(lanes);
			for (int i = 0; i < lanes.Count; i++)
			{
				if (lanes[i] == null)
				{
					continue;
				}
				HashSet<Vector2Int> squares = new HashSet<Vector2Int>();
				AddSquares(i, lanes[i], squares);
				if (!squares.Overlaps(more))
				{
					continue;
				}
				if (taken == null)
				{
					taken = new HashSet<Vector2Int>(solid);
					taken.UnionWith(more);
				}
				next[i] = Find(i, taken, AnySide);
				if (next[i] == null)
				{
					return(null);
				}
			}
			return(next);
		}

		/// <summary>
		/// Finds a boat's shortest lane out to open water
		/// </summary>
		/// <param name="berth">The berth's number</param>
		/// <param name="taken">The squares something stands on</param>
		/// <param name="side">The side of the harbor it leaves by, or AnySide</param>
		/// <returns>The points it turns at, or null when it has none</returns>
		private List<Vector2> Find(int berth, HashSet<Vector2Int> taken, int side)
		{
			if (Covered(berth, taken))
			{
				return(null);
			}
			return(HarborRoute.Find(berths[berth].Middle, Step, MostSquares, (Vector2 at) => Clear(berth, at, taken), (Vector2 at) => Left(at, side) <= 0f, (Vector2 at) => Left(at, side)));
		}

		/// <summary>
		/// Measures how far a point is from open water
		/// </summary>
		/// <param name="at">The point</param>
		/// <param name="side">The side of the harbor to leave by, or AnySide</param>
		/// <returns>How far, in meters, 0 or less once it's there</returns>
		private float Left(Vector2 at, int side)
		{
			float[] left = { at.x - low.x, high.x - at.x, at.y - low.y, high.y - at.y };
			return((side == AnySide) ? Mathf.Min(left) : left[side]);
		}

		/// <summary>
		/// Checks whether something stands in the water a boat lies in, or another boat does
		/// </summary>
		/// <param name="berth">The berth's number</param>
		/// <param name="taken">The squares something stands on</param>
		/// <returns>True when something does</returns>
		private bool Covered(int berth, HashSet<Vector2Int> taken)
		{
			// The deck's own tiles and what reaches over its edge can come a little into the berth
			Vector2 middle = berths[berth].Middle;
			Vector2 half = Vector2.Max(berths[berth].Half - Vector2.one * HarborPlot.Overhang, Vector2.one * 0.1f);
			Vector2Int from = SquareAt(middle - half);
			Vector2Int to = SquareAt(middle + half);
			for (int x = from.x; x <= to.x; x++)
			{
				for (int y = from.y; y <= to.y; y++)
				{
					if (taken.Contains(new Vector2Int(x, y)))
					{
						return(true);
					}
				}
			}
			for (int i = 0; i < berths.Count; i++)
			{
				Vector2 apart = berths[i].Middle - middle;
				if (i != berth && Mathf.Abs(apart.x) < half.x + berths[i].Half.x && Mathf.Abs(apart.y) < half.y + berths[i].Half.y)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a boat has the room it needs at a point
		/// </summary>
		/// <param name="berth">Its berth's number</param>
		/// <param name="at">The point</param>
		/// <param name="taken">The squares something stands on</param>
		/// <returns>True when it has</returns>
		private bool Clear(int berth, Vector2 at, HashSet<Vector2Int> taken)
		{
			if (!water(at))
			{
				return(false);
			}
			float room = RoomAt(berth, at);
			Vector2Int from = SquareAt(at - Vector2.one * room);
			Vector2Int to = SquareAt(at + Vector2.one * room);
			for (int x = from.x; x <= to.x; x++)
			{
				for (int y = from.y; y <= to.y; y++)
				{
					if (taken.Contains(new Vector2Int(x, y)) && Apart(at, new Vector2(x + 0.5f, y + 0.5f) * cell, Vector2.one * (cell / 2f)) < room)
					{
						return(false);
					}
				}
			}
			for (int i = 0; i < berths.Count; i++)
			{
				if (i != berth && Apart(at, berths[i].Middle, berths[i].Half) < room)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Gives the room a boat needs to every side at a point
		/// </summary>
		/// <param name="berth">Its berth's number</param>
		/// <param name="at">The point</param>
		/// <returns>The room, in meters</returns>
		private float RoomAt(int berth, Vector2 at)
		{
			return((Vector2.Distance(at, berths[berth].Middle) < berths[berth].Near) ? berths[berth].NearRoom : berths[berth].Room);
		}

		/// <summary>
		/// Adds the squares a lane needs free
		/// </summary>
		/// <param name="berth">The berth's number</param>
		/// <param name="lane">The lane, or null</param>
		/// <param name="squares">The squares, added to</param>
		private void AddSquares(int berth, List<Vector2> lane, HashSet<Vector2Int> squares)
		{
			foreach (Vector2 at in Along(lane))
			{
				float room = RoomAt(berth, at);
				Vector2Int from = SquareAt(at - Vector2.one * room);
				Vector2Int to = SquareAt(at + Vector2.one * room);
				for (int x = from.x; x <= to.x; x++)
				{
					for (int y = from.y; y <= to.y; y++)
					{
						if (Apart(at, new Vector2(x + 0.5f, y + 0.5f) * cell, Vector2.one * (cell / 2f)) < room)
						{
							squares.Add(new Vector2Int(x, y));
						}
					}
				}
			}
		}

		/// <summary>
		/// Lists points along a lane, at most half a step apart
		/// </summary>
		/// <param name="lane">The lane, or null</param>
		/// <returns>The points</returns>
		private static IEnumerable<Vector2> Along(List<Vector2> lane)
		{
			for (int i = 1; lane != null && i < lane.Count; i++)
			{
				int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(lane[i - 1], lane[i]) / (Step / 2f)));
				for (int j = ((i == 1) ? 0 : 1); j <= steps; j++)
				{
					yield return(Vector2.Lerp(lane[i - 1], lane[i], (float)j / steps));
				}
			}
		}

		/// <summary>
		/// Measures how far a point is from a box
		/// </summary>
		/// <param name="at">The point</param>
		/// <param name="middle">The box's middle</param>
		/// <param name="half">How far it reaches from there each way</param>
		/// <returns>How far, in meters, 0 inside it</returns>
		private static float Apart(Vector2 at, Vector2 middle, Vector2 half)
		{
			return(new Vector2(Mathf.Max(0f, Mathf.Abs(at.x - middle.x) - half.x), Mathf.Max(0f, Mathf.Abs(at.y - middle.y) - half.y)).magnitude);
		}

		/// <summary>
		/// Finds the square a point is in
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The square</returns>
		private Vector2Int SquareAt(Vector2 at)
		{
			return(new Vector2Int(Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.y / cell)));
		}
	}
}
