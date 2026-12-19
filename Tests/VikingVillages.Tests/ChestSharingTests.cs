using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a chest is open to a viking, shared with the other vikings its game runs (see
	/// VillageLife.OpenByOtherFor), and how a stop-gap chest's building is read from its role (see
	/// VillageLife.BuildingOfRole)
	/// </summary>
	public class ChestSharingTests
	{
		/// <summary>
		/// Checks that a chest no one has open is free
		/// </summary>
		[Fact]
		public void AChestNoOneHasOpenIsFree()
		{
			Assert.False(VillageLife.OpenByOtherFor(false, false, false, false));
		}

		/// <summary>
		/// Checks that a chest another viking of the same game has open is shared
		/// </summary>
		[Fact]
		public void AChestAnotherVikingHereHasOpenIsShared()
		{
			Assert.False(VillageLife.OpenByOtherFor(false, true, false, true));
		}

		/// <summary>
		/// Checks that the viking's own open chest stays its to use
		/// </summary>
		[Fact]
		public void ItsOwnOpenChestStaysFree()
		{
			Assert.False(VillageLife.OpenByOtherFor(false, true, true, false));
		}

		/// <summary>
		/// Checks that a chest marked in use by a player or another game, with no viking here sharing it, is busy
		/// </summary>
		[Fact]
		public void AChestInUseElsewhereIsBusy()
		{
			Assert.True(VillageLife.OpenByOtherFor(false, true, false, false));
		}

		/// <summary>
		/// Checks that a chest a player of another game stands at is busy even before it's marked in use
		/// </summary>
		[Fact]
		public void AChestAPlayerHoldsIsBusy()
		{
			Assert.True(VillageLife.OpenByOtherFor(true, false, false, false));
		}

		/// <summary>
		/// Checks that the building is the role's name before its last colon
		/// </summary>
		[Fact]
		public void ReadsTheBuildingFromTheRole()
		{
			Assert.Equal("Bakery", VillageLife.BuildingOfRole("Bakery:1"));
			Assert.Equal("Storage Hall", VillageLife.BuildingOfRole("Storage Hall:12"));
		}

		/// <summary>
		/// Checks that a chest with no role has no building
		/// </summary>
		[Fact]
		public void AChestWithNoRoleHasNoBuilding()
		{
			Assert.Null(VillageLife.BuildingOfRole(""));
			Assert.Null(VillageLife.BuildingOfRole(null));
			Assert.Null(VillageLife.BuildingOfRole("Bakery"));
		}
	}
}
