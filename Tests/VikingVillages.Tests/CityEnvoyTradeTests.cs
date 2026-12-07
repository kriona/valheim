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
			Assert.Equal(0, CityEnvoyTrade.Excess("OnionSoup", 100, 240, 10));
			Assert.Equal(30, CityEnvoyTrade.Excess("OnionSoup", 150, 240, 10));
			Assert.Equal(50, CityEnvoyTrade.Excess("LoxPelt", 50, 0, 50));
			Assert.Equal(CityExcess.Excess("Wood", 1000, 50), CityEnvoyTrade.Excess("Wood", 1000, 1200, 50));
			Assert.Equal(100, CityEnvoyTrade.Excess(CityExcess.TarPrefab, CityExcess.TarKept + 100, 400, 50));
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
			List<KeyValuePair<string, int>> purchases = CityEnvoyTrade.Purchases(held, stacks, 10000);
			Assert.Equal(new KeyValuePair<string, int>("ArrowCarapace", 50), purchases[0]);
			Assert.DoesNotContain(purchases, (KeyValuePair<string, int> item) => item.Key == "MisthareSupreme");
			Assert.Contains(new KeyValuePair<string, int>(CityEnvoyTrade.MarblePrefab, 20), purchases);
			Assert.Contains(new KeyValuePair<string, int>(CityEnvoyTrade.YggdrasilPrefab, 100), purchases);
			// 96 coins of arrows leave 4 for one Yggdrasil wood, the only ware left they pay for
			List<KeyValuePair<string, int>> poor = CityEnvoyTrade.Purchases(new Dictionary<string, int>(), stacks, 100);
			Assert.Equal(new KeyValuePair<string, int>("ArrowCarapace", 12), poor[0]);
			Assert.Equal(new KeyValuePair<string, int>(CityEnvoyTrade.YggdrasilPrefab, 1), poor[1]);
			Assert.Equal(2, poor.Count);
		}

		/// <summary>
		/// Checks that PC vikings keep up the Dvergr foods, and NPC vikings don't
		/// </summary>
		[Fact]
		public void PCVikingsEatTheDvergrFoods()
		{
			Assert.True(CityFood.InDiet("MeatPlatter", false));
			Assert.False(CityFood.InDiet("MeatPlatter", true));
			Assert.True(CityFood.CityMeal("HoneyGlazedChicken"));
			CityChests.Kept[] tavern = CityChests.RoleFrom(CityChests.RoleName(CityDesigns.TavernName, 0));
			CityChests.Kept kept = CityChests.KeptBy(tavern, new CityChests.Facts { Prefab = "MisthareSupreme", MaxStack = 10 });
			Assert.NotNull(kept);
			Assert.Equal(CityChests.DvergrFoodKept, CityChests.Limit(tavern, kept, 24, 10));
		}
	}
}
