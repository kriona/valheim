using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city or village goes to Haldor for circlets, belts and pockets and what it spends there (see
	/// GearTrips)
	/// </summary>
	public class GearTripsTests
	{
		/// <summary>
		/// Checks that the rules cover circlets, belts and pockets, and none of the other trips to buy
		/// </summary>
		[Fact]
		public void CoversTheVikingsGear()
		{
			Assert.True(GearTrips.BuysGear(QuestKind.BuyCirclet));
			Assert.True(GearTrips.BuysGear(QuestKind.BuyBelt));
			Assert.True(GearTrips.BuysGear(QuestKind.BuyWiderPockets));
			Assert.True(GearTrips.BuysGear(QuestKind.BuyDeeperPockets));
			Assert.False(GearTrips.BuysGear(QuestKind.BuyFireworks));
			Assert.False(GearTrips.BuysGear(QuestKind.BuyBarley));
			Assert.False(GearTrips.BuysGear(QuestKind.BuyYmirFlesh));
			Assert.False(GearTrips.BuysGear(QuestKind.BuyBarrelHoops));
		}

		/// <summary>
		/// Checks that what a city keeps back covers the spice reserve on top of the food reserve and a Harvest Festival's
		/// fireworks, and that it spends only coins and treasure past it
		/// </summary>
		[Fact]
		public void ACityKeepsCoinsBack()
		{
			Assert.Equal(1250, GearTrips.Reserve(true));
			Assert.True(CitySpice.PastReserve(GearTrips.Reserve(true)) >= CityBuying.CoinReserve);
			Assert.True(CityCelebration.CanPrepareHarvest(CityCelebration.Stage.None, true, true, false, CitySpice.PastReserve(GearTrips.Reserve(true))));
			Assert.Equal(0, GearTrips.Budget(true, 1250, 0));
			Assert.Equal(999, GearTrips.Budget(true, 2249, 0));
			Assert.Equal(1000, GearTrips.Budget(true, 2250, 0));
			Assert.Equal(1000, GearTrips.Budget(true, 1250, 1000));
			Assert.Equal(230, GearTrips.Budget(true, 0, 1480));
			Assert.Equal(0, GearTrips.CoinsToTake(true, 500));
			Assert.Equal(750, GearTrips.CoinsToTake(true, 2000));
		}

		/// <summary>
		/// Checks that a village spends every coin and piece of treasure it has
		/// </summary>
		[Fact]
		public void AVillageKeepsNoneBack()
		{
			Assert.Equal(0, GearTrips.Reserve(false));
			Assert.Equal(950, GearTrips.Budget(false, 950, 0));
			Assert.Equal(950, GearTrips.Budget(false, 700, 250));
			Assert.Equal(0, GearTrips.Budget(false, 0, 0));
			Assert.Equal(700, GearTrips.CoinsToTake(false, 700));
		}

		/// <summary>
		/// Checks that a trip leaves what a city keeps back in coins, paying the rest with treasure
		/// </summary>
		[Fact]
		public void PaysWithTreasureRatherThanTheCoinsKeptBack()
		{
			Dictionary<string, int> purse = new Dictionary<string, int> { { "Coins", GearTrips.CoinsToTake(true, 1550) }, { "Ruby", 100 } };
			List<KeyValuePair<string, int>> payment = HaldorTrade.Payment(1000, purse, (string treasure) => ((treasure == "Ruby") ? 20 : 0));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Coins", 300), new KeyValuePair<string, int>("Ruby", 35) }, payment);
		}

		/// <summary>
		/// Checks what a trip costs, and that a price that isn't known is never paid for
		/// </summary>
		[Fact]
		public void AddsUpTheCost()
		{
			List<KeyValuePair<string, int>> buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("HelmetDverger", 2), new KeyValuePair<string, int>("BeltStrength", 3) };
			Assert.Equal(4090, GearTrips.Cost(buys, (string item) => ((item == "BeltStrength") ? 950 : 620)));
			Assert.Equal(int.MaxValue, GearTrips.Cost(buys, (string item) => int.MaxValue));
			Assert.Equal(0, GearTrips.Cost(new List<KeyValuePair<string, int>>(), (string item) => 620));
		}

		/// <summary>
		/// Checks that a spare counts against those lacking only while one of them would take it up
		/// </summary>
		[Fact]
		public void CountsOnlySparesSomeoneTakesUp()
		{
			Assert.Equal(20, GearTrips.Missing(20, 20, 0));
			Assert.Equal(17, GearTrips.Missing(20, 20, 3));
			Assert.Equal(0, GearTrips.Missing(2, 2, 5));
			Assert.Equal(1, GearTrips.Missing(1, 0, 1));
			Assert.Equal(2, GearTrips.Missing(3, 1, 5));
			Assert.Equal(0, GearTrips.Missing(0, 0, 4));
		}

		/// <summary>
		/// Checks that pockets and belts take turns, belts first, and that pockets no one lacks never hold up belts
		/// </summary>
		[Fact]
		public void TakesTurnsBetweenBeltsAndPockets()
		{
			Assert.False(GearTrips.PocketsNext(0L, 0L, true));
			Assert.True(GearTrips.PocketsNext(100L, 0L, true));
			Assert.False(GearTrips.PocketsNext(100L, 200L, true));
			Assert.True(GearTrips.PocketsNext(300L, 200L, true));
			Assert.False(GearTrips.PocketsNext(300L, 200L, false));
		}

		/// <summary>
		/// Checks that a trip waits for food, then for what a city puts first, then for another trip to leave with its
		/// coins
		/// </summary>
		[Fact]
		public void WaitsForWhatComesFirst()
		{
			Assert.Equal("", GearTrips.WhyWait(false, false, false));
			Assert.Contains("low on food", GearTrips.WhyWait(true, true, true));
			Assert.Contains("puts first", GearTrips.WhyWait(false, true, true));
			Assert.Contains("another trip", GearTrips.WhyWait(false, false, true));
		}

		/// <summary>
		/// Checks that a city goes for coins one quest at a time, resting between them, never ahead of what it puts first,
		/// and while low on food only below what it keeps back for food and spice
		/// </summary>
		[Fact]
		public void ACityGoesForCoinsOneQuestAtATime()
		{
			Assert.True(GearTrips.GoesForCoins(true, false, false, 1000, false, true));
			Assert.False(GearTrips.GoesForCoins(true, false, false, 1000, true, true));
			Assert.False(GearTrips.GoesForCoins(true, false, false, 1000, false, false));
			Assert.False(GearTrips.GoesForCoins(true, false, true, 0, false, true));
			Assert.False(GearTrips.GoesForCoins(true, true, false, CityBuying.CoinReserve + CitySpice.CoinReserve, false, true));
			Assert.True(GearTrips.GoesForCoins(true, true, false, CityBuying.CoinReserve + CitySpice.CoinReserve - 1, false, true));
		}

		/// <summary>
		/// Checks that a village goes for coins once it has rested, and never while it's low on food, however few it has
		/// </summary>
		[Fact]
		public void AVillageGoesForCoinsOnceItsFedAndRested()
		{
			Assert.True(GearTrips.GoesForCoins(false, false, false, 0, false, true));
			Assert.False(GearTrips.GoesForCoins(false, false, false, 0, false, false));
			Assert.False(GearTrips.GoesForCoins(false, true, false, 0, false, true));
		}

		/// <summary>
		/// Checks that a city is short of coins until it can pay for all the pockets its vikings lack, that one of anything
		/// else is enough, as it is for a village's pockets, and that nothing to buy never leaves it short
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="pockets">Whether it's pockets</param>
		/// <param name="coins">The coins it can spend</param>
		/// <param name="lacking">How many it still has to buy, at 1000 coins each</param>
		/// <param name="expected">Whether it's short</param>
		[Theory]
		[InlineData(true, true, 999, 1, true)]
		[InlineData(true, true, 1000, 1, false)]
		[InlineData(true, true, 1000, 22, true)]
		[InlineData(true, true, 21999, 22, true)]
		[InlineData(true, true, 22000, 22, false)]
		[InlineData(true, false, 999, 8, true)]
		[InlineData(true, false, 1000, 8, false)]
		[InlineData(false, true, 999, 8, true)]
		[InlineData(false, true, 1000, 8, false)]
		[InlineData(true, true, 0, 0, false)]
		[InlineData(false, false, 0, 0, false)]
		public void ACityStaysShortUntilItPaysForEveryPocket(bool city, bool pockets, int coins, int lacking, bool expected)
		{
			Assert.Equal(expected, GearTrips.ShortOfCoins(city, pockets, coins, 1000, lacking));
		}

		/// <summary>
		/// Checks that a city looks for a second quest for coins only beside one that's out, and never a third, while it's
		/// low on food, ahead of what it puts first or before it has rested
		/// </summary>
		[Fact]
		public void ASecondQuestForCoinsGoesBesideTheFirst()
		{
			Assert.True(GearTrips.GoesForMoreCoins(false, false, 1, true));
			Assert.False(GearTrips.GoesForMoreCoins(false, false, 0, true));
			Assert.False(GearTrips.GoesForMoreCoins(false, false, 2, true));
			Assert.False(GearTrips.GoesForMoreCoins(true, false, 1, true));
			Assert.False(GearTrips.GoesForMoreCoins(false, true, 1, true));
			Assert.False(GearTrips.GoesForMoreCoins(false, false, 1, false));
		}

		/// <summary>
		/// Checks that a second quest for coins leaves one Adventurer free for the Merchant, and as many as the largest
		/// quest waiting for them takes
		/// </summary>
		[Fact]
		public void ASecondQuestForCoinsLeavesAdventurersForTheRest()
		{
			Assert.False(GearTrips.LeavesEnough(0, new int[0]));
			Assert.True(GearTrips.LeavesEnough(1, new int[0]));
			Assert.False(GearTrips.LeavesEnough(2, new[] { 1, 3 }));
			Assert.True(GearTrips.LeavesEnough(3, new[] { 1, 3 }));
		}

		/// <summary>
		/// Checks that a village back from a quest for coins in the evening stays home the whole next day before it goes
		/// for more, while a city is ready for its next by the morning
		/// </summary>
		[Fact]
		public void AVillageRestsADayBetweenQuestsForCoins()
		{
			const long day = 1800L;
			long back = day * 8 / 10;
			long nextCutoff = day + day * 64 / 100;
			long secondMorning = 2 * day + day * 15 / 100;
			Assert.False(QuestRules.Rested(back, nextCutoff, day, GearTrips.CoinRest(false)));
			Assert.True(QuestRules.Rested(back, secondMorning, day, GearTrips.CoinRest(false)));
			Assert.True(QuestRules.Rested(back, day + day * 15 / 100, day, GearTrips.CoinRest(true)));
		}
	}
}
