using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which round a city's Merchant buys what its chests keep in, and how much
	/// </summary>
	public class CityBuyingTests
	{
		/// <summary>
		/// Checks that under 2 stacks is running very low, under a quarter of the chests running low, and that nothing is
		/// bought past half the chests
		/// </summary>
		[Fact]
		public void BuysWhatsRunningLow()
		{
			// Wood, kept a full chest of 24 stacks of 50
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf(99, 1200, 50));
			Assert.Equal(CityBuying.LowRound, CityBuying.RoundOf(100, 1200, 50));
			Assert.Equal(CityBuying.LowRound, CityBuying.RoundOf(299, 1200, 50));
			Assert.Equal(0, CityBuying.RoundOf(300, 1200, 50));
			// Honey, kept 4 stacks of 50, so 2 stacks is already half
			Assert.Equal(CityBuying.ShortRound, CityBuying.RoundOf(50, 200, 50));
			Assert.Equal(0, CityBuying.RoundOf(100, 200, 50));
			Assert.Equal(0, CityBuying.RoundOf(0, 0, 50));
		}

		/// <summary>
		/// Checks that the Merchant buys up to half of what the chests keep
		/// </summary>
		[Fact]
		public void BuysUpToHalfTheChests()
		{
			Assert.Equal(500, CityBuying.Wanted(100, 1200));
			Assert.Equal(0, CityBuying.Wanted(700, 1200));
		}

		/// <summary>
		/// Checks that the city may spend all its coins on food, and on anything else only those past the coins it keeps
		/// back
		/// </summary>
		[Fact]
		public void KeepsCoinsBackForFood()
		{
			Assert.Equal(999, CityBuying.Spendable(999, true));
			Assert.Equal(999 - CityBuying.CoinReserve, CityBuying.Spendable(999, false));
			Assert.Equal(0, CityBuying.Spendable(CityBuying.CoinReserve - 1, false));
			Assert.Equal(0, CityBuying.Spendable(-5, true));
		}

		/// <summary>
		/// Checks that the city's meals, the cloudberries and what its cooks make the meals from feed it, and the rest
		/// doesn't
		/// </summary>
		[Fact]
		public void KnowsWhatFeedsTheCity()
		{
			Assert.True(CityBuying.FeedsCity("Bread"));
			Assert.True(CityBuying.FeedsCity("OnionSoup"));
			Assert.True(CityBuying.FeedsCity("MeatPlatter"));
			Assert.True(CityBuying.FeedsCity("Cloudberry"));
			Assert.True(CityBuying.FeedsCity("Onion"));
			Assert.True(CityBuying.FeedsCity("BarleyFlour"));
			Assert.False(CityBuying.FeedsCity("Wood"));
			Assert.False(CityBuying.FeedsCity("Tar"));
			Assert.False(CityBuying.FeedsCity("ArrowCarapace"));
		}
	}
}
