using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a number of a wandering merchant's ware costs or pays (see TraderAmounts)
	/// </summary>
	public class TraderAmountsTests
	{
		/// <summary>
		/// Checks that buying rounds up, selling rounds down, and a whole set costs its price both ways
		/// </summary>
		[Fact]
		public void SharesTheSetsPrice()
		{
			Assert.Equal(150, TraderAmounts.BuyCost(50, 150, 50));
			Assert.Equal(150, TraderAmounts.SalePay(50, 150, 50));
			Assert.Equal(3, TraderAmounts.BuyCost(50, 150, 1));
			Assert.Equal(3, TraderAmounts.SalePay(50, 150, 1));
			// Fishing bait, half a coin each
			Assert.Equal(1, TraderAmounts.BuyCost(20, 10, 1));
			Assert.Equal(0, TraderAmounts.SalePay(20, 10, 1));
			Assert.Equal(2, TraderAmounts.BuyCost(20, 10, 3));
			Assert.Equal(1, TraderAmounts.SalePay(20, 10, 3));
			Assert.Equal(0, TraderAmounts.BuyCost(20, 10, 0));
		}

		/// <summary>
		/// Checks that buying one at a time and selling them back never makes coins
		/// </summary>
		[Fact]
		public void OneAtATimeMakesNothing()
		{
			int paid = 0;
			int got = 0;
			for (int i = 0; i < 20; i++)
			{
				paid += TraderAmounts.BuyCost(20, 10, 1);
				got += TraderAmounts.SalePay(20, 10, 1);
			}
			Assert.True(got <= paid);
		}

		/// <summary>
		/// Checks the most a number of coins buys - none of what has no price limit by coins
		/// </summary>
		[Fact]
		public void CountsWhatCoinsBuy()
		{
			Assert.Equal(33, TraderAmounts.MostAffordable(50, 150, 100));
			Assert.Equal(0, TraderAmounts.MostAffordable(50, 150, 2));
			Assert.Equal(200, TraderAmounts.MostAffordable(20, 10, 100));
			Assert.Equal(1, TraderAmounts.MostAffordable(1, 620, 620));
			Assert.Equal(int.MaxValue, TraderAmounts.MostAffordable(1, 0, 0));
			Assert.True(TraderAmounts.BuyCost(50, 150, TraderAmounts.MostAffordable(50, 150, 100)) <= 100);
		}

		/// <summary>
		/// Checks the fewest worth selling - one of what pays a coin or more each, and enough to pay one otherwise
		/// </summary>
		[Fact]
		public void SellsAtLeastACoinsWorth()
		{
			Assert.Equal(1, TraderAmounts.LeastSale(50, 150));
			Assert.Equal(1, TraderAmounts.LeastSale(1, 40));
			Assert.Equal(2, TraderAmounts.LeastSale(20, 10));
			Assert.Equal(3, TraderAmounts.LeastSale(5, 2));
			Assert.Equal(1, TraderAmounts.SalePay(5, 2, TraderAmounts.LeastSale(5, 2)));
		}

		/// <summary>
		/// Checks what one costs as it's shown - whole, or with up to two decimals
		/// </summary>
		[Fact]
		public void ShowsWhatOneCosts()
		{
			Assert.Equal("3", TraderAmounts.Each(50, 150));
			Assert.Equal("0.5", TraderAmounts.Each(20, 10));
			Assert.Equal("0.33", TraderAmounts.Each(3, 1));
			Assert.Equal("620", TraderAmounts.Each(1, 620));
		}

		/// <summary>
		/// Checks that a city's shop buys as many as the city wants, its coins pay for and its Merchant can carry,
		/// whichever is fewest
		/// </summary>
		[Fact]
		public void AShopBuysWhatItWantsAndCanPayFor()
		{
			Assert.Equal(120, TraderAmounts.ShopWanted(120, 10000, 50, 50, 1000));
			Assert.Equal(75, TraderAmounts.ShopWanted(120, 75, 50, 50, 1000));
			Assert.Equal(40, TraderAmounts.ShopWanted(120, 10000, 50, 50, 40));
			Assert.Equal(0, TraderAmounts.ShopWanted(120, 0, 50, 50, 1000));
			Assert.Equal(7, TraderAmounts.ShopWanted(10, 15, 1, 2, 100));
			Assert.Equal(10, TraderAmounts.ShopWanted(10, 0, 1, 0, 100));
		}
	}
}
