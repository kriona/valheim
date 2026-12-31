namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for how much of a village's wood its vikings leave for the rest of its work, and when it's running
	/// low
	/// </summary>
	public class WoodRulesTests
	{
		/// <summary>
		/// Checks that a craft that can wait goes ahead only when it leaves the village the wood it keeps
		/// </summary>
		/// <param name="held">The wood the village has</param>
		/// <param name="takes">The wood the craft takes</param>
		/// <param name="expected">Whether the village can spare it</param>
		[Theory]
		[InlineData(0, 8, false)]
		[InlineData(8, 8, false)]
		[InlineData(47, 8, false)]
		[InlineData(48, 8, true)]
		[InlineData(133, 8, true)]
		public void SparesWoodOnlyPastWhatItKeeps(int held, int takes, bool expected)
		{
			Assert.Equal(expected, WoodRules.Spares(held, takes));
		}

		/// <summary>
		/// Checks that a village with the wood it wants in its chests has a batch of arrows to spare, but not a second
		/// </summary>
		[Fact]
		public void AFullStockSparesOneBatchOfArrows()
		{
			const int batchWood = 8;
			Assert.True(WoodRules.Spares(VillageLife.WoodGoal, batchWood));
			Assert.False(WoodRules.Spares(VillageLife.WoodGoal - batchWood, batchWood));
		}

		/// <summary>
		/// Checks that a village is low on wood under a quarter of what it wants, and a city under a quarter of what its
		/// chests keep
		/// </summary>
		/// <param name="held">The wood it has</param>
		/// <param name="wanted">The wood it wants</param>
		/// <param name="expected">Whether it's low</param>
		[Theory]
		[InlineData(0, VillageLife.WoodGoal, true)]
		[InlineData(12, VillageLife.WoodGoal, true)]
		[InlineData(13, VillageLife.WoodGoal, false)]
		[InlineData(VillageLife.WoodGoal, VillageLife.WoodGoal, false)]
		[InlineData(549, 2200, true)]
		[InlineData(550, 2200, false)]
		[InlineData(0, 0, false)]
		public void LowUnderAQuarterOfWhatItWants(int held, int wanted, bool expected)
		{
			Assert.Equal(expected, WoodRules.Low(held, wanted));
		}
	}
}
