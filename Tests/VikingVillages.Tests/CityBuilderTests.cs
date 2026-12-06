namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how long a city's build may take a frame (see CityBuilder.BudgetAt)
	/// </summary>
	public class CityBuilderTests
	{
		/// <summary>
		/// Checks that a city's build takes the near budget while a player is by its ground, and the small background one
		/// once they're well past it or there's no player
		/// </summary>
		[Fact]
		public void BuildsSlowerWithNoPlayerNear()
		{
			Assert.Equal(CityBuilder.NearBudget, CityBuilder.BudgetAt(0f));
			Assert.Equal(CityBuilder.NearBudget, CityBuilder.BudgetAt(CitySites.SiteReach + 100f));
			Assert.Equal(CityBuilder.BackgroundBudget, CityBuilder.BudgetAt(CitySites.SiteReach + 200f));
			Assert.Equal(CityBuilder.BackgroundBudget, CityBuilder.BudgetAt(float.MaxValue));
			Assert.True(CityBuilder.BackgroundBudget < CityBuilder.NearBudget);
		}
	}
}
