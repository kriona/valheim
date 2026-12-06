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
	/// pieces between its towers and gate, leaving a little extra open ground inside. When gates on opposite sides can't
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
		/// side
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

			/// <summary>
			/// Gets how long a wall piece is along the line, which is how far apart the pieces stand
			/// </summary>
			public float Pitch => (SpanMax - SpanMin);
		}

		/// <summary>
		/// What a piece of the walls is
		/// </summary>
		public enum Kind
		{
			Wall,
			Gate,
			Tower
		}

		/// <summary>
		/// A piece of the walls laid out - what it is, where its design's middle stands, which way it's turned in
		/// degrees about the vertical, the way Unity measures it, and which side of the city it's on, an index into
		/// CityLayout.Sides (a tower is on the side it's the first corner of, going clockwise from the north)
		/// </summary>
		public struct Placed
		{
			public Kind Kind;
			public Vector2 Position;
			public float Yaw;
			public int Side;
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
		/// <returns>The walls</returns>
		public static Plan Lay(CityLayout.Plan layout, Piece wall, Piece gate, Piece tower)
		{
			Plan plan = new Plan();
			float reach = Mathf.Max(wall.InsideReach, gate.InsideReach);
			CityLayout.Box least = layout.Inside.Grow(RingRoadWidth + reach);
			// Where each gate's walls run along its side, from its road's middle, by side
			float[] gateLo = new float[4];
			float[] gateHi = new float[4];
			float[] gateYaw = new float[4];
			bool[] hasGate = new bool[4];
			foreach (int side in layout.Gates)
			{
				hasGate[side] = true;
				gateYaw[side] = CityLayout.YawToFace(gate.Inside, -CityLayout.Sides[side]);
				Vector2 along = CityLayout.Turn(gate.Along, gateYaw[side]);
				float sign = Vector2.Dot(along, AxisOf(side));
				gateLo[side] = Mathf.Min(sign * gate.SpanMin, sign * gate.SpanMax);
				gateHi[side] = Mathf.Max(sign * gate.SpanMin, sign * gate.SpanMax);
			}
			// The north and south sides decide how far west and east the walls stand, and the east and west sides how far
			// south and north
			Corners(least.Min.x, least.Max.x, 0, 2, hasGate, gateLo, gateHi, wall.Pitch, tower.Arm, out float west, out float east);
			Corners(least.Min.y, least.Max.y, 1, 3, hasGate, gateLo, gateHi, wall.Pitch, tower.Arm, out float south, out float north);
			plan.Line = new CityLayout.Box { Min = new Vector2(west, south), Max = new Vector2(east, north) };
			plan.RingOuter = plan.Line.Grow(-reach);
			plan.RingInner = plan.Line.Grow(-reach - RingRoadWidth);
			for (int side = 0; side < 4; side++)
			{
				LaySide(plan, side, hasGate[side], gateLo[side], gateHi[side], gateYaw[side], wall, gate, tower);
			}
			plan.Gates = new Vector2[layout.Gates.Count];
			for (int i = 0; i < layout.Gates.Count; i++)
			{
				plan.Gates[i] = CityLayout.Sides[layout.Gates[i]] * CityLayout.Reach(plan.Line, layout.Gates[i]);
			}
			foreach (CityLayout.Road road in layout.Roads)
			{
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
		/// Gets the direction along a side's wall, east for the north and south sides and north for the east and west ones
		/// </summary>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <returns>The direction</returns>
		internal static Vector2 AxisOf(int side)
		{
			return(((side % 2) == 0) ? new Vector2(1f, 0f) : new Vector2(0f, 1f));
		}

		/// <summary>
		/// Works out where two opposite sides' corners stand along their walls - at least as far out as the least given,
		/// each rounded out until the wall from its tower to the gate on either side fills with whole pieces, or with no
		/// gate on either, until the whole side does
		/// </summary>
		/// <param name="least">The farthest the low corner can stand, along the axis</param>
		/// <param name="most">The nearest the high corner can stand</param>
		/// <param name="sideA">One side running along the axis, an index into CityLayout.Sides</param>
		/// <param name="sideB">The other</param>
		/// <param name="hasGate">Whether each side has a gate</param>
		/// <param name="gateLo">How far along its side each gate's walls start, from its road's middle</param>
		/// <param name="gateHi">How far along its side each gate's walls end</param>
		/// <param name="pitch">How long a wall piece is</param>
		/// <param name="arm">How far each tower's walls run along a side from its corner</param>
		/// <param name="low">The low corner</param>
		/// <param name="high">The high corner</param>
		internal static void Corners(float least, float most, int sideA, int sideB, bool[] hasGate, float[] gateLo, float[] gateHi, float pitch, float arm, out float low, out float high)
		{
			int gateSide = (hasGate[sideA] ? sideA : (hasGate[sideB] ? sideB : -1));
			if (gateSide < 0)
			{
				high = most;
				int pieces = Mathf.Max(0, Mathf.CeilToInt((high - least - 2f * arm) / pitch - 0.001f));
				low = high - 2f * arm - pieces * pitch;
				return;
			}
			// Whole pieces from the high tower back to the gate, and from the gate back to the low tower
			float highStart = gateHi[gateSide] + arm;
			high = highStart + Mathf.Max(0, Mathf.CeilToInt((most - highStart) / pitch - 0.001f)) * pitch;
			float lowStart = gateLo[gateSide] - arm;
			low = lowStart - Mathf.Max(0, Mathf.CeilToInt((lowStart - least) / pitch - 0.001f)) * pitch;
		}

		/// <summary>
		/// Lays out one side's pieces - the tower at its first corner going clockwise, its gate when it has one, and the
		/// wall pieces between
		/// </summary>
		/// <param name="plan">The walls, with their line, added to</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="hasGate">Whether it has a gate</param>
		/// <param name="gateLo">How far along it the gate's walls start, from its road's middle</param>
		/// <param name="gateHi">How far along it the gate's walls end</param>
		/// <param name="gateYaw">How the gate is turned</param>
		/// <param name="wall">How a wall piece meets the line</param>
		/// <param name="gate">How a gate meets the line</param>
		/// <param name="tower">How a tower meets the line</param>
		private static void LaySide(Plan plan, int side, bool hasGate, float gateLo, float gateHi, float gateYaw, Piece wall, Piece gate, Piece tower)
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
			if (hasGate)
			{
				Vector2 anchor = outward * line;
				plan.Pieces.Add(new Placed { Kind = Kind.Gate, Position = anchor - CityLayout.Turn(gate.Anchor, gateYaw), Yaw = gateYaw, Side = side });
				gaps.Add(new KeyValuePair<float, float>(start + tower.Arm, gateLo));
				gaps.Add(new KeyValuePair<float, float>(gateHi, end - tower.Arm));
			}
			else
			{
				gaps.Add(new KeyValuePair<float, float>(start + tower.Arm, end - tower.Arm));
			}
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
