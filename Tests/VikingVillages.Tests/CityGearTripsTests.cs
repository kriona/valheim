using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city goes to Haldor for circlets, belts and pockets and what it spends there (see CityGearTrips)
	/// </summary>
	public class CityGearTripsTests
	{
		/// <summary>
		/// Checks that the rules cover circlets, belts and pockets, and none of a city's other trips to buy
		/// </summary>
		[Fact]
		public void CoversTheVikingsGear()
		{
			Assert.True(CityGearTrips.BuysGear(QuestKind.BuyCirclet));
			Assert.True(CityGearTrips.BuysGear(QuestKind.BuyBelt));
			Assert.True(CityGearTrips.BuysGear(QuestKind.BuyWiderPockets));
			Assert.True(CityGearTrips.BuysGear(QuestKind.BuyDeeperPockets));
			Assert.False(CityGearTrips.BuysGear(QuestKind.BuyFireworks));
			Assert.False(CityGearTrips.BuysGear(QuestKind.BuyBarley));
			Assert.False(CityGearTrips.BuysGear(QuestKind.BuyYmirFlesh));
		}

		/// <summary>
		/// Checks that what's kept back covers the food reserve and a Harvest Festival's fireworks, and that the city spends
		/// only coins and treasure past it
		/// </summary>
		[Fact]
		public void KeepsCoinsBack()
		{
			Assert.Equal(770, CityGearTrips.Reserve());
			Assert.True(CityGearTrips.Reserve() >= CityBuying.CoinReserve);
			Assert.True(CityCelebration.CanPrepareHarvest(CityCelebration.Stage.None, true, true, false, CityGearTrips.Reserve()));
			Assert.Equal(0, CityGearTrips.Budget(770, 0));
			Assert.Equal(999, CityGearTrips.Budget(1769, 0));
			Assert.Equal(1000, CityGearTrips.Budget(1770, 0));
			Assert.Equal(1000, CityGearTrips.Budget(770, 1000));
			Assert.Equal(230, CityGearTrips.Budget(0, 1000));
			Assert.Equal(0, CityGearTrips.CoinsToTake(500));
			Assert.Equal(1230, CityGearTrips.CoinsToTake(2000));
		}

		/// <summary>
		/// Checks that a trip leaves what's kept back in coins, paying the rest with treasure
		/// </summary>
		[Fact]
		public void PaysWithTreasureRatherThanTheCoinsKeptBack()
		{
			Dictionary<string, int> purse = new Dictionary<string, int> { { "Coins", CityGearTrips.CoinsToTake(1070) }, { "Ruby", 100 } };
			List<KeyValuePair<string, int>> payment = CityFoodTrips.Payment(1000, purse, (string treasure) => ((treasure == "Ruby") ? 20 : 0));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Coins", 300), new KeyValuePair<string, int>("Ruby", 35) }, payment);
		}

		/// <summary>
		/// Checks what a trip costs, and that a price that isn't known is never paid for
		/// </summary>
		[Fact]
		public void AddsUpTheCost()
		{
			List<KeyValuePair<string, int>> buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("HelmetDverger", 2), new KeyValuePair<string, int>("BeltStrength", 3) };
			Assert.Equal(4090, CityGearTrips.Cost(buys, (string item) => ((item == "BeltStrength") ? 950 : 620)));
			Assert.Equal(int.MaxValue, CityGearTrips.Cost(buys, (string item) => int.MaxValue));
			Assert.Equal(0, CityGearTrips.Cost(new List<KeyValuePair<string, int>>(), (string item) => 620));
		}

		/// <summary>
		/// Checks that only spare ones count against those lacking, not those the others wear
		/// </summary>
		[Fact]
		public void CountsOnlySpareOnes()
		{
			Assert.Equal(20, CityGearTrips.Missing(20, 40, 40));
			Assert.Equal(17, CityGearTrips.Missing(20, 43, 40));
			Assert.Equal(0, CityGearTrips.Missing(2, 45, 40));
			Assert.Equal(20, CityGearTrips.Missing(20, 0, 0));
		}

		/// <summary>
		/// Checks that pockets and belts take turns, belts first, and that pockets no one lacks never hold up belts
		/// </summary>
		[Fact]
		public void TakesTurnsBetweenBeltsAndPockets()
		{
			Assert.False(CityGearTrips.PocketsNext(0L, 0L, true));
			Assert.True(CityGearTrips.PocketsNext(100L, 0L, true));
			Assert.False(CityGearTrips.PocketsNext(100L, 200L, true));
			Assert.True(CityGearTrips.PocketsNext(300L, 200L, true));
			Assert.False(CityGearTrips.PocketsNext(300L, 200L, false));
		}

		/// <summary>
		/// Checks that a trip waits for food, then for what the city puts first, then for another trip to leave with its
		/// coins
		/// </summary>
		[Fact]
		public void WaitsForWhatTheCityPutsFirst()
		{
			Assert.Equal("", CityGearTrips.WhyWait(false, false, false));
			Assert.Contains("low on food", CityGearTrips.WhyWait(true, true, true));
			Assert.Contains("puts first", CityGearTrips.WhyWait(false, true, true));
			Assert.Contains("another trip", CityGearTrips.WhyWait(false, false, true));
		}

		/// <summary>
		/// Checks that a city goes for coins one quest at a time, resting between them, never ahead of what it puts first,
		/// and while low on food only below what it keeps back for food
		/// </summary>
		[Fact]
		public void GoesForCoinsOneQuestAtATime()
		{
			Assert.True(CityGearTrips.GoesForCoins(false, false, 1000, false, true));
			Assert.False(CityGearTrips.GoesForCoins(false, false, 1000, true, true));
			Assert.False(CityGearTrips.GoesForCoins(false, false, 1000, false, false));
			Assert.False(CityGearTrips.GoesForCoins(false, true, 0, false, true));
			Assert.False(CityGearTrips.GoesForCoins(true, false, CityBuying.CoinReserve, false, true));
			Assert.True(CityGearTrips.GoesForCoins(true, false, CityBuying.CoinReserve - 1, false, true));
		}
	}
}
