using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the points beside a bed the way to it is tested from
	/// </summary>
	public class BedSidesTests
	{
		/// <summary>
		/// Half the size of a bed lying along z, like a piece_bed02 turned that way
		/// </summary>
		private static readonly Vector3 Extents = new Vector3(1.15f, 0.25f, 1.5f);

		/// <summary>
		/// Checks that the point facing a viking off the bed's long side stands Out past that side, at the floor's height,
		/// ahead of the four sides
		/// </summary>
		[Fact]
		public void FacingTheVikingFirst()
		{
			Vector3 center = new Vector3(10f, 46.5f, 20f);
			List<Vector3> points = BedSides.Points(center, Extents, 46.3f, new Vector3(15f, 39.2f, 20f));
			Assert.Equal(5, points.Count);
			Assert.Equal(10f + 1.15f + BedSides.Out, points[0].x, 3);
			Assert.Equal(20f, points[0].z, 3);
			Assert.Equal(46.3f, points[0].y, 3);
		}

		/// <summary>
		/// Checks that each side's point stands Out past the middle of that side
		/// </summary>
		[Fact]
		public void EachSide()
		{
			List<Vector3> points = BedSides.Points(Vector3.zero, Extents, 0f, new Vector3(0f, 0f, 9f));
			Assert.Equal(1.15f + BedSides.Out, points[1].x, 3);
			Assert.Equal(-1.15f - BedSides.Out, points[2].x, 3);
			Assert.Equal(1.5f + BedSides.Out, points[3].z, 3);
			Assert.Equal(-1.5f - BedSides.Out, points[4].z, 3);
		}

		/// <summary>
		/// Checks that a viking right over the bed's middle has no point facing it, only the four sides
		/// </summary>
		[Fact]
		public void OverTheMiddle()
		{
			List<Vector3> points = BedSides.Points(Vector3.zero, Extents, 0f, new Vector3(0f, 2f, 0f));
			Assert.Equal(4, points.Count);
		}

		/// <summary>
		/// Checks that the point facing a viking off a corner stands Out past the edge it crosses, seen from above
		/// </summary>
		[Fact]
		public void TowardACorner()
		{
			Vector3 toward = new Vector3(1f, 0f, 1f).normalized;
			// Going diagonally, it crosses the long side at x 1.15 before the foot at z 1.5
			Assert.Equal(1.15f / toward.x, BedSides.EdgeDistance(Extents, toward), 3);
			List<Vector3> points = BedSides.Points(Vector3.zero, Extents, 0f, new Vector3(5f, 0f, 5f));
			float reach = new Vector2(points[0].x, points[0].z).magnitude;
			Assert.Equal(1.15f / toward.x + BedSides.Out, reach, 3);
		}

		/// <summary>
		/// Checks that feet on the bed's floor, a little above it or below it are on the floor, and feet up on the bed's
		/// top, 0.38m above it, aren't
		/// </summary>
		/// <param name="feet">How high the feet are</param>
		/// <param name="onFloor">Whether they're on the floor</param>
		[Theory]
		[InlineData(73.9f, true)]
		[InlineData(74.0f, true)]
		[InlineData(73.0f, true)]
		[InlineData(74.28f, false)]
		[InlineData(74.3f, false)]
		public void FeetOnTheFloor(float feet, bool onFloor)
		{
			Assert.Equal(onFloor, BedSides.OnFloor(feet, 73.9f));
		}
	}
}
