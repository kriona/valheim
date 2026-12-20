using System.Collections.Generic;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// The water pieces' shapes, which never change since a piece's prefab holds its shape - the 1x1 and 2x2 squares,
	/// and the 2x2 cut along the quarter circle Dvergr Build Pieces' curved walls follow: the convex quarter circle inside the
	/// curve and the concave rest of the square outside it
	/// </summary>
	internal enum WaterShape
	{
		Square1 = 0,
		Square2 = 1,
		Convex = 2,
		Concave = 3
	}

	/// <summary>
	/// A stretch of a piece's side, on the ground plane - where it starts and ends, running counterclockwise around the
	/// piece, its middle, and the way out of the piece there
	/// </summary>
	internal struct EdgeSample
	{
		public Vector2 From;
		public Vector2 To;
		public Vector2 Point;
		public Vector2 Normal;
	}

	/// <summary>
	/// Where the water pieces' outlines run and what's inside them
	/// </summary>
	/// <remarks>
	/// Points are on the ground, x and z, in a piece's own space, with its middle at 0 and its bottom at y 0. Every
	/// piece is Height tall. The curved pieces' quarter circle is Radius around the pole at the square's -x, -z corner,
	/// like Dvergr Build Pieces' curved floors, cut into straight stretches. Outlines run counterclockwise seen from above
	/// </remarks>
	internal static class WaterShapes
	{
		/// <summary>
		/// How tall every piece is, in meters
		/// </summary>
		public const float Height = 1f;

		/// <summary>
		/// The curve's radius, Dvergr Build Pieces' curved walls'
		/// </summary>
		public const float Radius = 2f;

		/// <summary>
		/// How many straight stretches the curve is cut into, for the outline and the surface drawn
		/// </summary>
		public const int ArcSegments = 24;

		/// <summary>
		/// The pole the curve is around, and the square's corner farthest from it
		/// </summary>
		public static readonly Vector2 Pole = new Vector2(-1f, -1f);
		public static readonly Vector2 FarCorner = new Vector2(1f, 1f);

		/// <summary>
		/// Each shape's outline, cut into ArcSegments along the curve, made the first time it's asked for
		/// </summary>
		private static readonly Dictionary<WaterShape, List<Vector2>> outlines = new Dictionary<WaterShape, List<Vector2>>();

		/// <summary>
		/// Half the width of the square a shape fills or is cut from
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <returns>Half its width, in meters</returns>
		public static float HalfSize(WaterShape shape)
		{
			return((shape == WaterShape.Square1) ? 0.5f : 1f);
		}

		/// <summary>
		/// A point on the curve
		/// </summary>
		/// <param name="index">Which point, from 0 at the square's +x side to segments at its +z side</param>
		/// <param name="segments">How many stretches the curve is cut into</param>
		/// <returns>The point</returns>
		public static Vector2 ArcPoint(int index, int segments)
		{
			float angle = ((float)index / segments) * Mathf.PI * 0.5f;
			return(Pole + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius));
		}

		/// <summary>
		/// Where along one of a piece's axes the middle of a piece stacked on it goes - its corners on the piece's corners
		/// or a meter in from them, the one nearest the point aimed at, with the smaller of the two inside the larger
		/// </summary>
		/// <param name="aimed">The point aimed at along the axis, from the piece's middle</param>
		/// <param name="halfBelow">Half the width of the piece below</param>
		/// <param name="halfAbove">Half the width of the piece stacked on it</param>
		/// <returns>The stacked piece's middle along the axis, from the piece's middle</returns>
		public static float StackOffset(float aimed, float halfBelow, float halfAbove)
		{
			float reach = Mathf.Abs(halfBelow - halfAbove);
			float offset = Mathf.Floor(aimed - halfAbove + halfBelow + 0.5f) - halfBelow + halfAbove;
			return(Mathf.Clamp(offset, -reach, reach));
		}

		/// <summary>
		/// A shape's outline, with the curve cut into ArcSegments
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <returns>Its corners, counterclockwise, shared - not to be changed</returns>
		public static List<Vector2> Outline(WaterShape shape)
		{
			if (!outlines.TryGetValue(shape, out List<Vector2> outline))
			{
				outline = Outline(shape, ArcSegments);
				outlines[shape] = outline;
			}
			return(outline);
		}

		/// <summary>
		/// A shape's outline
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <param name="segments">How many stretches the curve is cut into</param>
		/// <returns>Its corners, counterclockwise</returns>
		public static List<Vector2> Outline(WaterShape shape, int segments)
		{
			List<Vector2> outline = new List<Vector2>();
			if (shape == WaterShape.Convex)
			{
				outline.Add(Pole);
				for (int i = 0; i <= segments; i++)
				{
					outline.Add(ArcPoint(i, segments));
				}
			}
			else if (shape == WaterShape.Concave)
			{
				outline.Add(FarCorner);
				for (int i = segments; i >= 0; i--)
				{
					outline.Add(ArcPoint(i, segments));
				}
			}
			else
			{
				float half = HalfSize(shape);
				outline.Add(new Vector2(-half, -half));
				outline.Add(new Vector2(half, -half));
				outline.Add(new Vector2(half, half));
				outline.Add(new Vector2(-half, half));
			}
			return(outline);
		}

		/// <summary>
		/// Whether a point is inside a shape, or within a little of its outline
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <param name="point">The point</param>
		/// <param name="slack">How far outside the outline still counts, in meters</param>
		/// <returns>True when it's inside</returns>
		public static bool Contains(WaterShape shape, Vector2 point, float slack)
		{
			List<Vector2> outline = Outline(shape);
			return(InPolygon(outline, point) || (slack > 0f && DistanceToOutline(outline, point) <= slack));
		}

		/// <summary>
		/// A shape's sides cut into stretches, together running all the way around it - each straight side cut into
		/// stretches of equal length no longer than the spacing
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <param name="spacing">The most length of a stretch, in meters</param>
		/// <returns>The stretches</returns>
		public static List<EdgeSample> EdgeSamples(WaterShape shape, float spacing)
		{
			List<Vector2> outline = Outline(shape);
			List<EdgeSample> samples = new List<EdgeSample>();
			for (int i = 0; i < outline.Count; i++)
			{
				Vector2 from = outline[i];
				Vector2 to = outline[(i + 1) % outline.Count];
				Vector2 along = to - from;
				float length = along.magnitude;
				if (length <= 0f)
				{
					continue;
				}
				Vector2 normal = new Vector2(along.y, -along.x) / length;
				int count = Mathf.Max(1, Mathf.CeilToInt((length / spacing) - 0.0001f));
				for (int j = 0; j < count; j++)
				{
					samples.Add(new EdgeSample
					{
						From = from + (along * ((float)j / count)),
						To = from + (along * ((float)(j + 1) / count)),
						Point = from + (along * ((j + 0.5f) / count)),
						Normal = normal
					});
				}
			}
			return(samples);
		}

		/// <summary>
		/// Points spread over a shape, on a grid across its square, keeping those inside it
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <param name="spacing">About how far apart the points are, in meters</param>
		/// <returns>The points</returns>
		public static List<Vector2> AreaSamples(WaterShape shape, float spacing)
		{
			List<Vector2> outline = Outline(shape);
			float half = HalfSize(shape);
			int count = Mathf.Max(1, Mathf.RoundToInt((2f * half) / spacing));
			float step = (2f * half) / count;
			List<Vector2> samples = new List<Vector2>();
			for (int i = 0; i < count; i++)
			{
				for (int j = 0; j < count; j++)
				{
					Vector2 point = new Vector2(-half + ((i + 0.5f) * step), -half + ((j + 0.5f) * step));
					if (InPolygon(outline, point))
					{
						samples.Add(point);
					}
				}
			}
			return(samples);
		}

		/// <summary>
		/// A shape cut into convex pieces, which together fill it - the shape itself when it's convex, and the concave
		/// shape cut into a triangle for each stretch of the curve, from the far corner, which sees all of the curve
		/// </summary>
		/// <param name="shape">The shape</param>
		/// <param name="segments">How many stretches the curve is cut into</param>
		/// <returns>The pieces' corners, each counterclockwise</returns>
		public static List<List<Vector2>> ConvexParts(WaterShape shape, int segments)
		{
			List<List<Vector2>> parts = new List<List<Vector2>>();
			if (shape != WaterShape.Concave)
			{
				parts.Add(Outline(shape, segments));
				return(parts);
			}
			for (int i = 0; i < segments; i++)
			{
				List<Vector2> triangle = new List<Vector2> { FarCorner, ArcPoint(i, segments), ArcPoint(i + 1, segments) };
				if (SignedArea(triangle) < 0f)
				{
					triangle.Reverse();
				}
				parts.Add(triangle);
			}
			return(parts);
		}

		/// <summary>
		/// A polygon's area, positive when its corners run counterclockwise
		/// </summary>
		/// <param name="polygon">The corners</param>
		/// <returns>The area, in square meters</returns>
		public static float SignedArea(List<Vector2> polygon)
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
		/// Whether a point is inside a polygon, by how many of its sides a line out from the point crosses
		/// </summary>
		/// <param name="polygon">The corners</param>
		/// <param name="point">The point</param>
		/// <returns>True when it's inside</returns>
		internal static bool InPolygon(List<Vector2> polygon, Vector2 point)
		{
			bool inside = false;
			for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
			{
				Vector2 a = polygon[i];
				Vector2 b = polygon[j];
				if ((a.y > point.y) != (b.y > point.y) && point.x < (((b.x - a.x) * (point.y - a.y)) / (b.y - a.y)) + a.x)
				{
					inside = !inside;
				}
			}
			return(inside);
		}

		/// <summary>
		/// How far a point is from the nearest of a polygon's sides
		/// </summary>
		/// <param name="polygon">The corners</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		internal static float DistanceToOutline(List<Vector2> polygon, Vector2 point)
		{
			float nearest = float.MaxValue;
			for (int i = 0; i < polygon.Count; i++)
			{
				Vector2 a = polygon[i];
				Vector2 b = polygon[(i + 1) % polygon.Count];
				Vector2 along = b - a;
				float lengthSquared = along.sqrMagnitude;
				float t = ((lengthSquared > 0f) ? Mathf.Clamp01(Vector2.Dot(point - a, along) / lengthSquared) : 0f);
				nearest = Mathf.Min(nearest, (a + (along * t) - point).magnitude);
			}
			return(nearest);
		}
	}
}
