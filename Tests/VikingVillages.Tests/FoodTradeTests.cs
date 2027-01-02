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
		/// Checks that a village trading for food goes for enough to have six foods for each viking, and none once it has
		/// them
		/// </summary>
		[Theory]
		[InlineData(26, 9, 28)]
		[InlineData(0, 10, 60)]
		[InlineData(60, 10, 0)]
		[InlineData(90, 10, 0)]
		public void ATripStocksSixFoodsEach(int food, int vikings, int wanted)
		{
			Assert.Equal(wanted, FoodTrade.FoodWanted(food, vikings));
		}

		/// <summary>
		/// Checks that a village's trip to trade for food is worth it from 10 foods on, whatever they are
		/// </summary>
		[Fact]
		public void ATripIsWorthItFromTenFoods()
		{
			Assert.False(FoodTrade.WorthTrip(new List<KeyValuePair<string, int>>()));
			Assert.False(FoodTrade.WorthTrip(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 5), new KeyValuePair<string, int>("Carrot", 4) }));
			Assert.True(FoodTrade.WorthTrip(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 5), new KeyValuePair<string, int>("Carrot", 5) }));
		}

		/// <summary>
		/// Checks that food is shared out evenly among its kinds, the first getting what doesn't share evenly, however
		/// much there is
		/// </summary>
		[Fact]
		public void FoodIsSharedOutEvenly()
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(basket, new List<string> { "A", "B", "C" }, 7);
			Assert.Equal(new List<int> { 3, 2, 2 }, basket.Select((KeyValuePair<string, int> entry) => entry.Value).ToList());
			List<KeyValuePair<string, int>> big = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(big, new List<string> { "A" }, 40);
			Assert.Equal(40, big.Single().Value);
			List<KeyValuePair<string, int>> none = new List<KeyValuePair<string, int>>();
			FoodTrade.Share(none, new List<string>(), 5);
			Assert.Empty(none);
		}

		/// <summary>
		/// Checks that a purse too small for everything buys the same share of each kind, that a big one buys it all, and
		/// that what's left buys more of what it still pays for
		/// </summary>
		[Fact]
		public void ASmallPurseBuysSomeOfEachKind()
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 10), new KeyValuePair<string, int>("Carrot", 10) };
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Meal", 5), new KeyValuePair<string, int>("Carrot", 5) }, FoodTrade.PaidEvenly(basket, 60, Price));
			Assert.Equal(basket, FoodTrade.PaidEvenly(basket, 1000, Price));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Carrot", 4) }, FoodTrade.PaidEvenly(basket, 9, Price));
			Assert.Empty(FoodTrade.PaidEvenly(basket, 1, Price));
			Assert.Empty(FoodTrade.PaidEvenly(basket, -5, Price));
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
		/// Checks that a village keeps a few wolf fangs and trophies for its gear rather than a full stack, and a full
		/// stack of anything else, and sells the dearest of the rest first
		/// </summary>
		[Fact]
		public void VillagesSellTheSpoilsOfWolfHunts()
		{
			Assert.Equal(20, FoodTrade.KeptOf("WolfFang", 50));
			Assert.Equal(5, FoodTrade.KeptOf("TrophyWolf", 20));
			Assert.Equal(50, FoodTrade.KeptOf("WolfPelt", 50));
			Dictionary<string, int> held = new Dictionary<string, int> { { "WolfFang", 74 }, { "TrophyWolf", 14 } };
			Dictionary<string, int> kept = held.Keys.ToDictionary((string item) => item, (string item) => FoodTrade.KeptOf(item, 50));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("TrophyWolf", 9), new KeyValuePair<string, int>("WolfFang", 54) }, FoodTrade.Spare(held, kept, 1000));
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

		/// <summary>
		/// Checks that a city buys the barley it's short of what its fields hold back, less what its quests are bringing
		/// home, up to what its coins pay for at 2 coins each
		/// </summary>
		/// <param name="held">The barley it has</param>
		/// <param name="reserve">The barley its fields hold back</param>
		/// <param name="coming">The barley its quests are bringing home</param>
		/// <param name="coins">Its coins</param>
		/// <param name="expected">How much it buys</param>
		[Theory]
		[InlineData(500, 1000, 0, 10000, 500)]
		[InlineData(500, 1000, 200, 10000, 300)]
		[InlineData(500, 800, 0, 400, 200)]
		[InlineData(0, 2000, 0, 10000, 2000)]
		public void CitiesBuyTheBarleyTheirFieldsAreShort(int held, int reserve, int coming, int coins, int expected)
		{
			Assert.Equal(expected, FoodTrade.BarleyToBuy(held, reserve, coming, coins));
		}

		/// <summary>
		/// Checks that a city buys no barley when it's short of less than a stack, or its coins pay for less than one
		/// </summary>
		[Fact]
		public void CitiesBuyNoBarleyNotWorthATrip()
		{
			Assert.Equal(0, FoodTrade.BarleyToBuy(980, 1000, 0, 10000));
			Assert.Equal(0, FoodTrade.BarleyToBuy(500, 1000, 480, 10000));
			Assert.Equal(0, FoodTrade.BarleyToBuy(1200, 1000, 0, 10000));
			Assert.Equal(0, FoodTrade.BarleyToBuy(0, 1000, 0, 99));
			Assert.Equal(0, FoodTrade.BarleyToBuy(0, 1000, 0, -5));
			Assert.Equal(FoodTrade.BarleyLeast, FoodTrade.BarleyToBuy(0, 1000, 0, FoodTrade.BarleyLeast * FoodTrade.GoodsPrice(FoodTrade.Barley)));
		}

		/// <summary>
		/// Checks that the barley a city buys is shared among those going evenly, then what one can't carry to those who
		/// can, by weight and by free slots, buying no more than they can carry between them
		/// </summary>
		[Fact]
		public void BarleyIsSharedByWhatEachCanCarry()
		{
			List<CarrySpace> roomy = new List<CarrySpace> { new CarrySpace { WeightRoom = 200f, FreeSlots = 20 }, new CarrySpace { WeightRoom = 200f, FreeSlots = 20 } };
			Assert.Equal(new List<int> { 151, 150 }, FoodTrade.BarleyShares(301, roomy, 0.5f, 50));
			Assert.Equal(new List<int> { 400, 400 }, FoodTrade.BarleyShares(2000, roomy, 0.5f, 50));
			List<CarrySpace> uneven = new List<CarrySpace> { new CarrySpace { WeightRoom = 50f, FreeSlots = 20 }, new CarrySpace { WeightRoom = 300f, FreeSlots = 20 } };
			Assert.Equal(new List<int> { 100, 500 }, FoodTrade.BarleyShares(600, uneven, 0.5f, 50));
			List<CarrySpace> fewSlots = new List<CarrySpace> { new CarrySpace { WeightRoom = 300f, FreeSlots = 2 }, new CarrySpace { WeightRoom = 300f, FreeSlots = 20 } };
			Assert.Equal(new List<int> { 100, 600 }, FoodTrade.BarleyShares(1000, fewSlots, 0.5f, 50));
			List<CarrySpace> full = new List<CarrySpace> { new CarrySpace { WeightRoom = 0f, FreeSlots = 20 }, new CarrySpace { WeightRoom = -5f, FreeSlots = 0 } };
			Assert.Equal(new List<int> { 0, 0 }, FoodTrade.BarleyShares(500, full, 0.5f, 50));
			Assert.Empty(FoodTrade.BarleyShares(500, new List<CarrySpace>(), 0.5f, 50));
		}

		/// <summary>
		/// Checks that trading for food goes to villages of the village's own biome and easier ones, never a harder one,
		/// and buying barley and a harbor's supplies only to the Plains
		/// </summary>
		[Fact]
		public void FoodIsTradedForInEasierBiomesToo()
		{
			Assert.True(FoodTrade.SellsIn(QuestKind.TradeFood, ResourceBook.Mountain, ResourceBook.Mountain));
			Assert.True(FoodTrade.SellsIn(QuestKind.TradeFood, ResourceBook.BlackForest, ResourceBook.Mountain));
			Assert.True(FoodTrade.SellsIn(QuestKind.TradeFood, ResourceBook.Meadows, ResourceBook.Mountain));
			Assert.False(FoodTrade.SellsIn(QuestKind.TradeFood, ResourceBook.Plains, ResourceBook.Mountain));
			Assert.False(FoodTrade.SellsIn(QuestKind.TradeFood, -1, ResourceBook.Mountain));
			Assert.True(FoodTrade.SellsIn(QuestKind.BuyBarley, ResourceBook.Plains, ResourceBook.Mistlands));
			Assert.False(FoodTrade.SellsIn(QuestKind.BuyBarley, ResourceBook.Meadows, ResourceBook.Mistlands));
			Assert.False(FoodTrade.SellsIn(QuestKind.BuySupplies, ResourceBook.Meadows, ResourceBook.Mistlands));
		}

		/// <summary>
		/// Checks that a village without fields sells no food, but for a Meadows village with pens
		/// </summary>
		[Fact]
		public void OnlyVillagesThatGrowFoodSellIt()
		{
			Assert.True(FoodTrade.HasFoodToSell(QuestKind.TradeFood, ResourceBook.Mountain, true, false));
			Assert.False(FoodTrade.HasFoodToSell(QuestKind.TradeFood, ResourceBook.Mountain, false, true));
			Assert.True(FoodTrade.HasFoodToSell(QuestKind.TradeFood, ResourceBook.Meadows, false, true));
			Assert.False(FoodTrade.HasFoodToSell(QuestKind.TradeFood, ResourceBook.Meadows, false, false));
			Assert.False(FoodTrade.HasFoodToSell(QuestKind.BuyBarley, ResourceBook.Plains, false, true));
		}

		/// <summary>
		/// Checks that buying barley is a trade at a Plains village, paid for there like trading for food, and that
		/// trading for food goes no harder than the village's own biome, by the biome its road goes to once it's known
		/// </summary>
		[Fact]
		public void BuyingBarleyIsATradeAtAPlainsVillage()
		{
			Assert.True(ResourceBook.IsTrade(QuestKind.BuyBarley));
			Assert.False(ResourceBook.IsPurchase(QuestKind.BuyBarley));
			Assert.True(ResourceBook.TradesAtVillage(QuestKind.BuyBarley));
			Assert.True(ResourceBook.BuysAtVillage(QuestKind.BuyBarley));
			Assert.True(ResourceBook.BuysAtVillage(QuestKind.TradeFood));
			Assert.False(ResourceBook.BuysAtVillage(QuestKind.SellExcess));
			Assert.True(NPCQuests.Allows(QuestKind.BuyBarley));
			Assert.Equal(ResourceBook.Plains, FoodTrade.TradeBiome(QuestKind.BuyBarley, ResourceBook.Mistlands));
			Assert.Equal(ResourceBook.Swamp, FoodTrade.TradeBiome(QuestKind.TradeFood, ResourceBook.Swamp));
			Assert.Equal(ResourceBook.Meadows, QuestGame.QuestBiomeOf(QuestKind.TradeFood, "", ResourceBook.Swamp, ResourceBook.Meadows, ResourceBook.Meadows));
			Assert.Equal(ResourceBook.Swamp, QuestGame.QuestBiomeOf(QuestKind.TradeFood, "", ResourceBook.Swamp, -1, ResourceBook.Meadows));
			Assert.False(VillageQuests.IsFoodQuest(QuestKind.BuyBarley, ""));
		}
	}
}
