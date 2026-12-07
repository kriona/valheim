using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests trading back what a player sold a city's shop, or bought from it, while its window is open (see
	/// ShopReturns)
	/// </summary>
	public class ShopReturnsTests
	{
		/// <summary>
		/// Checks that buying back everything sold costs exactly what the sales paid
		/// </summary>
		[Fact]
		public void BuyingAllBackCostsWhatItPaid()
		{
			ShopReturns sales = new ShopReturns();
			sales.Add("Wood", 30, 7);
			sales.Add("Wood", 20, 5);
			Assert.Equal(50, sales.Count("Wood"));
			Assert.Equal(12, sales.Cost("Wood", 50));
			Assert.Equal(12, sales.Take("Wood", 50));
			Assert.Equal(0, sales.Count("Wood"));
			Assert.Empty(sales.Prefabs());
		}

		/// <summary>
		/// Checks that buying back a few at a time rounds up, so it never costs less than the sales paid, and the last of
		/// them costs exactly what's left
		/// </summary>
		[Fact]
		public void BuyingBackFewAtATimeNeverMakesCoins()
		{
			ShopReturns sales = new ShopReturns();
			sales.Add("Resin", 3, 1);
			Assert.Equal(1, sales.Take("Resin", 1));
			Assert.Equal(0, sales.Take("Resin", 1));
			Assert.Equal(0, sales.Take("Resin", 1));
			sales.Add("Coal", 10, 25);
			int paid = 0;
			for (int i = 0; i < 10; i++)
			{
				paid += sales.Take("Coal", 1);
			}
			Assert.Equal(25, paid);
		}

		/// <summary>
		/// Checks that selling back everything bought pays exactly what the buys cost
		/// </summary>
		[Fact]
		public void SellingAllBackPaysWhatItCost()
		{
			ShopReturns buys = new ShopReturns();
			buys.Add("Stone", 30, 9);
			buys.Add("Stone", 20, 6);
			Assert.Equal(15, buys.Refund("Stone", 50));
			Assert.Equal(15, buys.TakeRefund("Stone", 50));
			Assert.Empty(buys.Prefabs());
		}

		/// <summary>
		/// Checks that selling back a few at a time rounds down, so it never pays more than the buys cost, and the last of
		/// them pays exactly what's left
		/// </summary>
		[Fact]
		public void SellingBackFewAtATimeNeverMakesCoins()
		{
			ShopReturns buys = new ShopReturns();
			buys.Add("Resin", 3, 1);
			Assert.Equal(0, buys.TakeRefund("Resin", 1));
			Assert.Equal(0, buys.TakeRefund("Resin", 1));
			Assert.Equal(1, buys.TakeRefund("Resin", 1));
			buys.Add("Coal", 10, 25);
			int got = 0;
			for (int i = 0; i < 10; i++)
			{
				got += buys.TakeRefund("Coal", 1);
			}
			Assert.Equal(25, got);
		}

		/// <summary>
		/// Checks that no more can be traded back than were traded, nor anything never traded
		/// </summary>
		[Fact]
		public void OnlyWhatWasTraded()
		{
			ShopReturns sales = new ShopReturns();
			sales.Add("Flax", 5, 10);
			Assert.Equal(-1, sales.Cost("Flax", 6));
			Assert.Equal(-1, sales.Take("Flax", 6));
			Assert.Equal(-1, sales.Refund("Flax", 6));
			Assert.Equal(-1, sales.TakeRefund("Flax", 6));
			Assert.Equal(5, sales.Count("Flax"));
			Assert.Equal(-1, sales.Cost("Barley", 1));
			Assert.Equal(-1, sales.Cost("Flax", 0));
			sales.Add("Flax", 0, 10);
			sales.Add(null, 5, 10);
			Assert.Single(sales.Prefabs());
		}

		/// <summary>
		/// Checks how many a number of coins buys back
		/// </summary>
		[Fact]
		public void MostAffordable()
		{
			ShopReturns sales = new ShopReturns();
			sales.Add("Iron", 10, 100);
			Assert.Equal(10, sales.MostAffordable("Iron", 100));
			Assert.Equal(5, sales.MostAffordable("Iron", 59));
			Assert.Equal(0, sales.MostAffordable("Iron", 9));
			Assert.Equal(0, sales.MostAffordable("Silver", 1000));
		}

		/// <summary>
		/// Checks that forgetting an item's trades, or all of them, leaves nothing to trade back
		/// </summary>
		[Fact]
		public void Forgets()
		{
			ShopReturns sales = new ShopReturns();
			sales.Add("Iron", 10, 100);
			sales.Add("Silver", 10, 150);
			sales.Remove("Iron");
			Assert.Equal(0, sales.Count("Iron"));
			Assert.Equal(10, sales.Count("Silver"));
			sales.Clear();
			Assert.Empty(sales.Prefabs());
		}

		/// <summary>
		/// Checks the second line of a row of what the shop is looking to purchase
		/// </summary>
		[Fact]
		public void NeedNote()
		{
			Assert.Equal("Buying 20", TraderWindow.NeedNote(20, 0));
			Assert.Equal("Buying 20, 5 to buy back", TraderWindow.NeedNote(20, 5));
			Assert.Equal("Has enough, 5 to buy back", TraderWindow.NeedNote(0, 5));
			Assert.Equal("Has enough", TraderWindow.NeedNote(0, 0));
		}

		/// <summary>
		/// Checks the second line of a row of a merchant's goods
		/// </summary>
		[Fact]
		public void StockNote()
		{
			Assert.Equal("12 in stock", TraderWindow.StockNote(12, 0));
			Assert.Equal("0 in stock, 5 to sell back", TraderWindow.StockNote(0, 5));
		}
	}
}
