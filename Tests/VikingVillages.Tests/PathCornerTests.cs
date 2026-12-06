namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking keeps walking to the corner of its path ahead of it rather than the game dropping it
	/// </summary>
	public class PathCornerTests
	{
		/// <summary>
		/// Checks that a corner within the game's reach is kept while the way past it leaves the navmesh, walking or
		/// running
		/// </summary>
		[Fact]
		public void KeepsCornerWhileWayPastLeavesNavmesh()
		{
			Assert.True(PathCorners.KeepCorner(0.4f, 0.5f, false));
			Assert.True(PathCorners.KeepCorner(0.9f, 1f, false));
		}

		/// <summary>
		/// Checks that a corner is left to the game once the way past it stays on the navmesh
		/// </summary>
		[Fact]
		public void DropsCornerOnceWayPastIsClear()
		{
			Assert.False(PathCorners.KeepCorner(0.4f, 0.5f, true));
		}

		/// <summary>
		/// Checks that a corner within CornerReached counts as reached, however the way past it runs
		/// </summary>
		[Fact]
		public void DropsReachedCorner()
		{
			Assert.False(PathCorners.KeepCorner(PathCorners.CornerReached, 0.5f, false));
			Assert.False(PathCorners.KeepCorner(0.05f, 0.5f, false));
			Assert.True(PathCorners.KeepCorner(PathCorners.CornerReached + 0.01f, 0.5f, false));
		}

		/// <summary>
		/// Checks that a corner beyond the game's reach is left to the game, which walks to it as usual
		/// </summary>
		[Fact]
		public void LeavesCornerBeyondReachToGame()
		{
			Assert.False(PathCorners.KeepCorner(0.5f, 0.5f, false));
			Assert.False(PathCorners.KeepCorner(0.7f, 0.5f, false));
		}
	}
}
