using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which round a city's Merchant buys what its chests keep in, and how much, and what a trader gives a city low
	/// on food
	/// </summary>
	public class CityBuyingTests
	{
		/// <summary>
		/// Checks that under 2 stacks is running very low, under a quarter of the chests running low, and that nothing is
		/// bought past half the chests
		/// </summary>
		[Fact]
		public void BuysWhatsRunningLow()
		{
			// Stone, kept a full chest of 24 stacks of 50
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf("Stone", 99, 1200, 50));
			Assert.Equal(CityBuying.LowRound, CityBuying.RoundOf("Stone", 100, 1200, 50));
			Assert.Equal(CityBuying.LowRound, CityBuying.RoundOf("Stone", 299, 1200, 50));
			Assert.Equal(0, CityBuying.RoundOf("Stone", 300, 1200, 50));
			// Honey, kept 4 stacks of 50, so 2 stacks is already half
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf("Honey", 50, 200, 50));
			Assert.Equal(0, CityBuying.RoundOf("Honey", 100, 200, 50));
			Assert.Equal(0, CityBuying.RoundOf("Honey", 0, 0, 50));
		}

		/// <summary>
		/// Checks that wood is bought only under 100, since the city's Woodcutters keep it stocked
		/// </summary>
		[Fact]
		public void BuysWoodOnlyUnderAHundred()
		{
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf("Wood", 0, 2200, 50));
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf("Wood", 99, 2200, 50));
			Assert.Equal(0, CityBuying.RoundOf("Wood", 100, 2200, 50));
			Assert.Equal(0, CityBuying.RoundOf("Wood", 549, 2200, 50));
		}

		/// <summary>
		/// Checks that the Merchant buys up to half of what the chests keep
		/// </summary>
		[Fact]
		public void BuysUpToHalfTheChests()
		{
			Assert.Equal(500, CityBuying.Wanted(100, 1200));
			Assert.Equal(0, CityBuying.Wanted(700, 1200));
		}

		/// <summary>
		/// Checks that the city may spend the coins past those kept for spice on food, and on anything else only those past
		/// the coins it keeps back for food too
		/// </summary>
		[Fact]
		public void KeepsCoinsBackForFoodAndSpice()
		{
			Assert.Equal(519, CityBuying.Spendable(999, true));
			Assert.Equal(19, CityBuying.Spendable(999, false));
			Assert.Equal(0, CityBuying.Spendable(979, false));
			Assert.Equal(0, CityBuying.Spendable(CitySpice.CoinReserve, true));
			Assert.Equal(0, CityBuying.Spendable(-5, true));
		}

		/// <summary>
		/// Checks that the city's meals, the cloudberries and what its cooks make the meals from feed it, and the rest
		/// doesn't
		/// </summary>
		[Fact]
		public void KnowsWhatFeedsTheCity()
		{
			Assert.True(CityBuying.FeedsCity("Bread"));
			Assert.True(CityBuying.FeedsCity("OnionSoup"));
			Assert.True(CityBuying.FeedsCity("MeatPlatter"));
			Assert.True(CityBuying.FeedsCity("Cloudberry"));
			Assert.True(CityBuying.FeedsCity("Onion"));
			Assert.True(CityBuying.FeedsCity("BarleyFlour"));
			Assert.False(CityBuying.FeedsCity("Wood"));
			Assert.False(CityBuying.FeedsCity("Tar"));
			Assert.False(CityBuying.FeedsCity("ArrowCarapace"));
		}

		/// <summary>
		/// Checks that while the city is low on food, the Merchant buys anything that feeds it from players, and from a
		/// trader only what its cooks make its meals from
		/// </summary>
		[Fact]
		public void BuysRawFoodFromTradersWhileLow()
		{
			Assert.True(CityBuying.BuysWhileLow("Cloudberry", false));
			Assert.False(CityBuying.BuysWhileLow("Cloudberry", true));
			Assert.True(CityBuying.BuysWhileLow("Barley", false));
			Assert.True(CityBuying.BuysWhileLow("Barley", true));
			Assert.False(CityBuying.BuysWhileLow("Wood", false));
			Assert.False(CityBuying.BuysWhileLow("Wood", true));
		}

		/// <summary>
		/// Checks that every meal the city sells is left to its cooks, and its linen thread to its Weaver, rather than
		/// bought, and that the crops they're made from and the rest of what its chests keep aren't
		/// </summary>
		[Fact]
		public void LeavesWhatItMakesAndSellsToItsMakers()
		{
			foreach (string food in TraderStock.CityFoodBought)
			{
				Assert.Equal(food != "Barley" && food != "Onion", CityBuying.LeftToItsMakers(food));
			}
			Assert.True(CityBuying.LeftToItsMakers("MeadHealthMedium"));
			Assert.True(CityBuying.LeftToItsMakers("MeadHealthMajor"));
			Assert.True(CityBuying.LeftToItsMakers("LinenThread"));
			Assert.False(CityBuying.LeftToItsMakers("Flax"));
			Assert.False(CityBuying.LeftToItsMakers("Cloudberry"));
			Assert.False(CityBuying.LeftToItsMakers("LoxMeat"));
			Assert.False(CityBuying.LeftToItsMakers("Stone"));
		}

		/// <summary>
		/// Checks that a city low on food still buys the meals it lacks from players, lox meat pies never among them, and
		/// that a trader still gives it their pies
		/// </summary>
		[Fact]
		public void StillGetsMealsWhileLow()
		{
			Assert.Equal(new[] { "Bread", "CookedLoxMeat", "OnionSoup" }, CityBuying.Foods);
			Assert.False(CityBuying.BuysWhileLow(CityFood.LoxPie, false));
			Assert.False(CityBuying.BuysWhileLow(CityFood.LoxPie, true));
			Assert.Equal(new List<string> { CityFood.LoxPie }, CityBuying.Gifts(new Dictionary<string, int> { { CityFood.LoxPie, 10 } }, (string prefab) => true));
		}

		/// <summary>
		/// Checks that a trader gives all the food they have, but not what the city's cooks make its meals from, what isn't
		/// food or what they've run out of
		/// </summary>
		[Fact]
		public void TradersGiveAllTheirFood()
		{
			Dictionary<string, int> stock = new Dictionary<string, int>
			{
				{ "Bread", 40 },
				{ "Barley", 20 },
				{ "Onion", 50 },
				{ "Cloudberry", 1 },
				{ "CookedLoxMeat", 0 },
				{ "Wood", 100 },
				{ "Sausages", 20 }
			};
			Assert.Equal(new List<string> { "Bread", "Cloudberry", "Sausages" }, CityBuying.Gifts(stock, (string prefab) => prefab != "Wood" && prefab != "Barley"));
			Assert.Empty(CityBuying.Gifts(new Dictionary<string, int>(), (string prefab) => true));
		}

		/// <summary>
		/// Checks that a harbor low on food buys its own meals from players and what its cooks use from traders, who give it
		/// the rest of their food, and that its cooks' food is left to them
		/// </summary>
		[Fact]
		public void HarborBuysItsOwnFood()
		{
			Assert.Equal(CityFood.MistlandsDiet, CityBuying.FoodsOf(CityKind.Mistlands));
			Assert.Same(CityBuying.Foods, CityBuying.FoodsOf(CityKind.Plains));
			foreach (string raw in new[] { CityFood.SeekerMeat, CityFood.HareMeat, CityFood.RawFish, "Barley", MistlandsSupplies.Carrot })
			{
				Assert.True(CityBuying.BuysWhileLow(raw, true, CityKind.Mistlands), raw);
				Assert.True(CityBuying.BuysWhileLow(raw, false, CityKind.Mistlands), raw);
			}
			Assert.False(CityBuying.BuysWhileLow("Onion", true, CityKind.Mistlands));
			Assert.False(CityBuying.BuysWhileLow(CityFood.SeekerMeat, true));
			Dictionary<string, int> stock = new Dictionary<string, int> { { CityFood.HareMeat, 10 }, { CityFood.CookedHareMeat, 20 }, { "Onion", 5 } };
			Assert.Equal(new List<string> { CityFood.CookedHareMeat, "Onion" }, CityBuying.Gifts(stock, (string prefab) => true, CityKind.Mistlands));
			foreach (string made in new[] { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish, CityFood.MisthareSupreme, CityFood.Porridge })
			{
				Assert.True(CityBuying.LeftToItsMakers(made), made);
			}
		}
	}
}
