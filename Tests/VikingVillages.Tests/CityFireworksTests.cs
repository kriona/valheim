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
			List<KeyValuePair<string, int>> basket = CityFireworks.Basket(5, "Red", (int count) => rolls.Dequeue());
			Assert.Equal(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("FireworksRocket_White", 1),
				new KeyValuePair<string, int>("FireworksRocket_Red", 2),
				new KeyValuePair<string, int>("FireworksRocket_Blue", 2)
			}, basket);
			Assert.Empty(CityFireworks.Basket(0, "Red", (int count) => 0));
		}

		/// <summary>
		/// Checks that white fireworks cost 50 coins, those of a color 60, and that every color is bought on the trip to
		/// Hildir
		/// </summary>
		[Fact]
		public void ColorsCostMore()
		{
			Assert.Equal(50, CityFireworks.PriceOf("FireworksRocket_White"));
			Assert.Equal(60, CityFireworks.PriceOf("FireworksRocket_Cyan"));
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("FireworksRocket_White", 2), new KeyValuePair<string, int>("FireworksRocket_Green", 3) };
			Assert.Equal(280, CityFireworks.Cost(basket));
			foreach (string color in CityFireworks.Colors)
			{
				Assert.Equal(QuestKind.BuyFireworks, ResourceBook.PurchaseOf(CityFireworks.PrefabOf(color)));
			}
			Assert.False(CityFireworks.IsFirework("Coins"));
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
