namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests how a beehive's cover rays drawn with the navmesh are counted against the most its bees allow
	/// </summary>
	public class HiveRaysTests
	{
		/// <summary>
		/// Checks the most rays that can be blocked with the bees still happy - those whose share stays under the hive's
		/// most cover, one fewer when the share lands on it exactly, and every ray for a hive with no most cover
		/// </summary>
		/// <param name="maxCover">The hive's most cover</param>
		/// <param name="rays">How many rays there are</param>
		/// <param name="most">The most that can be blocked</param>
		[Theory]
		[InlineData(0.6f, 17, 10)]
		[InlineData(0.25f, 17, 4)]
		[InlineData(0.5f, 4, 1)]
		[InlineData(1f, 17, 16)]
		[InlineData(0f, 17, 17)]
		[InlineData(0.01f, 17, 0)]
		public void AllowsTheRaysUnderTheMostCover(float maxCover, int rays, int most)
		{
			Assert.Equal(most, HiveRays.MostBlocked(maxCover, rays));
		}

		/// <summary>
		/// Checks that the description says the bees are happy up to the most rays they allow, and too covered past it
		/// </summary>
		[Fact]
		public void SaysWhetherTheBeesAreHappy()
		{
			Assert.Equal("10 of 17 cover rays blocked (59%) - its bees allow 10 (under 60%), so they're happy", HiveRays.Describe(10, 17, 0.6f).Replace(" ", " ").Replace(" %", "%"));
			Assert.EndsWith("so they're too covered", HiveRays.Describe(11, 17, 0.6f));
		}
	}
}
