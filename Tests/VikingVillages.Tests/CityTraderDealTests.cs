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
