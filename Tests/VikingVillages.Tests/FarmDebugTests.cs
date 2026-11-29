using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests telling which field's or pen's fence a piece looked at in debug mode is part of
	/// </summary>
	public class FarmDebugTests
	{
		/// <summary>
		/// Checks that points on or near the fence's line count, on any side and either side of the line, and points well
		/// inside or outside don't
		/// </summary>
		[Theory]
		[InlineData(4f, 0f, true)]
		[InlineData(-4.5f, 1f, true)]
		[InlineData(3.2f, -2f, true)]
		[InlineData(0f, 6f, true)]
		[InlineData(1f, -6.8f, true)]
		[InlineData(4.9f, 6.9f, true)]
		[InlineData(0f, 0f, false)]
		[InlineData(2f, 4f, false)]
		[InlineData(5.5f, 0f, false)]
		[InlineData(0f, -7.5f, false)]
		public void PiecesOnTheFenceLineCount(float x, float y, bool expected)
		{
			Assert.Equal(expected, FarmDebug.OnFence(new Vector2(x, y), new Vector2(4f, 6f), FarmDebug.FenceBand));
		}

		/// <summary>
		/// Checks that a point is put into a turned field's frame the way its fence is laid out of it, so a point laid
		/// out from the frame comes back where it started
		/// </summary>
		[Fact]
		public void PointsComeBackIntoTheirFrame()
		{
			FarmPlots.Plot plot = new FarmPlots.Plot { Center = new Vector3(100f, 30f, -50f), Yaw = 37f };
			Vector2 local = new Vector2(3.5f, -2.25f);
			Vector2 back = FarmDebug.ToLocal(FarmPlots.ToWorld(plot, local), plot.Center, plot.Yaw);
			Assert.Equal(local.x, back.x, 3);
			Assert.Equal(local.y, back.y, 3);
		}
	}
}
