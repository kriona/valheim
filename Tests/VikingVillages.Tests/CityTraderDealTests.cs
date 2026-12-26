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
		/// Checks that trophies are sold past the most any one thing takes, or past Eikthyr's 2 deer trophies when that's
		/// more
		/// </summary>
		[Fact]
		public void SellsSpareTrophies()
		{
			Assert.Equal(6, CityTraderDeal.TrophySale("TrophyGoblin", 6, 0, 1));
			Assert.Equal(4, CityTraderDeal.TrophySale("TrophyLox", 5, 1, 1));
			Assert.Equal(0, CityTraderDeal.TrophySale("TrophyLox", 1, 1, 1));
			Assert.Equal(3, CityTraderDeal.TrophySale("TrophyDeer", 5, 0, 1));
			Assert.Equal(0, CityTraderDeal.TrophySale("TrophyDeer", 5, 8, 1));
			Assert.Equal(2, CityTraderDeal.TrophySale("TrophyDeer", 10, 8, 1));
		}

		/// <summary>
		/// Checks that no boss's trophy is ever sold, and that no trader coming to a city buys one
		/// </summary>
		[Fact]
		public void NeverSellsABossTrophy()
		{
			foreach (string trophy in QuestLoot.BossTrophies)
			{
				Assert.Equal(0, CityTraderDeal.TrophySale(trophy, 20, 0, 1));
				for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
				{
					Assert.DoesNotContain(TraderStock.CityLinesFor(biome, false), (TraderStock.Line line) => line.Prefab == trophy);
				}
			}
		}

		/// <summary>
		/// Checks that only the goods past what the city keeps are sold, in whole sets, and nothing else
		/// </summary>
		[Fact]
		public void SellsExcessInWholeSets()
		{
			Assert.Equal(0, CityTraderDeal.ExcessSale("Wood", 2240, 50, 50, 2200));
			Assert.Equal(50, CityTraderDeal.ExcessSale("Wood", 2280, 50, 50, 2200));
			Assert.Equal(50, CityTraderDeal.ExcessSale("Stone", 680, 50, 50, 2200));
			Assert.Equal(0, CityTraderDeal.ExcessSale("TrophyDeer", 40, 20, 1, 2200));
			Assert.Equal(0, CityTraderDeal.ExcessSale("FineWood", 5000, 50, 10, 2200));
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
			Assert.Equal(0, CityTraderDeal.FoodSale("Bread", 240, 480, 0, false, 1));
			Assert.Equal(60, CityTraderDeal.FoodSale("Bread", 300, 480, 0, false, 1));
			Assert.Equal(60, CityTraderDeal.FoodSale("Barley", 305, 480, 200, false, 10));
			Assert.Equal(10, CityTraderDeal.FoodSale("Barley", 300, 480, 290, false, 1));
		}

		/// <summary>
		/// Checks that none of the city's meals are sold while it's low on food
		/// </summary>
		/// <param name="meal">The meal's prefab name</param>
		[Theory]
		[InlineData("OnionSoup")]
		[InlineData("CookedLoxMeat")]
		[InlineData("LoxPie")]
		[InlineData("Bread")]
		public void KeepsMealsWhileLow(string meal)
		{
			Assert.Equal(0, CityTraderDeal.FoodSale(meal, 480, 480, 0, true, 1));
		}

		/// <summary>
		/// Checks that onions and barley sell the same while the city is low on food as when it isn't, and never when no
		/// chest keeps them by name
		/// </summary>
		/// <param name="crop">The crop's prefab name</param>
		[Theory]
		[InlineData("Onion")]
		[InlineData("Barley")]
		public void SellsCropsWhileLow(string crop)
		{
			foreach (bool foodLow in new[] { false, true })
			{
				Assert.Equal(0, CityTraderDeal.FoodSale(crop, 240, 480, 0, foodLow, 1));
				Assert.Equal(60, CityTraderDeal.FoodSale(crop, 305, 480, 200, foodLow, 10));
				Assert.Equal(10, CityTraderDeal.FoodSale(crop, 300, 480, 290, foodLow, 1));
				Assert.Equal(0, CityTraderDeal.FoodSale(crop, 100, 0, 0, foodLow, 1));
			}
		}

		/// <summary>
		/// Checks that however much of a crop the city holds and its fields hold back, what's left after a sale is too much
		/// for the Merchant to buy more of it, and for a quest to go for barley
		/// </summary>
		/// <param name="capacity">How many the chests keep at most</param>
		/// <param name="reserve">How many the fields hold back</param>
		[Theory]
		[InlineData(2400, 0)]
		[InlineData(2400, 1058)]
		[InlineData(2400, 2116)]
		[InlineData(1200, 2116)]
		[InlineData(101, 0)]
		public void NeverBuysBackTheCropsItSells(int capacity, int reserve)
		{
			for (int held = 0; held <= 3000; held += 7)
			{
				int sold = CityTraderDeal.FoodSale("Barley", held, capacity, reserve, true, 1);
				if (sold > 0)
				{
					int left = held - sold;
					Assert.Equal(0, CityBuying.RoundOf("Barley", left, capacity, 50));
					Assert.Equal(0, CityBuying.Wanted(left, capacity));
					Assert.Equal(0, FoodTrade.BarleyToBuy(left, reserve, 0, 10000));
				}
			}
		}

		/// <summary>
		/// Checks that a trader buys at most 2 stacks of an item a visit, counting what earlier deals sold, in whole sets
		/// </summary>
		/// <param name="count">How many the city would sell</param>
		/// <param name="bought">How many the trader has bought this visit</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many make a set</param>
		/// <param name="expected">How many it sells</param>
		[Theory]
		[InlineData(1800, 0, 100, 20, 200)]
		[InlineData(40, 0, 100, 20, 40)]
		[InlineData(1800, 160, 100, 20, 40)]
		[InlineData(1800, 190, 100, 20, 0)]
		[InlineData(1800, 200, 100, 20, 0)]
		[InlineData(50, 300, 100, 20, 0)]
		[InlineData(5, 0, 1, 1, 2)]
		[InlineData(0, 0, 50, 50, 0)]
		public void HoldsSalesToTheVisitsMost(int count, int bought, int maxStack, int set, int expected)
		{
			Assert.Equal(expected, CityTraderDeal.VisitSale(count, bought, maxStack, set));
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
