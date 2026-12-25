using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the deal a city's Merchant strikes with a Dvergr envoy (see CityEnvoyTrade)
	/// </summary>
	public class CityEnvoyTradeTests
	{
		/// <summary>
		/// Checks that the Dvergr bring 500-1000 coins, in tens
		/// </summary>
		[Fact]
		public void BringsFiveHundredToAThousandCoins()
		{
			Assert.Equal(500, CityEnvoyTrade.Budget(0f));
			Assert.Equal(1000, CityEnvoyTrade.Budget(1f));
			Assert.Equal(750, CityEnvoyTrade.Budget(0.5f));
			Assert.Equal(0, CityEnvoyTrade.Budget(0.123f) % 10);
		}

		/// <summary>
		/// Checks that the city's excess is what's past half its chests, and the resources' and tar's as CityExcess has it
		/// </summary>
		[Fact]
		public void SellsWhatsPastHalfItsChests()
		{
			Assert.Equal(0, CityEnvoyTrade.Excess("OnionSoup", 100, 240, 10, false, 0));
			Assert.Equal(30, CityEnvoyTrade.Excess("OnionSoup", 150, 240, 10, false, 0));
			Assert.Equal(50, CityEnvoyTrade.Excess("LoxPelt", 50, 0, 50, false, 0));
			Assert.Equal(100, CityEnvoyTrade.Excess("Wood", 2300, 2200, 50, false, 0));
			Assert.Equal(400, CityEnvoyTrade.Excess("Stone", 1000, 1200, 50, false, 0));
			Assert.Equal(100, CityEnvoyTrade.Excess(CityExcess.TarPrefab, CityExcess.TarKept + 100, 400, 50, false, 0));
		}

		/// <summary>
		/// Checks that the city sells none of its meals while it's low on food, and its crops and the rest as usual
		/// </summary>
		[Fact]
		public void KeepsMealsWhileLow()
		{
			Assert.Equal(0, CityEnvoyTrade.Excess("OnionSoup", 150, 240, 10, true, 0));
			Assert.Equal(0, CityEnvoyTrade.Excess("Bread", 150, 240, 10, true, 0));
			Assert.Equal(300, CityEnvoyTrade.Excess("Barley", 500, 400, 50, true, 0));
			Assert.Equal(200, CityEnvoyTrade.Excess("Onion", 500, 400, 50, true, 300));
			Assert.Equal(50, CityEnvoyTrade.Excess("LoxPelt", 50, 0, 50, true, 0));
		}

		/// <summary>
		/// Checks that the meads the Dvergr buy are those counted and taken from the Brewery's chest alone
		/// </summary>
		[Fact]
		public void BuysOnlyTheBrewerysMeads()
		{
			List<string> meads = new List<string>();
			foreach (CityEnvoyTrade.Ware ware in CityEnvoyTrade.Bought)
			{
				if (ware.Prefab.StartsWith("Mead"))
				{
					meads.Add(ware.Prefab);
				}
			}
			Assert.Equal(CityExcess.MeadsSold, meads);
		}

		/// <summary>
		/// Checks that the Dvergr buy the same food as a wandering trader in a city, at its prices, and that the city
		/// sells it to them by the same rule
		/// </summary>
		[Fact]
		public void BuysTheTradersFood()
		{
			foreach (string food in TraderStock.CityFoodBought)
			{
				CityEnvoyTrade.Ware ware = System.Array.Find(CityEnvoyTrade.Bought, (CityEnvoyTrade.Ware bought) => bought.Prefab == food);
				Assert.Equal(food, ware.Prefab);
				Assert.Equal((int)TraderStock.CityFoodLine(food).Price, ware.Price);
				Assert.Equal(CityTraderDeal.FoodSale(food, 300, 480, 100, false, 1), CityEnvoyTrade.Excess(food, 300, 480, 50, false, 100));
				Assert.Equal(CityTraderDeal.FoodSale(food, 300, 480, 100, true, 1), CityEnvoyTrade.Excess(food, 300, 480, 50, true, 100));
			}
			Assert.Equal(0, CityEnvoyTrade.Excess("Onion", 100, 0, 50, false, 0));
		}

		/// <summary>
		/// Checks that the city keeps what its fields hold back to plant with when that's more than half its chests, and
		/// half its chests when that's more
		/// </summary>
		[Fact]
		public void KeepsTheFieldsReserve()
		{
			Assert.Equal(56, CityEnvoyTrade.Excess("Barley", 1500, 2000, 100, false, 1444));
			Assert.Equal(0, CityEnvoyTrade.Excess("Barley", 1400, 2000, 100, false, 1444));
			Assert.Equal(500, CityEnvoyTrade.Excess("Flax", 1500, 2000, 100, false, 100));
		}

		/// <summary>
		/// Checks that the Dvergr buy in order as far as their coins go, and only whole items
		/// </summary>
		[Fact]
		public void BuysAsFarAsTheirCoinsGo()
		{
			Dictionary<string, int> excess = new Dictionary<string, int> { { "Wood", 300 }, { "OnionSoup", 20 }, { "LoxPelt", 100 } };
			List<KeyValuePair<string, int>> sales = CityEnvoyTrade.Sales(excess, 500);
			Assert.Equal(new KeyValuePair<string, int>("Wood", 300), sales[0]);
			Assert.Equal(new KeyValuePair<string, int>("OnionSoup", 11), sales[1]);
			Assert.Equal(2, sales.Count);
			Assert.True(CityEnvoyTrade.Worth(sales, CityEnvoyTrade.Bought) <= 500);
			Assert.Empty(CityEnvoyTrade.Sales(new Dictionary<string, int>(), 1000));
		}

		/// <summary>
		/// Checks that the city buys arrows first, up to 2 stacks of each and what the Dvergr brought, as far as its
		/// coins go
		/// </summary>
		[Fact]
		public void BuysUpToTwoStacks()
		{
			Dictionary<string, int> stacks = new Dictionary<string, int> { { "ArrowCarapace", 100 }, { "MisthareSupreme", 10 }, { "HoneyGlazedChicken", 10 }, { "MeatPlatter", 10 }, { CityEnvoyTrade.MarblePrefab, 50 }, { CityEnvoyTrade.YggdrasilPrefab, 50 } };
			Dictionary<string, int> held = new Dictionary<string, int> { { "ArrowCarapace", 150 }, { "MisthareSupreme", 20 }, { CityEnvoyTrade.MarblePrefab, 80 } };
			List<KeyValuePair<string, int>> purchases = CityEnvoyTrade.Purchases(held, stacks, 10000, 0, false);
			Assert.Equal(new KeyValuePair<string, int>("ArrowCarapace", 50), purchases[0]);
			Assert.DoesNotContain(purchases, (KeyValuePair<string, int> item) => item.Key == "MisthareSupreme");
			Assert.Contains(new KeyValuePair<string, int>(CityEnvoyTrade.MarblePrefab, 20), purchases);
			Assert.Contains(new KeyValuePair<string, int>(CityEnvoyTrade.YggdrasilPrefab, 100), purchases);
			// 96 coins of arrows leave 4 for one Yggdrasil wood, the only ware left they pay for
			List<KeyValuePair<string, int>> poor = CityEnvoyTrade.Purchases(new Dictionary<string, int>(), stacks, 100, 0, false);
			Assert.Equal(new KeyValuePair<string, int>("ArrowCarapace", 12), poor[0]);
			Assert.Equal(new KeyValuePair<string, int>(CityEnvoyTrade.YggdrasilPrefab, 1), poor[1]);
			Assert.Equal(2, poor.Count);
		}

		/// <summary>
		/// Checks that the city buys the Dvergr's arrows, marble and wood only with the coins past those it keeps back for
		/// food, and their foods with any of its coins
		/// </summary>
		[Fact]
		public void KeepsCoinsBackForFood()
		{
			Dictionary<string, int> stacks = new Dictionary<string, int> { { "ArrowCarapace", 100 }, { "MisthareSupreme", 10 }, { "HoneyGlazedChicken", 10 }, { "MeatPlatter", 10 }, { CityEnvoyTrade.MarblePrefab, 50 }, { CityEnvoyTrade.YggdrasilPrefab, 50 } };
			// 59 coins, as the city held on day 14 of Plains-19, buy no arrows but one Misthare Supreme
			List<KeyValuePair<string, int>> poor = CityEnvoyTrade.Purchases(new Dictionary<string, int>(), stacks, 59, CityBuying.CoinReserve, false);
			Assert.Single(poor);
			Assert.Equal(new KeyValuePair<string, int>("MisthareSupreme", 1), poor[0]);
			// 580 coins leave 80 past the reserve for 10 arrows, then the foods may spend into it
			List<KeyValuePair<string, int>> some = CityEnvoyTrade.Purchases(new Dictionary<string, int>(), stacks, 580, CityBuying.CoinReserve, false);
			Assert.Equal(new KeyValuePair<string, int>("ArrowCarapace", 10), some[0]);
			Assert.Equal(new KeyValuePair<string, int>("MisthareSupreme", 10), some[1]);
			Assert.Equal(new KeyValuePair<string, int>("HoneyGlazedChicken", 2), some[2]);
			Assert.Equal(3, some.Count);
		}

		/// <summary>
		/// Checks that while the city is low on food, the Dvergr give it all the foods they brought and it buys nothing,
		/// and otherwise they give nothing
		/// </summary>
		[Fact]
		public void GiveFoodWhileLow()
		{
			Dictionary<string, int> stacks = new Dictionary<string, int> { { "ArrowCarapace", 100 }, { "MisthareSupreme", 10 }, { "HoneyGlazedChicken", 10 }, { "MeatPlatter", 10 }, { CityEnvoyTrade.MarblePrefab, 50 }, { CityEnvoyTrade.YggdrasilPrefab, 50 } };
			List<KeyValuePair<string, int>> given = CityEnvoyTrade.Donations(true);
			Assert.Equal(3, given.Count);
			Assert.Contains(new KeyValuePair<string, int>("MisthareSupreme", 10), given);
			Assert.Contains(new KeyValuePair<string, int>("HoneyGlazedChicken", 10), given);
			Assert.Contains(new KeyValuePair<string, int>("MeatPlatter", 10), given);
			Assert.Empty(CityEnvoyTrade.Donations(false));
			Assert.Empty(CityEnvoyTrade.Purchases(new Dictionary<string, int>(), stacks, 10000, CityBuying.CoinReserve, true));
		}

		/// <summary>
		/// Checks that PC vikings keep up the Dvergr foods, and NPC vikings don't
		/// </summary>
		[Fact]
		public void PCVikingsEatTheDvergrFoods()
		{
			Assert.True(CityFood.InDiet("MeatPlatter", false, CityFood.Diet.Deer));
			Assert.False(CityFood.InDiet("MeatPlatter", true, CityFood.Diet.Deer));
			Assert.True(CityFood.CityMeal("HoneyGlazedChicken", CityFood.Diet.Deer));
			CityChests.Kept[] tavern = CityChests.RoleFrom(CityChests.RoleName(CityDesigns.TavernName, 0));
			CityChests.Kept kept = CityChests.KeptBy(tavern, new CityChests.Facts { Prefab = "MisthareSupreme", MaxStack = 10 });
			Assert.NotNull(kept);
			Assert.Equal(CityChests.DvergrFoodKept, CityChests.Limit(tavern, kept, 24, 10));
		}
	}
}
