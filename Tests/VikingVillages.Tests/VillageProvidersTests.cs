using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many Providers a village wants and when its chests are well stocked enough for them to go on to the
	/// rest of their work
	/// </summary>
	public class VillageProvidersTests
	{
		/// <summary>
		/// Checks that a village wants one Provider for every 5 of its vikings or part of 5, and none with no vikings
		/// </summary>
		/// <param name="vikings">How many vikings the village has</param>
		/// <param name="wanted">How many Providers it wants</param>
		[Theory]
		[InlineData(0, 0)]
		[InlineData(1, 1)]
		[InlineData(5, 1)]
		[InlineData(6, 2)]
		[InlineData(10, 2)]
		[InlineData(11, 3)]
		public void OneForEveryFiveVikings(int vikings, int wanted)
		{
			Assert.Equal(wanted, VillageProviders.Wanted(vikings));
		}

		/// <summary>
		/// Checks that the chests are well stocked at twice the food that keeps the village from being short
		/// </summary>
		[Fact]
		public void WellStockedAtTwiceTheShortLine()
		{
			Assert.Equal(VillageLife.SpareFoods * 2, VillageLife.PlentyMeals);
			Assert.False(VillageLife.WellStocked(29, 5, true));
			Assert.True(VillageLife.WellStocked(30, 5, true));
			Assert.False(VillageLife.WellStocked(5, 0, true));
			Assert.True(VillageLife.WellStocked(6, 0, true));
		}

		/// <summary>
		/// Checks that a village still loading counts as well stocked, since its chests may not all be there yet
		/// </summary>
		[Fact]
		public void LoadingCountsAsWellStocked()
		{
			Assert.True(VillageLife.WellStocked(0, 5, false));
		}
	}
}
