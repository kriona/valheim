using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's treasury rules (see CityTreasury)
	/// </summary>
	public class CityTreasuryTests
	{
		/// <summary>
		/// Checks that coin quests stop once one coin chest is full
		/// </summary>
		[Fact]
		public void CoinQuestsStopAtOneFullChest()
		{
			Assert.True(CityTreasury.GoesForCoins(0));
			Assert.True(CityTreasury.GoesForCoins(CityTreasury.CoinChestHolds - 1));
			Assert.False(CityTreasury.GoesForCoins(CityTreasury.CoinChestHolds));
			Assert.Equal(23976, CityTreasury.CoinChestHolds);
		}

		/// <summary>
		/// Checks that Sell quests go out past one full coin chest and stop once all 3 are full
		/// </summary>
		[Fact]
		public void SellQuestsStopAtThreeFullChests()
		{
			Assert.True(CityTreasury.GoesToSell(0));
			Assert.True(CityTreasury.GoesToSell(CityTreasury.CoinChestHolds));
			Assert.True(CityTreasury.GoesToSell(71927));
			Assert.False(CityTreasury.GoesToSell(71928));
		}

		/// <summary>
		/// Checks that the Merchant sells once the treasure chests are full, until every coin chest is
		/// </summary>
		[Fact]
		public void SellsWithFullTreasureUntilEveryCoinChestIsFull()
		{
			Assert.False(CityTreasury.Sells(false, 0));
			Assert.True(CityTreasury.Sells(true, 0));
			Assert.True(CityTreasury.Sells(true, CityTreasury.CoinChestHolds * 3 - 1));
			Assert.False(CityTreasury.Sells(true, CityTreasury.CoinChestHolds * 3));
		}

		/// <summary>
		/// Checks that 10 each of the Shop's own treasures are kept, and every other treasure sold
		/// </summary>
		[Fact]
		public void KeepsTenOfTheShopsTreasures()
		{
			Assert.Equal(15, CityTreasury.ToSell("Ruby", 25));
			Assert.Equal(0, CityTreasury.ToSell("Amber", 7));
			Assert.Equal(0, CityTreasury.ToSell("SilverNecklace", CityTreasury.KeptEach));
			Assert.Equal(1, CityTreasury.ToSell("AmberPearl", 11));
			Assert.Equal(4, CityTreasury.ToSell("AncientCoin", 4));
		}
	}
}
