using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Merchant sells a wandering trader (see CityTraderDeal)
	/// </summary>
	public class CityTraderDealTests
	{
		/// <summary>
		/// Checks that the treasury's 10 of each kept treasure stay, and all of the rest is sold
		/// </summary>
		[Fact]
		public void KeepsTheTreasurysShare()
		{
			Assert.Equal(0, CityTreasury.ToSell("Ruby", 10));
			Assert.Equal(5, CityTreasury.ToSell("Ruby", 15));
			Assert.Equal(0, CityTreasury.ToSell("SilverNecklace", 4));
			Assert.Equal(7, CityTreasury.ToSell("AncientCoin", 7));
			Assert.Equal(3, CityTreasury.ToSell("AncientGemstoneGreen", 3));
		}

		/// <summary>
		/// Checks that a Plains trader buys everything the city counts as loot to sell, and that treasure, excess and
		/// trophies aren't counted as it
		/// </summary>
		[Fact]
		public void KnowsTheLootItSells()
		{
			foreach (string prefab in new[] { "Upgrader0Armor", "Upgrader4Weapon", "SurtlingCore" })
			{
				Assert.True(CityTraderDeal.LootStock(prefab));
				Assert.Contains(TraderStock.CityLinesFor(TraderStock.Plains, false), (TraderStock.Line line) => line.Prefab == prefab);
			}
			Assert.False(CityTraderDeal.LootStock("GoblinTotem"));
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
			Assert.Equal(6, CityTraderDeal.TrophySale("TrophyGoblin", 6, 0));
			Assert.Equal(4, CityTraderDeal.TrophySale("TrophyLox", 5, 1));
			Assert.Equal(0, CityTraderDeal.TrophySale("TrophyLox", 1, 1));
			Assert.Equal(3, CityTraderDeal.TrophySale("TrophyDeer", 5, 0));
			Assert.Equal(2, CityTraderDeal.TrophySale("TrophyDeer", 10, 8));
		}

		/// <summary>
		/// Checks that no boss's trophy is ever sold, and that no trader coming to a city buys one
		/// </summary>
		[Fact]
		public void NeverSellsABossTrophy()
		{
			foreach (string trophy in QuestLoot.BossTrophies)
			{
				Assert.Equal(0, CityTraderDeal.TrophySale(trophy, 20, 0));
				for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
				{
					Assert.DoesNotContain(TraderStock.CityLinesFor(biome, false), (TraderStock.Line line) => line.Prefab == trophy);
				}
			}
		}

		/// <summary>
		/// Checks that all of the goods past what the city keeps are sold, and nothing else
		/// </summary>
		[Fact]
		public void SellsAllItsExcess()
		{
			Assert.Equal(0, CityExcess.Excess("Wood", 2200, 50, 2200));
			Assert.Equal(40, CityExcess.Excess("Wood", 2240, 50, 2200));
			Assert.Equal(80, CityExcess.Excess("Stone", 680, 50, 2200));
			Assert.Equal(0, CityExcess.Excess("TrophyDeer", 40, 20, 2200));
			Assert.Equal(0, CityExcess.Excess("FineWood", 5000, 50, 2200));
		}

		/// <summary>
		/// Checks that fine wood and core wood past half of what their chests keep are sold, as much as the Dvergr envoy
		/// would find in excess, and that plain wood goes by its own rule
		/// </summary>
		[Fact]
		public void SellsWoodPastHalfItsChests()
		{
			Assert.True(CityTraderDeal.WoodStock("FineWood"));
			Assert.True(CityTraderDeal.WoodStock("RoundLog"));
			Assert.False(CityTraderDeal.WoodStock("Wood"));
			foreach (string wood in TraderStock.CityWoodBought)
			{
				Assert.Equal(0, CityTraderDeal.WoodSale(wood, 650, 1300, 50));
				Assert.Equal(49, CityTraderDeal.WoodSale(wood, 699, 1300, 50));
				Assert.Equal(CityEnvoyTrade.Excess(wood, 780, 1300, 50, true, 0), CityTraderDeal.WoodSale(wood, 780, 1300, 50));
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
		/// Checks that food past half its chests, or past the fields' reserve when that's more, is sold
		/// </summary>
		[Fact]
		public void SellsFoodPastHalfItsChests()
		{
			Assert.Equal(0, CityTraderDeal.FoodSale("Bread", 240, 480, 0, false));
			Assert.Equal(60, CityTraderDeal.FoodSale("Bread", 300, 480, 0, false));
			Assert.Equal(65, CityTraderDeal.FoodSale("Barley", 305, 480, 200, false));
			Assert.Equal(10, CityTraderDeal.FoodSale("Barley", 300, 480, 290, false));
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
			Assert.Equal(0, CityTraderDeal.FoodSale(meal, 480, 480, 0, true));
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
				Assert.Equal(0, CityTraderDeal.FoodSale(crop, 240, 480, 0, foodLow));
				Assert.Equal(65, CityTraderDeal.FoodSale(crop, 305, 480, 200, foodLow));
				Assert.Equal(10, CityTraderDeal.FoodSale(crop, 300, 480, 290, foodLow));
				Assert.Equal(0, CityTraderDeal.FoodSale(crop, 100, 0, 0, foodLow));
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
				int sold = CityTraderDeal.FoodSale("Barley", held, capacity, reserve, true);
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
		/// Checks that a trader buys at most 4 stacks of an item a visit, counting what earlier deals sold, and any number
		/// up to it that pays at least a coin
		/// </summary>
		/// <param name="count">How many the city would sell</param>
		/// <param name="bought">How many the trader has bought this visit</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="set">How many make a set</param>
		/// <param name="price">What a set pays</param>
		/// <param name="expected">How many it sells</param>
		[Theory]
		[InlineData(1800, 0, 100, 20, 60, 400)]
		[InlineData(37, 0, 100, 20, 60, 37)]
		[InlineData(1, 0, 100, 20, 60, 1)]
		[InlineData(1800, 390, 100, 20, 60, 10)]
		[InlineData(1800, 400, 100, 20, 60, 0)]
		[InlineData(50, 500, 100, 20, 60, 0)]
		[InlineData(5, 0, 1, 1, 60, 4)]
		[InlineData(0, 0, 50, 50, 60, 0)]
		[InlineData(-5, 0, 50, 50, 60, 0)]
		[InlineData(1, 0, 100, 20, 10, 0)]
		[InlineData(3, 0, 100, 20, 10, 3)]
		public void HoldsSalesToTheVisitsMost(int count, int bought, int maxStack, int set, int price, int expected)
		{
			Assert.Equal(expected, CityTraderDeal.VisitSale(count, bought, maxStack, set, price));
		}
	}
}
