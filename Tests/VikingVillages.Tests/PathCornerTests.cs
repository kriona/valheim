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

		/// <summary>
		/// Checks that a hold starts over for a corner other than the one last kept to, however recently
		/// </summary>
		[Fact]
		public void HoldStartsOverForAnotherCorner()
		{
			Assert.True(PathCorners.HoldStartsOver(false, 0f));
			Assert.True(PathCorners.HoldStartsOver(false, 10f));
		}

		/// <summary>
		/// Checks that a hold on the same corner runs on from one update to the next
		/// </summary>
		[Fact]
		public void HoldRunsOnForSameCornerKeptUp()
		{
			Assert.False(PathCorners.HoldStartsOver(true, 0.05f));
			Assert.False(PathCorners.HoldStartsOver(true, PathCorners.HoldGap));
		}

		/// <summary>
		/// Checks that coming back to the same corner after a gap, as on the way back down the stairs, starts the hold
		/// over
		/// </summary>
		[Fact]
		public void HoldStartsOverForSameCornerComeBackTo()
		{
			Assert.True(PathCorners.HoldStartsOver(true, PathCorners.HoldGap + 0.01f));
			Assert.True(PathCorners.HoldStartsOver(true, 30f));
		}

		/// <summary>
		/// Checks that a point counts as off the navmesh only once the nearest navmesh is farther than CornerReached
		/// </summary>
		[Fact]
		public void OffNavmeshPastCornerReached()
		{
			Assert.False(PathCorners.OffNavmesh(0f));
			Assert.False(PathCorners.OffNavmesh(PathCorners.CornerReached));
			Assert.True(PathCorners.OffNavmesh(PathCorners.CornerReached + 0.01f));
		}

		/// <summary>
		/// Checks that a viking on a floor's edge beside a stairwell, 0.2m or 0.8m from the navmesh, is off it
		/// </summary>
		[Fact]
		public void OffNavmeshBesideStairwell()
		{
			Assert.True(PathCorners.OffNavmesh(0.2f));
			Assert.True(PathCorners.OffNavmesh(0.8f));
		}
	}
}
