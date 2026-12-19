using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many of an item a viking hands over to another of its village (see VillageLife.HandOverSpare), and how
	/// many it carries toward what the fields hold back (see VillageLife.HandOverCarried)
	/// </summary>
	public class HandOverTests
	{
		/// <summary>
		/// Checks that a viking not keeping what the fields take gives all its loot and none of what it carries to craft
		/// with
		/// </summary>
		[Fact]
		public void AnyOtherVikingGivesAllItsLoot()
		{
			Assert.Equal(40, VillageLife.HandOverSpare(40, 0, false, 0));
			Assert.Equal(40, VillageLife.HandOverSpare(40, 25, false, 100));
			Assert.Equal(0, VillageLife.HandOverSpare(0, 25, false, 0));
		}

		/// <summary>
		/// Checks that a Farmer keeps what the fields still take of its loot and planting stock together, and gives the
		/// rest
		/// </summary>
		[Fact]
		public void AFarmerKeepsWhatTheFieldsStillTake()
		{
			Assert.Equal(96, VillageLife.HandOverSpare(425, 0, true, 329));
			Assert.Equal(30, VillageLife.HandOverSpare(20, 40, true, 30));
			Assert.Equal(0, VillageLife.HandOverSpare(20, 10, true, 30));
			Assert.Equal(60, VillageLife.HandOverSpare(20, 40, true, 0));
		}

		/// <summary>
		/// Checks that all a Farmer carries counts toward what the fields hold back, and only another viking's loot
		/// </summary>
		[Fact]
		public void CountsTowardTheFieldsHoldBack()
		{
			Assert.Equal(60, VillageLife.HandOverCarried(20, 40, true));
			Assert.Equal(20, VillageLife.HandOverCarried(20, 40, false));
		}
	}
}
