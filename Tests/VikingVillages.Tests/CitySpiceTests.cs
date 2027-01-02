using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city goes to the Bog Witch for spice, how much it buys, and the coins it keeps for it (see CitySpice)
	/// </summary>
	public class CitySpiceTests
	{
		/// <summary>
		/// Checks that a city goes for spice under 3 days of it, buying up to a week's or as many sets as it can pay for
		/// </summary>
		/// <param name="held">The spice it has</param>
		/// <param name="purse">What it can pay</param>
		/// <param name="expected">How many sets it buys</param>
		[Theory]
		[InlineData(0, 999, 6)]
		[InlineData(0, 5000, 8)]
		[InlineData(15, 5000, 5)]
		[InlineData(16, 5000, 0)]
		[InlineData(12, 5000, 6)]
		[InlineData(0, 480, 3)]
		[InlineData(0, 159, 0)]
		[InlineData(0, -10, 0)]
		public void BuysAWeekOfSpice(int held, int purse, int expected)
		{
			Assert.Equal(expected, CitySpice.SetsNeeded(CitySpice.Plains, held, 5, 160, purse));
		}

		/// <summary>
		/// Checks that a harbor, whose feasts take less, goes for its own spice under 3 days of it, buying up to a week's
		/// </summary>
		/// <param name="held">The spice it has</param>
		/// <param name="purse">What it can pay</param>
		/// <param name="expected">How many sets it buys</param>
		[Theory]
		[InlineData(0, 5000, 3)]
		[InlineData(5, 5000, 2)]
		[InlineData(6, 5000, 0)]
		[InlineData(0, 480, 2)]
		[InlineData(0, 179, 0)]
		public void AHarborBuysLessSpice(int held, int purse, int expected)
		{
			Assert.Equal(expected, CitySpice.SetsNeeded(CitySpice.Mistlands, held, 5, 180, purse));
		}

		/// <summary>
		/// Checks which spice each kind of city's feasts take, and that every one's trip counts as spice
		/// </summary>
		[Fact]
		public void EachCityBuysItsOwnSpice()
		{
			Assert.Equal(ResourceBook.Spice, CitySpice.For(CityKind.Plains).Item);
			Assert.Equal(ResourceBook.MistlandsSpice, CitySpice.For(CityKind.Mistlands).Item);
			Assert.True(CitySpice.IsTrip(QuestKind.BuySpice));
			Assert.True(CitySpice.IsTrip(QuestKind.BuyMistlandsSpice));
			Assert.Equal(ResourceBook.AshlandsSpice, CitySpice.For(CityKind.Ashlands).Item);
			Assert.True(CitySpice.IsTrip(QuestKind.BuyAshlandsSpice));
			Assert.Equal(ResourceBook.DeepNorthSpice, CitySpice.For(CityKind.DeepNorth).Item);
			Assert.True(CitySpice.IsTrip(QuestKind.BuyDeepNorthSpice));
			Assert.False(CitySpice.IsTrip(QuestKind.BuyBait));
			foreach (CityKind city in CityKind.All)
			{
				Assert.Equal(CitySpice.For(city).Item, CitySpice.BoughtBy(CitySpice.For(city).Trip).Item);
			}
			Assert.True(CitySpice.CoinReserve >= 2 * 220);
			Assert.Equal(6, CitySpice.SetsToStockpile(CitySpice.Mistlands, 10, 5, 180, 10000, 10000));
		}

		/// <summary>
		/// Checks that a city with more than 2,000 coins stockpiles up to a stack, keeping its coins for spice and food,
		/// and doesn't go for only a few sets
		/// </summary>
		/// <param name="held">The spice it has</param>
		/// <param name="coins">Its coins</param>
		/// <param name="expected">How many sets it buys</param>
		[Theory]
		[InlineData(40, 2000, 0)]
		[InlineData(40, 2001, 6)]
		[InlineData(40, 10000, 12)]
		[InlineData(80, 10000, 4)]
		[InlineData(81, 10000, 0)]
		[InlineData(100, 10000, 0)]
		[InlineData(120, 10000, 0)]
		public void StockpilesWithCoinsToSpare(int held, int coins, int expected)
		{
			Assert.Equal(expected, CitySpice.SetsToStockpile(CitySpice.Plains, held, 5, 160, coins, coins));
		}

		/// <summary>
		/// Checks that nothing is bought at a price or in a set that isn't known
		/// </summary>
		[Fact]
		public void BuysNoneWithoutAPrice()
		{
			Assert.Equal(0, CitySpice.SetsNeeded(CitySpice.Plains, 0, 5, 0, 5000));
			Assert.Equal(0, CitySpice.SetsNeeded(CitySpice.Plains, 0, 0, 160, 5000));
			Assert.Equal(0, CitySpice.SetsToStockpile(CitySpice.Plains, 0, 5, 0, 5000, 5000));
		}

		/// <summary>
		/// Checks that a city goes for coins for its spice only with less than it keeps for it, and that a purse too small
		/// for one set of spice is always among those
		/// </summary>
		[Fact]
		public void GoesForCoinsBelowTheReserve()
		{
			Assert.True(CitySpice.NeedsCoins(0));
			Assert.True(CitySpice.NeedsCoins(159));
			Assert.True(CitySpice.NeedsCoins(CitySpice.CoinReserve - 1));
			Assert.False(CitySpice.NeedsCoins(CitySpice.CoinReserve));
			Assert.False(CitySpice.NeedsCoins(999));
		}

		/// <summary>
		/// Checks that the reserve pays for 3 sets and is taken out of a purse in coins first, then in treasure
		/// </summary>
		[Fact]
		public void KeepsTheReserveInCoinsThenTreasure()
		{
			Assert.Equal(3 * 160, CitySpice.CoinReserve);
			Assert.Equal(20, CitySpice.PastReserve(500));
			Assert.Equal(0, CitySpice.PastReserve(300));
			System.Func<string, int> valueOf = (string treasure) => ((treasure == "Ruby") ? 20 : 0);
			Assert.Equal(new Dictionary<string, int> { { "Coins", 120 }, { "Ruby", 5 } }, CitySpice.PastReserve(new Dictionary<string, int> { { "Coins", 600 }, { "Ruby", 5 } }, valueOf));
			Assert.Equal(new Dictionary<string, int> { { "Ruby", 6 } }, CitySpice.PastReserve(new Dictionary<string, int> { { "Coins", 400 }, { "Ruby", 10 } }, valueOf));
			Assert.Empty(CitySpice.PastReserve(new Dictionary<string, int> { { "Coins", 100 }, { "Ruby", 2 } }, valueOf));
		}
	}
}
