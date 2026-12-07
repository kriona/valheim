using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests buying back what a player sold a city's shop while its window is open (see ShopBuyBacks)
	/// </summary>
	public class ShopBuyBacksTests
	{
		/// <summary>
		/// Checks that buying back everything sold costs exactly what the sales paid
		/// </summary>
		[Fact]
		public void BuyingAllBackCostsWhatItPaid()
		{
			ShopBuyBacks sales = new ShopBuyBacks();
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
		public void FewAtATimeNeverMakesCoins()
		{
			ShopBuyBacks sales = new ShopBuyBacks();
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
		/// Checks that no more can be bought back than were sold, nor anything never sold
		/// </summary>
		[Fact]
		public void OnlyWhatWasSold()
		{
			ShopBuyBacks sales = new ShopBuyBacks();
			sales.Add("Flax", 5, 10);
			Assert.Equal(-1, sales.Cost("Flax", 6));
			Assert.Equal(-1, sales.Take("Flax", 6));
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
			ShopBuyBacks sales = new ShopBuyBacks();
			sales.Add("Iron", 10, 100);
			Assert.Equal(10, sales.MostAffordable("Iron", 100));
			Assert.Equal(5, sales.MostAffordable("Iron", 59));
			Assert.Equal(0, sales.MostAffordable("Iron", 9));
			Assert.Equal(0, sales.MostAffordable("Silver", 1000));
		}

		/// <summary>
		/// Checks that forgetting an item's sales, or all of them, leaves nothing to buy back
		/// </summary>
		[Fact]
		public void Forgets()
		{
			ShopBuyBacks sales = new ShopBuyBacks();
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
	}
}
