using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Where the parts of a spiral staircase base go - the game's spiral staircase climbed from two sides, in three parts.
	/// The spiral keeps what's less than Spiral from its pole. The steps' outer ends past Inner from the pole, with the
	/// metal band along them, are laid out as a straight flight from the floor on the side across from the top step up
	/// to the top step. New steps between the two join each of the spiral's steps to the flight's step at its height,
	/// so each step is one flat top from the spiral to the flight. The bottom step is new from the spiral out across the
	/// flight too, laid in boards like the Dvergr wood floor, and stays inside the square the staircase stands in, so it
	/// doesn't reach into the next square - only the post at the square's corner and the top step's back do, as on the
	/// game's staircase
	/// </summary>
	/// <remarks>
	/// Points are in the left staircase's space - its pole at the origin, its bottom step along +z and its top step a
	/// meter up along -x, in the square from the pole to Run along -x and +z. The right staircase is its mirror image
	/// across x. A point's angle around the pole goes from +x toward +z, from about 90° along the bottom step to 180°
	/// along the top. Laid out straight, a point keeps its height, its distance from the pole becomes how far it is along
	/// -x, and its angle becomes how far it is along z, from Run just in front of the bottom step to 0 along the top step
	/// </remarks>
	internal static class SpiralBaseLayout
	{
		/// <summary>
		/// How far from the pole the straight flight starts, in meters - the flight keeps what's farther than this from
		/// the pole along -x, and the steps between it and the spiral end there
		/// </summary>
		public const float Inner = 1.2f;

		/// <summary>
		/// How far from the pole the spiral reaches, in meters, where the steps between it and the flight start
		/// </summary>
		public const float Spiral = 1f;

		/// <summary>
		/// The radius of the spiral's curve, in meters - its steps' outer ends
		/// </summary>
		public const float Outer = 2f;

		/// <summary>
		/// How far the straight flight runs, from its bottom step to the top step, in meters - the side of the square the
		/// staircase stands in
		/// </summary>
		public const float Run = 2f;

		/// <summary>
		/// The angles around the pole laid out at the bottom of the straight flight, Run from the top step, and along the
		/// top step, in degrees - the bottom just short of the bottom step's front and the band's end, so the flight stays
		/// in the square
		/// </summary>
		public const float BottomAngle = 77.5f;
		public const float TopAngle = 180f;

		/// <summary>
		/// The angle of the square's side through the pole along +z, in degrees - the spiral's bottom step keeps only
		/// what's past it, inside the square
		/// </summary>
		public const float SideAngle = 90f;

		/// <summary>
		/// How far along +z the post at the square's corner reaches, in meters, with room to spare - the spiral keeps what's
		/// outside the square only this near the pole
		/// </summary>
		public const float PostReach = 0.3f;

		/// <summary>
		/// How far along +z the side of the spiral's bottom step on the square's side starts, in meters, inside the post
		/// </summary>
		private const float PostInside = 0.2f;

		/// <summary>
		/// The angles around the pole that the steps' outer ends lie between, in degrees, with room to spare, and how many
		/// degrees each wedge they're cut into before they're laid out straight covers
		/// </summary>
		public const float FirstAngle = 45f;
		public const float LastAngle = 225f;
		public const float WedgeAngle = 2f;

		/// <summary>
		/// How many steps the spiral staircase has
		/// </summary>
		public const int Steps = 8;

		/// <summary>
		/// How far across the staircase's wood texture a meter of wood reaches, as the game's spiral staircase shows it
		/// </summary>
		public const float TexturePerMeter = 0.25f;

		/// <summary>
		/// Where the wood starts in the texture either way, and where it ends along its grain, with room to spare - past
		/// WoodEnd the texture is empty
		/// </summary>
		public const float WoodStart = 0.04f;
		public const float WoodEnd = 0.62f;

		/// <summary>
		/// The farthest along the texture, across its grain, a step's wood can start, so its deepest step and tallest
		/// side stay inside the texture
		/// </summary>
		public const float LastWoodStart = 0.6f;

		/// <summary>
		/// How far in front of a step's front, in meters, the wood on its ends starts, so a step's nose stays in the wood
		/// </summary>
		private const float EndMargin = 0.3f;

		/// <summary>
		/// How wide each board of the bottom step is, in meters, lying along z like the Dvergr wood floor's boards, and
		/// where across the grain in the texture each board's wood starts, as the floor's boards show it
		/// </summary>
		public const float BoardWidth = 0.5f;
		public const float BoardStart = 0.078f;

		/// <summary>
		/// The height of the bottom step's top, in meters - the game's wood floor's, which the Dvergr wood floor is, so a
		/// floor beside it is flush with it
		/// </summary>
		public const float BottomHeight = 0.081f;

		/// <summary>
		/// How far apart the points along a step's front on the flight are, in meters
		/// </summary>
		private const float FrontPiece = 0.1f;

		/// <summary>
		/// The groove between two of the bottom step's boards, as on the Dvergr wood floor - how far to either side of
		/// where they meet each board's edge slopes down, and how far down, in meters
		/// </summary>
		public const float GrooveWidth = 0.015f;
		public const float GrooveDepth = 0.011f;

		/// <summary>
		/// How far the bottom step reaches under the flight's next step, past that step's front where it's nearest, in
		/// meters - so no gap shows between them
		/// </summary>
		private const float UnderNext = 0.05f;

		/// <summary>
		/// The least distance from the pole a point's angle is worked out at, in meters
		/// </summary>
		private const float LeastRadius = 0.001f;

		/// <summary>
		/// The angle the spiral is split at past the top step, in degrees - where the part of the spiral beyond its steps
		/// is cut in two, so each piece is less than half a turn
		/// </summary>
		private const float SplitAngle = 315f;

		/// <summary>
		/// How far a point can be from a step's front, in meters, to count as on it
		/// </summary>
		private const float OnLine = 0.0005f;

		/// <summary>
		/// The snap point on the square's side in front of the outer end of the straight flight's bottom step, as far from
		/// the pole as the spiral's bottom step's is along the square's side through the pole
		/// </summary>
		public static readonly Vector3 BottomEdge = new Vector3(-1.75f, 0f, Run);

		/// <summary>
		/// The height of each step's top, from the bottom step up, in meters - from the game's spiral staircase
		/// </summary>
		private static readonly float[] Heights = { 0.11f, 0.252f, 0.412f, 0.564f, 0.711f, 0.857f, 1.008f, 1.139f };

		/// <summary>
		/// The angle of each step's front around the pole, Spiral and Inner from it, from the bottom step up, and last the
		/// angle of the top step's back, in degrees - from the game's spiral staircase, whose fronts run past the pole
		/// rather than through it
		/// </summary>
		private static readonly float[] SpiralFronts = { 75.74f, 90.96f, 104.84f, 118.32f, 132.26f, 146.54f, 156.12f, 167.46f, 194.44f };
		private static readonly float[] FlightFronts = { 77.96f, 92.98f, 107.26f, 120.52f, 134.48f, 148.9f, 158.36f, 169.58f, 191.9f };

		/// <summary>
		/// A point's angle around the pole
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>Its angle, in degrees from -90 up to 270, so the steps' angles run on without a break</returns>
		public static float Angle(Vector3 point)
		{
			float angle = Mathf.Atan2(point.z, point.x) * Mathf.Rad2Deg;
			return((angle < -90f) ? angle + 360f : angle);
		}

		/// <summary>
		/// Where a point of the spiral lands on the straight flight
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The point laid out straight</returns>
		public static Vector3 Straighten(Vector3 point)
		{
			float radius = new Vector2(point.x, point.z).magnitude;
			return(new Vector3(-radius, point.y, Run * (TopAngle - Angle(point)) / (TopAngle - BottomAngle)));
		}

		/// <summary>
		/// Which way a surface of the spiral faces once it's laid out straight - turned with it, and tipped by how much
		/// laying it out stretches or squeezes it around the pole
		/// </summary>
		/// <param name="point">A point on the surface</param>
		/// <param name="normal">The way it faces there</param>
		/// <returns>The way it faces on the straight flight</returns>
		public static Vector3 StraightenNormal(Vector3 point, Vector3 normal)
		{
			float radius = Mathf.Max(new Vector2(point.x, point.z).magnitude, LeastRadius);
			float radians = Angle(point) * Mathf.Deg2Rad;
			Vector3 outward = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
			Vector3 around = new Vector3(-Mathf.Sin(radians), 0f, Mathf.Cos(radians));
			float stretch = Run / ((TopAngle - BottomAngle) * Mathf.Deg2Rad) / radius;
			return(new Vector3(-Vector3.Dot(normal, outward), normal.y, -Vector3.Dot(normal, around) / stretch).normalized);
		}

		/// <summary>
		/// The edge the straight flight is cut along once it's laid out - it keeps what's past Inner from the pole along -x
		/// </summary>
		/// <returns>The edge</returns>
		public static FloorCut.Edge FlightEdge()
		{
			return(new FloorCut.Edge { Normal = new Vector2(-1f, 0f), Offset = Inner });
		}

		/// <summary>
		/// The wedges around the pole that the steps' outer ends are cut into before they're laid out straight, each kept
		/// from the straight line across it at Inner from the pole outward - so the angles of a piece's corners differ by
		/// no more than a wedge, and a piece stays flat once laid out
		/// </summary>
		/// <returns>The wedges, each the edges a polygon is cut along to keep the part of it in that wedge</returns>
		public static List<FloorCut.Edge[]> Wedges()
		{
			List<FloorCut.Edge[]> wedges = new List<FloorCut.Edge[]>();
			float half = WedgeAngle * 0.5f * Mathf.Deg2Rad;
			for (float start = FirstAngle; start < LastAngle - 0.001f; start += WedgeAngle)
			{
				float middle = (start * Mathf.Deg2Rad) + half;
				wedges.Add(new FloorCut.Edge[]
				{
					From(start),
					To(start + WedgeAngle),
					new FloorCut.Edge { Normal = new Vector2(Mathf.Cos(middle), Mathf.Sin(middle)), Offset = Inner * Mathf.Cos(half) }
				});
			}
			return(wedges);
		}

		/// <summary>
		/// The pieces the spiral keeps - for each step, the triangle from the pole to its front and back Spiral from the
		/// pole, the bottom step's from the square's side, and the part of the spiral past its steps, in two. For the
		/// spiral's bottom step, the second keeps only the post where it's outside the square, so the bottom step stays in
		/// the square, while the steps above it keep their ends beside the post
		/// </summary>
		/// <param name="bottomStep">Whether the pieces are for the spiral's bottom step</param>
		/// <returns>The pieces, each the edges a polygon is cut along to keep the part of it in that piece</returns>
		public static List<FloorCut.Edge[]> SpiralPieces(bool bottomStep)
		{
			List<FloorCut.Edge[]> pieces = new List<FloorCut.Edge[]>();
			pieces.Add(new FloorCut.Edge[] { From(SideAngle), To(SpiralFronts[1]), Side(SideCorner, SpiralCorner(1), Vector2.zero) });
			for (int step = 1; step < Steps; step++)
			{
				pieces.Add(new FloorCut.Edge[] { From(SpiralFronts[step]), To(SpiralFronts[step + 1]), Side(SpiralCorner(step), SpiralCorner(step + 1), Vector2.zero) });
			}
			pieces.Add(new FloorCut.Edge[] { From(SpiralFronts[Steps]), To(SplitAngle) });
			if (bottomStep)
			{
				pieces.Add(new FloorCut.Edge[] { From(SplitAngle), To(SideAngle + 360f), new FloorCut.Edge { Normal = new Vector2(0f, -1f), Offset = -PostReach } });
			}
			else
			{
				pieces.Add(new FloorCut.Edge[] { From(SplitAngle), To(SideAngle + 360f) });
			}
			return(pieces);
		}

		/// <summary>
		/// The top of a step between the spiral and the flight, seen from above - from the spiral to where the flight
		/// starts, inside the square, between the line from its front Spiral from the pole to its front on the flight and
		/// the next step's
		/// </summary>
		/// <param name="step">The step, from 0 at the bottom</param>
		/// <returns>Its corners in order, fewer than 3 when it has none</returns>
		public static List<Vector2> Step(int step)
		{
			Vector2 front = Middle(step);
			Vector2 back = Middle(step + 1);
			FloorCut.Edge[] edges =
			{
				new FloorCut.Edge { Normal = new Vector2(1f, 0f), Offset = -Inner },
				new FloorCut.Edge { Normal = new Vector2(-1f, 0f), Offset = 0f },
				Side(SpiralStart(step), SpiralStart(step + 1), (SpiralStart(step) + SpiralStart(step + 1)) * 2f),
				Side(FrontStart(step), FrontEnd(step), back),
				Side(FrontStart(step + 1), FrontEnd(step + 1), front)
			};
			List<Vector2> outline = new List<Vector2> { new Vector2(-4f, -4f), new Vector2(4f, -4f), new Vector2(4f, 4f), new Vector2(-4f, 4f) };
			foreach (FloorCut.Edge edge in edges)
			{
				outline = FloorCut.Clip(outline, edge, (Vector2 point) => point, Vector2.Lerp, null);
				if (outline.Count < 3)
				{
					break;
				}
			}
			return(outline);
		}

		/// <summary>
		/// The part of the bottom step where the flight is, seen from above - from where the flight starts out to its
		/// steps' outer ends, and from the square's side back under the flight's next step
		/// </summary>
		/// <returns>Its corners in order</returns>
		public static List<Vector2> BottomFlight()
		{
			float radians = FrontAngleAt(1, Outer) * Mathf.Deg2Rad;
			float back = Straighten(new Vector3(Outer * Mathf.Cos(radians), 0f, Outer * Mathf.Sin(radians))).z;
			back = Mathf.Min(back, FlightCorner(1).y) - UnderNext;
			return(new List<Vector2> { new Vector2(-Inner, back), new Vector2(-Inner, Run), new Vector2(-Outer, Run), new Vector2(-Outer, back) });
		}

		/// <summary>
		/// The places along x where the bottom step's top bends - each groove's edges and middle
		/// </summary>
		/// <returns>The places, from the lowest</returns>
		public static List<float> BottomBends()
		{
			List<float> bends = new List<float>();
			for (int board = Mathf.RoundToInt(Run / BoardWidth) - 1; board >= 1; board--)
			{
				float line = -board * BoardWidth;
				bends.Add(line - GrooveWidth);
				bends.Add(line);
				bends.Add(line + GrooveWidth);
			}
			return(bends);
		}

		/// <summary>
		/// The height of the bottom step's top, at its height but for the grooves between its boards
		/// </summary>
		/// <param name="x">Where along x</param>
		/// <returns>The height, in meters</returns>
		public static float BottomTop(float x)
		{
			float off = GrooveOffset(x);
			return(BottomHeight - (GrooveDepth * Mathf.Max(0f, 1f - (Mathf.Abs(off) / GrooveWidth))));
		}

		/// <summary>
		/// Points along a step's front on the flight once laid out, from where the flight starts out to its steps' outer
		/// ends
		/// </summary>
		/// <param name="front">The step, from 1 for the step above the bottom one, or Steps for the top step's back</param>
		/// <returns>The points, seen from above</returns>
		public static List<Vector2> FlightFront(int front)
		{
			List<Vector2> points = new List<Vector2>();
			int count = Mathf.CeilToInt((Outer - Inner) / FrontPiece);
			for (int i = 0; i <= count; i++)
			{
				float radius = Mathf.Lerp(Inner, Outer, (float)i / count);
				float radians = FrontAngleAt(front, radius) * Mathf.Deg2Rad;
				Vector3 laid = Straighten(new Vector3(radius * Mathf.Cos(radians), 0f, radius * Mathf.Sin(radians)));
				points.Add(new Vector2(laid.x, laid.z));
			}
			return(points);
		}

		/// <summary>
		/// Which way the bottom step's top faces - up, or tipped toward a groove's middle on its edges
		/// </summary>
		/// <param name="x">Where along x, between two of its bends</param>
		/// <returns>The way, a unit vector</returns>
		public static Vector3 BottomNormal(float x)
		{
			float off = GrooveOffset(x);
			if (Mathf.Abs(off) >= GrooveWidth)
			{
				return(Vector3.up);
			}
			return(new Vector3(((off < 0f) ? GrooveDepth : -GrooveDepth), GrooveWidth, 0f).normalized);
		}

		/// <summary>
		/// Where a point of the bottom step's top is in the wood texture - each board's grain along z at the game's
		/// TexturePerMeter, starting at the square's side, and across it from its edge at BoardStart, as the Dvergr wood
		/// floor lays its boards
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="middle">Where along x the face it's on is, which says which board it's on</param>
		/// <returns>The place in the texture</returns>
		public static Vector2 BoardUv(Vector3 point, float middle)
		{
			float edge = -Mathf.Floor(-middle / BoardWidth) * BoardWidth;
			return(new Vector2(WoodStart + (TexturePerMeter * (Run - point.z)), BoardStart + (TexturePerMeter * (edge - point.x))));
		}

		/// <summary>
		/// The height of the lowest point of a step's top - the bottom step's is lower than the spiral's bottom step, and
		/// its grooves dip below it
		/// </summary>
		/// <param name="step">The step, from 0 at the bottom</param>
		/// <returns>The height of its lowest point, in meters</returns>
		public static float LowestTop(int step)
		{
			return((step == 0) ? BottomHeight - GrooveDepth : Heights[step]);
		}

		/// <summary>
		/// The side of the spiral's bottom step along the square's side, from the post to where the steps between the
		/// spiral and the flight start, seen from above - it closes the space under the spiral's next step, which the
		/// bottom step's part outside the square covered
		/// </summary>
		/// <returns>Its ends, from the post outward</returns>
		public static Vector2[] BottomSide()
		{
			return(new[] { new Vector2(0f, PostInside), SideCorner });
		}

		/// <summary>
		/// The convex hull of points, the way Andrew's monotone chain finds it
		/// </summary>
		/// <param name="points">The points</param>
		/// <returns>The indices of the hull's corners in order, counterclockwise, with none in a straight line between
		/// two others - fewer than 3 when the points all lie on one line</returns>
		public static List<int> Hull(List<Vector2> points)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < points.Count; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) => ((points[a].x != points[b].x) ? points[a].x.CompareTo(points[b].x) : points[a].y.CompareTo(points[b].y)));
			List<int> hull = new List<int>();
			for (int pass = 0; pass < 2; pass++)
			{
				int start = hull.Count;
				foreach (int index in order)
				{
					while (hull.Count >= start + 2 && Turn(points[hull[hull.Count - 2]], points[hull[hull.Count - 1]], points[index]) <= 0f)
					{
						hull.RemoveAt(hull.Count - 1);
					}
					hull.Add(index);
				}
				hull.RemoveAt(hull.Count - 1);
				order.Reverse();
			}
			return(hull);
		}

		/// <summary>
		/// Whether a point is on a step's front between the spiral and the flight
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <param name="point">The point</param>
		/// <returns>True when it's on the line</returns>
		public static bool OnFront(int front, Vector2 point)
		{
			FloorCut.Edge edge = Side(FrontStart(front), FrontEnd(front), Vector2.zero);
			return(Mathf.Abs(Vector2.Dot(edge.Normal, point) - edge.Offset) < OnLine);
		}

		/// <summary>
		/// The height of a step's top
		/// </summary>
		/// <param name="step">The step, from 0 at the bottom</param>
		/// <returns>Its height, in meters</returns>
		public static float Height(int step)
		{
			return(Heights[step]);
		}

		/// <summary>
		/// The step whose top is nearest a height
		/// </summary>
		/// <param name="top">The height, in meters</param>
		/// <returns>The step, from 0 at the bottom</returns>
		public static int StepAt(float top)
		{
			int nearest = 0;
			for (int step = 1; step < Steps; step++)
			{
				if (Mathf.Abs(Heights[step] - top) < Mathf.Abs(Heights[nearest] - top))
				{
					nearest = step;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Where a point of the straight flight or the steps between it and the spiral is in the wood texture - its grain
		/// along x, as the flight's steps run, at the game's TexturePerMeter, from the square's side through the pole.
		/// Tops and fronts take u from x, so the wood runs on over a step's nose, and ends take it from z. Across the grain,
		/// a top's wood starts at its step's front on the flight and a side's at its step's top, so each step's wood runs
		/// on from the flight over the steps beside it
		/// </summary>
		/// <param name="point">The point, laid out</param>
		/// <param name="facing">Which way its face looks</param>
		/// <param name="step">The step it's part of, from 0 at the bottom</param>
		/// <param name="start">Where the step's wood starts across the grain</param>
		/// <returns>The place in the texture</returns>
		public static Vector2 WoodUv(Vector3 point, Vector3 facing, int step, float start)
		{
			float front = FlightCorner(step).y;
			float x = Mathf.Abs(facing.x);
			float y = Mathf.Abs(facing.y);
			float z = Mathf.Abs(facing.z);
			if (y >= x && y >= z)
			{
				return(new Vector2(WoodStart - (TexturePerMeter * point.x), start + (TexturePerMeter * (front - point.z))));
			}
			float down = start + (TexturePerMeter * (Heights[step] - point.y));
			if (z >= x)
			{
				return(new Vector2(WoodStart - (TexturePerMeter * point.x), down));
			}
			return(new Vector2(WoodStart + (TexturePerMeter * (front + EndMargin - point.z)), down));
		}

		/// <summary>
		/// Where a step's front is Spiral from the pole
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		public static Vector2 SpiralCorner(int front)
		{
			float radians = SpiralFronts[front] * Mathf.Deg2Rad;
			return(new Vector2(Spiral * Mathf.Cos(radians), Spiral * Mathf.Sin(radians)));
		}

		/// <summary>
		/// Where a step's front meets the flight's edge, Inner from the pole along -x, once laid out straight
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		public static Vector2 FlightCorner(int front)
		{
			return(new Vector2(-Inner, Run * (TopAngle - FlightFronts[front]) / (TopAngle - BottomAngle)));
		}

		/// <summary>
		/// Where the square's side through the pole is Spiral from it
		/// </summary>
		private static Vector2 SideCorner
		{
			get
			{
				return(new Vector2(0f, Spiral));
			}
		}

		/// <summary>
		/// Where a step starts Spiral from the pole - the bottom step at the square's side, and the others at their fronts
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		private static Vector2 SpiralStart(int front)
		{
			return((front == 0) ? SideCorner : SpiralCorner(front));
		}

		/// <summary>
		/// Where a step's front between the spiral and the flight starts - the bottom step's on the square's side, since
		/// its front runs along the square's side, and the others' Spiral from the pole
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		private static Vector2 FrontStart(int front)
		{
			return((front == 0) ? new Vector2(0f, Run) : SpiralCorner(front));
		}

		/// <summary>
		/// Where a step's front between the spiral and the flight ends, where the flight starts - the bottom step's on the
		/// square's side, and the others' at their fronts on the flight
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		private static Vector2 FrontEnd(int front)
		{
			return((front == 0) ? new Vector2(-Inner, Run) : FlightCorner(front));
		}

		/// <summary>
		/// The middle of a step's front between the spiral and the flight
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <returns>The point</returns>
		private static Vector2 Middle(int front)
		{
			return((FrontStart(front) + FrontEnd(front)) * 0.5f);
		}

		/// <summary>
		/// How far a point turns left from the line through two others, twice the area of their triangle
		/// </summary>
		/// <param name="a">The line's first point</param>
		/// <param name="b">Its second point</param>
		/// <param name="c">The point</param>
		/// <returns>More than 0 when it turns left, less when it turns right, 0 on the line</returns>
		private static float Turn(Vector2 a, Vector2 b, Vector2 c)
		{
			return(((b.x - a.x) * (c.y - a.y)) - ((b.y - a.y) * (c.x - a.x)));
		}

		/// <summary>
		/// How far a place along x is from the nearest line where two of the bottom step's boards meet
		/// </summary>
		/// <param name="x">The place along x</param>
		/// <returns>How far, less than 0 on the line's lower side</returns>
		private static float GrooveOffset(float x)
		{
			int boards = Mathf.RoundToInt(Run / BoardWidth);
			int board = Mathf.Clamp(Mathf.RoundToInt(-x / BoardWidth), 1, boards - 1);
			return(x + (board * BoardWidth));
		}

		/// <summary>
		/// The angle around the pole of a step's front at a distance from the pole, on the straight line through its
		/// fronts Spiral and Inner from it
		/// </summary>
		/// <param name="front">The step, from 0 at the bottom, or Steps for the top step's back</param>
		/// <param name="radius">The distance, in meters, at least Spiral</param>
		/// <returns>The angle, in degrees</returns>
		private static float FrontAngleAt(int front, float radius)
		{
			Vector2 near = SpiralCorner(front);
			float radians = FlightFronts[front] * Mathf.Deg2Rad;
			Vector2 way = ((Inner * new Vector2(Mathf.Cos(radians), Mathf.Sin(radians))) - near).normalized;
			float along = Vector2.Dot(near, way);
			float t = -along + Mathf.Sqrt((along * along) - near.sqrMagnitude + (radius * radius));
			Vector2 point = near + (t * way);
			return(Angle(new Vector3(point.x, 0f, point.y)));
		}

		/// <summary>
		/// The edge along the line through two points that keeps the side a third point is on
		/// </summary>
		/// <param name="from">One point on the line</param>
		/// <param name="to">Another point on the line</param>
		/// <param name="kept">A point on the side kept</param>
		/// <returns>The edge</returns>
		private static FloorCut.Edge Side(Vector2 from, Vector2 to, Vector2 kept)
		{
			Vector2 normal = new Vector2(from.y - to.y, to.x - from.x).normalized;
			if (Vector2.Dot(normal, kept - from) < 0f)
			{
				normal = -normal;
			}
			return(new FloorCut.Edge { Normal = normal, Offset = Vector2.Dot(normal, from) });
		}

		/// <summary>
		/// The edge that keeps what's around the pole past an angle, toward higher angles
		/// </summary>
		/// <param name="angle">The angle, in degrees</param>
		/// <returns>The edge</returns>
		private static FloorCut.Edge From(float angle)
		{
			float radians = angle * Mathf.Deg2Rad;
			return(new FloorCut.Edge { Normal = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)), Offset = 0f });
		}

		/// <summary>
		/// The edge that keeps what's around the pole short of an angle, toward lower angles
		/// </summary>
		/// <param name="angle">The angle, in degrees</param>
		/// <returns>The edge</returns>
		private static FloorCut.Edge To(float angle)
		{
			float radians = angle * Mathf.Deg2Rad;
			return(new FloorCut.Edge { Normal = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians)), Offset = 0f });
		}
	}
}
