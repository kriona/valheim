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

		/// <summary>
		/// Checks that the coin chests take what they have room for past the coins already on their way there, and that
		/// asked about any number of coins, as for what a quest may bring home, it's all of that room
		/// </summary>
		/// <param name="coins">The coins the city was paid</param>
		/// <param name="room">How many the coin chests have room for</param>
		/// <param name="coming">How many the vikings carry there</param>
		/// <param name="expected">How many they take</param>
		[Theory]
		[InlineData(100, 5000, 0, 100)]
		[InlineData(3690, 105, 0, 105)]
		[InlineData(3690, 0, 0, 0)]
		[InlineData(100, 150, 100, 50)]
		[InlineData(100, 50, 200, 0)]
		[InlineData(0, 50, 0, 0)]
		[InlineData(int.MaxValue, 55325, 37, 55288)]
		[InlineData(int.MaxValue, 0, 37, 0)]
		public void StoresCoinsPastThoseOnTheWay(int coins, int room, int coming, int expected)
		{
			Assert.Equal(expected, CityTreasury.Stores(coins, room, coming));
		}

		/// <summary>
		/// Checks that only coins a quest earned are lost with no room for them, never those it took along
		/// </summary>
		/// <param name="brought">The coins it brings home</param>
		/// <param name="stored">How many of them the coin chests can take</param>
		/// <param name="spent">The coins it took along</param>
		/// <param name="expected">How many are lost</param>
		[Theory]
		[InlineData(500, 500, 0, 0)]
		[InlineData(500, 200, 0, 300)]
		[InlineData(500, 0, 400, 100)]
		[InlineData(500, 450, 400, 50)]
		[InlineData(300, 0, 400, 0)]
		public void LosesOnlyCoinsTheQuestEarned(int brought, int stored, int spent, int expected)
		{
			Assert.Equal(expected, CityTreasury.LostOfQuest(brought, stored, spent));
		}

		/// <summary>
		/// Checks that only a city's coins are never carried out to be thrown away
		/// </summary>
		[Fact]
		public void OnlyACitysCoinsStay()
		{
			Assert.True(CityTreasury.StaysInCity(true, "Coins"));
			Assert.False(CityTreasury.StaysInCity(false, "Coins"));
			Assert.False(CityTreasury.StaysInCity(true, "Stone"));
			Assert.False(CityTreasury.StaysInCity(true, null));
		}
	}
}
