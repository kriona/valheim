using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a viking's food - how the time left on it is written, how long it lasts, when it can eat, how much health a
	/// food adds as it wears off, the floor its max health keeps to, and how its meals are noted and put off while
	/// players sleep
	/// </summary>
	public class VikingFoodTests
	{
		/// <summary>
		/// Makes a meal
		/// </summary>
		/// <param name="prefab">The food's prefab hash</param>
		/// <param name="until">Until when it lasts, in ticks</param>
		/// <returns>The meal</returns>
		private static VikingFood.Meal Meal(int prefab, long until)
		{
			return(new VikingFood.Meal { Prefab = prefab, Until = until });
		}

		/// <summary>
		/// Checks that times are written in minutes and seconds, rounding part of a second up
		/// </summary>
		/// <param name="seconds">The time, in seconds</param>
		/// <param name="expected">How it should be written</param>
		[Theory]
		[InlineData(0f, "0s")]
		[InlineData(0.2f, "1s")]
		[InlineData(59f, "59s")]
		[InlineData(59.5f, "1m 0s")]
		[InlineData(60f, "1m 0s")]
		[InlineData(252f, "4m 12s")]
		[InlineData(3600f, "60m 0s")]
		public void DurationWritesMinutesAndSeconds(float seconds, string expected)
		{
			Assert.Equal(expected, VikingFood.Duration(seconds));
		}

		/// <summary>
		/// Checks that a time already past is written as no time at all
		/// </summary>
		[Fact]
		public void DurationNeverGoesNegative()
		{
			Assert.Equal("0s", VikingFood.Duration(-30f));
		}

		/// <summary>
		/// Gives how much of a food is left once it's half worn off, for foods that all last 1000 ticks
		/// </summary>
		/// <param name="prefab">The food's prefab hash</param>
		/// <returns>How much, in ticks</returns>
		private static long Half(int prefab)
		{
			return(500L);
		}

		/// <summary>
		/// Makes a food from what it gives
		/// </summary>
		/// <param name="health">Its health</param>
		/// <param name="regen">How much it heals every tick</param>
		/// <param name="stamina">Its stamina</param>
		/// <returns>The food</returns>
		private static ItemDrop.ItemData.SharedData Food(float health, float regen, float stamina)
		{
			ItemDrop.ItemData.SharedData food = new ItemDrop.ItemData.SharedData();
			food.m_food = health;
			food.m_foodRegen = regen;
			food.m_foodStamina = stamina;
			return(food);
		}

		/// <summary>
		/// Checks that a new food takes a free place beside up to two others, and none beside three that aren't half
		/// worn off
		/// </summary>
		[Fact]
		public void EatsUpToThreeFoods()
		{
			Assert.Equal(0, VikingFood.PlaceFor(new List<VikingFood.Meal>(), 9, 1000L, Half));
			Assert.Equal(2, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 1100L) }, 9, 1000L, Half));
			Assert.Equal(-1, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 1500L), Meal(3, 5000L) }, 9, 1000L, Half));
		}

		/// <summary>
		/// Checks that with three foods eaten, a new one takes the place of the one that runs out soonest of those half
		/// worn off, by each food's own burn time
		/// </summary>
		[Fact]
		public void ANewFoodReplacesTheMostWornOff()
		{
			Assert.Equal(1, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 1499L), Meal(3, 5000L) }, 9, 1000L, Half));
			Assert.Equal(2, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 1400L), Meal(2, 5000L), Meal(3, 1300L) }, 9, 1000L, Half));
			// The food with the least time left lasts so short a time that it isn't half worn off
			Assert.Equal(0, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 1400L), Meal(2, 5000L), Meal(3, 1300L) }, 9, 1000L, (int prefab) => ((prefab == 3) ? 200L : 500L)));
		}

		/// <summary>
		/// Checks that a food already eaten is eaten again once less than half of it is left, and not while half or
		/// more is, even with a place free or another food half worn off
		/// </summary>
		/// <param name="until">Until when the food eaten lasts, in ticks</param>
		/// <param name="expected">The place it takes</param>
		[Theory]
		[InlineData(1499L, 1)]
		[InlineData(1500L, -1)]
		[InlineData(1600L, -1)]
		public void EatsTheSameFoodAgainOnceHalfGone(long until, int expected)
		{
			Assert.Equal(expected, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(9, until) }, 9, 1000L, Half));
			Assert.Equal(expected, VikingFood.PlaceFor(new List<VikingFood.Meal> { Meal(1, 1100L), Meal(9, until), Meal(2, 5000L) }, 9, 1000L, Half));
		}

		/// <summary>
		/// Checks that wounded, a food that heals faster is better, or one with more health when they heal alike, however
		/// strong the slower one is
		/// </summary>
		[Fact]
		public void TheFasterHealingFoodIsBetterForWounds()
		{
			Assert.True(VikingFood.IsBetter(Food(35f, 3f, 0f), Food(80f, 2f, 0f), VikingFood.EatFor.Wounds));
			Assert.False(VikingFood.IsBetter(Food(80f, 2f, 0f), Food(35f, 3f, 0f), VikingFood.EatFor.Wounds));
			Assert.True(VikingFood.IsBetter(Food(45f, 2f, 0f), Food(35f, 2f, 0f), VikingFood.EatFor.Wounds));
			Assert.False(VikingFood.IsBetter(Food(35f, 2f, 0f), Food(35f, 2f, 0f), VikingFood.EatFor.Wounds));
		}

		/// <summary>
		/// Checks that keeping foods up, only a stronger food is better, so a Dvergr food takes the place of onion soup
		/// but cloudberries never take that of cooked lox meat, and that on stamina food it's the one with more stamina
		/// </summary>
		[Fact]
		public void OnlyAStrongerFoodIsBetterForKeepingFoodsUp()
		{
			Assert.True(VikingFood.IsBetter(Food(80f, 5f, 26f), Food(12f, 1f, 60f), VikingFood.EatFor.KeepUp));
			Assert.False(VikingFood.IsBetter(Food(13f, 1f, 40f), Food(50f, 4f, 16f), VikingFood.EatFor.KeepUp));
			Assert.False(VikingFood.IsBetter(Food(50f, 4f, 16f), Food(50f, 4f, 16f), VikingFood.EatFor.KeepUp));
			Assert.True(VikingFood.IsBetter(Food(12f, 1f, 60f), Food(80f, 5f, 26f), VikingFood.EatFor.Stamina));
			Assert.False(VikingFood.IsBetter(Food(80f, 5f, 26f), Food(12f, 1f, 60f), VikingFood.EatFor.Stamina));
		}

		/// <summary>
		/// Checks that any food could fit with a place free, whatever is left of the foods eaten
		/// </summary>
		[Fact]
		public void AnyRoomWithAPlaceFree()
		{
			Assert.True(VikingFood.AnyRoom(new List<VikingFood.Meal>(), 1000L, (int prefab) => 500L));
			Assert.True(VikingFood.AnyRoom(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 5000L) }, 1000L, (int prefab) => 500L));
		}

		/// <summary>
		/// Checks that with three foods eaten, a food could fit only once one of them is below its own share left
		/// </summary>
		/// <param name="until">Until when the third food lasts, in ticks</param>
		/// <param name="expected">Whether any food could fit</param>
		[Theory]
		[InlineData(5000L, false)]
		[InlineData(1700L, false)]
		[InlineData(1699L, true)]
		public void AnyRoomOnceAFoodIsBelowItsShare(long until, bool expected)
		{
			List<VikingFood.Meal> meals = new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 5000L), Meal(9, until) };
			Assert.Equal(expected, VikingFood.AnyRoom(meals, 1000L, (int prefab) => ((prefab == 9) ? 700L : 500L)));
		}

		/// <summary>
		/// Checks that AnyRoom says a food could fit just when there's a place for one - one of those eaten or one that
		/// isn't - so a viking for which it says none could skips no food it would eat
		/// </summary>
		/// <param name="second">Until when the second food lasts, in ticks</param>
		/// <param name="third">Until when the third food lasts, in ticks</param>
		[Theory]
		[InlineData(5000L, 5000L)]
		[InlineData(5000L, 1700L)]
		[InlineData(5000L, 1699L)]
		[InlineData(1400L, 5000L)]
		[InlineData(1400L, 1001L)]
		public void AnyRoomWheneverAFoodFits(long second, long third)
		{
			List<VikingFood.Meal> meals = new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, second), Meal(9, third) };
			System.Func<int, long> eatAgainOf = (int prefab) => ((prefab == 9) ? 700L : 500L);
			bool any = System.Array.Exists(new[] { 1, 2, 9, 42 }, (int prefab) => VikingFood.PlaceFor(meals, prefab, 1000L, eatAgainOf) >= 0);
			Assert.Equal(any, VikingFood.AnyRoom(meals, 1000L, eatAgainOf));
			Assert.True(VikingFood.AnyRoom(meals.GetRange(0, 2), 1000L, eatAgainOf));
		}

		/// <summary>
		/// Checks how much of a food's health it adds - all of it when just eaten or longer, none once worn off, and
		/// more than half at half time, since it fades slowly at first
		/// </summary>
		/// <param name="left">How long the food has left, in seconds</param>
		/// <param name="expected">The share of its health</param>
		[Theory]
		[InlineData(100f, 1f)]
		[InlineData(150f, 1f)]
		[InlineData(50f, 0.81225f)]
		[InlineData(0f, 0f)]
		[InlineData(-10f, 0f)]
		public void HealthShareFadesAsItWearsOff(float left, float expected)
		{
			Assert.Equal(expected, VikingFood.HealthShare(left, 100f), 3);
		}

		/// <summary>
		/// Checks that a food lasts its burn time at the usual food rate, half as long at twice the rate, twice as long at
		/// half the rate, and its burn time when the rate isn't above 0
		/// </summary>
		/// <param name="foodRate">The world's food rate</param>
		/// <param name="expected">How long the food lasts, in seconds</param>
		[Theory]
		[InlineData(1f, 1200f)]
		[InlineData(2f, 600f)]
		[InlineData(0.5f, 2400f)]
		[InlineData(0f, 1200f)]
		public void FoodLastsByTheFoodRate(float foodRate, float expected)
		{
			Assert.Equal(expected, VikingFood.Lasts(1200f, foodRate), 3);
		}

		/// <summary>
		/// Checks that meals read back as they were written
		/// </summary>
		[Fact]
		public void MealsRoundTrip()
		{
			List<VikingFood.Meal> meals = new List<VikingFood.Meal> { Meal(-123456, 638000000000000000L), Meal(42, 0L) };
			Assert.Equal(meals, VikingFood.Decode(VikingFood.Encode(meals)));
			Assert.Empty(VikingFood.Decode(VikingFood.Encode(new List<VikingFood.Meal>())));
		}

		/// <summary>
		/// Checks that no bytes, bytes too short to hold a count, and bytes cut off partway through a meal all read as no
		/// meals rather than failing
		/// </summary>
		[Fact]
		public void CorruptMealsReadAsNone()
		{
			Assert.Empty(VikingFood.Decode(null));
			Assert.Empty(VikingFood.Decode(new byte[] { 1, 2, 3 }));
			byte[] bytes = VikingFood.Encode(new List<VikingFood.Meal> { Meal(1, 100L), Meal(2, 200L) });
			Assert.Empty(VikingFood.Decode(bytes[..(bytes.Length - 1)]));
		}

		/// <summary>
		/// Checks that a meal lasting until now or earlier has worn off, and one lasting past now hasn't
		/// </summary>
		[Fact]
		public void MealsWearOffAtTheirEnd()
		{
			List<VikingFood.Meal> lasting = VikingFood.Lasting(new List<VikingFood.Meal> { Meal(1, 999L), Meal(2, 1000L), Meal(3, 1001L) }, 1000L);
			Assert.Equal(new List<VikingFood.Meal> { Meal(3, 1001L) }, lasting);
		}

		/// <summary>
		/// Checks that adding the meals that still last to a list gives the same meals in the same order as Lasting,
		/// leaving the meals it read as they were
		/// </summary>
		[Fact]
		public void LastingIntoMatchesLasting()
		{
			List<VikingFood.Meal> meals = new List<VikingFood.Meal> { Meal(1, 1200L), Meal(2, 999L), Meal(3, 1000L), Meal(4, 1001L) };
			List<VikingFood.Meal> into = new List<VikingFood.Meal>();
			VikingFood.LastingInto(meals, 1000L, into);
			Assert.Equal(VikingFood.Lasting(new List<VikingFood.Meal>(meals), 1000L), into);
			Assert.Equal(4, meals.Count);
		}

		/// <summary>
		/// Checks that putting off meals by a skip moves on those still lasting as it began - including one that wore off
		/// during it - and leaves out those that had worn off by then
		/// </summary>
		[Fact]
		public void PostponesMealsStillLastingAsTheSkipBegan()
		{
			// The skip began at 7000 and ended at 10000
			List<VikingFood.Meal> meals = new List<VikingFood.Meal> { Meal(1, 6000L), Meal(2, 7000L), Meal(3, 8000L), Meal(4, 12000L) };
			List<VikingFood.Meal> postponed = VikingFood.Postponed(meals, 10000L, 3000L);
			Assert.Equal(new List<VikingFood.Meal> { Meal(3, 11000L), Meal(4, 15000L) }, postponed);
			Assert.Equal(8000L, meals[2].Until);
		}

		/// <summary>
		/// Checks that no skip, or a skip backwards, puts nothing off
		/// </summary>
		/// <param name="skipped">How far the world skipped ahead, in ticks</param>
		[Theory]
		[InlineData(0L)]
		[InlineData(-500L)]
		public void PostponesNothingWithoutASkip(long skipped)
		{
			Assert.Empty(VikingFood.Postponed(new List<VikingFood.Meal> { Meal(1, 12000L) }, 10000L, skipped));
		}

		/// <summary>
		/// Checks that keeping its foods up, a viking eats the weakest food first, and of two alike the one that heals
		/// slower, leaving the strongest for the wounded
		/// </summary>
		[Fact]
		public void TopsUpOnTheWeakestFoodFirst()
		{
			Assert.True(VikingFood.TopUpOrder(35f, 1f, 45f, 1f) < 0);
			Assert.True(VikingFood.TopUpOrder(45f, 1f, 25f, 1f) > 0);
			Assert.True(VikingFood.TopUpOrder(8f, 1f, 25f, 1f) < 0);
			Assert.True(VikingFood.TopUpOrder(35f, 1f, 35f, 3f) < 0);
			Assert.Equal(0, VikingFood.TopUpOrder(35f, 2f, 35f, 2f));
		}

		/// <summary>
		/// Checks that any food raises a viking's max health by what it adds, a weak one too, as long as it adds a point
		/// </summary>
		[Fact]
		public void EveryFoodRaisesMaxHealth()
		{
			Assert.True(VikingFood.RaisesMaxHealth(110f, 0f, 45f));
			Assert.True(VikingFood.RaisesMaxHealth(60f, 0f, 8f));
			Assert.True(VikingFood.RaisesMaxHealth(0f, 0f, 1f));
			Assert.False(VikingFood.RaisesMaxHealth(60f, 0f, 0.5f));
		}

		/// <summary>
		/// Checks that eating a food again counts only what it adds over what's left of it
		/// </summary>
		[Fact]
		public void EatingAFoodAgainRaisesOnlyWhatsWornOff()
		{
			// 25 + 100 + 30 = 155 now; eaten again, its 30 left becomes 35, 160
			Assert.True(VikingFood.RaisesMaxHealth(130f, 30f, 35f));
			// What's left of it is all of it, so eating it again adds nothing
			Assert.False(VikingFood.RaisesMaxHealth(130f, 35f, 35f));
		}

		/// <summary>
		/// Checks that the strongest food comes first, and of two alike the one that heals faster
		/// </summary>
		[Fact]
		public void StrongestFoodComesFirst()
		{
			Assert.True(VikingFood.StrongestOrder(45f, 1f, 35f, 3f) < 0);
			Assert.True(VikingFood.StrongestOrder(35f, 3f, 35f, 1f) < 0);
			Assert.True(VikingFood.StrongestOrder(35f, 1f, 45f, 1f) > 0);
		}

		/// <summary>
		/// Checks that a village's viking keeping its foods up eats one again only once it has a tenth of it left, and a
		/// city's once it's 60% worn off
		/// </summary>
		[Fact]
		public void CityTopsUpAt60PercentWornOff()
		{
			Assert.Equal(VikingFood.TopUpShare, VikingFood.TopUpAt(false, 0f, 1000f));
			Assert.Equal(VikingFood.CityTopUpShare, VikingFood.TopUpAt(true, 0f, 1000f));
		}

		/// <summary>
		/// Checks that a viking unnoted as loaded for longer than the gap counts as away the whole while, one noted within
		/// it or never noted not at all
		/// </summary>
		/// <param name="seen">When it was last noted, in ticks</param>
		/// <param name="expected">How long it counts as away, in ticks</param>
		[Theory]
		[InlineData(0L, 0L)]
		[InlineData(9800L, 0L)]
		[InlineData(9700L, 0L)]
		[InlineData(9699L, 301L)]
		[InlineData(1000L, 9000L)]
		public void FoodIsPutAwayWhileTheVikingIsOutOfReach(long seen, long expected)
		{
			Assert.Equal(expected, VikingFood.Unseen(seen, 10000L, 300L));
		}

		/// <summary>
		/// Checks that the foods a viking comes home from a quest with last their time left past the quest's end, leaving
		/// out those with none
		/// </summary>
		[Fact]
		public void FoodsFromAQuestLastTheirTimeLeft()
		{
			List<QuestMeal> lasting = new List<QuestMeal> { new QuestMeal { Item = "Bread", Left = 2f }, new QuestMeal { Item = "Stew", Left = 0f } };
			List<VikingFood.Meal> meals = VikingFood.MealsFrom(lasting, 1000L);
			Assert.Equal(new List<VikingFood.Meal> { Meal("Bread".GetStableHashCode(), 1000L + 2L * System.TimeSpan.TicksPerSecond) }, meals);
		}

		/// <summary>
		/// Checks that a viking's max health is the base health and what its food adds, the way a player's is
		/// </summary>
		/// <param name="foodHealth">What its food adds</param>
		/// <param name="expected">Its max health</param>
		[Theory]
		[InlineData(0f, 25f)]
		[InlineData(90f, 115f)]
		[InlineData(325f, 350f)]
		public void MaxHealthIsTheBaseAndFood(float foodHealth, float expected)
		{
			Assert.Equal(expected, VikingFood.MaxHealth(foodHealth), 3);
		}

		/// <summary>
		/// Checks that a food is stamina food when it gives more stamina than health, like carrot soup or turnip stew, and
		/// not otherwise, like cooked meat or deer stew
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="stamina">Its stamina</param>
		/// <param name="expected">Whether it's stamina food</param>
		[Theory]
		[InlineData(15f, 45f, true)]
		[InlineData(18f, 55f, true)]
		[InlineData(30f, 10f, false)]
		[InlineData(45f, 15f, false)]
		[InlineData(20f, 20f, false)]
		public void StaminaFoodGivesMoreStaminaThanHealth(float health, float stamina, bool expected)
		{
			Assert.Equal(expected, VikingFood.IsStamina(health, stamina));
		}

		/// <summary>
		/// Checks that a viking keeping its foods up eats one again once it wouldn't last as long as it has to - once it
		/// has nearly run out when it needn't last, and never before half of it has worn off
		/// </summary>
		/// <param name="lastFor">How long the food has to last, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <param name="expected">The share of it left at which it's eaten again</param>
		[Theory]
		[InlineData(0f, 900f, 0.1f)]
		[InlineData(45f, 900f, 0.1f)]
		[InlineData(270f, 900f, 0.3f)]
		[InlineData(450f, 900f, 0.5f)]
		[InlineData(650f, 900f, 0.5f)]
		[InlineData(650f, 0f, 0.1f)]
		public void FoodIsEatenAgainOnceItWouldntLast(float lastFor, float burnTime, float expected)
		{
			Assert.Equal(expected, VikingFood.AgainShare(lastFor, burnTime), 4);
		}

		/// <summary>
		/// Checks how long it is until the next dawn, at 6:00 on the clock - through the night after midnight, at dusk and
		/// in the evening, and by day - counting the night's hours shorter than the day's
		/// </summary>
		/// <param name="dayFraction">The time of day on the clock</param>
		/// <param name="expected">How long until dawn, in seconds, in a 1200 second day</param>
		[Theory]
		[InlineData(0f, 180f)]
		[InlineData(0.2f, 36f)]
		[InlineData(0.25f, 0f)]
		[InlineData(0.5f, 780f)]
		[InlineData(0.71f, 427.2f)]
		[InlineData(0.75f, 360f)]
		[InlineData(0.9f, 252f)]
		public void SecondsToDawnCountToTheNextDawn(float dayFraction, float expected)
		{
			Assert.Equal(expected, VikingFood.SecondsToDawn(dayFraction, 1200f), 2);
		}

		/// <summary>
		/// Checks that a village keeps one stamina meal for each of its vikings, and always one
		/// </summary>
		/// <param name="vikings">How many vikings it has</param>
		/// <param name="expected">How many it keeps</param>
		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 1)]
		[InlineData(12, 12)]
		public void VillagesKeepAStaminaMealEach(int vikings, int expected)
		{
			Assert.Equal(expected, VillageLife.StaminaKeep(vikings));
		}
	}
}
