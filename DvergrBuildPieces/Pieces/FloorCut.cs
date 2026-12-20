using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Where a curved floor's edge runs and which side of it the floor keeps - a 2x2 floor cut along the quarter circle a
	/// curved wall follows, around the spiral staircase's pole at one of its corners. The convex floor is the quarter
	/// circle inside the curve, and the concave floor is the rest of the square, outside it
	/// </summary>
	/// <remarks>
	/// Points are on the ground, x and z, in the floor's space, with the floor's middle at 0. The curve is cut into
	/// Segments wedges around the pole, each kept up to or past the straight line across its stretch of the curve, so
	/// each wedge is convex and a polygon is cut to it by cutting it along each of the wedge's edges in turn. The first
	/// and last wedges reach around past the floor's sides beside the pole until they meet behind it, so nothing hanging
	/// a little past those sides is cut off
	/// </remarks>
	internal static class FloorCut
	{
		/// <summary>
		/// How many straight stretches the curve is cut into
		/// </summary>
		public const int Segments = 24;

		/// <summary>
		/// The curve's radius, the curved walls' (see CurveLayout)
		/// </summary>
		public const float Radius = CurveLayout.Radius;

		/// <summary>
		/// The pole the curve is around, at one of the floor's corners
		/// </summary>
		public static readonly Vector2 Pole = new Vector2(-1f, -1f);

		/// <summary>
		/// The way from the pole, in radians around it from its x side, where the first and last wedges meet - straight
		/// away from the floor's middle
		/// </summary>
		private const float BehindPole = Mathf.PI * 1.25f;

		/// <summary>
		/// The smallest piece of a floor's cover kept, in square meters - the concave floor's wedges at the ends of the
		/// curve leave slivers a few millimeters wide between the curve and the square's sides
		/// </summary>
		private const float SliverArea = 0.0005f;

		/// <summary>
		/// How near a point of the cut has to be to a stretch's line to be on it, in meters
		/// </summary>
		private const float OnLine = 0.001f;

		/// <summary>
		/// One edge of a wedge - a polygon keeps the points p where Vector2.Dot(Normal, p) is at least Offset - and whether
		/// it's the edge along the curve
		/// </summary>
		internal struct Edge
		{
			public Vector2 Normal;
			public float Offset;
			public bool Curve;
		}

		/// <summary>
		/// Where the curve is at a point between its stretches
		/// </summary>
		/// <param name="index">The point, from 0 on the pole's x side to Segments on its z side</param>
		/// <returns>The point on the ground</returns>
		public static Vector2 ArcPoint(int index)
		{
			float angle = ((90f * index) / Segments) * Mathf.Deg2Rad;
			return(Pole + Radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
		}

		/// <summary>
		/// The points the rim along the cut runs through - the curve's points, with its two ends carried on along the
		/// first and last stretches as far as the cut reaches past them, over what hangs past the floor's sides
		/// </summary>
		/// <param name="cut">The points made where a mesh was cut along the curve</param>
		/// <returns>The rim's points, Segments + 1 of them</returns>
		public static List<Vector2> RimPoints(List<Vector2> cut)
		{
			List<Vector2> points = new List<Vector2>();
			for (int i = 0; i <= Segments; i++)
			{
				points.Add(ArcPoint(i));
			}
			points[0] = Reach(points[1], points[0], cut);
			points[Segments] = Reach(points[Segments - 1], points[Segments], cut);
			return(points);
		}

		/// <summary>
		/// How far the cut reaches along a stretch of the curve past its end
		/// </summary>
		/// <param name="inner">The stretch's other end</param>
		/// <param name="end">The end it's carried on past</param>
		/// <param name="cut">The points made where a mesh was cut along the curve</param>
		/// <returns>The farthest point of the cut on the stretch's line past its end, or the end when there's none</returns>
		private static Vector2 Reach(Vector2 inner, Vector2 end, List<Vector2> cut)
		{
			Vector2 along = end - inner;
			float length = along.magnitude;
			along /= length;
			float farthest = length;
			foreach (Vector2 point in cut)
			{
				Vector2 offset = point - inner;
				float off = Mathf.Abs(offset.x * along.y - offset.y * along.x);
				float distance = Vector2.Dot(offset, along);
				if (off < OnLine && distance > farthest)
				{
					farthest = distance;
				}
			}
			return(inner + along * farthest);
		}

		/// <summary>
		/// The wedges a floor keeps, each the edges a polygon is cut along to keep the part of it in that wedge
		/// </summary>
		/// <param name="side">+1 for the convex floor inside the curve, -1 for the concave floor outside it</param>
		/// <returns>The wedges</returns>
		public static List<Edge[]> Wedges(int side)
		{
			List<Edge[]> wedges = new List<Edge[]>();
			float step = (90f / Segments) * Mathf.Deg2Rad;
			float across = Radius * Mathf.Cos(step * 0.5f);
			for (int i = 0; i < Segments; i++)
			{
				List<Edge> edges = new List<Edge>();
				float start = step * i;
				float end = start + step;
				float middle = start + step * 0.5f;
				Vector2 outward = new Vector2(Mathf.Cos(middle), Mathf.Sin(middle));
				edges.Add(Through((side > 0) ? -outward : outward, (side > 0) ? -across : across, true));
				if (i == 0)
				{
					start = BehindPole - Mathf.PI * 2f;
				}
				if (i == Segments - 1)
				{
					end = BehindPole;
				}
				edges.Add(Through(new Vector2(-Mathf.Sin(start), Mathf.Cos(start)), 0f, false));
				edges.Add(Through(new Vector2(Mathf.Sin(end), -Mathf.Cos(end)), 0f, false));
				wedges.Add(edges.ToArray());
			}
			return(wedges);
		}

		/// <summary>
		/// Cuts a convex polygon along an edge, keeping what's on its kept side - each corner kept, and a new corner
		/// wherever a side of the polygon crosses the edge, made between that side's corners
		/// </summary>
		/// <typeparam name="T">A corner, which may carry more than where it is</typeparam>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <param name="edge">The edge</param>
		/// <param name="at">Where a corner is on the ground</param>
		/// <param name="between">Makes a corner part of the way from one corner to another, from 0 to 1</param>
		/// <param name="made">Gets each new corner, or null to keep none</param>
		/// <returns>The corners kept, which may be fewer than 3 when nothing is</returns>
		public static List<T> Clip<T>(List<T> polygon, Edge edge, Func<T, Vector2> at, Func<T, T, float, T> between, List<T> made)
		{
			List<T> kept = new List<T>();
			for (int i = 0; i < polygon.Count; i++)
			{
				T from = polygon[i];
				T to = polygon[(i + 1) % polygon.Count];
				float fromBy = Vector2.Dot(edge.Normal, at(from)) - edge.Offset;
				float toBy = Vector2.Dot(edge.Normal, at(to)) - edge.Offset;
				if (fromBy >= 0f)
				{
					kept.Add(from);
				}
				if ((fromBy >= 0f) != (toBy >= 0f))
				{
					T cut = between(from, to, fromBy / (fromBy - toBy));
					kept.Add(cut);
					made?.Add(cut);
				}
			}
			return(kept);
		}

		/// <summary>
		/// The part of the floor's square a floor covers, in convex pieces, one for each wedge, each going counterclockwise
		/// seen from above - leaving out slivers too thin to stand on
		/// </summary>
		/// <remarks>
		/// The game finds where a piece being placed touches what it's placed on from the closest points of its colliders,
		/// which Unity works out only for convex shapes
		/// </remarks>
		/// <param name="side">+1 for the convex floor, -1 for the concave floor</param>
		/// <returns>The pieces' corners</returns>
		public static List<List<Vector2>> Cover(int side)
		{
			List<Vector2> square = new List<Vector2> { Pole, new Vector2(-Pole.x, Pole.y), -Pole, new Vector2(Pole.x, -Pole.y) };
			List<List<Vector2>> pieces = new List<List<Vector2>>();
			foreach (Edge[] wedge in Wedges(side))
			{
				List<Vector2> piece = square;
				foreach (Edge edge in wedge)
				{
					piece = Clip(piece, edge, (Vector2 point) => point, Vector2.Lerp, null);
				}
				if (piece.Count >= 3 && Area(piece) >= SliverArea)
				{
					pieces.Add(piece);
				}
			}
			return(pieces);
		}

		/// <summary>
		/// The area of a polygon, positive when its corners go counterclockwise seen from above
		/// </summary>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <returns>Its area</returns>
		public static float Area(List<Vector2> polygon)
		{
			float twice = 0f;
			for (int i = 0; i < polygon.Count; i++)
			{
				Vector2 a = polygon[i];
				Vector2 b = polygon[(i + 1) % polygon.Count];
				twice += (a.x * b.y) - (b.x * a.y);
			}
			return(twice * 0.5f);
		}

		/// <summary>
		/// An edge through the pole, or a distance from it, facing a way
		/// </summary>
		/// <param name="normal">The way the kept side is</param>
		/// <param name="fromPole">How far the edge is past the pole the way its kept side is, negative for before it</param>
		/// <param name="curve">Whether it's the edge along the curve</param>
		/// <returns>The edge</returns>
		private static Edge Through(Vector2 normal, float fromPole, bool curve)
		{
			return(new Edge { Normal = normal, Offset = Vector2.Dot(normal, Pole) + fromPole, Curve = curve });
		}
	}
}
