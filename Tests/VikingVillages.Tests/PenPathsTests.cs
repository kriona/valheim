namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the end of the path from a viking taken for penned toward the open ground is named for the test log's
	/// totals
	/// </summary>
	public class PenPathsTests
	{
		/// <summary>
		/// Checks that no path at all and a whole path found this time are named first, whatever else holds
		/// </summary>
		[Fact]
		public void NoPathAndWholePathComeFirst()
		{
			Assert.Equal("no path at all", PenPaths.WhereItEnds(false, false, true, 0f));
			Assert.Equal("a whole path this time", PenPaths.WhereItEnds(true, true, true, 0f));
		}

		/// <summary>
		/// Checks that a viking in a pen is named as one, wherever its partial path ends
		/// </summary>
		[Fact]
		public void VikingInAPenIsNamed()
		{
			Assert.Equal("the viking in a pen", PenPaths.WhereItEnds(true, false, true, 0f));
			Assert.Equal("the viking in a pen", PenPaths.WhereItEnds(true, false, true, 10f));
		}

		/// <summary>
		/// Checks that a partial path out of any pen ends at a tile edge only within CityWallTops.TileEdgeReach of one
		/// </summary>
		[Fact]
		public void TileEdgeOnlyWithinReach()
		{
			Assert.Equal("at a tile edge", PenPaths.WhereItEnds(true, false, false, 0f));
			Assert.Equal("at a tile edge", PenPaths.WhereItEnds(true, false, false, CityWallTops.TileEdgeReach));
			Assert.Equal("elsewhere", PenPaths.WhereItEnds(true, false, false, CityWallTops.TileEdgeReach + 0.1f));
		}
	}
}
