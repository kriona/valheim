using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's trips to trade for food at another village - what the Merchant goes for, what they pay with and
	/// whether the trip for barley goes first (see CityFoodTrips)
	/// </summary>
	public class CityFoodTripsTests
	{
		/// <summary>
		/// Makes a meal a trip could go for
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <param name="perDay">How many the city eats in a day</param>
		/// <param name="held">How many the city has</param>
		/// <param name="price">What one costs, in coins</param>
		/// <returns>The meal</returns>
		private static CityFoodTrips.Meal Meal(string prefab, float perDay, int held, int price = 10)
		{
			return(new CityFoodTrips.Meal { Prefab = prefab, PerDay = perDay, Held = held, Price = price });
		}

		/// <summary>
		/// Makes one meal or item and how many of it there are
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>The pair</returns>
		private static KeyValuePair<string, int> Some(string prefab, int count)
		{
			return(new KeyValuePair<string, int>(prefab, count));
		}

		/// <summary>
		/// Checks that a trip goes for the meals the city has the fewest days of, evening them out, and not for one it
		/// has plenty of
		/// </summary>
		[Fact]
		public void GoesForTheShortestMeals()
		{
			List<CityFoodTrips.Meal> meals = new List<CityFoodTrips.Meal> { Meal("OnionSoup", 100f, 500), Meal("LoxPie", 50f, 0), Meal("Bread", 10f, 2) };
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("LoxPie", 40), Some("Bread", 6) }, CityFoodTrips.Basket(46, 10000, meals));
		}

		/// <summary>
		/// Checks that a trip goes for no more meals than the city lacks, none no one eats, and none when it lacks none
		/// </summary>
		[Fact]
		public void GoesForWhatTheCityLacks()
		{
			List<CityFoodTrips.Meal> meals = new List<CityFoodTrips.Meal> { Meal("LoxPie", 50f, 0), Meal("Bread", 0f, 0) };
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("LoxPie", 12) }, CityFoodTrips.Basket(12, 10000, meals));
			Assert.Empty(CityFoodTrips.Basket(0, 10000, meals));
		}

		/// <summary>
		/// Checks that a trip goes for only what the purse pays for, the last of it on a cheaper meal once it can't pay for
		/// the shortest
		/// </summary>
		[Fact]
		public void GoesForWhatThePursePaysFor()
		{
			List<CityFoodTrips.Meal> meals = new List<CityFoodTrips.Meal> { Meal("LoxPie", 50f, 0, 20), Meal("CookedLoxMeat", 50f, 40, 10) };
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("LoxPie", 5), Some("CookedLoxMeat", 1) }, CityFoodTrips.Basket(100, 115, meals));
			Assert.Empty(CityFoodTrips.Basket(100, 9, meals));
			Assert.Empty(CityFoodTrips.Basket(100, -5, meals));
		}

		/// <summary>
		/// Trims a basket of soup and bread at 10 coins and a weight of 1 each, in stacks of 10 soup and 20 bread
		/// </summary>
		/// <param name="purse">What the purse is worth</param>
		/// <param name="weight">The weight the carrier has room for</param>
		/// <param name="slots">The slots they have free</param>
		/// <returns>What's left of 30 soup and 20 bread</returns>
		private static List<KeyValuePair<string, int>> Trimmed(int purse, float weight, int slots)
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>> { Some("OnionSoup", 30), Some("Bread", 20) };
			return(CityFoodTrips.Trim(basket, purse, new CarrySpace { WeightRoom = weight, FreeSlots = slots }, (string meal) => 10, (string meal) => 1f, (string meal) => (meal == "Bread") ? 20 : 10));
		}

		/// <summary>
		/// Checks that a trip buys no more than its purse pays for and its carrier has the weight and slots for, taking
		/// from the meal there's the most of
		/// </summary>
		[Fact]
		public void BuysWhatTheMerchantCanPayForAndCarry()
		{
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("OnionSoup", 30), Some("Bread", 20) }, Trimmed(500, 50f, 4));
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("OnionSoup", 25), Some("Bread", 20) }, Trimmed(450, 100f, 10));
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("OnionSoup", 15), Some("Bread", 15) }, Trimmed(500, 30f, 10));
			Assert.Equal(new List<KeyValuePair<string, int>> { Some("OnionSoup", 20), Some("Bread", 20) }, Trimmed(500, 100f, 3));
			Assert.Empty(Trimmed(0, 100f, 10));
			Assert.Empty(Trimmed(500, 100f, 0));
		}

		/// <summary>
		/// Checks that a trip pays with coins first and takes no more than it costs, then as few pieces of treasure as
		/// make up the rest
		/// </summary>
		[Fact]
		public void PaysWithCoinsThenTreasure()
		{
			Dictionary<string, int> purse = new Dictionary<string, int> { { ResourceBook.Coins, 100 }, { "Amber", 3 }, { "Ruby", 5 } };
			System.Func<string, int> valueOf = (string treasure) => (treasure == "Amber") ? 5 : ((treasure == "Ruby") ? 20 : 0);
			Assert.Equal(new List<KeyValuePair<string, int>> { Some(ResourceBook.Coins, 80) }, HaldorTrade.Payment(80, purse, valueOf));
			Assert.Equal(new List<KeyValuePair<string, int>> { Some(ResourceBook.Coins, 100), Some("Amber", 3), Some("Ruby", 2) }, HaldorTrade.Payment(140, purse, valueOf));
			Assert.Empty(HaldorTrade.Payment(0, purse, valueOf));
		}

		/// <summary>
		/// Checks that the trip that brings home more food for the time it takes goes first, 5 barley counting as a meal and
		/// the barley winning a tie
		/// </summary>
		/// <param name="barley">How much barley one trip buys</param>
		/// <param name="barleySeconds">How long it takes</param>
		/// <param name="meals">How many meals the other buys</param>
		/// <param name="mealSeconds">How long it takes</param>
		/// <param name="expected">Whether the barley goes first</param>
		[Theory]
		[InlineData(250, 700f, 30, 700f, true)]
		[InlineData(100, 700f, 30, 700f, false)]
		[InlineData(150, 700f, 30, 700f, true)]
		[InlineData(250, 1400f, 30, 700f, false)]
		[InlineData(100, 700f, 30, 1400f, true)]
		public void TheTripThatBringsMoreFoodGoesFirst(int barley, float barleySeconds, int meals, float mealSeconds, bool expected)
		{
			Assert.Equal(expected, CityFoodTrips.BarleyFirst(barley, barleySeconds, meals, mealSeconds));
		}

		/// <summary>
		/// Checks that a trip goes for every one of the city's own meals, and nothing a city doesn't count as a meal
		/// </summary>
		[Fact]
		public void GoesForTheCitysOwnMeals()
		{
			foreach (string meal in CityFoodTrips.Meals)
			{
				Assert.True(CityFood.CityMeal(meal, CityFood.Diet.Deer));
			}
			foreach (string meal in CityFood.DeerDiet)
			{
				Assert.Contains(meal, CityFoodTrips.Meals);
			}
			foreach (string meal in CityFood.NPCMeals(CityFood.Diet.Deer))
			{
				Assert.Contains(meal, CityFoodTrips.Meals);
			}
		}
	}
}
