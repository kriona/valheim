using UnityEngine;
using Xunit;

namespace BuildWater.Tests
{
	/// <summary>
	/// Tests the water pieces' icons - each shape drawn where it is in its square, at the same scale for every piece
	/// </summary>
	public class WaterIconTests
	{
		/// <summary>
		/// The icons' size in pixels
		/// </summary>
		private const int Size = 64;

		/// <summary>
		/// Checks that the convex piece fills the corner by its pole, at the icon's bottom left, and leaves the far
		/// corner clear, and the concave piece the other way round
		/// </summary>
		[Fact]
		public void CurvedPiecesFillTheirSide()
		{
			Color32[] convex = WaterIcon.Pixels(WaterShape.Convex, Size, Size);
			Color32[] concave = WaterIcon.Pixels(WaterShape.Concave, Size, Size);
			int nearPole = (12 * Size) + 12;
			int farCorner = (52 * Size) + 52;
			Assert.Equal(255, convex[nearPole].a);
			Assert.Equal(0, convex[farCorner].a);
			Assert.Equal(0, concave[nearPole].a);
			Assert.Equal(255, concave[farCorner].a);
		}

		/// <summary>
		/// Checks that the 1x1 piece covers about a quarter of what the 2x2 covers, and nothing near the icon's edge
		/// </summary>
		[Fact]
		public void SmallPieceIsDrawnSmaller()
		{
			Color32[] small = WaterIcon.Pixels(WaterShape.Square1, Size, Size);
			Color32[] large = WaterIcon.Pixels(WaterShape.Square2, Size, Size);
			Assert.InRange(Covered(small) / Covered(large), 0.22f, 0.28f);
			Assert.Equal(0, small[(4 * Size) + 4].a);
			Assert.Equal(255, large[(8 * Size) + 8].a);
		}

		/// <summary>
		/// How much of an icon is covered, adding up each pixel's share
		/// </summary>
		/// <param name="pixels">The icon's pixels</param>
		/// <returns>The number of pixels' worth covered</returns>
		private static float Covered(Color32[] pixels)
		{
			float covered = 0f;
			foreach (Color32 pixel in pixels)
			{
				covered += pixel.a / 255f;
			}
			return(covered);
		}
	}
}
