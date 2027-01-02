using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the food a viking starts out with - the foods of each biome, how many it carries and which
	/// </summary>
	public class VikingStartFoodTests
	{
		/// <summary>
		/// Checks that every biome has three different foods, the first two its village's starter foods, so a viking can
		/// have eaten all three at once
		/// </summary>
		[Fact]
		public void EachBiomeHasThreeFoodsStartingWithTheStarterFoods()
		{
			Assert.Equal(VillageFurnishing.StarterFoods.Length, VikingStartFood.Foods.Length);
			for (int biome = 0; biome < VikingStartFood.Foods.Length; biome++)
			{
				string[] foods = VikingStartFood.Foods[biome];
				Assert.Equal(VikingStartFood.EatenCount, foods.Length);
				Assert.Equal(foods.Length, new HashSet<string>(foods).Count);
				Assert.Equal(VillageFurnishing.StarterFoods[biome][0], foods[0]);
				Assert.Equal(VillageFurnishing.StarterFoods[biome][1], foods[1]);
			}
		}

		/// <summary>
		/// Checks that a biome out of range gets the nearest biome's foods
		/// </summary>
		[Fact]
		public void FoodsForKeepsToTheTable()
		{
			Assert.Same(VikingStartFood.Foods[0], VikingStartFood.FoodsFor(-3));
			Assert.Same(VikingStartFood.Foods[VikingStartFood.Foods.Length - 1], VikingStartFood.FoodsFor(99));
		}

		/// <summary>
		/// Checks that a count is spread evenly across its range, from the fewest to the most
		/// </summary>
		/// <param name="roll">The roll</param>
		/// <param name="min">The fewest</param>
		/// <param name="max">The most</param>
		/// <param name="expected">The count</param>
		[Theory]
		[InlineData(0f, 5, 6, 5)]
		[InlineData(0.49f, 5, 6, 5)]
		[InlineData(0.5f, 5, 6, 6)]
		[InlineData(1f, 5, 6, 6)]
		[InlineData(0f, 0, 2, 0)]
		[InlineData(0.34f, 0, 2, 1)]
		[InlineData(0.67f, 0, 2, 2)]
		[InlineData(1f, 0, 2, 2)]
		public void CountForSpreadsEvenly(float roll, int min, int max, int expected)
		{
			Assert.Equal(expected, VikingStartFood.CountFor(roll, min, max));
		}

		/// <summary>
		/// Checks that each roll carries one of the biome's foods, counted together by food in the table's order
		/// </summary>
		[Fact]
		public void CarriedCountsEachFoodRolled()
		{
			List<KeyValuePair<string, int>> carried = VikingStartFood.Carried(VikingStartFood.FoodsFor(0), new List<float> { 0.9f, 0f, 0.1f, 0.95f, 0.2f });
			Assert.Equal(2, carried.Count);
			Assert.Equal(new KeyValuePair<string, int>("CookedMeat", 3), carried[0]);
			Assert.Equal(new KeyValuePair<string, int>("NeckTailGrilled", 2), carried[1]);
		}

		/// <summary>
		/// Checks that no rolls carry nothing
		/// </summary>
		[Fact]
		public void CarriedIsEmptyWithNoRolls()
		{
			Assert.Empty(VikingStartFood.Carried(VikingStartFood.FoodsFor(3), new List<float>()));
		}

		/// <summary>
		/// Checks that a Plains city's and a harbor's PC and NPC vikings start out with their own diet's foods, and every
		/// other viking with its biome's
		/// </summary>
		[Fact]
		public void CityVikingsStartWithTheirDiet()
		{
			Assert.Same(CityFood.DeerDiet, VikingStartFood.StartFoods(4, true, false));
			Assert.Same(CityFood.NPCDiet(CityFood.Diet.Deer), VikingStartFood.StartFoods(4, true, true));
			Assert.Same(CityFood.MistlandsDiet, VikingStartFood.StartFoods(ResourceBook.Mistlands, true, false));
			Assert.Same(CityFood.NPCDiet(CityFood.Diet.Mistlands), VikingStartFood.StartFoods(ResourceBook.Mistlands, true, true));
			Assert.Same(VikingStartFood.FoodsFor(4), VikingStartFood.StartFoods(4, false, false));
			Assert.Same(VikingStartFood.FoodsFor(4), VikingStartFood.StartFoods(4, false, true));
			// An NPC viking of a city carries only onion soup, bread and cloudberries
			List<KeyValuePair<string, int>> carried = VikingStartFood.Carried(VikingStartFood.StartFoods(4, true, true), new List<float> { 0f, 0.9f, 0.4f, 0.6f, 1f });
			Assert.Equal(new KeyValuePair<string, int>("OnionSoup", 1), carried[0]);
			Assert.Equal(new KeyValuePair<string, int>("Bread", 2), carried[1]);
			Assert.Equal(new KeyValuePair<string, int>(CityFood.Cloudberry, 2), carried[2]);
			Assert.Equal(3, carried.Count);
			Assert.True(VikingStartFood.EatenCount >= CityFood.DeerDiet.Length);
		}

		/// <summary>
		/// Checks that a mage of a biome with mages starts out with its own foods, in a city or not, the last of them the
		/// strongest of its biome's, and one of any other biome with what everyone eats
		/// </summary>
		[Fact]
		public void MagesStartWithTheirOwnFoods()
		{
			for (int biome = 0; biome < VikingStartFood.Foods.Length; biome++)
			{
				string[] foods = VikingStartFood.StartFoods(biome, false, false, true);
				if (!VikingGear.HasMages(biome))
				{
					Assert.Same(VikingStartFood.FoodsFor(biome), foods);
					continue;
				}
				Assert.Same(VikingStartFood.MageFoods[biome], foods);
				Assert.Same(foods, VikingStartFood.StartFoods(biome, true, false, true));
				Assert.Equal(VikingStartFood.EatenCount, new HashSet<string>(foods).Count);
				Assert.Equal(VikingStartFood.FoodsFor(biome)[2], foods[2]);
			}
		}
	}
}
