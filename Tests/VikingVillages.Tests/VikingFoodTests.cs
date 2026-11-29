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
		/// Checks that a new food fits beside up to two others, but not three
		/// </summary>
		[Fact]
		public void EatsUpToThreeFoods()
		{
			Assert.True(VikingFood.HasRoom(new List<VikingFood.Meal>(), 9, 1000L, 500L));
			Assert.True(VikingFood.HasRoom(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 5000L) }, 9, 1000L, 500L));
			Assert.False(VikingFood.HasRoom(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 5000L), Meal(3, 5000L) }, 9, 1000L, 500L));
		}

		/// <summary>
		/// Checks that a food already eaten is eaten again once less than half of it is left, and not while half or
		/// more is
		/// </summary>
		/// <param name="until">Until when the food eaten lasts, in ticks</param>
		/// <param name="expected">Whether it's eaten again</param>
		[Theory]
		[InlineData(1499L, true)]
		[InlineData(1500L, false)]
		[InlineData(1600L, false)]
		public void EatsTheSameFoodAgainOnceHalfGone(long until, bool expected)
		{
			Assert.Equal(expected, VikingFood.HasRoom(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(9, until) }, 9, 1000L, 500L));
		}

		/// <summary>
		/// Checks that a food already eaten is eaten again once half gone even with three foods eaten, since it takes its
		/// own place
		/// </summary>
		[Fact]
		public void EatsTheSameFoodAgainBesideTwoOthers()
		{
			Assert.True(VikingFood.HasRoom(new List<VikingFood.Meal> { Meal(1, 5000L), Meal(2, 5000L), Meal(9, 1200L) }, 9, 1000L, 500L));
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
		/// Checks that every biome vikings come from has a health floor
		/// </summary>
		[Fact]
		public void EveryBiomeHasAHealthFloor()
		{
			Assert.Equal(VikingGear.Biomes.Length, VikingFood.HealthFloors.Length);
		}

		/// <summary>
		/// Checks each biome's health floor - the base health and the previous biome's three best foods
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="expected">Its floor</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 50f)]
		[InlineData(Heightmap.Biome.BlackForest, 115f)]
		[InlineData(Heightmap.Biome.Swamp, 155f)]
		[InlineData(Heightmap.Biome.Mountain, 175f)]
		[InlineData(Heightmap.Biome.Plains, 195f)]
		[InlineData(Heightmap.Biome.Mistlands, 235f)]
		[InlineData(Heightmap.Biome.AshLands, 270f)]
		[InlineData(Heightmap.Biome.DeepNorth, 325f)]
		public void HealthFloorFollowsThePreviousBiomesFood(Heightmap.Biome biome, float expected)
		{
			Assert.Equal(expected, VikingFood.HealthFloor(VikingGear.IndexOf(biome)));
		}

		/// <summary>
		/// Checks that a biome index out of the table's range gets the nearest biome's floor
		/// </summary>
		[Fact]
		public void HealthFloorKeepsWithinTheTable()
		{
			Assert.Equal(50f, VikingFood.HealthFloor(-1));
			Assert.Equal(325f, VikingFood.HealthFloor(99));
		}

		/// <summary>
		/// Checks that a food raises a viking above its floor when a full set like it would add more than the floor
		/// holds over the base - for a Black Forest floor of 115, more than 30
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="expected">Whether it raises the viking above its floor</param>
		[Theory]
		[InlineData(25f, false)]
		[InlineData(30f, false)]
		[InlineData(35f, true)]
		public void FoodBeatsTheFloorByAThirdOfItOverTheBase(float health, bool expected)
		{
			Assert.Equal(expected, VikingFood.BeatsFloor(health, 115f));
		}

		/// <summary>
		/// Checks that keeping its foods up, a viking eats the weakest food that raises it above its floor before a
		/// stronger one, either of them before one that doesn't, and of those that don't the strongest first
		/// </summary>
		[Fact]
		public void TopsUpOnTheWeakestFoodAboveTheFloor()
		{
			Assert.True(VikingFood.TopUpOrder(35f, 1f, 45f, 1f, 115f) < 0);
			Assert.True(VikingFood.TopUpOrder(45f, 1f, 25f, 1f, 115f) < 0);
			Assert.True(VikingFood.TopUpOrder(25f, 1f, 8f, 1f, 115f) < 0);
			Assert.True(VikingFood.TopUpOrder(35f, 1f, 35f, 3f, 115f) < 0);
			Assert.Equal(0, VikingFood.TopUpOrder(35f, 2f, 35f, 2f, 115f));
		}

		/// <summary>
		/// Checks that a food raises a viking's max health only when what it adds lifts it past its floor, by at least a
		/// point - a Mountains viking at a floor of 175, eating 110 already, gains from a wolf meat of 45 only past 150
		/// </summary>
		[Fact]
		public void FoodRaisesMaxHealthOnlyPastTheFloor()
		{
			// 25 + 110 + 45 = 180, above 175
			Assert.True(VikingFood.RaisesMaxHealth(175f, 110f, 0f, 45f));
			// 25 + 90 + 45 = 160, still below the floor
			Assert.False(VikingFood.RaisesMaxHealth(175f, 90f, 0f, 45f));
			// 25 + 105.5 + 45 = 175.5, under a point above the floor
			Assert.False(VikingFood.RaisesMaxHealth(175f, 105.5f, 0f, 45f));
			// With no floor in the way, any food raises it
			Assert.True(VikingFood.RaisesMaxHealth(50f, 60f, 0f, 8f));
		}

		/// <summary>
		/// Checks that eating a food again counts only what it adds over what's left of it
		/// </summary>
		[Fact]
		public void EatingAFoodAgainRaisesOnlyWhatsWornOff()
		{
			// 25 + 100 + 30 = 155 now; eaten again, its 30 left becomes 35, 160
			Assert.True(VikingFood.RaisesMaxHealth(50f, 130f, 30f, 35f));
			// What's left of it is all of it, so eating it again adds nothing
			Assert.False(VikingFood.RaisesMaxHealth(50f, 130f, 35f, 35f));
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
		/// Checks that a food eaten to keep its foods up is eaten again only once it has nearly run out
		/// </summary>
		/// <param name="until">Until when the food eaten lasts, in ticks</param>
		/// <param name="expected">Whether it's eaten again</param>
		[Theory]
		[InlineData(1099L, true)]
		[InlineData(1100L, false)]
		[InlineData(1499L, false)]
		public void TopsUpTheSameFoodOnceNearlyGone(long until, bool expected)
		{
			// A food lasting 1000 ticks is eaten again with less than a tenth of it left
			long again = (long)(1000L * VikingFood.TopUpShare);
			Assert.Equal(expected, VikingFood.HasRoom(new List<VikingFood.Meal> { Meal(9, until) }, 9, 1000L, again));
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
		/// Checks that a viking's max health is the base and its food when that's above its floor, and the floor when
		/// it isn't
		/// </summary>
		/// <param name="foodHealth">What its food adds</param>
		/// <param name="expected">Its max health</param>
		[Theory]
		[InlineData(0f, 325f)]
		[InlineData(250f, 325f)]
		[InlineData(300f, 325f)]
		[InlineData(325f, 350f)]
		public void MaxHealthIsFoodOrTheFloor(float foodHealth, float expected)
		{
			Assert.Equal(expected, VikingFood.MaxHealth(325f, foodHealth), 3);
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
