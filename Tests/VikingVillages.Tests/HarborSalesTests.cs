using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a harbor's Merchants sell a wandering trader besides what every city does (see HarborSales)
	/// </summary>
	public class HarborSalesTests
	{
		/// <summary>
		/// Checks that each find is sold only past what the harbor keeps of it
		/// </summary>
		/// <param name="find">The find's prefab name</param>
		/// <param name="kept">How many the harbor keeps</param>
		[Theory]
		[InlineData("Carapace", 150)]
		[InlineData("Sap", 250)]
		[InlineData("RoyalJelly", 200)]
		[InlineData("Mandible", 20)]
		[InlineData("BlackCore", 15)]
		[InlineData("GiantBloodSack", 50)]
		[InlineData("Hook", 2)]
		public void SellsFindsPastWhatItKeeps(string find, int kept)
		{
			Assert.True(HarborSales.Stock(find));
			Assert.Equal(0, HarborSales.Sale(find, kept, 0, 50, false));
			Assert.Equal(7, HarborSales.Sale(find, kept + 7, 0, 50, false));
			Assert.Equal(7, HarborSales.Sale(find, kept + 7, 0, 50, true));
		}

		/// <summary>
		/// Checks that what the goal has set aside is kept on top of the rest
		/// </summary>
		[Fact]
		public void LeavesWhatTheGoalSetsAside()
		{
			Assert.Equal(60, HarborSales.Sale("Carapace", 250, 40, 50, false));
			Assert.Equal(0, HarborSales.Sale("Carapace", 180, 40, 50, false));
			Assert.Equal(5, HarborSales.Sale("HareMeat", 250, 5, 20, false));
		}

		/// <summary>
		/// Checks that raw meat and fish are sold past half a chest, and never while the harbor is low on food
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		[Theory]
		[InlineData("BugMeat")]
		[InlineData("HareMeat")]
		[InlineData("FishRaw")]
		public void SellsRawFoodPastHalfAChest(string food)
		{
			Assert.True(HarborSales.Stock(food));
			Assert.Equal(0, HarborSales.Sale(food, 240, 0, 20, false));
			Assert.Equal(30, HarborSales.Sale(food, 270, 0, 20, false));
			Assert.Equal(0, HarborSales.Sale(food, 480, 0, 20, true));
		}

		/// <summary>
		/// Checks that anything else is left to the rules every city goes by
		/// </summary>
		[Fact]
		public void LeavesTheRestToTheCitysRules()
		{
			foreach (string prefab in new[] { "Wood", "Onion", "TrophySeeker", "Eitr", "Coins", VikingGear.HookPrefab })
			{
				Assert.False(HarborSales.Stock(prefab));
				Assert.Equal(0, HarborSales.Sale(prefab, 1000, 0, 50, false));
			}
		}

		/// <summary>
		/// Checks that 2 seeker trophies are kept on top of the goal's, or the most any one thing takes when that's more,
		/// and other trophies go by what they're needed for alone
		/// </summary>
		[Fact]
		public void KeepsSeekerTrophies()
		{
			Assert.Equal(2, HarborSales.TrophiesKept("TrophySeeker", 1, 0));
			Assert.Equal(3, HarborSales.TrophiesKept("TrophySeeker", 1, 1));
			Assert.Equal(6, HarborSales.TrophiesKept("TrophySeeker", 6, 0));
			Assert.Equal(0, HarborSales.TrophiesKept("TrophyTick", 0, 0));
			Assert.Equal(1, HarborSales.TrophiesKept("TrophyTick", 1, 5));
		}

		/// <summary>
		/// Checks that a Mistlands trader coming to a harbor buys everything it sells, and a Plains trader coming to a
		/// Plains city none of its finds
		/// </summary>
		[Fact]
		public void MistlandsTradersBuyItAll()
		{
			foreach (string prefab in new[] { "Carapace", "Sap", "RoyalJelly", "Mandible", "BlackCore", "GiantBloodSack", "Hook", "BugMeat", "HareMeat", "FishRaw", "TrophySeeker", "TrophySeekerBrute", "TrophyTick" })
			{
				Assert.Contains(TraderStock.CityLinesFor(TraderStock.Mistlands, false), (TraderStock.Line line) => line.Prefab == prefab);
				Assert.DoesNotContain(TraderStock.CityLinesFor(TraderStock.Plains, false), (TraderStock.Line line) => line.Prefab == prefab);
			}
		}

		/// <summary>
		/// Checks that a Mistlands trader coming to a harbor sells its own biome's goods and only buys the Plains' food
		/// </summary>
		[Fact]
		public void MistlandsTradersSellTheirOwnGoods()
		{
			Assert.False(TraderStock.CityLinesFor(TraderStock.Mistlands, false).Find((TraderStock.Line line) => line.Prefab == "Sap").BuyOnly);
			Assert.True(TraderStock.CityLinesFor(TraderStock.Mistlands, false).Find((TraderStock.Line line) => line.Prefab == "Bread").BuyOnly);
		}
	}
}
