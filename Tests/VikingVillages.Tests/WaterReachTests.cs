namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when an enemy or prey out in deep water is out of a viking's reach, so it doesn't swim after it
	/// </summary>
	public class WaterReachTests
	{
		/// <summary>
		/// Checks that an enemy that isn't in deep water is never out of reach for being in the water
		/// </summary>
		/// <param name="archer">Whether the viking has a bow</param>
		/// <param name="swimming">Whether the viking is swimming</param>
		/// <param name="distance">How far the enemy is, in meters</param>
		[Theory]
		[InlineData(false, false, 3f)]
		[InlineData(false, true, 3f)]
		[InlineData(true, true, 3f)]
		[InlineData(true, false, 40f)]
		public void KeepsEnemiesOutOfDeepWater(bool archer, bool swimming, float distance)
		{
			Assert.False(VillageLife.WaterOutOfReach(false, archer, swimming, distance));
		}

		/// <summary>
		/// Checks that a viking without a bow leaves an enemy in deep water alone, however near it is
		/// </summary>
		/// <param name="swimming">Whether the viking is swimming</param>
		/// <param name="distance">How far the enemy is, in meters</param>
		[Theory]
		[InlineData(false, 1f)]
		[InlineData(true, 1f)]
		[InlineData(false, 15f)]
		public void LeavesDeepWaterToArchers(bool swimming, float distance)
		{
			Assert.True(VillageLife.WaterOutOfReach(true, false, swimming, distance));
		}

		/// <summary>
		/// Checks that an archer ashore keeps an enemy in deep water within bowshot and leaves one past it
		/// </summary>
		[Fact]
		public void ArcherShootsFromTheShoreWithinBowshot()
		{
			Assert.False(VillageLife.WaterOutOfReach(true, true, false, 3.6f));
			Assert.False(VillageLife.WaterOutOfReach(true, true, false, 20f));
			Assert.True(VillageLife.WaterOutOfReach(true, true, false, 20.5f));
		}

		/// <summary>
		/// Checks that an archer that's swimming leaves an enemy in deep water alone, even close by, rather than
		/// following it farther out
		/// </summary>
		[Fact]
		public void SwimmingArcherLetsDeepWaterEnemyGo()
		{
			Assert.True(VillageLife.WaterOutOfReach(true, true, true, 3.6f));
			Assert.True(VillageLife.WaterOutOfReach(true, true, true, 0f));
		}
	}
}
