using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out how the city's wall piece, gate and tower designs meet the walls' line (see CityWalls.Piece) from their
	/// pieces, so a design saved again with PlanBuild still lines up
	/// </summary>
	/// <remarks>
	/// The walls are two courses of 4x2 stone walls side by side, a meter apart, so a pair of them along the same line
	/// marks where a design's wall runs. A wall piece's pairs all lie on one line, a gate's lie on one line either side of
	/// its opening, between its doors, and a tower's arms lie on two lines meeting at its corner, one for each wall leaving it,
	/// reaching out to the design's edges past any double walls of the tower's own.
	/// The inside of a wall piece is the side its walkway's low floors are on, and the outside of a gate the side its
	/// drawbridge is on
	/// </remarks>
	internal static class CityParts
	{
		/// <summary>
		/// The stone wall the city's walls are built of, how long it is and how high, and how far apart the two courses
		/// of a wall stand, in meters
		/// </summary>
		internal const string WallStone = "stone_wall_4x2";
		internal const float StoneLength = 4f;
		internal const float StoneHeight = 2f;
		private const float CourseGap = 1f;

		/// <summary>
		/// How thick every stone wall is, and how far the outer face of a design's double wall stands from its line, in
		/// meters
		/// </summary>
		internal const float StoneThickness = 1f;
		internal const float WallFace = CourseGap / 2f + StoneThickness / 2f;

		/// <summary>
		/// The start of every stone wall's prefab name, which goes on with its length and height, like stone_wall_4x2
		/// </summary>
		private const string StonePrefix = "stone_wall_";

		/// <summary>
		/// How far the two stones of a pair can be from lining up, how near two lines have to be to be the same, and how
		/// far a little room is added to how far a design reaches in, in meters
		/// </summary>
		private const float Slack = 0.3f;
		private const float SameLine = 0.6f;
		private const float ReachMargin = 0.5f;

		/// <summary>
		/// The part of the drawbridge's prefab name that marks a gate's outside
		/// </summary>
		private const string DrawbridgeName = "drawbridge";

		/// <summary>
		/// The part of the stairs' prefab names, like wood_stair and stone_stair, that marks the stairs up a wall piece
		/// </summary>
		private const string StairName = "stair";

		/// <summary>
		/// Where two stones lie side by side as one double wall - the middle between them, which way the wall runs and
		/// how high it stands
		/// </summary>
		internal struct Pair
		{
			public Vector2 Middle;
			public Vector2 Along;
			public float Height;
		}

		/// <summary>
		/// A line the design's walls run along - a point on it, which way it runs, and the pairs on it
		/// </summary>
		internal class Line
		{
			public Vector2 Point;
			public Vector2 Along;
			public List<Pair> Pairs = new List<Pair>();
		}

		/// <summary>
		/// Finds the pairs of stones lying side by side as double walls in a design, in its lowest course, flat
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <returns>The pairs</returns>
		internal static List<Pair> Pairs(List<VillageBlueprints.Part> parts)
		{
			List<VillageBlueprints.Part> stones = parts.FindAll((VillageBlueprints.Part part) => part.Prefab == WallStone);
			List<Pair> pairs = new List<Pair>();
			if (stones.Count == 0)
			{
				return(pairs);
			}
			float lowest = float.MaxValue;
			foreach (VillageBlueprints.Part stone in stones)
			{
				lowest = Mathf.Min(lowest, stone.Position.y);
			}
			stones = stones.FindAll((VillageBlueprints.Part stone) => stone.Position.y <= lowest + Slack);
			bool[] used = new bool[stones.Count];
			for (int i = 0; i < stones.Count; i++)
			{
				if (used[i])
				{
					continue;
				}
				Vector2 along = Flat(stones[i].Rotation * Vector3.right);
				for (int j = i + 1; j < stones.Count; j++)
				{
					if (used[j] || Mathf.Abs(Vector2.Dot(along, Flat(stones[j].Rotation * Vector3.right))) < 0.99f)
					{
						continue;
					}
					Vector2 offset = Flat(stones[j].Position) - Flat(stones[i].Position);
					float lengthwise = Mathf.Abs(Vector2.Dot(offset, along));
					float across = Mathf.Abs(Vector2.Dot(offset, new Vector2(along.y, -along.x)));
					if (lengthwise > Slack || Mathf.Abs(across - CourseGap) > Slack)
					{
						continue;
					}
					used[i] = true;
					used[j] = true;
					pairs.Add(new Pair { Middle = (Flat(stones[i].Position) + Flat(stones[j].Position)) / 2f, Along = along, Height = lowest });
					break;
				}
			}
			return(pairs);
		}

		/// <summary>
		/// Groups pairs into the lines they lie on
		/// </summary>
		/// <param name="pairs">The pairs</param>
		/// <returns>The lines, the one with the most pairs first</returns>
		internal static List<Line> Lines(List<Pair> pairs)
		{
			List<Line> lines = new List<Line>();
			foreach (Pair pair in pairs)
			{
				Line found = lines.Find((Line line) => Mathf.Abs(Vector2.Dot(line.Along, pair.Along)) > 0.99f && Mathf.Abs(Vector2.Dot(pair.Middle - line.Point, new Vector2(line.Along.y, -line.Along.x))) <= SameLine);
				if (found == null)
				{
					found = new Line { Point = pair.Middle, Along = Snap(pair.Along) };
					lines.Add(found);
				}
				found.Pairs.Add(pair);
			}
			lines.Sort((Line a, Line b) => b.Pairs.Count.CompareTo(a.Pairs.Count));
			return(lines);
		}

		/// <summary>
		/// Works out how a wall piece meets the line - its pairs' line, its middle where they're centered, its length,
		/// and its inside the side its walkway's low floors are on, or either side for a wall with none, like one with a
		/// walkway along each side
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="piece">How it meets the line</param>
		/// <returns>False when it has no double wall</returns>
		internal static bool MeasureWall(List<VillageBlueprints.Part> parts, out CityWalls.Piece piece)
		{
			piece = new CityWalls.Piece();
			List<Line> lines = Lines(Pairs(parts));
			if (lines.Count == 0)
			{
				return(false);
			}
			Line line = lines[0];
			Span(line, line.Point, out float lo, out float hi);
			piece.Along = line.Along;
			piece.Anchor = line.Point + line.Along * ((lo + hi) / 2f);
			piece.SpanMin = (lo - hi) / 2f;
			piece.SpanMax = (hi - lo) / 2f;
			// The walkway's low floors stand a little off the ground on the inside
			Vector2 side = new Vector2(-line.Along.y, line.Along.x);
			float bottom = line.Pairs[0].Height - StoneHeight / 2f;
			float lean = 0f;
			foreach (VillageBlueprints.Part part in parts)
			{
				float up = part.Position.y - bottom;
				if (part.Prefab.IndexOf("floor", System.StringComparison.OrdinalIgnoreCase) >= 0 && up >= 1f && up <= 4f)
				{
					lean += Vector2.Dot(Flat(part.Position) - piece.Anchor, side);
				}
			}
			piece.Inside = ((lean >= 0f) ? side : -side);
			piece.InsideReach = Reach(parts, piece.Anchor, piece.Inside);
			return(true);
		}

		/// <summary>
		/// Works out how a wall piece with stairs up to its walkway meets the line - as a wall piece (see MeasureWall),
		/// its inside the side its stairs are on, and its Rise the way along the line they climb, from the lowest stair to
		/// the highest
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="piece">How it meets the line</param>
		/// <returns>False when it has no double wall, or no stairs climbing along it</returns>
		internal static bool MeasureStairs(List<VillageBlueprints.Part> parts, out CityWalls.Piece piece)
		{
			if (!MeasureWall(parts, out piece))
			{
				return(false);
			}
			List<VillageBlueprints.Part> stairs = parts.FindAll((VillageBlueprints.Part part) => part.Prefab.IndexOf(StairName, System.StringComparison.OrdinalIgnoreCase) >= 0);
			if (stairs.Count < 2)
			{
				return(false);
			}
			VillageBlueprints.Part lowest = stairs[0];
			VillageBlueprints.Part highest = stairs[0];
			Vector2 middle = Vector2.zero;
			foreach (VillageBlueprints.Part stair in stairs)
			{
				lowest = ((stair.Position.y < lowest.Position.y) ? stair : lowest);
				highest = ((stair.Position.y > highest.Position.y) ? stair : highest);
				middle += Flat(stair.Position);
			}
			middle /= stairs.Count;
			float climb = Vector2.Dot(Flat(highest.Position) - Flat(lowest.Position), piece.Along);
			if (Mathf.Abs(climb) < Slack)
			{
				return(false);
			}
			piece.Rise = Mathf.Sign(climb);
			Vector2 side = new Vector2(-piece.Along.y, piece.Along.x);
			piece.Inside = ((Vector2.Dot(middle - piece.Anchor, side) >= 0f) ? side : -side);
			piece.InsideReach = Reach(parts, piece.Anchor, piece.Inside);
			return(true);
		}

		/// <summary>
		/// Works out how a gate meets the line - its opening the middle of its doors, the line its pairs lie on, its walls
		/// running along it either side of the opening, its outside the side its drawbridge is on, and how far out past
		/// the line its drawbridge stands
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="isDoor">Checks whether a piece is a door</param>
		/// <param name="piece">How it meets the line</param>
		/// <returns>False when it has no double wall or no door</returns>
		internal static bool MeasureGate(List<VillageBlueprints.Part> parts, System.Predicate<VillageBlueprints.Part> isDoor, out CityWalls.Piece piece)
		{
			piece = new CityWalls.Piece();
			List<Line> lines = Lines(Pairs(parts));
			List<VillageBlueprints.Part> doors = parts.FindAll(isDoor);
			if (lines.Count == 0 || doors.Count == 0)
			{
				return(false);
			}
			Line line = lines[0];
			Vector2 doorMiddle = Vector2.zero;
			foreach (VillageBlueprints.Part door in doors)
			{
				doorMiddle += Flat(door.Position);
			}
			doorMiddle /= doors.Count;
			// The opening sits on the walls' line, where the doors' middle falls along it
			piece.Anchor = line.Point + line.Along * Vector2.Dot(doorMiddle - line.Point, line.Along);
			piece.Along = line.Along;
			Span(line, piece.Anchor, out piece.SpanMin, out piece.SpanMax);
			Vector2 side = new Vector2(-line.Along.y, line.Along.x);
			VillageBlueprints.Part bridge = parts.Find((VillageBlueprints.Part part) => part.Prefab.IndexOf(DrawbridgeName, System.StringComparison.OrdinalIgnoreCase) >= 0);
			float outward = ((bridge != null) ? Vector2.Dot(Flat(bridge.Position) - piece.Anchor, side) : -1f);
			piece.Inside = ((outward <= 0f) ? side : -side);
			piece.InsideReach = Reach(parts, piece.Anchor, piece.Inside);
			piece.BridgeReach = ((bridge != null) ? Mathf.Abs(outward) : 0f);
			return(true);
		}

		/// <summary>
		/// Works out how a tower meets the line - its corner where its two arms' lines of pairs meet, each arm the way its
		/// line runs from there to its pairs, and as long as the farthest of them reaches. The arms are the walls leaving
		/// the tower, which run out to the design's edges to meet the wall pieces beside it, so they're the line whose
		/// stones reach farthest from the design's middle and the farthest reaching line at right angles to it - never a
		/// double wall of the tower's own, like its outer faces, which stop short of the edges
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="piece">How it meets the line</param>
		/// <returns>False when it doesn't have two lines of pairs at right angles</returns>
		internal static bool MeasureTower(List<VillageBlueprints.Part> parts, out CityWalls.Piece piece)
		{
			piece = new CityWalls.Piece();
			List<Line> lines = Lines(Pairs(parts));
			Vector2 middle = Middle(parts);
			Line first = null;
			Line second = null;
			foreach (Line line in lines)
			{
				if (first == null || Outreach(line, middle) > Outreach(first, middle) + Slack)
				{
					first = line;
				}
			}
			foreach (Line line in lines)
			{
				if (first != null && Mathf.Abs(Vector2.Dot(first.Along, line.Along)) < 0.01f && (second == null || Outreach(line, middle) > Outreach(second, middle) + Slack))
				{
					second = line;
				}
			}
			if (first == null || second == null)
			{
				return(false);
			}
			// Where the two lines cross - first.Point + first.Along * t lies on the second line
			Vector2 normal = new Vector2(second.Along.y, -second.Along.x);
			float t = Vector2.Dot(second.Point - first.Point, normal) / Vector2.Dot(first.Along, normal);
			piece.Anchor = first.Point + first.Along * t;
			piece.ArmA = ArmOf(first, piece.Anchor, out float armA);
			piece.ArmB = ArmOf(second, piece.Anchor, out float armB);
			piece.Arm = Mathf.Max(armA, armB);
			piece.Inside = (piece.ArmA + piece.ArmB).normalized;
			piece.InsideReach = Reach(parts, piece.Anchor, piece.Inside);
			return(true);
		}

		/// <summary>
		/// Works out which way an arm of a tower runs from its corner and how far
		/// </summary>
		/// <param name="line">The arm's line</param>
		/// <param name="corner">The tower's corner</param>
		/// <param name="length">How far its stones reach from the corner, in meters</param>
		/// <returns>The way it runs</returns>
		private static Vector2 ArmOf(Line line, Vector2 corner, out float length)
		{
			Span(line, corner, out float lo, out float hi);
			if (Mathf.Abs(hi) >= Mathf.Abs(lo))
			{
				length = hi;
				return(line.Along);
			}
			length = -lo;
			return(-line.Along);
		}

		/// <summary>
		/// Works out how far a line's stones reach along it from a point, the farther of their two ends
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="from">The point</param>
		/// <returns>How far, in meters</returns>
		internal static float Outreach(Line line, Vector2 from)
		{
			Span(line, from, out float lo, out float hi);
			return(Mathf.Max(Mathf.Abs(lo), Mathf.Abs(hi)));
		}

		/// <summary>
		/// Gets the middle of a design seen from above, halfway between its pieces' farthest reaches each way
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <returns>The middle, or the origin for a design with no pieces</returns>
		internal static Vector2 Middle(List<VillageBlueprints.Part> parts)
		{
			if (parts.Count == 0)
			{
				return(Vector2.zero);
			}
			Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
			Vector2 max = new Vector2(float.MinValue, float.MinValue);
			foreach (VillageBlueprints.Part part in parts)
			{
				min = Vector2.Min(min, Flat(part.Position));
				max = Vector2.Max(max, Flat(part.Position));
			}
			return((min + max) / 2f);
		}

		/// <summary>
		/// Works out how far a line's stones run along it either side of a point, to the stones' ends
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="from">The point, on the line</param>
		/// <param name="lo">How far back along the line they start, negative behind the point</param>
		/// <param name="hi">How far along it they end</param>
		internal static void Span(Line line, Vector2 from, out float lo, out float hi)
		{
			lo = float.MaxValue;
			hi = float.MinValue;
			foreach (Pair pair in line.Pairs)
			{
				float at = Vector2.Dot(pair.Middle - from, line.Along);
				lo = Mathf.Min(lo, at - StoneLength / 2f);
				hi = Mathf.Max(hi, at + StoneLength / 2f);
			}
		}

		/// <summary>
		/// Works out how far a design's pieces reach past a point in a direction, with a little room
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="from">The point</param>
		/// <param name="direction">The direction</param>
		/// <returns>How far, in meters, at least nothing</returns>
		internal static float Reach(List<VillageBlueprints.Part> parts, Vector2 from, Vector2 direction)
		{
			float reach = 0f;
			foreach (VillageBlueprints.Part part in parts)
			{
				reach = Mathf.Max(reach, Vector2.Dot(Flat(part.Position) - from, direction));
			}
			return(reach + ReachMargin);
		}

		/// <summary>
		/// Reads a stone wall's size from its prefab name, like stone_wall_4x2 - 4 meters long and 2 high, all of them
		/// StoneThickness thick and standing around their middle
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="length">How long it is, in meters</param>
		/// <param name="height">How high it is, in meters</param>
		/// <returns>False when it isn't a stone wall</returns>
		internal static bool StoneSize(string prefab, out float length, out float height)
		{
			length = 0f;
			height = 0f;
			if (prefab == null || !prefab.StartsWith(StonePrefix, System.StringComparison.OrdinalIgnoreCase))
			{
				return(false);
			}
			string[] size = prefab.Substring(StonePrefix.Length).Split('x');
			System.Globalization.CultureInfo invariant = System.Globalization.CultureInfo.InvariantCulture;
			return(size.Length == 2 && float.TryParse(size[0], System.Globalization.NumberStyles.Float, invariant, out length) && float.TryParse(size[1], System.Globalization.NumberStyles.Float, invariant, out height));
		}

		/// <summary>
		/// Gets a point or direction's ground coordinates, x east and y north
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>Its x and z</returns>
		internal static Vector2 Flat(Vector3 point)
		{
			return(new Vector2(point.x, point.z));
		}

		/// <summary>
		/// Snaps a direction to the nearest of the four sides when it's within a little of one
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <returns>The snapped direction</returns>
		private static Vector2 Snap(Vector2 direction)
		{
			foreach (Vector2 side in CityLayout.Sides)
			{
				if ((direction - side).sqrMagnitude < 0.01f)
				{
					return(side);
				}
			}
			return(direction.normalized);
		}
	}
}
