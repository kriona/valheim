using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village that grows nothing keeps itself fed - which villages those are and what they buy
	/// </summary>
	public class HungryVillagesTests
	{
		/// <summary>
		/// Checks that only a village past the Meadows with no fields grows nothing, and never a city
		/// </summary>
		[Fact]
		public void OnlyVillagesPastTheMeadowsWithNoFieldsGrowNothing()
		{
			Assert.True(HungryVillages.GrowsNothing(false, ResourceBook.Mountain, 0));
			Assert.True(HungryVillages.GrowsNothing(false, ResourceBook.Swamp, 0));
			Assert.False(HungryVillages.GrowsNothing(false, ResourceBook.Mountain, 1));
			Assert.False(HungryVillages.GrowsNothing(false, ResourceBook.Meadows, 0));
			Assert.False(HungryVillages.GrowsNothing(true, ResourceBook.Plains, 0));
		}

		/// <summary>
		/// Checks that it has two quests for food out while low on it, one until it's well stocked, and none while the raw
		/// food it holds makes up for what it's short of
		/// </summary>
		[Fact]
		public void TwoQuestsForFoodGoOutWhileItsLow()
		{
			Assert.Equal(2, HungryVillages.FoodQuestsWanted(true, true));
			Assert.Equal(1, HungryVillages.FoodQuestsWanted(false, true));
			Assert.Equal(0, HungryVillages.FoodQuestsWanted(false, false));
			Assert.Equal(0, HungryVillages.FoodQuestsWanted(true, false));
		}

		/// <summary>
		/// Checks that a second quest leaves at least half the village's PC vikings home
		/// </summary>
		/// <param name="pcs">How many PC vikings it has</param>
		/// <param name="away">How many are on its first quest</param>
		/// <param name="expected">How many can go on the second</param>
		[Theory]
		[InlineData(10, 3, 2)]
		[InlineData(7, 2, 1)]
		[InlineData(4, 2, 0)]
		[InlineData(4, 3, 0)]
		public void HalfThePCVikingsStayHome(int pcs, int away, int expected)
		{
			Assert.Equal(expected, HungryVillages.PCsToSpare(pcs, away));
		}

		/// <summary>
		/// Checks that a Mountains village buys the cheapest of the meals giving at least half the health of its
		/// strongest, serpent stew - not the stew itself, nor onion soup, which costs more than deer stew and gives little
		/// health
		/// </summary>
		[Fact]
		public void TheCheapestFillingMealsAreBought()
		{
			List<HungryVillages.Meal> meals = new List<HungryVillages.Meal>
			{
				new HungryVillages.Meal { Prefab = "SerpentStew", Health = 80f, Price = 21 },
				new HungryVillages.Meal { Prefab = "WolfMeatSkewer", Health = 65f, Price = 17 },
				new HungryVillages.Meal { Prefab = "Sausages", Health = 55f, Price = 15 },
				new HungryVillages.Meal { Prefab = "BlackSoup", Health = 50f, Price = 13 },
				new HungryVillages.Meal { Prefab = "DeerStew", Health = 45f, Price = 12 },
				new HungryVillages.Meal { Prefab = "MinceMeatSauce", Health = 40f, Price = 11 },
				new HungryVillages.Meal { Prefab = "BoarJerky", Health = 23f, Price = 9 },
				new HungryVillages.Meal { Prefab = "OnionSoup", Health = 20f, Price = 16 }
			};
			Assert.Equal(new List<string> { "MinceMeatSauce", "DeerStew", "BlackSoup" }, HungryVillages.CheapestFilling(meals, 3));
			Assert.Empty(HungryVillages.CheapestFilling(new List<HungryVillages.Meal>(), 3));
		}

		/// <summary>
		/// Checks that a village buys onions for a soup for each of its vikings, less what it holds, and no more than the
		/// food it goes for
		/// </summary>
		/// <param name="vikings">How many vikings it feeds</param>
		/// <param name="held">How many stamina foods it holds</param>
		/// <param name="wanted">How much food it goes for</param>
		/// <param name="expected">How many soups</param>
		[Theory]
		[InlineData(16, 0, 96, 16)]
		[InlineData(16, 6, 50, 10)]
		[InlineData(16, 20, 50, 0)]
		[InlineData(16, 0, 5, 5)]
		public void OnionsAreBoughtForASoupEach(int vikings, int held, int wanted, int expected)
		{
			Assert.Equal(expected, HungryVillages.SoupsToMake(vikings, held, wanted));
		}
	}
}
