using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out a city's walls around what's inside them - a tower at each corner, each gate with its opening centered
	/// on its road, and wall pieces filling the gaps between - and the stone road all the way around inside them, in the
	/// city's own flat coordinates (see CityLayout)
	/// </summary>
	/// <remarks>
	/// The walls run along a rectangle, their line, which goes around the city's buildings and roads with room inside
	/// for the ring road and the walls' own depth. Each side is rounded up to the next size where it fills with whole wall
	/// pieces between its towers and gate, leaving a little extra open ground inside, which the buildings facing the ring
	/// road move out across (see BuildingsUpToRing). When gates on opposite sides can't
	/// both fill with whole pieces, the pieces on the second side are spread out to cover it, overlapping a little
	/// </remarks>
	internal static class CityWalls
	{
		/// <summary>
		/// How wide the road all the way around inside the walls is, in meters
		/// </summary>
		public const float RingRoadWidth = 4f;

		/// <summary>
		/// How the design of a wall piece, gate or tower meets the walls' line, in its own flat coordinates before it's
		/// turned - the point on the line (the middle of a wall piece's walls, a gate's opening, a tower's corner), the way
		/// along the line and the way into the city, how far its walls run along the line either side of that point, and
		/// how far it reaches into the city past the line, and for a gate, how far out past the line its drawbridge
		/// stands. A tower has two arms instead, one along each side of its corner, each running Arm meters along its
		/// side. A wall piece with stairs up to the walkway climbs them the way Rise says along its line, 1 with Along
		/// and -1 against it, and every other piece has a Rise of 0
		/// </summary>
		public class Piece
		{
			public Vector2 Anchor;
			public Vector2 Along = new Vector2(1f, 0f);
			public Vector2 Inside = new Vector2(0f, 1f);
			public float SpanMin;
			public float SpanMax;
			public float InsideReach;
			public float BridgeReach;
			public Vector2 ArmA;
			public Vector2 ArmB;
			public float Arm;
			public float Rise;

			/// <summary>
			/// Gets how long a wall piece is along the line, which is how far apart the pieces stand
			/// </summary>
			public float Pitch => (SpanMax - SpanMin);

			/// <summary>
			/// Gets how the piece's design meets the line once it's mirrored (see BlueprintMirror) - every point and way
			/// mirrored, and its lengths, reaches and Rise the same, as they're measured along its mirrored ways
			/// </summary>
			/// <returns>The mirrored piece</returns>
			public Piece Mirrored()
			{
				return(new Piece { Anchor = BlueprintMirror.Flip(Anchor), Along = BlueprintMirror.Flip(Along), Inside = BlueprintMirror.Flip(Inside), SpanMin = SpanMin, SpanMax = SpanMax, InsideReach = InsideReach, BridgeReach = BridgeReach, ArmA = BlueprintMirror.Flip(ArmA), ArmB = BlueprintMirror.Flip(ArmB), Arm = Arm, Rise = Rise });
			}
		}

		/// <summary>
		/// What a piece of the walls is - Stairs being a wall piece with stairs up to the walkway
		/// </summary>
		public enum Kind
		{
			Wall,
			Gate,
			Tower,
			Stairs
		}

		/// <summary>
		/// A piece of the walls laid out - what it is, where its design's middle stands, which way it's turned in
		/// degrees about the vertical, the way Unity measures it, which side of the city it's on, an index into
		/// CityLayout.Sides (a tower is on the side it's the first corner of, going clockwise from the north), and whether
		/// its design is built mirrored (see BlueprintMirror)
		/// </summary>
		public struct Placed
		{
			public Kind Kind;
			public Vector2 Position;
			public float Yaw;
			public int Side;
			public bool Mirrored;
		}

		/// <summary>
		/// A city's walls laid out - their line, every piece, where each gate's opening stands on the line and the way
		/// out of it, the ring road's outer and inner edges, and the roads from the plaza run on to the ring road, or to a
		/// gate's drawbridge
		/// </summary>
		public class Plan
		{
			public CityLayout.Box Line;
			public List<Placed> Pieces = new List<Placed>();
			public Vector2[] Gates = new Vector2[0];
			public CityLayout.Box RingOuter;
			public CityLayout.Box RingInner;
			public List<CityLayout.Road> Roads = new List<CityLayout.Road>();

			/// <summary>
			/// Whether a side's pieces had to overlap to cover it, since it couldn't fill with whole pieces
			/// </summary>
			public bool Overlapped;
		}

		/// <summary>
		/// Lays out a city's walls around its layout
		/// </summary>
		/// <param name="layout">The city's layout</param>
		/// <param name="wall">How a wall piece meets the line</param>
		/// <param name="gate">How a gate meets the line</param>
		/// <param name="tower">How a tower meets the line</param>
		/// <param name="stairs">How the wall piece with stairs up to the walkway meets the line, or null for walls with
		/// none</param>
		/// <param name="stairsHigh">For each side, by its index into CityLayout.Sides, whether a side with no gate has its
		/// stairs past where its gate would stand along it, rather than before - or null for before on every side</param>
		/// <returns>The walls</returns>
		public static Plan Lay(CityLayout.Plan layout, Piece wall, Piece gate, Piece tower, Piece stairs = null, bool[] stairsHigh = null)
		{
			Plan plan = new Plan();
			float reach = Mathf.Max(wall.InsideReach, gate.InsideReach);
			if (stairs != null)
			{
				reach = Mathf.Max(reach, stairs.InsideReach);
			}
			CityLayout.Box least = layout.Inside.Grow(RingRoadWidth + reach);
			Stretch[] stretches = new Stretch[4];
			for (int side = 0; side < 4; side++)
			{
				stretches[side] = Arrange(side, layout.Gates.Contains(side), (stairsHigh != null && stairsHigh[side]), gate, stairs);
			}
			// The north and south sides decide how far west and east the walls stand, and the east and west sides how far
			// south and north
			Corners(least.Min.x, least.Max.x, stretches[0], stretches[2], stairs != null, wall.Pitch, tower.Arm, out float west, out float east);
			Corners(least.Min.y, least.Max.y, stretches[1], stretches[3], stairs != null, wall.Pitch, tower.Arm, out float south, out float north);
			plan.Line = new CityLayout.Box { Min = new Vector2(west, south), Max = new Vector2(east, north) };
			plan.RingOuter = plan.Line.Grow(-reach);
			plan.RingInner = plan.Line.Grow(-reach - RingRoadWidth);
			for (int side = 0; side < 4; side++)
			{
				LaySide(plan, side, stretches[side], wall, gate, tower, stairs);
			}
			plan.Gates = new Vector2[layout.Gates.Count];
			for (int i = 0; i < layout.Gates.Count; i++)
			{
				plan.Gates[i] = CityLayout.Sides[layout.Gates[i]] * CityLayout.Reach(plan.Line, layout.Gates[i]);
			}
			foreach (CityLayout.Road road in layout.Roads)
			{
				if (road.Lane)
				{
					// A lane runs on both ways to the ring road
					bool northSouth = (road.Box.Max.y - road.Box.Min.y > road.Box.Max.x - road.Box.Min.x);
					CityLayout.Box box = (northSouth ? new CityLayout.Box { Min = new Vector2(road.Box.Min.x, plan.RingInner.Min.y), Max = new Vector2(road.Box.Max.x, plan.RingInner.Max.y) } : new CityLayout.Box { Min = new Vector2(plan.RingInner.Min.x, road.Box.Min.y), Max = new Vector2(plan.RingInner.Max.x, road.Box.Max.y) });
					plan.Roads.Add(new CityLayout.Road { Box = box, Width = road.Width, Side = road.Side, Gate = false, Lane = true });
					continue;
				}
				if (road.Side < 0)
				{
					plan.Roads.Add(road);
					continue;
				}
				// Each road from the plaza runs on to the ring road, and one to a gate on across the ground inside the walls
				// and through the gate to its drawbridge, so no grass cuts across the way out
				Vector2 direction = CityLayout.Sides[road.Side];
				Vector2 across = new Vector2(Mathf.Abs(direction.y), Mathf.Abs(direction.x)) * (road.Width / 2f);
				Vector2 start = direction * CityLayout.Reach(layout.PlazaRoad, road.Side);
				Vector2 end = direction * (road.Gate ? GateRoadReach(plan.Line, road.Side, gate.BridgeReach) : CityLayout.Reach(plan.RingInner, road.Side));
				plan.Roads.Add(new CityLayout.Road { Box = CityLayout.Box.Of(start - across, end + across), Width = road.Width, Side = road.Side, Gate = road.Gate });
			}
			return(plan);
		}

		/// <summary>
		/// Works out how far from the city's middle a road to a gate runs - out to the walls' line on its side, and on past
		/// it as far as the gate's drawbridge stands
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="side">The road's side, an index into CityLayout.Sides</param>
		/// <param name="bridgeReach">How far past the line the gate's drawbridge stands, in meters</param>
		/// <returns>How far, in meters</returns>
		internal static float GateRoadReach(CityLayout.Box line, int side, float bridgeReach)
		{
			return(CityLayout.Reach(line, side) + bridgeReach);
		}

		/// <summary>
		/// How much farther than CityLayout.Gap from the ring road a building facing it may stand before it's moved up to
		/// it, in meters (see BuildingsUpToRing)
		/// </summary>
		private const float RingSlack = 0.01f;

		/// <summary>
		/// Moves each building facing the ring road with nothing between them, no road and no other building, out to
		/// CityLayout.Gap from it, as a building facing any other road stands - a side of the walls rounded out to whole
		/// pieces leaves the ring road up to a piece's length past the buildings along it. The layout's Inside stays the
		/// ground the walls were laid around
		/// </summary>
		/// <param name="layout">The city's layout, whose buildings are moved</param>
		/// <param name="walls">The walls laid around it, with their roads</param>
		internal static void BuildingsUpToRing(CityLayout.Plan layout, Plan walls)
		{
			foreach (CityLayout.Placed placed in layout.Buildings)
			{
				float shift = CityLayout.Reach(walls.RingInner, placed.Facing) - CityLayout.Gap - CityLayout.Reach(placed.Box, placed.Facing);
				if (shift <= RingSlack)
				{
					continue;
				}
				// The ground from the building out to the ring road, and a gap's width round it
				CityLayout.Box ahead = Stretched(placed.Box, placed.Facing, shift + CityLayout.Gap).Grow(CityLayout.Gap - RingSlack);
				if (walls.Roads.Exists((CityLayout.Road road) => road.Box.Overlaps(ahead)) || layout.Buildings.Exists((CityLayout.Placed other) => other != placed && other.Box.Overlaps(ahead)))
				{
					continue;
				}
				Vector2 offset = CityLayout.Sides[placed.Facing] * shift;
				placed.Center += offset;
				placed.Box = new CityLayout.Box { Min = placed.Box.Min + offset, Max = placed.Box.Max + offset };
			}
		}

		/// <summary>
		/// Gets a box stretched out on one side
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="by">How far, in meters</param>
		/// <returns>The stretched box</returns>
		internal static CityLayout.Box Stretched(CityLayout.Box box, int side, float by)
		{
			Vector2 outward = CityLayout.Sides[side] * by;
			return(new CityLayout.Box { Min = Vector2.Min(box.Min, box.Min + outward), Max = Vector2.Max(box.Max, box.Max + outward) });
		}

		/// <summary>
		/// Gets the direction along a side's wall, east for the north and south sides and north for the east and west ones
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The direction</returns>
		internal static Vector2 AxisOf(int side)
		{
			return(((side % 2) == 0) ? new Vector2(1f, 0f) : new Vector2(0f, 1f));
		}

		/// <summary>
		/// What stands along a side between the wall pieces - its gate when it has one, with stairs on either side of it,
		/// or with no gate, one stairs where it would have one beside its gate - and the stretch they take up with where
		/// its gate stands or would stand, each from and to how far along the side from its road's middle
		/// </summary>
		internal class Stretch
		{
			public bool HasGate;
			public List<Opening> Openings = new List<Opening>();
			public float Lo;
			public float Hi;
		}

		/// <summary>
		/// A gate or stairs along a side - what it is, from and to how far along the side it runs, how it's turned and
		/// whether it's mirrored
		/// </summary>
		internal class Opening
		{
			public Kind Kind;
			public float Lo;
			public float Hi;
			public float Yaw;
			public bool Mirrored;
		}

		/// <summary>
		/// Works out what stands along a side between its wall pieces - its gate when it has one, the stairs either side
		/// of it each climbing away from it, or for a side with no gate, one stairs before or after where its gate would
		/// stand, climbing away from there - each stairs built as drawn or mirrored, whichever climbs its way
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="hasGate">Whether it has a gate</param>
		/// <param name="high">For a side with no gate, whether its stairs stand past where its gate would stand along
		/// the side, rather than before</param>
		/// <param name="gate">How a gate meets the line</param>
		/// <param name="stairs">How the wall piece with stairs meets the line, or null for walls with none</param>
		/// <returns>The stretch</returns>
		internal static Stretch Arrange(int side, bool hasGate, bool high, Piece gate, Piece stairs)
		{
			Stretch stretch = new Stretch { HasGate = hasGate };
			float gateYaw = CityLayout.YawToFace(gate.Inside, -CityLayout.Sides[side]);
			float sign = Vector2.Dot(CityLayout.Turn(gate.Along, gateYaw), AxisOf(side));
			stretch.Lo = Mathf.Min(sign * gate.SpanMin, sign * gate.SpanMax);
			stretch.Hi = Mathf.Max(sign * gate.SpanMin, sign * gate.SpanMax);
			float gateLo = stretch.Lo;
			float gateHi = stretch.Hi;
			if (hasGate)
			{
				stretch.Openings.Add(new Opening { Kind = Kind.Gate, Lo = gateLo, Hi = gateHi, Yaw = gateYaw });
			}
			if (stairs != null)
			{
				if (hasGate || !high)
				{
					stretch.Openings.Add(StairsAt(side, gateLo - stairs.Pitch, gateLo, -1f, stairs));
				}
				if (hasGate || high)
				{
					stretch.Openings.Add(StairsAt(side, gateHi, gateHi + stairs.Pitch, 1f, stairs));
				}
			}
			foreach (Opening opening in stretch.Openings)
			{
				stretch.Lo = Mathf.Min(stretch.Lo, opening.Lo);
				stretch.Hi = Mathf.Max(stretch.Hi, opening.Hi);
			}
			stretch.Openings.Sort((Opening a, Opening b) => a.Lo.CompareTo(b.Lo));
			return(stretch);
		}

		/// <summary>
		/// Places stairs along a side, facing into the city and climbing one way along it - as drawn when its design
		/// climbs that way, and otherwise mirrored
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="lo">How far along the side it starts, from the road's middle</param>
		/// <param name="hi">How far along it ends</param>
		/// <param name="climb">Which way along the side it climbs, 1 with AxisOf and -1 against it</param>
		/// <param name="stairs">How the wall piece with stairs meets the line, as drawn</param>
		/// <returns>The stairs</returns>
		internal static Opening StairsAt(int side, float lo, float hi, float climb, Piece stairs)
		{
			float yaw = CityLayout.YawToFace(stairs.Inside, -CityLayout.Sides[side]);
			bool mirrored = (Vector2.Dot(CityLayout.Turn(stairs.Along, yaw), AxisOf(side)) * stairs.Rise * climb < 0f);
			if (mirrored)
			{
				yaw = CityLayout.YawToFace(stairs.Mirrored().Inside, -CityLayout.Sides[side]);
			}
			return(new Opening { Kind = Kind.Stairs, Lo = lo, Hi = hi, Yaw = yaw, Mirrored = mirrored });
		}

		/// <summary>
		/// Works out where two opposite sides' corners stand along their walls - at least as far out as the least given,
		/// each rounded out until the wall from its tower to the gate and its stairs on either side fills with whole
		/// pieces, or with no gate on either, until the whole side does - from where the first side's gate would stand
		/// when the walls have stairs, which stand by it
		/// </summary>
		/// <param name="least">The farthest the low corner can stand, along the axis</param>
		/// <param name="most">The nearest the high corner can stand</param>
		/// <param name="sideA">What stands along one side running along the axis</param>
		/// <param name="sideB">What stands along the other</param>
		/// <param name="stairs">Whether the walls have stairs</param>
		/// <param name="pitch">How long a wall piece is</param>
		/// <param name="arm">How far each tower's walls run along a side from its corner</param>
		/// <param name="low">The low corner</param>
		/// <param name="high">The high corner</param>
		internal static void Corners(float least, float most, Stretch sideA, Stretch sideB, bool stairs, float pitch, float arm, out float low, out float high)
		{
			Stretch from = (sideA.HasGate ? sideA : (sideB.HasGate ? sideB : (stairs ? sideA : null)));
			if (from == null)
			{
				high = most;
				int pieces = Mathf.Max(0, Mathf.CeilToInt((high - least - 2f * arm) / pitch - 0.001f));
				low = high - 2f * arm - pieces * pitch;
				return;
			}
			// Whole pieces from the high tower back to the gate, and from the gate back to the low tower
			float highStart = from.Hi + arm;
			high = highStart + Mathf.Max(0, Mathf.CeilToInt((most - highStart) / pitch - 0.001f)) * pitch;
			float lowStart = from.Lo - arm;
			low = lowStart - Mathf.Max(0, Mathf.CeilToInt((lowStart - least) / pitch - 0.001f)) * pitch;
		}

		/// <summary>
		/// Lays out one side's pieces - the tower at its first corner going clockwise, its gate and stairs, and the wall
		/// pieces between
		/// </summary>
		/// <param name="plan">The walls, with their line, added to</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="stretch">What stands along it between the wall pieces</param>
		/// <param name="wall">How a wall piece meets the line</param>
		/// <param name="gate">How a gate meets the line</param>
		/// <param name="tower">How a tower meets the line</param>
		/// <param name="stairs">How the wall piece with stairs meets the line, or null for walls with none</param>
		private static void LaySide(Plan plan, int side, Stretch stretch, Piece wall, Piece gate, Piece tower, Piece stairs)
		{
			Vector2 outward = CityLayout.Sides[side];
			Vector2 axis = AxisOf(side);
			float line = CityLayout.Reach(plan.Line, side);
			float start = (((side % 2) == 0) ? plan.Line.Min.x : plan.Line.Min.y);
			float end = (((side % 2) == 0) ? plan.Line.Max.x : plan.Line.Max.y);
			// The corner clockwise from the side's middle - the north side's eastern end, the east side's southern end
			// and so on - takes the side's tower
			Vector2 corner = outward * line + axis * ((side == 0 || side == 3) ? end : start);
			Vector2 toOther = CityLayout.Sides[(side + 1) % 4];
			plan.Pieces.Add(new Placed { Kind = Kind.Tower, Position = TowerSpot(tower, corner, -outward, -toOther, out float towerYaw), Yaw = towerYaw, Side = side });
			List<KeyValuePair<float, float>> gaps = new List<KeyValuePair<float, float>>();
			float from = start + tower.Arm;
			foreach (Opening opening in stretch.Openings)
			{
				if (opening.Kind == Kind.Gate)
				{
					plan.Pieces.Add(new Placed { Kind = Kind.Gate, Position = outward * line - CityLayout.Turn(gate.Anchor, opening.Yaw), Yaw = opening.Yaw, Side = side });
				}
				else
				{
					// A wall piece's middle is its anchor, so the stairs' anchor goes to the middle of its stretch
					Piece built = (opening.Mirrored ? stairs.Mirrored() : stairs);
					Vector2 anchor = outward * line + axis * ((opening.Lo + opening.Hi) / 2f);
					plan.Pieces.Add(new Placed { Kind = Kind.Stairs, Position = anchor - CityLayout.Turn(built.Anchor, opening.Yaw), Yaw = opening.Yaw, Side = side, Mirrored = opening.Mirrored });
				}
				gaps.Add(new KeyValuePair<float, float>(from, opening.Lo));
				from = opening.Hi;
			}
			gaps.Add(new KeyValuePair<float, float>(from, end - tower.Arm));
			float wallYaw = CityLayout.YawToFace(wall.Inside, -outward);
			Vector2 wallAlong = CityLayout.Turn(wall.Along, wallYaw);
			// The middle of a wall piece's walls along the line, from its anchor
			float middle = (wall.SpanMin + wall.SpanMax) / 2f * Vector2.Dot(wallAlong, axis);
			foreach (KeyValuePair<float, float> gap in gaps)
			{
				foreach (float at in Fill(gap.Key, gap.Value, wall.Pitch, out bool overlapped))
				{
					plan.Overlapped |= overlapped;
					Vector2 anchor = outward * line + axis * (at - middle);
					plan.Pieces.Add(new Placed { Kind = Kind.Wall, Position = anchor - CityLayout.Turn(wall.Anchor, wallYaw), Yaw = wallYaw, Side = side });
				}
			}
		}

		/// <summary>
		/// Works out where a tower's design's middle stands for its corner, turned so its arms run along the two walls
		/// meeting there
		/// </summary>
		/// <param name="tower">How a tower meets the line</param>
		/// <param name="corner">The corner</param>
		/// <param name="armOne">The way one wall runs from the corner</param>
		/// <param name="armTwo">The way the other runs</param>
		/// <param name="yaw">Which way it's turned</param>
		/// <returns>Where its middle stands</returns>
		internal static Vector2 TowerSpot(Piece tower, Vector2 corner, Vector2 armOne, Vector2 armTwo, out float yaw)
		{
			yaw = 0f;
			for (int quarter = 0; quarter < 4; quarter++)
			{
				float tried = quarter * 90f;
				Vector2 a = CityLayout.Turn(tower.ArmA, tried);
				Vector2 b = CityLayout.Turn(tower.ArmB, tried);
				if ((Near(a, armOne) && Near(b, armTwo)) || (Near(a, armTwo) && Near(b, armOne)))
				{
					yaw = tried;
					break;
				}
			}
			return(corner - CityLayout.Turn(tower.Anchor, yaw));
		}

		/// <summary>
		/// Checks whether two directions are the same, to within a little
		/// </summary>
		/// <param name="a">One direction</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		private static bool Near(Vector2 a, Vector2 b)
		{
			return((a - b).sqrMagnitude < 0.01f);
		}

		/// <summary>
		/// Works out where the middles of the wall pieces filling a stretch of wall go - whole pieces end to end when it
		/// fills with them, or else as many as cover it, spread evenly so they overlap a little
		/// </summary>
		/// <param name="from">Where the stretch starts along its side</param>
		/// <param name="to">Where it ends</param>
		/// <param name="pitch">How long a piece is</param>
		/// <param name="overlapped">Set to whether the pieces overlap</param>
		/// <returns>The middles</returns>
		internal static List<float> Fill(float from, float to, float pitch, out bool overlapped)
		{
			List<float> middles = new List<float>();
			overlapped = false;
			float length = to - from;
			if (length < 0.01f || pitch <= 0f)
			{
				return(middles);
			}
			int whole = Mathf.RoundToInt(length / pitch);
			int count = whole;
			if (Mathf.Abs(whole * pitch - length) > 0.01f)
			{
				count = Mathf.CeilToInt(length / pitch);
				overlapped = true;
			}
			float step = length / count;
			for (int i = 0; i < count; i++)
			{
				middles.Add(from + step * (i + 0.5f));
			}
			return(middles);
		}
	}
}
