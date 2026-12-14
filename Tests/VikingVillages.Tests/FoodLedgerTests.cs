using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which items the test log's food ledger notes, and as food or raw food
	/// </summary>
	public class FoodLedgerTests
	{
		/// <summary>
		/// Checks that in a city only its meals are food, and the rest of what's edible is raw food
		/// </summary>
		[Fact]
		public void ACitysFoodIsItsMeals()
		{
			Assert.True(FoodLedger.Sort(true, false, true, true, out bool soup));
			Assert.True(soup);
			Assert.True(FoodLedger.Sort(true, false, true, false, out bool onion));
			Assert.False(onion);
		}

		/// <summary>
		/// Checks that in a village anything edible is food, meal or not
		/// </summary>
		[Fact]
		public void AVillagesFoodIsAnythingEdible()
		{
			Assert.True(FoodLedger.Sort(true, false, false, false, out bool onion));
			Assert.True(onion);
		}

		/// <summary>
		/// Checks that what the cooking station or oven cooks is raw food in a village or a city, and that what's neither
		/// edible nor cooked isn't noted
		/// </summary>
		[Fact]
		public void RawFoodIsRawAndTheRestLeftOut()
		{
			Assert.True(FoodLedger.Sort(false, true, false, false, out bool villageMeat));
			Assert.False(villageMeat);
			Assert.True(FoodLedger.Sort(false, true, true, false, out bool cityMeat));
			Assert.False(cityMeat);
			Assert.False(FoodLedger.Sort(false, false, true, false, out bool _));
		}
	}
}
