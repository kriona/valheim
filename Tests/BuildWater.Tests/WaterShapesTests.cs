using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace BuildWater.Tests
{
	/// <summary>
	/// Tests the water pieces' shapes - their outlines and areas, which points are in them, the points their openings
	/// are looked for at, and the convex pieces their colliders are made of
	/// </summary>
	public class WaterShapesTests
	{
		/// <summary>
		/// The area of a quarter of the circle the curve follows
		/// </summary>
		private static readonly float QuarterCircle = Mathf.PI * WaterShapes.Radius * WaterShapes.Radius / 4f;

		/// <summary>
		/// Checks that each outline runs counterclockwise around the area its shape fills, the curved shapes to within
		/// what the curve's straight stretches leave out
		/// </summary>
		/// <param name="shape">The shape, as a number</param>
		/// <param name="area">The area it fills</param>
		/// <param name="digits">How many decimal places the area is checked to</param>
		[Theory]
		[InlineData((int)WaterShape.Square1, 1f, 4)]
		[InlineData((int)WaterShape.Square2, 4f, 4)]
		[InlineData((int)WaterShape.Convex, 3.14159f, 2)]
		[InlineData((int)WaterShape.Concave, 0.85841f, 2)]
		public void OutlinesFillTheirArea(int shape, float area, int digits)
		{
			Assert.Equal(area, WaterShapes.SignedArea(WaterShapes.Outline((WaterShape)shape)), digits);
		}

		/// <summary>
		/// Checks that the convex and concave shapes together fill the 2x2 square exactly, so they meet along the curve
		/// </summary>
		[Fact]
		public void CurvedShapesFillTheSquare()
		{
			float convex = WaterShapes.SignedArea(WaterShapes.Outline(WaterShape.Convex));
			float concave = WaterShapes.SignedArea(WaterShapes.Outline(WaterShape.Concave));
			Assert.Equal(4f, convex + concave, 4);
			Assert.Equal(QuarterCircle, convex, 2);
		}

		/// <summary>
		/// Checks that the curve runs from the square's +x side to its +z side, Radius from the pole, as Dvergr Build
		/// Pieces' curved walls do
		/// </summary>
		[Fact]
		public void CurveEndsAtTheCorners()
		{
			AssertSame(new Vector2(1f, -1f), WaterShapes.ArcPoint(0, WaterShapes.ArcSegments));
			AssertSame(new Vector2(-1f, 1f), WaterShapes.ArcPoint(WaterShapes.ArcSegments, WaterShapes.ArcSegments));
			for (int i = 0; i <= WaterShapes.ArcSegments; i++)
			{
				Assert.Equal(WaterShapes.Radius, (WaterShapes.ArcPoint(i, WaterShapes.ArcSegments) - WaterShapes.Pole).magnitude, 4);
			}
		}

		/// <summary>
		/// Checks which points are in each shape - the pole's corner in the convex shape, the far corner in the concave
		/// one, and points a little outside only with slack
		/// </summary>
		[Fact]
		public void FindsPointsInShapes()
		{
			Assert.True(WaterShapes.Contains(WaterShape.Square1, new Vector2(0.4f, -0.4f), 0f));
			Assert.False(WaterShapes.Contains(WaterShape.Square1, new Vector2(0.6f, 0f), 0f));
			Assert.True(WaterShapes.Contains(WaterShape.Square1, new Vector2(0.51f, 0f), 0.02f));
			Assert.True(WaterShapes.Contains(WaterShape.Convex, new Vector2(-0.8f, -0.8f), 0f));
			Assert.False(WaterShapes.Contains(WaterShape.Convex, new Vector2(0.8f, 0.8f), 0f));
			Assert.True(WaterShapes.Contains(WaterShape.Concave, new Vector2(0.8f, 0.8f), 0f));
			Assert.False(WaterShapes.Contains(WaterShape.Concave, new Vector2(-0.8f, -0.8f), 0f));
		}

		/// <summary>
		/// Checks that every point along a shape's sides is on its outline, with the way out pointing out of it - a
		/// millimeter inside the point is in the shape and a millimeter outside isn't
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		[Theory]
		[InlineData((int)WaterShape.Square1)]
		[InlineData((int)WaterShape.Square2)]
		[InlineData((int)WaterShape.Convex)]
		[InlineData((int)WaterShape.Concave)]
		public void EdgeSamplesFaceOut(int shapeNumber)
		{
			WaterShape shape = (WaterShape)shapeNumber;
			List<EdgeSample> samples = WaterShapes.EdgeSamples(shape, 0.25f);
			Assert.NotEmpty(samples);
			foreach (EdgeSample sample in samples)
			{
				Assert.True(WaterShapes.DistanceToOutline(WaterShapes.Outline(shape), sample.Point) < 0.0001f);
				Assert.Equal(1f, sample.Normal.magnitude, 4);
				// The concave shape narrows to a couple of millimeters where the curve meets the square's sides
				Assert.True(WaterShapes.Contains(shape, sample.Point - (sample.Normal * 0.001f), 0f));
				Assert.False(WaterShapes.Contains(shape, sample.Point + (sample.Normal * 0.001f), 0f));
			}
		}

		/// <summary>
		/// Checks that points along the sides are no farther apart than the spacing asked for - a 2x2 square's side has 8
		/// a quarter of a meter apart
		/// </summary>
		[Fact]
		public void EdgeSamplesKeepTheirSpacing()
		{
			Assert.Equal(32, WaterShapes.EdgeSamples(WaterShape.Square2, 0.25f).Count);
			Assert.Equal(16, WaterShapes.EdgeSamples(WaterShape.Square1, 0.25f).Count);
		}

		/// <summary>
		/// Checks that the stretches along a shape's sides join end to end all the way around it, each with its middle
		/// halfway along, so the sides drawn from them have no gaps
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		[Theory]
		[InlineData((int)WaterShape.Square1)]
		[InlineData((int)WaterShape.Square2)]
		[InlineData((int)WaterShape.Convex)]
		[InlineData((int)WaterShape.Concave)]
		public void EdgeSamplesJoinUp(int shapeNumber)
		{
			List<EdgeSample> samples = WaterShapes.EdgeSamples((WaterShape)shapeNumber, 0.25f);
			for (int i = 0; i < samples.Count; i++)
			{
				AssertSame(samples[i].To, samples[(i + 1) % samples.Count].From);
				AssertSame((samples[i].From + samples[i].To) * 0.5f, samples[i].Point);
			}
		}

		/// <summary>
		/// Checks that the points spread over each shape are all in it and cover it about evenly
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		/// <param name="area">The area it fills</param>
		[Theory]
		[InlineData((int)WaterShape.Square1, 1f)]
		[InlineData((int)WaterShape.Square2, 4f)]
		[InlineData((int)WaterShape.Convex, 3.14159f)]
		[InlineData((int)WaterShape.Concave, 0.85841f)]
		public void AreaSamplesCoverTheShape(int shapeNumber, float area)
		{
			WaterShape shape = (WaterShape)shapeNumber;
			List<Vector2> samples = WaterShapes.AreaSamples(shape, 0.25f);
			foreach (Vector2 sample in samples)
			{
				Assert.True(WaterShapes.Contains(shape, sample, 0f));
			}
			Assert.InRange(samples.Count * 0.0625f, area - 0.2f, area + 0.2f);
		}

		/// <summary>
		/// Checks that each shape's convex pieces run counterclockwise, are each convex, and together fill the shape
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		/// <param name="segments">How many stretches the curve is cut into</param>
		[Theory]
		[InlineData((int)WaterShape.Square1, 24)]
		[InlineData((int)WaterShape.Square2, 24)]
		[InlineData((int)WaterShape.Convex, 24)]
		[InlineData((int)WaterShape.Concave, 24)]
		[InlineData((int)WaterShape.Concave, 6)]
		public void ConvexPartsFillTheShape(int shapeNumber, int segments)
		{
			WaterShape shape = (WaterShape)shapeNumber;
			float total = 0f;
			foreach (List<Vector2> part in WaterShapes.ConvexParts(shape, segments))
			{
				Assert.True(WaterShapes.SignedArea(part) > 0f);
				AssertConvex(part);
				total += WaterShapes.SignedArea(part);
			}
			Assert.Equal(WaterShapes.SignedArea(WaterShapes.Outline(shape, segments)), total, 4);
		}

		/// <summary>
		/// Checks where a piece stacked on another goes along one axis, wherever on the piece below it's aimed - right
		/// above a piece its own size, in the nearer half of a larger piece, and over the nearer half of a smaller one
		/// </summary>
		/// <param name="aimed">The point aimed at, from the middle of the piece below</param>
		/// <param name="halfBelow">Half the width of the piece below</param>
		/// <param name="halfAbove">Half the width of the piece stacked</param>
		/// <param name="expected">Where the stacked piece's middle goes</param>
		[Theory]
		[InlineData(0.9f, 1f, 1f, 0f)]
		[InlineData(-0.6f, 1f, 1f, 0f)]
		[InlineData(0.4f, 0.5f, 0.5f, 0f)]
		[InlineData(-0.9f, 1f, 0.5f, -0.5f)]
		[InlineData(-0.1f, 1f, 0.5f, -0.5f)]
		[InlineData(0.1f, 1f, 0.5f, 0.5f)]
		[InlineData(0.9f, 1f, 0.5f, 0.5f)]
		[InlineData(-0.4f, 0.5f, 1f, -0.5f)]
		[InlineData(0.4f, 0.5f, 1f, 0.5f)]
		public void StacksInLine(float aimed, float halfBelow, float halfAbove, float expected)
		{
			Assert.Equal(expected, WaterShapes.StackOffset(aimed, halfBelow, halfAbove), 4);
		}

		/// <summary>
		/// Checks that a water piece's prefab name, and a copy's, is known as water, and no other piece's is
		/// </summary>
		/// <param name="name">The prefab name</param>
		/// <param name="water">Whether it's water</param>
		[Theory]
		[InlineData("BuildWater1x1", true)]
		[InlineData("BuildWater2x2Concave_planned", true)]
		[InlineData("piece_bathtub", false)]
		[InlineData("", false)]
		[InlineData(null, false)]
		public void KnowsWaterByName(string name, bool water)
		{
			Assert.Equal(water, WaterPieces.IsWaterName(name));
		}

		/// <summary>
		/// Checks that a polygon running counterclockwise turns left, or goes on straight, at every corner
		/// </summary>
		/// <param name="polygon">The corners</param>
		private static void AssertConvex(List<Vector2> polygon)
		{
			for (int i = 0; i < polygon.Count; i++)
			{
				Vector2 a = polygon[i];
				Vector2 b = polygon[(i + 1) % polygon.Count];
				Vector2 c = polygon[(i + 2) % polygon.Count];
				Vector2 ab = b - a;
				Vector2 bc = c - b;
				Assert.True((ab.x * bc.y) - (ab.y * bc.x) >= -0.0001f);
			}
		}

		/// <summary>
		/// Checks that two points are the same, to within float rounding
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertSame(Vector2 expected, Vector2 actual)
		{
			Assert.Equal(expected.x, actual.x, 4);
			Assert.Equal(expected.y, actual.y, 4);
		}
	}
}
