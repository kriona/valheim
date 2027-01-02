using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a harbor buys because the Mistlands have none of it (see MistlandsSupplies)
	/// </summary>
	public class MistlandsSuppliesTests
	{
		/// <summary>
		/// Works out what a trip to a Plains village buys, at 2 coins a barley, 8 a carrot and 9 a honey
		/// </summary>
		/// <param name="barley">The barley the harbor has</param>
		/// <param name="carrots">The carrots it has</param>
		/// <param name="honey">The honey it has</param>
		/// <param name="purse">What it can pay</param>
		/// <returns>How many of each, by prefab name</returns>
		private static Dictionary<string, int> Bought(int barley, int carrots, int honey, int purse)
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { FoodTrade.Barley, barley }, { MistlandsSupplies.Carrot, carrots }, { MistlandsSupplies.Honey, honey } };
			Dictionary<string, int> prices = new Dictionary<string, int> { { FoodTrade.Barley, 2 }, { MistlandsSupplies.Carrot, 8 }, { MistlandsSupplies.Honey, 9 } };
			Dictionary<string, int> bought = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> supply in MistlandsSupplies.Basket((string item) => held[item], purse, (string item) => prices[item]))
			{
				bought[supply.Key] = supply.Value;
			}
			return(bought);
		}

		/// <summary>
		/// Checks that a harbor low on one of its supplies buys what it's short of in all of them
		/// </summary>
		/// <param name="barley">The barley it has</param>
		/// <param name="carrots">The carrots it has</param>
		/// <param name="honey">The honey it has</param>
		[Theory]
		[InlineData(71, 20, 40)]
		[InlineData(100, 11, 40)]
		[InlineData(100, 20, 19)]
		public void TopsUpAllThreeWhenLowOnOne(int barley, int carrots, int honey)
		{
			Assert.Equal(new Dictionary<string, int> { { FoodTrade.Barley, 168 - barley }, { MistlandsSupplies.Carrot, 28 - carrots }, { MistlandsSupplies.Honey, 50 - honey } }, Bought(barley, carrots, honey, 5000));
		}

		/// <summary>
		/// Checks that a harbor low on none of them stays home, as does one that can't pay for enough to be worth the trip
		/// </summary>
		[Fact]
		public void StaysHomeWithEnoughOrNoCoins()
		{
			Assert.Empty(Bought(72, 12, 20, 5000));
			Assert.Empty(Bought(0, 0, 0, 0));
			Assert.Empty(Bought(0, 0, 0, 30));
		}

		/// <summary>
		/// Checks that a harbor leaves out what it already has all of
		/// </summary>
		[Fact]
		public void LeavesOutWhatItHasAllOf()
		{
			Assert.Equal(new Dictionary<string, int> { { FoodTrade.Barley, 168 } }, Bought(0, 28, 60, 5000));
		}

		/// <summary>
		/// Checks that a harbor short of coins buys less of what it wants the most of, and never more than it can pay for
		/// </summary>
		[Fact]
		public void BuysWhatItsPursePaysFor()
		{
			Dictionary<string, int> bought = Bought(0, 0, 0, 900);
			Assert.Equal(28, bought[MistlandsSupplies.Carrot]);
			Assert.Equal(50, bought[MistlandsSupplies.Honey]);
			Assert.Equal(113, bought[FoodTrade.Barley]);
		}

		/// <summary>
		/// Checks that a harbor low on bait buys whole sets up to 2 stacks, or as many as it can pay for
		/// </summary>
		/// <param name="held">The bait it has</param>
		/// <param name="purse">What it can pay</param>
		/// <param name="expected">How many sets of 20 it buys</param>
		[Theory]
		[InlineData(0, 5000, 10)]
		[InlineData(50, 5000, 7)]
		[InlineData(51, 5000, 0)]
		[InlineData(0, 45, 4)]
		[InlineData(0, -5, 0)]
		public void BuysBaitUpToTwoStacks(int held, int purse, int expected)
		{
			Assert.Equal(expected, MistlandsSupplies.BaitSets(held, 20, 10, purse));
		}

		/// <summary>
		/// Checks that no bait is bought at a price or in a set that isn't known
		/// </summary>
		[Fact]
		public void BuysNoBaitWithoutAPrice()
		{
			Assert.Equal(0, MistlandsSupplies.BaitSets(0, 20, 0, 5000));
			Assert.Equal(0, MistlandsSupplies.BaitSets(0, 0, 10, 5000));
		}

		/// <summary>
		/// Checks that a harbor buys sap only when it's nearly out
		/// </summary>
		[Fact]
		public void BuysSapOnlyWhenNearlyOut()
		{
			Assert.Equal(96, MistlandsSupplies.SapToBuy(0));
			Assert.Equal(6, MistlandsSupplies.SapToBuy(90));
			Assert.Equal(0, MistlandsSupplies.SapToBuy(96));
			Assert.Equal(0, MistlandsSupplies.SapToBuy(400));
		}

		/// <summary>
		/// Checks that the trips go with the Merchant and an Adventurer, however low the harbor's food, the supplies to a
		/// Plains village and the bait to Haldor
		/// </summary>
		[Fact]
		public void TheMerchantGoesForThem()
		{
			foreach (QuestKind kind in new[] { QuestKind.BuySupplies, QuestKind.BuyBait, QuestKind.BuyMistlandsSpice })
			{
				Assert.True(ResourceBook.IsTrade(kind));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Merchant));
				Assert.True(CityQuests.Goes(kind, CityProfessions.Profession.Adventurer));
				Assert.False(CityQuests.Goes(kind, CityProfessions.Profession.Forager));
				Assert.False(CityQuests.WaitsForFood(kind));
			}
			Assert.True(ResourceBook.BuysAtVillage(QuestKind.BuySupplies));
			Assert.False(ResourceBook.IsPurchase(QuestKind.BuySupplies));
			Assert.Equal(ResourceBook.Plains, FoodTrade.TradeBiome(QuestKind.BuySupplies, ResourceBook.Mistlands));
			Assert.Equal("vendor_blackforest", QuestTargets.LocationOf(QuestKind.BuyBait));
			List<string> carried = QuestTargets.Carried(QuestKind.BuySupplies, "");
			Assert.Contains(FoodTrade.Barley, carried);
			Assert.Contains(MistlandsSupplies.Carrot, carried);
			Assert.Contains(MistlandsSupplies.Honey, carried);
		}

		/// <summary>
		/// Checks that a harbor low on food leaves its raw carrots for the feasts, while other cities eat theirs
		/// </summary>
		[Fact]
		public void AHarborKeepsItsCarrotsForTheFeasts()
		{
			Assert.False(CityFood.Eats(MistlandsSupplies.Carrot, false, false, CityFood.Level.VeryLow, CityFood.StartingDiet, CityKind.Mistlands));
			Assert.True(CityFood.Eats(MistlandsSupplies.Carrot, false, false, CityFood.Level.VeryLow, CityFood.StartingDiet));
			Assert.True(CityFood.BackupFood("Sausages", CityKind.Mistlands));
		}

		/// <summary>
		/// Checks that a harbor's Merchant buys the poison resistance mead a trader brings, up to half of what the Brewery
		/// keeps
		/// </summary>
		[Fact]
		public void BuysPoisonMeadFromATrader()
		{
			Assert.False(CityBuying.LeftToItsMakers(CityBrewing.PoisonMead));
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf(CityBrewing.PoisonMead, 0, CityBrewing.PoisonMeadKept, 10));
			Assert.Equal(CityBrewing.PoisonMeadKept / 2, CityBuying.Wanted(0, CityBrewing.PoisonMeadKept));
		}
	}
}
