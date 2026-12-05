using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's diets and food levels (see CityFood)
	/// </summary>
	public class CityFoodTests
	{
		/// <summary>
		/// Checks that a food eaten again once it's 60% worn off is eaten a day's length over 60% of its burn time
		/// times a day, summed over the diet
		/// </summary>
		[Fact]
		public void CountsMealsPerDay()
		{
			Assert.Equal(1800f / 600f, CityFood.MealsPerDay(1800f, new[] { 1000f }), 3);
			Assert.Equal(1800f / 600f + 1800f / 1200f, CityFood.MealsPerDay(1800f, new[] { 1000f, 2000f }), 3);
			// An item that's no food adds nothing
			Assert.Equal(0f, CityFood.MealsPerDay(1800f, new[] { 0f }));
		}

		/// <summary>
		/// Checks the food levels - very low below 2 days and staying so until 3, low below 3
		/// </summary>
		[Fact]
		public void KeepsVeryLowUntilRecovered()
		{
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(3f, CityFood.Level.Enough));
			Assert.Equal(CityFood.Level.Low, CityFood.LevelFor(2.5f, CityFood.Level.Enough));
			Assert.Equal(CityFood.Level.VeryLow, CityFood.LevelFor(1.9f, CityFood.Level.Low));
			Assert.Equal(CityFood.Level.VeryLow, CityFood.LevelFor(2.5f, CityFood.Level.VeryLow));
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(3f, CityFood.Level.VeryLow));
			Assert.Equal(2f, CityFood.Days(200, 100f));
			Assert.Equal(float.MaxValue, CityFood.Days(5, 0f));
		}

		/// <summary>
		/// Checks each diet, and that an NPC viking leaves the onion soup to the PC vikings while the city is low, and
		/// every food once the PC vikings' is gone
		/// </summary>
		[Fact]
		public void PutsPCFirst()
		{
			Assert.True(CityFood.InDiet("LoxPie", false));
			Assert.False(CityFood.InDiet("LoxPie", true));
			Assert.True(CityFood.InDiet("Bread", true));
			Assert.False(CityFood.InDiet("Bread", false));
			Assert.True(CityFood.CityMeal("Bread"));
			Assert.False(CityFood.CityMeal("Raspberry"));
			Assert.False(CityFood.LeftForPC("OnionSoup", CityFood.Level.Enough, true));
			Assert.True(CityFood.LeftForPC("OnionSoup", CityFood.Level.Low, true));
			Assert.False(CityFood.LeftForPC("Bread", CityFood.Level.Low, true));
			Assert.True(CityFood.LeftForPC("Bread", CityFood.Level.VeryLow, false));
		}
	}
}
