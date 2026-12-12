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

		/// <summary>
		/// Checks that a station with floor in front of it is worked at from the front, whether or not there's floor
		/// behind it
		/// </summary>
		[Fact]
		public void FloorInFrontKeepsTheFront()
		{
			Assert.False(VillageLife.StationFrontBehind(0.2f, 0.1f));
			Assert.False(VillageLife.StationFrontBehind(VillageLife.StationFrontFloor, float.MaxValue));
		}

		/// <summary>
		/// Checks that a station facing a wall, like a mirrored Smithy's forge with no floor in front of it and the
		/// raised yard behind it, is worked at from behind
		/// </summary>
		[Fact]
		public void NoFloorInFrontTurnsToTheBack()
		{
			Assert.True(VillageLife.StationFrontBehind(float.MaxValue, 0.2f));
			Assert.True(VillageLife.StationFrontBehind(1.5f, VillageLife.StationFrontFloor));
		}

		/// <summary>
		/// Checks that a station with no floor on either side is still worked at from the front
		/// </summary>
		[Fact]
		public void NoFloorEitherSideKeepsTheFront()
		{
			Assert.False(VillageLife.StationFrontBehind(float.MaxValue, float.MaxValue));
			Assert.False(VillageLife.StationFrontBehind(1.5f, 1.2f));
		}

		/// <summary>
		/// Checks that a cook within 2 meters of an oven's middle is there to cook, with or without floor found near it
		/// </summary>
		[Fact]
		public void CookWithinReachOfTheOven()
		{
			Assert.True(VillageLife.WithinCookReach(1.9f, 2f, 5f, false));
			Assert.True(VillageLife.WithinCookReach(2f, 2f, 0f, true));
		}

		/// <summary>
		/// Checks that a cook who stopped by the floor nearest an oven is there to cook, though past 2 meters of its
		/// middle - like a Baker stopping 2.17 meters from an oven whose nearest floor is 1.77 meters from it, 0.4 meters
		/// short of that floor
		/// </summary>
		[Fact]
		public void CookStoppedByTheStandIsThere()
		{
			Assert.True(VillageLife.WithinCookReach(2.17f, 2f, 0.4f, true));
			Assert.True(VillageLife.WithinCookReach(2.77f, 2f, 1f, true));
		}

		/// <summary>
		/// Checks that a cook past 2 meters of a station is out of reach with no floor found near it or when it's over a
		/// meter from that floor, and that one at a station over a fire still has to stand at its spot outside the flames
		/// </summary>
		[Fact]
		public void CookPastBothIsOutOfReach()
		{
			Assert.False(VillageLife.WithinCookReach(2.5f, 2f, 0.4f, false));
			Assert.False(VillageLife.WithinCookReach(3.2f, 2f, 1.3f, true));
			Assert.True(VillageLife.WithinCookReach(0.9f, 0.5f, 0f, false));
			Assert.False(VillageLife.WithinCookReach(1.2f, 0.5f, 0f, false));
		}
	}
}
