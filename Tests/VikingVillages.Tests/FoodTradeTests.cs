using System.Collections.Generic;
using System.Linq;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests trading for food at another village - what the food and goods cost, what a purse buys, how the food is
	/// shared out and which goods a village spares
	/// </summary>
	public class FoodTradeTests
	{
		/// <summary>
		/// What things cost in the tests - 10 coins a meal, 2 an ingredient
		/// </summary>
		/// <param name="item">The thing's prefab name</param>
		/// <returns>The coins</returns>
		private static int Price(string item)
		{
			return((item == "Meal") ? 10 : 2);
		}

		/// <summary>
		/// Checks that a purse buys what it went for in order, as much of each as is left to pay for, and brings home the
		/// coins left over
		/// </summary>
		[Fact]
		public void APurseBuysInOrder()
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 3), new KeyValuePair<string, int>("Carrot", 5) };
			List<KeyValuePair<string, int>> bought = FoodTrade.Buy(basket, 35, Price, out bool spends);
			Assert.True(spends);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 3), new KeyValuePair<string, int>("Carrot", 2), new KeyValuePair<string, int>(ResourceBook.Coins, 1) }, bought);
		}

		/// <summary>
		/// Checks that a purse too small for anything buys nothing and spends nothing
		/// </summary>
		[Fact]
		public void ASmallPurseBuysNothing()
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 3) };
			Assert.Empty(FoodTrade.Buy(basket, 9, Price, out bool spends));
			Assert.False(spends);
		}

		/// <summary>
		/// Checks that food is shared out evenly among its kinds, the first getting what doesn't share evenly, and never
		/// more than 10 of one
		/// </summary>
		[Fact]
		public void FoodIsSharedOutEvenly()
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(basket, new List<string> { "A", "B", "C" }, 7);
			Assert.Equal(new List<int> { 3, 2, 2 }, basket.Select((KeyValuePair<string, int> entry) => entry.Value).ToList());
			List<KeyValuePair<string, int>> big = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(big, new List<string> { "A" }, 40);
			Assert.Equal(10, big.Single().Value);
			List<KeyValuePair<string, int>> none = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(none, new List<string>(), 5);
			Assert.Empty(none);
		}

		/// <summary>
		/// Checks that a food costs a coin for every 5 of its health and stamina, and never less than a coin
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="stamina">Its stamina</param>
		/// <param name="expected">The coins</param>
		[Theory]
		[InlineData(30f, 10f, 8)]
		[InlineData(100f, 30f, 26)]
		[InlineData(1f, 1f, 1)]
		public void FoodCostsByWhatItFeeds(float health, float stamina, int expected)
		{
			Assert.Equal(expected, FoodTrade.FoodPrice(health, stamina));
		}

		/// <summary>
		/// Checks that a village only spares what it holds past what it keeps of each good, the dearest first, up to what
		/// it's to pay
		/// </summary>
		[Fact]
		public void VillagesSpareOnlyPastWhatTheyKeep()
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { "Wood", 80 }, { "Iron", 40 }, { "Stone", 20 } };
			Dictionary<string, int> kept = new Dictionary<string, int> { { "Wood", 50 }, { "Iron", 30 }, { "Stone", 50 } };
			List<KeyValuePair<string, int>> spared = FoodTrade.Spare(held, kept, 105);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 10), new KeyValuePair<string, int>("Wood", 5) }, spared);
			Assert.Empty(FoodTrade.Spare(held, kept, 0));
		}

		/// <summary>
		/// Checks that a village keeps the barley and flax its fields hold back to plant with when that's more than a
		/// full stack, sparing only what's past it
		/// </summary>
		[Fact]
		public void VillagesKeepTheFieldsReserve()
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { "Barley", 300 }, { "Flax", 120 } };
			Dictionary<string, int> kept = new Dictionary<string, int> { { "Barley", 280 }, { "Flax", 150 } };
			List<KeyValuePair<string, int>> spared = FoodTrade.Spare(held, kept, 1000);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Barley", 20) }, spared);
		}

		/// <summary>
		/// Checks that goods the village doesn't trade are worth nothing, and the ones it does something
		/// </summary>
		[Fact]
		public void OnlyTradedGoodsHaveAPrice()
		{
			Assert.Equal(0, FoodTrade.GoodsPrice("SurtlingCore"));
			Assert.Equal(0, FoodTrade.GoodsPrice(null));
			Assert.True(FoodTrade.GoodsPrice("Iron") > FoodTrade.GoodsPrice("Wood"));
		}

		/// <summary>
		/// Checks that trading for food is a trade, which an NPC viking goes on with a PC viking, and not a purchase from
		/// Haldor
		/// </summary>
		[Fact]
		public void TradingForFoodIsATrade()
		{
			Assert.True(ResourceBook.IsTrade(QuestKind.TradeFood));
			Assert.False(ResourceBook.IsPurchase(QuestKind.TradeFood));
			Assert.True(NPCQuests.TradesWith(QuestKind.TradeFood));
			Assert.True(NPCQuests.Allows(QuestKind.TradeFood));
		}
	}
}
