using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Merchant sells a wandering trader (see CityTraderDeal)
	/// </summary>
	public class CityTraderDealTests
	{
		/// <summary>
		/// Checks that the treasury's 10 of each kept treasure stay, and the rest is sold in whole sets
		/// </summary>
		[Fact]
		public void KeepsTheTreasurysShare()
		{
			Assert.Equal(0, CityTraderDeal.TreasureSale("Ruby", 10, 1));
			Assert.Equal(5, CityTraderDeal.TreasureSale("Ruby", 15, 1));
			Assert.Equal(0, CityTraderDeal.TreasureSale("SilverNecklace", 4, 1));
			Assert.Equal(20, CityTraderDeal.TreasureSale("Amber", 33, 4));
		}

		/// <summary>
		/// Checks that treasure the treasury doesn't keep is all sold
		/// </summary>
		[Fact]
		public void SellsOtherTreasureWhole()
		{
			Assert.Equal(7, CityTraderDeal.TreasureSale("AncientCoin", 7, 1));
			Assert.Equal(3, CityTraderDeal.TreasureSale("AncientGemstoneGreen", 3, 1));
		}

		/// <summary>
		/// Checks that idols and fuling totems are all sold, and surtling cores past the 5 the city keeps, in whole sets
		/// </summary>
		[Fact]
		public void SellsIdolsCoresAndTotems()
		{
			Assert.Equal(3, CityTraderDeal.LootSale("Upgrader0Armor", 3, 1));
			Assert.Equal(1, CityTraderDeal.LootSale("Upgrader4Weapon", 1, 1));
			Assert.Equal(4, CityTraderDeal.LootSale("GoblinTotem", 4, 1));
			Assert.Equal(0, CityTraderDeal.LootSale("SurtlingCore", 3, 5));
			Assert.Equal(0, CityTraderDeal.LootSale("SurtlingCore", 9, 5));
			Assert.Equal(10, CityTraderDeal.LootSale("SurtlingCore", 17, 5));
		}

		/// <summary>
		/// Checks that a Plains trader buys everything the city counts as loot to sell, and that treasure, excess and
		/// trophies aren't counted as it
		/// </summary>
		[Fact]
		public void KnowsTheLootItSells()
		{
			foreach (string prefab in new[] { "Upgrader0Armor", "Upgrader4Weapon", "SurtlingCore", "GoblinTotem" })
			{
				Assert.True(CityTraderDeal.LootStock(prefab));
				Assert.Contains(TraderStock.CityLinesFor(TraderStock.Plains, false), (TraderStock.Line line) => line.Prefab == prefab);
			}
			Assert.False(CityTraderDeal.LootStock("Ruby"));
			Assert.False(CityTraderDeal.LootStock("Wood"));
			Assert.False(CityTraderDeal.LootStock("TrophyGoblin"));
		}

		/// <summary>
		/// Checks that only the goods past half a chest are sold, in whole sets, and nothing else
		/// </summary>
		[Fact]
		public void SellsExcessInWholeSets()
		{
			Assert.Equal(0, CityTraderDeal.ExcessSale("Wood", 600, 50, 50));
			Assert.Equal(50, CityTraderDeal.ExcessSale("Wood", 680, 50, 50));
			Assert.Equal(0, CityTraderDeal.ExcessSale("TrophyDeer", 40, 20, 1));
			Assert.Equal(0, CityTraderDeal.ExcessSale("FineWood", 5000, 50, 10));
		}

		/// <summary>
		/// Checks that fine wood and core wood past half of what their chests keep are sold in whole sets, as much as the
		/// Dvergr envoy would find in excess, and that plain wood goes by its own rule
		/// </summary>
		[Fact]
		public void SellsWoodPastHalfItsChests()
		{
			Assert.True(CityTraderDeal.WoodStock("FineWood"));
			Assert.True(CityTraderDeal.WoodStock("RoundLog"));
			Assert.False(CityTraderDeal.WoodStock("Wood"));
			foreach (string wood in TraderStock.CityWoodBought)
			{
				Assert.Equal(0, CityTraderDeal.WoodSale(wood, 650, 1300, 50, 50));
				Assert.Equal(0, CityTraderDeal.WoodSale(wood, 699, 1300, 50, 50));
				Assert.Equal(100, CityTraderDeal.WoodSale(wood, 780, 1300, 50, 50));
				Assert.Equal(CityEnvoyTrade.Excess(wood, 780, 1300, 50, true, 0), CityTraderDeal.WoodSale(wood, 780, 1300, 50, 1));
			}
		}

		/// <summary>
		/// Checks that the meals the city makes, barley and onions count as food the city sells, and nothing else
		/// </summary>
		[Fact]
		public void KnowsTheFoodItSells()
		{
			Assert.True(CityTraderDeal.FoodStock("OnionSoup"));
			Assert.True(CityTraderDeal.FoodStock("Bread"));
			Assert.False(CityTraderDeal.FoodStock("MeatPlatter"));
			Assert.True(CityTraderDeal.FoodStock("Barley"));
			Assert.True(CityTraderDeal.FoodStock("Onion"));
			Assert.False(CityTraderDeal.FoodStock("Wood"));
			Assert.False(CityTraderDeal.FoodStock("Flax"));
		}

		/// <summary>
		/// Checks that food past half its chests, or past the fields' reserve when that's more, is sold in whole sets
		/// </summary>
		[Fact]
		public void SellsFoodPastHalfItsChests()
		{
			Assert.Equal(0, CityTraderDeal.FoodSale(240, 480, 0, false, 1));
			Assert.Equal(60, CityTraderDeal.FoodSale(300, 480, 0, false, 1));
			Assert.Equal(60, CityTraderDeal.FoodSale(305, 480, 200, false, 10));
			Assert.Equal(10, CityTraderDeal.FoodSale(300, 480, 290, false, 1));
		}

		/// <summary>
		/// Checks that no food is sold while the city is low on food, or when no chest keeps it by name
		/// </summary>
		[Fact]
		public void KeepsFoodWhileLowOrUnkept()
		{
			Assert.Equal(0, CityTraderDeal.FoodSale(480, 480, 0, true, 1));
			Assert.Equal(0, CityTraderDeal.FoodSale(100, 0, 0, false, 1));
		}

		/// <summary>
		/// Checks rounding down to whole sets
		/// </summary>
		[Fact]
		public void RoundsDownToWholeSets()
		{
			Assert.Equal(0, CityTraderDeal.WholeSets(-5, 10));
			Assert.Equal(20, CityTraderDeal.WholeSets(29, 10));
			Assert.Equal(7, CityTraderDeal.WholeSets(7, 0));
		}
	}
}
