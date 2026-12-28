using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a mage eats - two eitr foods and a health food at once, at home and out of reach
	/// </summary>
	public class MageDietTests
	{
		/// <summary>
		/// Makes a food a viking carries, lasting 1500 seconds
		/// </summary>
		/// <param name="item">Its name</param>
		/// <param name="health">Its health</param>
		/// <param name="kind">Its kind</param>
		/// <param name="count">How many of it</param>
		/// <returns>The food</returns>
		private static QuestFood Food(string item, float health, FoodKind kind, int count = 1)
		{
			return(new QuestFood { Item = item, Health = health, Regen = 3f, Burn = 1500f, Kind = kind, Count = count });
		}

		/// <summary>
		/// Lists a pack of two health foods, three eitr foods and a stamina food
		/// </summary>
		/// <returns>The foods</returns>
		private static List<QuestFood> Pack()
		{
			return(new List<QuestFood>
			{
				Food("CookedHareMeat", 60f, FoodKind.Health),
				Food("MeatPlatter", 80f, FoodKind.Health),
				Food("SeekerAspic", 28f, FoodKind.Eitr),
				Food("YggdrasilPorridge", 27f, FoodKind.Eitr),
				Food("MagicallyStuffedShroom", 25f, FoodKind.Eitr),
				Food("Salad", 26f, FoodKind.Stamina)
			});
		}

		/// <summary>
		/// Checks each kind of food by what the game's own give - a magecap and a feast give eitr but no more of it than
		/// health, and lingonberry oatmeal gives more stamina than eitr
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="stamina">Its stamina</param>
		/// <param name="eitr">Its eitr</param>
		/// <param name="expected">Its kind</param>
		[Theory]
		[InlineData(28f, 14f, 85f, "Eitr")]
		[InlineData(37f, 18f, 105f, "Eitr")]
		[InlineData(25f, 25f, 25f, "Health")]
		[InlineData(65f, 65f, 33f, "Health")]
		[InlineData(80f, 26f, 0f, "Health")]
		[InlineData(39f, 115f, 85f, "Stamina")]
		[InlineData(18f, 55f, 0f, "Stamina")]
		public void FoodsAreTheKindTheyGiveMostOf(float health, float stamina, float eitr, string expected)
		{
			Assert.Equal(expected, MageDiet.KindOf(health, stamina, eitr).ToString());
		}

		/// <summary>
		/// Checks that a mage wants two eitr foods, then a health food, then anything else before a third eitr food
		/// </summary>
		[Fact]
		public void MagesWantTwoEitrFoodsAndAHealthFood()
		{
			Assert.Equal(0, MageDiet.Rank(FoodKind.Eitr, 0, 0, false));
			Assert.Equal(0, MageDiet.Rank(FoodKind.Eitr, 1, 1, false));
			Assert.Equal(1, MageDiet.Rank(FoodKind.Health, 2, 0, false));
			Assert.Equal(MageDiet.Filler, MageDiet.Rank(FoodKind.Health, 1, 1, false));
			Assert.Equal(MageDiet.Filler, MageDiet.Rank(FoodKind.Stamina, 0, 0, false));
			Assert.True(MageDiet.Rank(FoodKind.Eitr, 2, 0, false) > MageDiet.Filler);
		}

		/// <summary>
		/// Checks that a wounded mage wants its health food ahead of its eitr foods
		/// </summary>
		[Fact]
		public void WoundedMagesWantHealthFoodFirst()
		{
			Assert.True(MageDiet.Rank(FoodKind.Health, 0, 0, true) < MageDiet.Rank(FoodKind.Eitr, 0, 0, true));
			Assert.True(MageDiet.Rank(FoodKind.Eitr, 1, 1, true) < MageDiet.Rank(FoodKind.Health, 1, 1, true));
		}

		/// <summary>
		/// Checks that a village keeps two of each eitr food for each mage, and none without mages
		/// </summary>
		/// <param name="mages">How many mages it has</param>
		/// <param name="expected">How many it keeps</param>
		[Theory]
		[InlineData(-1, 0)]
		[InlineData(0, 0)]
		[InlineData(1, 2)]
		[InlineData(3, 6)]
		public void VillagesKeepEitrFoodForTheirMages(int mages, int expected)
		{
			Assert.Equal(expected, MageDiet.Keep(mages));
		}

		/// <summary>
		/// Checks that a mage packs its strongest two eitr foods and strongest health food, whether or not the quest fights
		/// </summary>
		/// <param name="fight">Whether the quest fights</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void MagesPackTheirDiet(bool fight)
		{
			List<QuestFood> foods = Pack();
			QuestSim.Rank(foods, fight, false, true);
			Dictionary<string, int> picks = QuestSim.Pack(new List<QuestMeal>(), foods, 1000f, 9, new Dictionary<string, int>(), true);
			Assert.Equal(new Dictionary<string, int> { { "SeekerAspic", 1 }, { "YggdrasilPorridge", 1 }, { "MeatPlatter", 1 } }, picks);
		}

		/// <summary>
		/// Checks that a mage goes on from what it has eaten already, eating only what its diet is short of
		/// </summary>
		[Fact]
		public void MagesFillWhatTheirDietIsShortOf()
		{
			List<QuestMeal> eating = new List<QuestMeal>
			{
				new QuestMeal { Item = "MisthareSupreme", Health = 85f, Regen = 5f, Burn = 1500f, Kind = FoodKind.Health, Left = 1500f },
				new QuestMeal { Item = "SeekerAspic", Health = 28f, Regen = 3f, Burn = 1500f, Kind = FoodKind.Eitr, Left = 1500f }
			};
			QuestMeals meals = TripFood.Meals(eating, Pack(), 1000f, 0f, false, true);
			Assert.Equal(new Dictionary<string, int> { { "YggdrasilPorridge", 1 } }, meals.Eaten);
			Assert.Equal(2, meals.Lasting.FindAll((QuestMeal meal) => meal.Kind == FoodKind.Eitr).Count);
		}

		/// <summary>
		/// Checks that a mage with no eitr food fills its places with what it has
		/// </summary>
		[Fact]
		public void MagesWithNoEitrFoodEatWhatTheyHave()
		{
			List<QuestFood> foods = Pack().FindAll((QuestFood food) => food.Kind != FoodKind.Eitr);
			QuestMeals meals = TripFood.Meals(new List<QuestMeal>(), foods, 1000f, 0f, false, true);
			Assert.Equal(3, meals.Eaten.Count);
		}

		/// <summary>
		/// Checks that a viking who isn't a mage eats eitr food only after everything else, though it's the weakest
		/// </summary>
		[Fact]
		public void OthersEatEitrFoodLast()
		{
			QuestMeals meals = TripFood.Meals(new List<QuestMeal>(), Pack(), 1000f, 0f, false);
			Assert.Equal(new Dictionary<string, int> { { "Salad", 1 }, { "CookedHareMeat", 1 }, { "MeatPlatter", 1 } }, meals.Eaten);
		}
	}
}
