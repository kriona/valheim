using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the fireworks a city buys from Hildir for its celebrations
	/// </summary>
	public class CityFireworksTests
	{
		/// <summary>
		/// Checks that a basket holds as many fireworks as asked, those picked for the city's color in it and the rest
		/// in the color picked from all of them, in the order of the colors
		/// </summary>
		[Fact]
		public void PicksHalfInTheCitysColor()
		{
			// Each firework rolls for the city's color first (0 of 2), then any color by its index
			Queue<int> rolls = new Queue<int>(new[] { 0, 1, 0, 1, 2, 0, 1, 2 });
			List<KeyValuePair<string, int>> basket = CityFireworks.Basket(5, 0, "Red", (int count) => rolls.Dequeue());
			Assert.Equal(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("FireworksRocket_White", 1),
				new KeyValuePair<string, int>("FireworksRocket_Red", 2),
				new KeyValuePair<string, int>("FireworksRocket_Blue", 2)
			}, basket);
			Assert.Empty(CityFireworks.Basket(0, 0, "Red", (int count) => 0));
		}

		/// <summary>
		/// Checks that the fireworks for the finale are in the city's color without a roll, and the rest roll as ever
		/// </summary>
		[Fact]
		public void BuysTheFinaleInTheCitysColor()
		{
			// The 2 for the finale take no rolls, the last firework rolls any color, then white
			Queue<int> rolls = new Queue<int>(new[] { 1, 0 });
			List<KeyValuePair<string, int>> basket = CityFireworks.Basket(3, 2, "Blue", (int count) => rolls.Dequeue());
			Assert.Equal(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("FireworksRocket_White", 1),
				new KeyValuePair<string, int>("FireworksRocket_Blue", 2)
			}, basket);
			Assert.Empty(rolls);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("FireworksRocket_Blue", 1) }, CityFireworks.Basket(1, 2, "Blue", (int count) => 0));
		}

		/// <summary>
		/// Checks what a city still buys - its fireworks less those it has, 2 of them in its color less those in its color
		/// it has, and a thunderstone only for a thunderstone finale it has none for
		/// </summary>
		[Fact]
		public void BuysWhatTheShowIsShortOf()
		{
			Assert.Equal(12, CityFireworks.ShortOf(12, 0, 0, true, 0, out int colored, out bool thunderstone));
			Assert.Equal(2, colored);
			Assert.True(thunderstone);
			Assert.Equal(5, CityFireworks.ShortOf(12, 7, 1, true, 1, out colored, out thunderstone));
			Assert.Equal(1, colored);
			Assert.False(thunderstone);
			Assert.Equal(0, CityFireworks.ShortOf(7, 9, 0, false, 0, out colored, out thunderstone));
			Assert.Equal(0, colored);
			Assert.False(thunderstone);
			Assert.Equal(1, CityFireworks.ShortOf(7, 6, 0, false, 0, out colored, out thunderstone));
			Assert.Equal(1, colored);
		}

		/// <summary>
		/// Checks that a finale is a surtling core half the time only when the city has one, and otherwise a thunderstone
		/// </summary>
		[Fact]
		public void PicksTheFinale()
		{
			Assert.Equal(CityFireworks.SurtlingCore, CityFireworks.PickFinale(true, (int count) => 0));
			Assert.Equal(CityFireworks.Thunderstone, CityFireworks.PickFinale(true, (int count) => 1));
			Assert.Equal(CityFireworks.Thunderstone, CityFireworks.PickFinale(false, (int count) => 0));
		}

		/// <summary>
		/// Checks that the Jarl sets off one firework at a time, keeping 2 in the city's color back, and then the finale -
		/// those 2 and the thunderstone or surtling core together
		/// </summary>
		[Fact]
		public void EndsTheShowWithTheFinale()
		{
			List<KeyValuePair<string, int>> held = new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("FireworksRocket_Red", 3),
				new KeyValuePair<string, int>(CityFireworks.Thunderstone, 1),
				new KeyValuePair<string, int>("FireworksRocket_Green", 1)
			};
			Assert.Equal(new List<string> { "FireworksRocket_Red" }, CityFireworks.NextOfShow(held, "FireworksRocket_Red", out bool finale));
			Assert.False(finale);
			held[0] = new KeyValuePair<string, int>("FireworksRocket_Red", 2);
			Assert.Equal(new List<string> { "FireworksRocket_Green" }, CityFireworks.NextOfShow(held, "FireworksRocket_Red", out finale));
			Assert.False(finale);
			held.RemoveAt(2);
			Assert.Equal(new List<string> { "FireworksRocket_Red", "FireworksRocket_Red", CityFireworks.Thunderstone }, CityFireworks.NextOfShow(held, "FireworksRocket_Red", out finale));
			Assert.True(finale);
			Assert.Empty(CityFireworks.NextOfShow(new List<KeyValuePair<string, int>>(), "FireworksRocket_Red", out finale));
		}

		/// <summary>
		/// Checks that white fireworks cost 50 coins, those of a color 60 and a thunderstone 50, and that every color and
		/// the thunderstone are bought on the trip for fireworks
		/// </summary>
		[Fact]
		public void ColorsCostMore()
		{
			Assert.Equal(50, CityFireworks.PriceOf("FireworksRocket_White"));
			Assert.Equal(60, CityFireworks.PriceOf("FireworksRocket_Cyan"));
			Assert.Equal(50, CityFireworks.PriceOf(CityFireworks.Thunderstone));
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("FireworksRocket_White", 2), new KeyValuePair<string, int>("FireworksRocket_Green", 3) };
			Assert.Equal(280, CityFireworks.Cost(basket));
			foreach (string color in CityFireworks.Colors)
			{
				Assert.Equal(QuestKind.BuyFireworks, ResourceBook.PurchaseOf(CityFireworks.PrefabOf(color)));
			}
			Assert.Equal(QuestKind.BuyFireworks, ResourceBook.PurchaseOf(CityFireworks.Thunderstone));
			Assert.Equal(QuestKind.None, ResourceBook.PurchaseOf(CityFireworks.SurtlingCore));
			Assert.False(CityFireworks.IsFirework("Coins"));
			Assert.False(CityFireworks.IsFirework(CityFireworks.Thunderstone));
		}

		/// <summary>
		/// Checks that each city's color scheme has a firework color, an orange city's yellow
		/// </summary>
		[Fact]
		public void MatchesTheCitysColor()
		{
			foreach (CityColors.Scheme scheme in CityColors.Schemes)
			{
				Assert.Contains(CityFireworks.ColorFor(scheme.Name), CityFireworks.Colors);
			}
			Assert.Equal("Yellow", CityFireworks.ColorFor("orange"));
			Assert.Equal("Purple", CityFireworks.ColorFor("purple"));
		}
	}
}
