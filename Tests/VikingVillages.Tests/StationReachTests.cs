using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how near a crafting station a viking has to stand to work at it
	/// </summary>
	public class StationReachTests
	{
		/// <summary>
		/// Checks that a viking within CraftReach of a station is near enough, wherever it stands from the spot in front
		/// of it
		/// </summary>
		[Fact]
		public void WithinCraftReachIsNearEnough()
		{
			Assert.True(VillageLife.WithinStationReach(1.7f, 1.5f));
			Assert.True(VillageLife.WithinStationReach(VillageLife.CraftReach, 2.5f));
		}

		/// <summary>
		/// Checks that a viking that walked to the spot in front of a station and stopped a meter short of it, coming at
		/// the station head on, is near enough - up to 2 meters from the station
		/// </summary>
		[Fact]
		public void StoppedByTheFrontIsNearEnough()
		{
			Assert.True(VillageLife.WithinStationReach(1.86f, 0.96f));
			Assert.True(VillageLife.WithinStationReach(2f, 1f));
		}

		/// <summary>
		/// Checks that a viking past CraftReach of a station and more than a meter from the spot in front of it isn't
		/// near enough
		/// </summary>
		[Fact]
		public void PastBothIsntNearEnough()
		{
			Assert.False(VillageLife.WithinStationReach(1.9f, 1.2f));
			Assert.False(VillageLife.WithinStationReach(3f, 2f));
		}
	}
}
