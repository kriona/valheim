using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how a curved floor's square is cut along the curve - the convex floor keeping the quarter circle, the
	/// concave floor the rest, with nothing kept twice or lost, and the outlines its colliders are made from
	/// </summary>
	public class FloorCutTests
	{
		/// <summary>
		/// The area of a quarter of the circle the curve follows
		/// </summary>
		private static readonly float QuarterCircle = Mathf.PI * FloorCut.Radius * FloorCut.Radius / 4f;

		/// <summary>
		/// Checks that the curve starts and ends at the corners of the square beside the pole, where the curved walls end
		/// </summary>
		[Fact]
		public void CurveEndsAtTheCorners()
		{
			AssertSame(new Vector2(1f, -1f), FloorCut.ArcPoint(0));
			AssertSame(new Vector2(-1f, 1f), FloorCut.ArcPoint(FloorCut.Segments));
		}

		/// <summary>
		/// Checks that the convex floor keeps the quarter circle of the square and the concave floor the rest, to within
		/// what the curve's straight stretches leave out
		/// </summary>
		[Fact]
		public void FloorsSplitTheSquare()
		{
			float convex = KeptOf(Square(1f), 1);
			float concave = KeptOf(Square(1f), -1);
			Assert.Equal(QuarterCircle, convex, 2);
			Assert.Equal(4f - QuarterCircle, concave, 2);
			Assert.Equal(4f, convex + concave, 4);
		}

		/// <summary>
		/// Checks that a floor reaching a little past the square's sides keeps what's past the sides beside the pole on
		/// the convex floor, and past the far sides on the concave floor, with nothing kept by both
		/// </summary>
		[Fact]
		public void KeepsWhatHangsPastTheSides()
		{
			float convex = KeptOf(Square(1.05f), 1);
			float concave = KeptOf(Square(1.05f), -1);
			Assert.Equal(2.1f * 2.1f, convex + concave, 3);
			Assert.True(convex > QuarterCircle + 0.05f);
		}

		/// <summary>
		/// Checks that each floor's cover is made of convex pieces going counterclockwise seen from above, covering what
		/// the floor keeps but for slivers
		/// </summary>
		[Theory]
		[InlineData(1)]
		[InlineData(-1)]
		public void CoverIsConvexPieces(int side)
		{
			float covered = 0f;
			foreach (List<Vector2> piece in FloorCut.Cover(side))
			{
				for (int i = 0; i < piece.Count; i++)
				{
					Vector2 from = piece[i];
					Vector2 to = piece[(i + 1) % piece.Count];
					Vector2 next = piece[(i + 2) % piece.Count];
					float turn = (to.x - from.x) * (next.y - to.y) - (to.y - from.y) * (next.x - to.x);
					Assert.True(turn >= -0.000001f, "piece turns clockwise at " + to.ToString("F4"));
				}
				covered += FloorCut.Area(piece);
			}
			float kept = KeptOf(Square(1f), side);
			Assert.InRange(covered, kept - 0.002f, kept + 0.0001f);
		}

		/// <summary>
		/// Checks that the rim's ends carry on along the curve's end stretches as far as the cut reaches past them, and
		/// no farther
		/// </summary>
		[Fact]
		public void RimReachesOverWhatHangsPastTheSides()
		{
			Vector2 first = FloorCut.ArcPoint(0);
			Vector2 last = FloorCut.ArcPoint(FloorCut.Segments);
			Vector2 firstWay = (first - FloorCut.ArcPoint(1)).normalized;
			Vector2 lastWay = (last - FloorCut.ArcPoint(FloorCut.Segments - 1)).normalized;
			List<Vector2> cut = new List<Vector2> { first + firstWay * 0.05f, first + firstWay * 0.02f, last + lastWay * 0.03f, first + new Vector2(0.1f, -0.1f) };
			List<Vector2> points = FloorCut.RimPoints(cut);
			Assert.Equal(FloorCut.Segments + 1, points.Count);
			AssertSame(first + firstWay * 0.05f, points[0]);
			AssertSame(last + lastWay * 0.03f, points[FloorCut.Segments]);
			AssertSame(FloorCut.ArcPoint(1), points[1]);
			List<Vector2> none = FloorCut.RimPoints(new List<Vector2>());
			AssertSame(first, none[0]);
			AssertSame(last, none[FloorCut.Segments]);
		}

		/// <summary>
		/// Checks that cutting a polygon along an edge makes a corner where each of its sides crosses the edge
		/// </summary>
		[Fact]
		public void ClipMakesCornersOnTheEdge()
		{
			FloorCut.Edge edge = new FloorCut.Edge { Normal = new Vector2(1f, 0f), Offset = 0f };
			List<Vector2> made = new List<Vector2>();
			List<Vector2> kept = FloorCut.Clip(Square(1f), edge, (Vector2 point) => point, Vector2.Lerp, made);
			Assert.Equal(2f, FloorCut.Area(kept), 4);
			Assert.Equal(2, made.Count);
			foreach (Vector2 point in made)
			{
				Assert.Equal(0f, point.x, 4);
			}
		}

		/// <summary>
		/// How much of a polygon a floor keeps - the sum of what each of its wedges keeps
		/// </summary>
		/// <param name="polygon">The polygon</param>
		/// <param name="side">+1 for the convex floor, -1 for the concave floor</param>
		/// <returns>The area kept</returns>
		private static float KeptOf(List<Vector2> polygon, int side)
		{
			float area = 0f;
			foreach (FloorCut.Edge[] wedge in FloorCut.Wedges(side))
			{
				List<Vector2> piece = polygon;
				foreach (FloorCut.Edge edge in wedge)
				{
					piece = FloorCut.Clip(piece, edge, (Vector2 point) => point, Vector2.Lerp, null);
				}
				if (piece.Count >= 3)
				{
					area += FloorCut.Area(piece);
				}
			}
			return(area);
		}

		/// <summary>
		/// A square around the floor's middle, counterclockwise seen from above
		/// </summary>
		/// <param name="half">Half its width</param>
		/// <returns>Its corners</returns>
		private static List<Vector2> Square(float half)
		{
			return(new List<Vector2> { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(half, half), new Vector2(-half, half) });
		}

		/// <summary>
		/// Checks that two points are the same, to within a tenth of a millimeter
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertSame(Vector2 expected, Vector2 actual)
		{
			Assert.True(Vector2.Distance(expected, actual) < 0.0001f, "expected " + expected.ToString("F4") + " but found " + actual.ToString("F4"));
		}
	}
}
