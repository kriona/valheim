using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what happens to vikings out on a quest - what their tools get done, what they find and carry home, how hurt
	/// they come back and what they eat and drink - and how it's noted and where they go
	/// </summary>
	public class QuestSimTests
	{
		[Fact]
		public void ToolsSwingTogetherUntilTheresEnough()
		{
			List<QuestTool> tools = new List<QuestTool>
			{
				new QuestTool { Damage = 10f, Durability = 100f, Drain = 1f },
				new QuestTool { Damage = 10f, Durability = 100f, Drain = 1f }
			};
			GatherResult result = QuestSim.Gather(10, 20f, tools, 2f, 1f);
			Assert.Equal(10, result.Units);
			Assert.Equal(10, result.Hits[0]);
			Assert.Equal(10, result.Hits[1]);
			Assert.Equal(20f, result.Seconds, 3);
			Assert.Equal(90f, result.DurabilityLeft[0], 3);
		}

		[Fact]
		public void MoreToolsTakeLessTime()
		{
			List<QuestTool> one = new List<QuestTool> { new QuestTool { Damage = 10f, Durability = 1000f, Drain = 1f } };
			List<QuestTool> three = new List<QuestTool>
			{
				new QuestTool { Damage = 10f, Durability = 1000f, Drain = 1f },
				new QuestTool { Damage = 10f, Durability = 1000f, Drain = 1f },
				new QuestTool { Damage = 10f, Durability = 1000f, Drain = 1f }
			};
			Assert.True(QuestSim.Gather(30, 10f, three, 1f, 1f).Seconds < QuestSim.Gather(30, 10f, one, 1f, 1f).Seconds);
		}

		[Fact]
		public void AToolThatBreaksStopsShort()
		{
			List<QuestTool> tools = new List<QuestTool> { new QuestTool { Damage = 10f, Durability = 5f, Drain = 1f } };
			GatherResult result = QuestSim.Gather(100, 10f, tools, 1f, 1f);
			Assert.Equal(5, result.Units);
			Assert.Equal(0f, result.DurabilityLeft[0], 3);
		}

		[Fact]
		public void TheWorldsDurabilityRateWearsToolsFaster()
		{
			List<QuestTool> tools = new List<QuestTool> { new QuestTool { Damage = 10f, Durability = 100f, Drain = 1f } };
			Assert.Equal(80f, QuestSim.Gather(10, 10f, tools, 1f, 2f).DurabilityLeft[0], 3);
		}

		[Fact]
		public void NoToolsGetNothing()
		{
			GatherResult result = QuestSim.Gather(10, 10f, new List<QuestTool>(), 1f, 1f);
			Assert.Equal(0, result.Units);
			Assert.Equal(0f, result.Seconds, 3);
		}

		/// <summary>
		/// Checks that tools with time enough get all that's wanted, those without only as much as there's time for, and
		/// at least one however short it is
		/// </summary>
		[Fact]
		public void TimeRunningOutStopsTheWork()
		{
			List<QuestTool> tools = new List<QuestTool> { new QuestTool { Damage = 10f, Durability = 1000f, Drain = 1f } };
			Assert.Equal(20, QuestSim.GatherWithin(20, 50f, tools, 1f, 1f, float.MaxValue).Units);
			GatherResult half = QuestSim.GatherWithin(20, 50f, tools, 1f, 1f, 50f);
			Assert.Equal(10, half.Units);
			Assert.Equal(50, half.Hits[0]);
			Assert.Equal(1, QuestSim.GatherWithin(20, 50f, tools, 1f, 1f, 2f).Units);
		}

		[Fact]
		public void CarryingIsLimitedByWeightAndSlots()
		{
			List<CarrySpace> spaces = new List<CarrySpace>
			{
				new CarrySpace { WeightRoom = 100f, FreeSlots = 10 },
				new CarrySpace { WeightRoom = 1000f, FreeSlots = 1 }
			};
			Assert.Equal(10 + 30, QuestSim.CarryUnits(spaces, 10f, 30));
		}

		[Fact]
		public void ShareSpreadsTheLoadAndLeavesWhatDoesntFit()
		{
			List<CarrySpace> spaces = new List<CarrySpace>
			{
				new CarrySpace { WeightRoom = 60f, FreeSlots = 5 },
				new CarrySpace { WeightRoom = 60f, FreeSlots = 5 }
			};
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("CopperOre", 10), new KeyValuePair<string, int>("Amber", 5) };
			List<Dictionary<string, int>> shares = QuestSim.Share(found, spaces, (string item) => ((item == "CopperOre") ? 10f : 1f), (string item) => 30);
			Assert.Equal(5, shares[0]["CopperOre"]);
			Assert.Equal(5, shares[1]["CopperOre"]);
			Assert.Equal(5, shares[0]["Amber"] + shares[1]["Amber"]);
		}

		[Fact]
		public void ShareLeavesWhatNoOneHasRoomFor()
		{
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 60f, FreeSlots = 5 } };
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("CopperOre", 20) };
			List<Dictionary<string, int>> shares = QuestSim.Share(found, spaces, (string item) => 10f, (string item) => 30);
			Assert.Equal(6, shares[0]["CopperOre"]);
		}

		[Fact]
		public void ShareNeedsASlotForANewStack()
		{
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 1000f, FreeSlots = 1 } };
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("A", 3), new KeyValuePair<string, int>("B", 3) };
			List<Dictionary<string, int>> shares = QuestSim.Share(found, spaces, (string item) => 1f, (string item) => 2);
			Assert.Equal(2, shares[0]["A"]);
			Assert.False(shares[0].ContainsKey("B"));
		}

		[Fact]
		public void ACreaturesDropsRollOnTheirOwn()
		{
			LootTable table = new LootTable { Picks = false };
			table.Drops.Add(new LootDrop { Item = "TrollHide", Min = 5, Max = 5, Chance = 1f });
			table.Drops.Add(new LootDrop { Item = "Coins", Min = 10, Max = 10, Chance = 0f });
			Dictionary<string, int> tally = new Dictionary<string, int>();
			QuestSim.Roll(table, new System.Random(1), tally);
			Assert.Equal(5, tally["TrollHide"]);
			Assert.False(tally.ContainsKey("Coins"));
		}

		[Fact]
		public void AChestPicksItsDrops()
		{
			LootTable table = new LootTable { Picks = true, PicksMin = 3, PicksMax = 3, OneOfEach = true };
			table.Drops.Add(new LootDrop { Item = "Amber", Min = 1, Max = 1, Weight = 1f });
			table.Drops.Add(new LootDrop { Item = "Coins", Min = 2, Max = 2, Weight = 1f });
			table.Drops.Add(new LootDrop { Item = "Ruby", Min = 1, Max = 1, Weight = 1f });
			Dictionary<string, int> tally = new Dictionary<string, int>();
			QuestSim.Roll(table, new System.Random(7), tally);
			Assert.Equal(1, tally["Amber"]);
			Assert.Equal(2, tally["Coins"]);
			Assert.Equal(1, tally["Ruby"]);
		}

		[Fact]
		public void ATableThatNeverDropsDropsNothing()
		{
			LootTable table = new LootTable { Picks = true, Chance = 0f };
			table.Drops.Add(new LootDrop { Item = "Amber" });
			Dictionary<string, int> tally = new Dictionary<string, int>();
			QuestSim.Roll(table, new System.Random(3), tally);
			Assert.Empty(tally);
		}

		[Fact]
		public void SkillFindsMore()
		{
			Dictionary<string, int> tally = new Dictionary<string, int> { { "Raspberry", 10 } };
			QuestSim.ApplyBonus(tally, QuestSim.SkillBonus(100f));
			Assert.Equal(15, tally["Raspberry"]);
			Assert.Equal(0f, QuestSim.SkillBonus(0f), 3);
		}

		[Theory]
		[InlineData(0f, 0.4f)]
		[InlineData(50f, 0.7f)]
		[InlineData(100f, 1f)]
		[InlineData(150f, 1f)]
		public void SkillFactorIsTheGamesAverage(float level, float expected)
		{
			Assert.Equal(expected, QuestSim.SkillFactor(level), 3);
		}

		[Fact]
		public void HarmGrowsWithAHarderBiomeAndFewerVikings()
		{
			float even = QuestSim.Harm(QuestKind.RaidCrypts, 2, 2, 3, 3, 1800f, 100f);
			Assert.Equal(100f * QuestSim.Danger(QuestKind.RaidCrypts), even, 3);
			Assert.Equal(even * 2f, QuestSim.Harm(QuestKind.RaidCrypts, 3, 2, 3, 3, 1800f, 100f), 3);
			Assert.Equal(even / 2f, QuestSim.Harm(QuestKind.RaidCrypts, 1, 2, 3, 3, 1800f, 100f), 3);
			Assert.True(QuestSim.Harm(QuestKind.RaidCrypts, 2, 2, 6, 3, 1800f, 100f) < even);
			Assert.True(QuestSim.Harm(QuestKind.RaidCrypts, 2, 2, 1, 3, 1800f, 100f) > even);
		}

		[Theory]
		[InlineData(0, 0.1f)]
		[InlineData(-1, 0.05f)]
		[InlineData(-3, 0.01f)]
		[InlineData(-4, 0f)]
		[InlineData(-7, 0f)]
		[InlineData(4, 1.6f)]
		public void HarmHasNoCapAndRoundsDownToWholeHundredths(int gap, float expected)
		{
			// Eikthyr's danger of 0.6 for his 5 minutes is a tenth of a viking's health at its own biome
			Assert.Equal(expected, QuestSim.HarmShare(0.6f, gap, 2, 2, 300f), 4);
		}

		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(0.1f, 0f)]
		[InlineData(0.36f, 0f)]
		[InlineData(0.4f, 0.012f)]
		[InlineData(0.6f, 0.027f)]
		[InlineData(1f, 0.075f)]
		[InlineData(3f, 0.075f)]
		public void DeathOnAQuestGoesByTheSquareOfItsHarmFromOnePercent(float harmShare, float expected)
		{
			Assert.Equal(expected, QuestSim.DeathChance(harmShare), 5);
		}

		[Fact]
		public void NoQuestIsExpectedToKillAVikingOfItsOwnBiome()
		{
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				Assert.False(QuestSim.ExpectedToDie(kind, 0));
			}
		}

		[Fact]
		public void VikingsFarBehindAQuestStayHome()
		{
			// A crypt raid takes 60% of a Swamp viking's health, so a Black Forest one would lose all of it
			Assert.False(QuestSim.ExpectedToDie(QuestKind.RaidCrypts, 0));
			Assert.True(QuestSim.ExpectedToDie(QuestKind.RaidCrypts, 1));
			// A fuling raid takes 53% of a Plains viking's health, and a Mountains one would lose all of it
			Assert.True(QuestSim.ExpectedToDie(QuestKind.HuntGoblins, 1));
			Assert.False(QuestSim.ExpectedToDie(QuestKind.KillEikthyr, 2));
		}

		/// <summary>
		/// Makes a food a viking carries on a quest
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="health">The health it adds</param>
		/// <param name="burn">How long it lasts, in seconds</param>
		/// <param name="count">How many of it</param>
		/// <param name="regen">How much it heals every tick</param>
		/// <param name="from">When the viking has it, in seconds from when it set out</param>
		/// <returns>The food</returns>
		private static QuestFood Food(string item, float health, float burn, int count, float regen = 0f, float from = 0f)
		{
			return(new QuestFood { Item = item, Health = health, Burn = burn, Count = count, Regen = regen, From = from });
		}

		/// <summary>
		/// Works out what a viking eats of three foods of 60 health, each healing 2 a tick and lasting 3000 seconds
		/// </summary>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <returns>What it eats</returns>
		internal static QuestMeals FullSet(float seconds)
		{
			List<QuestFood> carried = new List<QuestFood> { Food("A", 60f, 3000f, 1, 2f), Food("B", 60f, 3000f, 1, 2f), Food("C", 60f, 3000f, 1, 2f) };
			return(QuestSim.Eat(new List<QuestMeal>(), carried, seconds));
		}

		/// <summary>
		/// Works out what a viking eats on a short trip who has eaten a food lasting so long that it barely fades, keeping
		/// its max health where it is, with nothing to heal it
		/// </summary>
		/// <param name="maxHealth">Its max health</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <returns>What it eats</returns>
		private static QuestMeals Steady(float maxHealth, float seconds)
		{
			List<QuestMeal> eating = new List<QuestMeal> { new QuestMeal { Item = "Steady", Health = maxHealth - VikingFood.BaseHealth, Burn = 1e9f, Left = 1e9f } };
			return(QuestSim.Eat(eating, new List<QuestFood>(), seconds));
		}

		[Fact]
		public void VikingsGoOnWithTheirFoodAndEatWhenAPlaceIsFree()
		{
			// Bread has 100 seconds left as they set out, so the stew and the berries fill the other two places; once
			// the bread wears off there's nothing new to eat, so the second stew waits for the first to wear off
			List<QuestMeal> eating = new List<QuestMeal> { new QuestMeal { Item = "Bread", Health = 30f, Burn = 1000f, Left = 100f } };
			List<QuestFood> carried = new List<QuestFood> { Food("Stew", 20f, 500f, 2), Food("Berries", 10f, 500f, 1) };
			QuestMeals meals = QuestSim.Eat(eating, carried, 1200f);
			Assert.Equal(2, meals.Eaten["Stew"]);
			Assert.Equal(1, meals.Eaten["Berries"]);
			Assert.False(meals.Eaten.ContainsKey("Bread"));
			Assert.Empty(meals.Lasting);
			Assert.Equal(2, carried[0].Count);
		}

		[Fact]
		public void VikingsNeverEatTwoOfAFoodAtOnce()
		{
			QuestMeals meals = QuestSim.Eat(new List<QuestMeal>(), new List<QuestFood> { Food("Stew", 20f, 1000f, 3) }, 2500f);
			Assert.Equal(3, meals.Eaten["Stew"]);
			Assert.Single(meals.Lasting);
			Assert.Equal(500f, meals.Lasting[0].Left, 3);
		}

		[Fact]
		public void VikingsKeepAllThreePlacesFull()
		{
			List<QuestFood> carried = new List<QuestFood> { Food("A", 20f, 1000f, 2), Food("B", 20f, 1000f, 2), Food("C", 20f, 1000f, 2) };
			QuestMeals meals = QuestSim.Eat(new List<QuestMeal>(), carried, 1500f);
			Assert.Equal(2, meals.Eaten["A"]);
			Assert.Equal(2, meals.Eaten["B"]);
			Assert.Equal(2, meals.Eaten["C"]);
			Assert.Equal(3, meals.Lasting.Count);
		}

		[Fact]
		public void VikingsEatWhatTheyFindOnceTheyFindIt()
		{
			QuestMeals meals = QuestSim.Eat(new List<QuestMeal>(), new List<QuestFood> { Food("Berries", 10f, 500f, 1, 0f, 600f) }, 1000f);
			Assert.Equal(1, meals.Eaten["Berries"]);
			Assert.Equal(600f, meals.Bites[0].Start, 3);
			Assert.Equal(100f, meals.Lasting[0].Left, 3);
		}

		[Fact]
		public void VikingsEatNoMoreThanTheMostTheyMay()
		{
			List<QuestFood> carried = new List<QuestFood> { Food("A", 20f, 100f, 10), Food("B", 20f, 100f, 10), Food("C", 20f, 100f, 10) };
			QuestMeals meals = QuestSim.Eat(new List<QuestMeal>(), carried, 10000f, 2);
			Assert.Equal(1, meals.Eaten["A"]);
			Assert.Equal(1, meals.Eaten["B"]);
			Assert.False(meals.Eaten.ContainsKey("C"));
		}

		[Fact]
		public void FoodSetsVikingsMaxHealthWhileTheyreOut()
		{
			List<QuestFood> carried = new List<QuestFood> { Food("A", 60f, 1000f, 1), Food("B", 60f, 1000f, 1), Food("C", 60f, 1000f, 1) };
			// Just eaten, three foods of 60 add 180 to the base 25
			Assert.Equal(205f, QuestSim.Eat(new List<QuestMeal>(), carried, 0f).EndMaxHealth, 3);
			// Fading as they wear off, they add 180 / 1.3 on average, and once worn off leave the base
			QuestMeals meals = QuestSim.Eat(new List<QuestMeal>(), carried, 1000f);
			Assert.InRange(meals.MaxHealth, 160f, 167f);
			Assert.Equal(VikingFood.BaseHealth, meals.EndMaxHealth, 3);
			Assert.Empty(meals.Lasting);
		}

		[Fact]
		public void BetterFoodRaisesVikingsMaxHealthOnAQuest()
		{
			List<QuestFood> plain = new List<QuestFood> { Food("A", 20f, 1800f, 1), Food("B", 20f, 1800f, 1), Food("C", 20f, 1800f, 1) };
			List<QuestFood> rich = new List<QuestFood> { Food("A", 80f, 1800f, 1), Food("B", 80f, 1800f, 1), Food("C", 80f, 1800f, 1) };
			QuestMeals plainMeals = QuestSim.Eat(new List<QuestMeal>(), plain, 900f);
			QuestMeals richMeals = QuestSim.Eat(new List<QuestMeal>(), rich, 900f);
			// Over the first half of their time, three foods of 20 add about 55 to the base on average
			Assert.InRange(plainMeals.MaxHealth, 75f, 85f);
			Assert.True(richMeals.MaxHealth > 200f);
			Assert.True(richMeals.EndMaxHealth > 200f);
		}

		[Fact]
		public void FoodsLastingAtTheEndKeepTheirTimeLeft()
		{
			List<QuestMeal> eating = new List<QuestMeal> { new QuestMeal { Item = "Bread", Health = 30f, Burn = 1000f, Left = 900f } };
			QuestMeals meals = QuestSim.Eat(eating, new List<QuestFood>(), 300f);
			Assert.Single(meals.Lasting);
			Assert.Equal("Bread", meals.Lasting[0].Item);
			Assert.Equal(600f, meals.Lasting[0].Left, 3);
		}

		[Fact]
		public void VikingsPackWhatTheyWouldEatOnTheQuest()
		{
			// Three foods lasting 1000 seconds are eaten at the start, at 1000 and at 2000
			List<QuestFood> ranked = new List<QuestFood> { Food("A", 0f, 1000f, 10), Food("B", 0f, 1000f, 10), Food("C", 0f, 1000f, 10) };
			Dictionary<string, int> picks = QuestSim.Pack(new List<QuestMeal>(), ranked, 2500f, 9, new Dictionary<string, int>());
			Assert.Equal(3, picks["A"]);
			Assert.Equal(3, picks["B"]);
			Assert.Equal(3, picks["C"]);
		}

		[Fact]
		public void VikingsPackByHowLongTheirFoodLasts()
		{
			Dictionary<string, int> none = new Dictionary<string, int>();
			Assert.Equal(1, QuestSim.Pack(new List<QuestMeal>(), new List<QuestFood> { Food("A", 0f, 3000f, 10) }, 2500f, 9, none)["A"]);
			Assert.Equal(5, QuestSim.Pack(new List<QuestMeal>(), new List<QuestFood> { Food("A", 0f, 500f, 10) }, 2500f, 9, none)["A"]);
		}

		[Fact]
		public void VikingsPackLessForWhatTheyveEaten()
		{
			// Still eating A for the whole quest, they only take B
			List<QuestMeal> eating = new List<QuestMeal> { new QuestMeal { Item = "A", Health = 30f, Burn = 3000f, Left = 2000f } };
			List<QuestFood> ranked = new List<QuestFood> { Food("A", 30f, 3000f, 10), Food("B", 20f, 3000f, 10) };
			Dictionary<string, int> picks = QuestSim.Pack(eating, ranked, 1500f, 9, new Dictionary<string, int>());
			Assert.False(picks.ContainsKey("A"));
			Assert.Equal(1, picks["B"]);
		}

		[Fact]
		public void VikingsPackNoMoreThanTheMost()
		{
			List<QuestFood> ranked = new List<QuestFood> { Food("A", 0f, 100f, 10), Food("B", 0f, 100f, 10), Food("C", 0f, 100f, 10) };
			Dictionary<string, int> picks = QuestSim.Pack(new List<QuestMeal>(), ranked, 10000f, 9, new Dictionary<string, int>());
			int total = 0;
			foreach (int count in picks.Values)
			{
				total += count;
			}
			Assert.Equal(9, total);
		}

		[Fact]
		public void VikingsPackCountingTheFoodTheyCarry()
		{
			List<QuestFood> ranked = new List<QuestFood> { Food("A", 0f, 1000f, 10), Food("B", 0f, 1000f, 10) };
			Dictionary<string, int> picks = QuestSim.Pack(new List<QuestMeal>(), ranked, 2500f, 9, new Dictionary<string, int> { { "A", 2 } });
			Assert.Equal(1, picks["A"]);
			Assert.Equal(3, picks["B"]);
		}

		[Fact]
		public void VikingsPackTheirStrongestFoodForAFight()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("Neck", 25f, 0f, 1), Food("Deer", 35f, 0f, 1), Food("Stew", 45f, 0f, 1), Food("Berries", 8f, 0f, 1) };
			QuestSim.Rank(foods, true, false);
			Assert.Equal(new[] { "Stew", "Deer", "Neck", "Berries" }, foods.ConvertAll((QuestFood food) => food.Item));
		}

		[Fact]
		public void VikingsTravelOnTheWeakestFood()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("Neck", 25f, 0f, 1), Food("Deer", 35f, 0f, 1), Food("Stew", 45f, 0f, 1), Food("Berries", 8f, 0f, 1) };
			QuestSim.Rank(foods, false, false);
			Assert.Equal(new[] { "Berries", "Neck", "Deer", "Stew" }, foods.ConvertAll((QuestFood food) => food.Item));
		}

		[Fact]
		public void CityVikingsTravelOnTheDvergrFoodsFirst()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("LoxPie", 75f, 4f, 1), Food("MisthareSupreme", 85f, 5f, 1), Food("OnionSoup", 12f, 1f, 1), Food("MeatPlatter", 80f, 5f, 1) };
			QuestSim.Rank(foods, false, true);
			Assert.Equal(new[] { "MeatPlatter", "MisthareSupreme", "OnionSoup", "LoxPie" }, foods.ConvertAll((QuestFood food) => food.Item));
			// A fight takes the strongest first for them too
			QuestSim.Rank(foods, true, true);
			Assert.Equal(new[] { "MisthareSupreme", "MeatPlatter", "LoxPie", "OnionSoup" }, foods.ConvertAll((QuestFood food) => food.Item));
		}

		/// <summary>
		/// Checks that a viking from a city low on food takes the strongest food on a quest that doesn't fight too, after
		/// the Dvergr foods, even one stronger than they are
		/// </summary>
		[Fact]
		public void VikingsFromACityLowOnFoodTravelOnTheStrongestFood()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("OnionSoup", 12f, 1f, 1), Food("LoxPie", 95f, 4f, 1), Food("CookedLoxMeat", 50f, 4f, 1), Food("MeatPlatter", 80f, 5f, 1) };
			QuestSim.Rank(foods, false, true, false, true);
			Assert.Equal(new[] { "MeatPlatter", "LoxPie", "CookedLoxMeat", "OnionSoup" }, foods.ConvertAll((QuestFood food) => food.Item));
		}

		[Fact]
		public void FoodHealsVikingsOnTheWay()
		{
			// Three foods healing 2 each heal 6 a tick, for 10 ticks
			float health = QuestSim.Health(FullSet(100f), 50f, 0f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _);
			Assert.Equal(110f, health, 1);
		}

		[Fact]
		public void HarmIsHealedByFoodOnTheWayHome()
		{
			// Fully fed at 205, harmed by 100 at once, then healed 6 a tick for 10 ticks
			float fed = QuestSim.Health(FullSet(100f), 1000f, 100f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _);
			Assert.InRange(fed, 163f, 166f);
			// With no food healing it, the harm stays
			Assert.Equal(65f, QuestSim.Health(Steady(115f, 100f), 115f, 50f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _), 2);
		}

		[Fact]
		public void HarmSpreadOverTheWorkIsAllTaken()
		{
			// Harmed by 60 over the middle 60 of 100 seconds, with nothing to heal it
			Assert.Equal(40f, QuestSim.Health(Steady(100f, 100f), 100f, 60f, 20f, 80f, 100f, 0, 0f, 0f, out int _, out float _), 2);
		}

		[Fact]
		public void FoodHealsHarmSpreadOverTheWorkAsItsTaken()
		{
			// Harmed by 6 a tick for 10 ticks while healing 6 a tick, a viking at its max health stays there, where the
			// same harm taken all at the end has no time to heal
			float spread = QuestSim.Health(FullSet(100f), 1000f, 60f, 0f, 100f, 100f, 0, 0f, 0f, out int _, out float _);
			float atOnce = QuestSim.Health(FullSet(100f), 1000f, 60f, 100f, 100f, 100f, 0, 0f, 0f, out int _, out float _);
			Assert.True(spread > atOnce);
		}

		[Fact]
		public void BadlyHurtVikingsDrinkAPotion()
		{
			float health = QuestSim.Health(Steady(100f, 100f), 100f, 90f, 0f, 0f, 100f, 2, 50f, 120f, out int drunk, out float healed);
			Assert.Equal(1, drunk);
			Assert.Equal(60f, health, 2);
			Assert.Equal(50f, healed, 2);
		}

		/// <summary>
		/// Checks that a viking on a quest drinks another healing mead only once the last one's cooldown is over, however
		/// badly hurt it is, and only while it's badly hurt
		/// </summary>
		[Fact]
		public void VikingsWaitOutAMeadsCooldownBeforeTheNext()
		{
			// 150 harm over 100 seconds of work, with meads that heal 30: badly hurt at 50 seconds, and again 120 later
			QuestSim.Health(Steady(100f, 100f), 100f, 150f, 0f, 100f, 100f, 5, 30f, 120f, out int waiting, out float _);
			Assert.Equal(1, waiting);
			QuestSim.Health(Steady(100f, 100f), 100f, 150f, 0f, 100f, 100f, 5, 30f, 10f, out int ready, out float _);
			Assert.True(ready > 1);
			QuestSim.Health(Steady(100f, 100f), 100f, 40f, 0f, 100f, 100f, 5, 30f, 0f, out int unhurt, out float _);
			Assert.Equal(0, unhurt);
		}

		[Fact]
		public void VikingsNeverComeHomeDead()
		{
			QuestMeals steady = Steady(100f, 100f);
			Assert.Equal(100f * QuestSim.HealthFloor, QuestSim.Health(steady, 100f, 10000f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _), 2);
			Assert.Equal(100f, QuestSim.Health(steady, 100f, 0f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _), 2);
		}

		/// <summary>
		/// Works out what a Dvergr of 350 health carrying four foods eats and its health as it gets home, harmed at once
		/// as it sets out
		/// </summary>
		/// <param name="start">Its health as it sets out</param>
		/// <param name="harm">The harm it takes, in health</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <param name="meals">Set to what it ate</param>
		/// <returns>Its health as it gets home</returns>
		private static float DvergrHealth(float start, float harm, float seconds, out QuestMeals meals)
		{
			List<QuestFood> carried = new List<QuestFood> { Food("A", 80f, 3000f, 2, 5f), Food("B", 10f, 3000f, 1, 4f), Food("C", 40f, 3000f, 1, 3f), Food("D", 90f, 3000f, 1, 2f) };
			meals = QuestSim.EatToHeal(new List<QuestMeal>(), carried, 350f);
			return(QuestSim.Health(meals, start, harm, 0f, 0f, seconds, 0, 0f, 0f, out int _, out float _));
		}

		[Fact]
		public void ADvergrsMaxHealthIsItsOwnWhateverItEats()
		{
			float health = DvergrHealth(1000f, 0f, 100f, out QuestMeals meals);
			Assert.Equal(350f, meals.MaxHealth, 3);
			Assert.Equal(350f, meals.EndMaxHealth, 3);
			Assert.Equal(350f, health, 3);
			// Eating and going hungry leave it alike
			DvergrHealth(100f, 0f, 100f, out QuestMeals hurt);
			Assert.Equal(350f, hurt.EndMaxHealth, 3);
			Assert.Equal(1000f, QuestSim.Health(QuestSim.EatToHeal(new List<QuestMeal>(), new List<QuestFood>(), 1000f), 1000f, 0f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _), 3);
		}

		[Fact]
		public void DvergrEatNothingWhileTheyreNotHurt()
		{
			// Three quarters of 350 is 262.5
			Assert.Equal(270f, DvergrHealth(270f, 0f, 1000f, out QuestMeals meals), 3);
			Assert.Empty(meals.Eaten);
			Assert.Empty(meals.Lasting);
			DvergrHealth(350f, 80f, 1000f, out QuestMeals scratched);
			Assert.Empty(scratched.Eaten);
		}

		[Fact]
		public void HurtDvergrEatThreeFoodsAndHealByThem()
		{
			// The three heal 12 a tick - from the start when it sets out hurt, for 10 ticks
			Assert.Equal(220f, DvergrHealth(100f, 0f, 100f, out QuestMeals meals), 2);
			Assert.Equal(new[] { "A", "B", "C" }, new List<string>(meals.Eaten.Keys));
			Assert.All(meals.Eaten.Values, (int count) => Assert.Equal(1, count));
			Assert.Equal(3, meals.Lasting.Count);
			Assert.Equal(2900f, meals.Lasting[0].Left, 2);
			// Harmed in the first tick, it eats as that ends and heals for the other 9
			Assert.Equal(208f, DvergrHealth(350f, 250f, 100f, out QuestMeals harmed), 2);
			Assert.Equal(3, harmed.Eaten.Count);
		}

		[Fact]
		public void DvergrLeaveTheRestOfTheirFoodOnceTheyreHealed()
		{
			// Its foods wear off after 100 seconds, healing it from 200 to 300, past three quarters
			List<QuestFood> carried = new List<QuestFood> { Food("A", 0f, 105f, 5, 10f) };
			QuestMeals meals = QuestSim.EatToHeal(new List<QuestMeal>(), carried, 350f);
			Assert.Equal(300f, QuestSim.Health(meals, 200f, 0f, 0f, 0f, 1000f, 0, 0f, 0f, out int _, out float _), 2);
			Assert.Equal(1, meals.Eaten["A"]);
			Assert.Equal(5, carried[0].Count);
		}

		[Fact]
		public void DvergrGoOnWithWhatTheyveEaten()
		{
			// One food up already leaves two places, never for a second of the same
			List<QuestMeal> eating = new List<QuestMeal> { new QuestMeal { Item = "A", Regen = 5f, Burn = 3000f, Left = 3000f } };
			List<QuestFood> carried = new List<QuestFood> { Food("A", 0f, 3000f, 1, 5f), Food("B", 0f, 3000f, 1, 4f), Food("C", 0f, 3000f, 1, 3f), Food("D", 0f, 3000f, 1, 2f) };
			QuestMeals meals = QuestSim.EatToHeal(eating, carried, 350f);
			QuestSim.Health(meals, 100f, 0f, 0f, 0f, 100f, 0, 0f, 0f, out int _, out float _);
			Assert.Equal(new[] { "B", "C" }, new List<string>(meals.Eaten.Keys));
		}

		[Fact]
		public void DvergrDrinkAMeadBelowHalfTheirOwnHealth()
		{
			// Left at 200 of 350 it isn't badly hurt, and at 150 it is
			QuestSim.Health(QuestSim.EatToHeal(new List<QuestMeal>(), new List<QuestFood>(), 350f), 350f, 150f, 0f, 0f, 100f, 1, 50f, 120f, out int unhurt, out float _);
			QuestSim.Health(QuestSim.EatToHeal(new List<QuestMeal>(), new List<QuestFood>(), 350f), 350f, 200f, 0f, 0f, 100f, 1, 50f, 120f, out int hurt, out float _);
			Assert.Equal(0, unhurt);
			Assert.Equal(1, hurt);
		}

		[Fact]
		public void DvergrPackTheThreeFoodsThatHealMost()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("Strong", 90f, 1000f, 9, 2f), Food("B", 10f, 1000f, 9, 4f), Food("Long", 10f, 2000f, 9, 4f), Food("C", 10f, 1000f, 9, 3f), Food("A", 10f, 1000f, 9, 6f), Food("None", 90f, 1000f, 9) };
			QuestSim.RankHealing(foods);
			Assert.Equal(new[] { "A", "Long", "B", "C", "Strong", "None" }, foods.ConvertAll((QuestFood food) => food.Item));
			Dictionary<string, int> picks = QuestSim.PackHealing(foods, new Dictionary<string, int>());
			Assert.Equal(new Dictionary<string, int> { { "A", 1 }, { "Long", 1 }, { "B", 1 } }, picks);
		}

		[Fact]
		public void DvergrPackCountingTheFoodTheyCarry()
		{
			List<QuestFood> foods = new List<QuestFood> { Food("A", 0f, 1000f, 9, 6f), Food("B", 0f, 1000f, 9, 4f), Food("C", 0f, 1000f, 9, 3f) };
			Assert.Equal(new Dictionary<string, int> { { "B", 1 }, { "C", 1 } }, QuestSim.PackHealing(foods, new Dictionary<string, int> { { "A", 1 } }));
			Assert.Equal(new Dictionary<string, int> { { "B", 1 } }, QuestSim.PackHealing(foods, new Dictionary<string, int> { { "A", 2 } }));
			Assert.Empty(QuestSim.PackHealing(foods, new Dictionary<string, int> { { "D", 3 } }));
			// Food that heals nothing is never taken, and no food leaves it without any
			Assert.Empty(QuestSim.PackHealing(new List<QuestFood> { Food("None", 90f, 1000f, 9) }, new Dictionary<string, int>()));
		}

		[Fact]
		public void HungryVikingsAreAtTheBaseHealth()
		{
			QuestMeals hungry = QuestSim.Eat(new List<QuestMeal>(), new List<QuestFood>(), 100f);
			Assert.Equal(VikingFood.BaseHealth, hungry.MaxHealth, 3);
			Assert.Equal(VikingFood.BaseHealth, hungry.EndMaxHealth, 3);
		}

		[Fact]
		public void OutcomeSurvivesBeingWrittenAndRead()
		{
			QuestOutcome outcome = new QuestOutcome();
			outcome.Kind = QuestKind.HuntTrolls;
			outcome.Item = "TrollHide";
			outcome.Companions.AddRange(new[] { "Ulf", "Sigrid" });
			outcome.Loot.Add(new KeyValuePair<string, int>("TrollHide", 7));
			outcome.Tool = "AxeBronze";
			outcome.ToolLeft = 12.5f;
			outcome.Used.Add(new KeyValuePair<string, int>("CookedMeat", 3));
			outcome.TorchSeconds = 750f;
			outcome.HealthShare = 0.4f;
			outcome.Skills.Add(new KeyValuePair<int, float>(7, 12f));
			outcome.Kills = 2;
			outcome.SetOutAt = 99L;
			outcome.Village = "Eikvik";
			outcome.Worked = 0.75f;
			QuestOutcome read = QuestOutcome.Decode(outcome.Encode());
			Assert.Equal(outcome.Kind, read.Kind);
			Assert.Equal(outcome.Item, read.Item);
			Assert.Equal(outcome.Companions, read.Companions);
			Assert.Equal(outcome.Loot, read.Loot);
			Assert.Equal(outcome.Tool, read.Tool);
			Assert.Equal(outcome.ToolLeft, read.ToolLeft);
			Assert.Equal(outcome.Used, read.Used);
			Assert.Equal(outcome.TorchSeconds, read.TorchSeconds);
			Assert.Equal(outcome.HealthShare, read.HealthShare);
			Assert.Equal(outcome.Skills, read.Skills);
			Assert.Equal(outcome.Kills, read.Kills);
			Assert.Equal(outcome.SetOutAt, read.SetOutAt);
			Assert.Equal(outcome.Village, read.Village);
			Assert.Equal(outcome.Worked, read.Worked);
			Assert.Null(QuestOutcome.Decode(new byte[0]));
		}

		/// <summary>
		/// Checks that a viking on a quest that works for a share of its time brings home, kills and learns that share, but
		/// always at least one of what the quest is for, with its tool worn by that share
		/// </summary>
		[Fact]
		public void AQuestCutShortBringsBackLess()
		{
			QuestOutcome outcome = new QuestOutcome { Item = "Dandelion", Kills = 10, Tool = "AxeBronze", ToolLeft = 20f };
			outcome.Loot.Add(new KeyValuePair<string, int>("Raspberry", 20));
			outcome.Loot.Add(new KeyValuePair<string, int>("Dandelion", 1));
			outcome.Loot.Add(new KeyValuePair<string, int>("Thistle", 1));
			outcome.CartLoot.Add(new KeyValuePair<string, int>("Raspberry", 40));
			outcome.Skills.Add(new KeyValuePair<int, float>(7, 12f));
			outcome.Cut(1f);
			Assert.Equal(20, outcome.Loot[0].Value);
			Assert.Equal(20f, outcome.WornTo(100f));
			outcome.Cut(0.25f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Raspberry", 5), new KeyValuePair<string, int>("Dandelion", 1) }, outcome.Loot);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Raspberry", 10) }, outcome.CartLoot);
			Assert.Equal(2, outcome.Kills);
			Assert.Equal(3f, outcome.Skills[0].Value, 3);
			Assert.Equal(80f, outcome.WornTo(100f), 3);
			Assert.Equal(10f, outcome.WornTo(10f));
		}

		/// <summary>
		/// Checks that a cart cut to nothing still holds one thing, since it only comes home with something in it
		/// </summary>
		[Fact]
		public void ACartCutShortStillComesHome()
		{
			QuestOutcome outcome = new QuestOutcome { Item = "Wood" };
			outcome.CartLoot.Add(new KeyValuePair<string, int>("RoundLog", 1));
			outcome.Cut(0.3f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("RoundLog", 1) }, outcome.CartLoot);
			Assert.Empty(outcome.Loot);
		}

		/// <summary>
		/// Checks that staying out for the morning runs down the viking's cooldown and Moder's power
		/// </summary>
		[Fact]
		public void StayingOutRunsPowersDown()
		{
			QuestOutcome outcome = new QuestOutcome { UsedPower = true, PowerReady = 900f, ModerLeft = 100f };
			outcome.StayOut(600f);
			Assert.Equal(300f, outcome.PowerReady, 3);
			Assert.True(outcome.ModerLeft <= 0f);
		}

		[Fact]
		public void PlansSurviveBeingWrittenAndRead()
		{
			QuestRecord record = new QuestRecord { Id = "q", Kind = QuestKind.MineCopper, Item = "CopperOre", Amount = 20, ActiveSeconds = 400f, QuestBiome = 1, Wanted = 2 };
			record.Members.Add("a");
			record.Names.Add("Ragna");
			record.Tools.Add("PickaxeAntler");
			MemberPlan plan = new MemberPlan { Tool = "PickaxeAntler", ToolLeft = 30f, Hits = 80, Kills = 1, FightHarm = 0.42f, BareFightHarm = 0.61f };
			plan.Loot.Add(new KeyValuePair<string, int>("CopperOre", 20));
			plan.Spend.Add(new KeyValuePair<string, int>("Amber", 2));
			record.Plans.Add(plan);
			QuestRecord read = QuestRecord.Decode(record.Encode());
			Assert.Equal(20, read.Amount);
			Assert.Equal(400f, read.ActiveSeconds);
			Assert.Equal(1, read.QuestBiome);
			Assert.Equal(2, read.Wanted);
			MemberPlan readPlan = read.PlanOf("a");
			Assert.Equal(plan.Loot, readPlan.Loot);
			Assert.Equal(plan.Tool, readPlan.Tool);
			Assert.Equal(plan.ToolLeft, readPlan.ToolLeft);
			Assert.Equal(plan.Hits, readPlan.Hits);
			Assert.Equal(plan.Kills, readPlan.Kills);
			Assert.Equal(plan.Spend, readPlan.Spend);
			Assert.Equal(plan.FightHarm, readPlan.FightHarm);
			Assert.Equal(plan.BareFightHarm, readPlan.BareFightHarm);
			Assert.Empty(read.PlanOf("nobody").Loot);
			Assert.Equal(-1f, read.PlanOf("nobody").FightHarm);
		}

		[Theory]
		[InlineData("crypt2", "crypt", true)]
		[InlineData("sunkencrypt4", "crypt", false)]
		[InlineData("sunkencrypt4", "sunkencrypt", true)]
		[InlineData("trollcave02", "trollcave", true)]
		[InlineData("hildir_crypt", "crypt", false)]
		[InlineData("mountaincave02", "mountaincave", true)]
		public void BurialChambersAreNotSunkenCrypts(string name, string kind, bool expected)
		{
			Assert.Equal(expected, QuestTargets.Matches(name, kind));
		}

		[Fact]
		public void QuestsGoToTheirOwnPlaces()
		{
			Assert.Equal("eikthyrnir", QuestTargets.LocationOf(QuestKind.KillEikthyr));
			Assert.Equal("vendor_blackforest", QuestTargets.LocationOf(QuestKind.BuyCirclet));
			Assert.Null(QuestTargets.LocationOf(QuestKind.MineCopper));
			Assert.Equal(ResourceBook.Mountain, QuestTargets.BiomeOf(QuestKind.MineSilver, "SilverOre", ResourceBook.Plains));
			Assert.Equal("mountaincave", QuestTargets.LocationOf(QuestKind.RaidFrostCaves));
			Assert.Equal(ResourceBook.Mountain, QuestTargets.BiomeOf(QuestKind.RaidFrostCaves, "JuteRed", ResourceBook.Plains));
			Assert.Equal(ResourceBook.Plains, QuestTargets.BiomeOf(QuestKind.Hunt, "", ResourceBook.Plains));
			Assert.Equal(ResourceBook.BlackForest, QuestTargets.BiomeOf(QuestKind.ChopTrees, "RoundLog", ResourceBook.Swamp));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.ChopTrees, "Wood", ResourceBook.Swamp));
			Assert.Equal(ResourceBook.Mistlands, QuestTargets.BiomeOf(QuestKind.ChopTrees, "YggdrasilWood", ResourceBook.AshLands));
			Assert.Null(QuestTargets.LocationOf(QuestKind.MineStone));
		}

		/// <summary>
		/// Checks that mining stone goes to the village's own biome, but for a Swamp village, which mines in the Black
		/// Forest, and an Ashlands village, which mines in the Mistlands
		/// </summary>
		/// <param name="village">The village's biome</param>
		/// <param name="expected">The biome it mines stone in</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, ResourceBook.Meadows)]
		[InlineData(ResourceBook.BlackForest, ResourceBook.BlackForest)]
		[InlineData(ResourceBook.Swamp, ResourceBook.BlackForest)]
		[InlineData(ResourceBook.Mountain, ResourceBook.Mountain)]
		[InlineData(ResourceBook.Plains, ResourceBook.Plains)]
		[InlineData(ResourceBook.Mistlands, ResourceBook.Mistlands)]
		[InlineData(ResourceBook.AshLands, ResourceBook.Mistlands)]
		[InlineData(ResourceBook.DeepNorth, ResourceBook.DeepNorth)]
		public void StoneIsMinedNearHome(int village, int expected)
		{
			Assert.Equal(expected, QuestTargets.BiomeOf(QuestKind.MineStone, "Stone", village));
		}

		[Fact]
		public void TreasureIsSoldToTheTradersOfTheVillagesBiomeAndThoseBefore()
		{
			Assert.Equal(new List<string> { "hildir_camp" }, QuestTargets.TradersFor(ResourceBook.Meadows));
			Assert.Equal(new List<string> { "hildir_camp", "vendor_blackforest" }, QuestTargets.TradersFor(ResourceBook.BlackForest));
			Assert.Equal(new List<string> { "hildir_camp", "vendor_blackforest", "bogwitch_camp" }, QuestTargets.TradersFor(ResourceBook.Swamp));
			Assert.Equal(3, QuestTargets.TradersFor(ResourceBook.DeepNorth).Count);
			Assert.Null(QuestTargets.LocationOf(QuestKind.SellTreasure));
			Assert.Equal(ResourceBook.Meadows, QuestTargets.BiomeOf(QuestKind.SellTreasure, "", ResourceBook.Meadows));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.SellTreasure, "", ResourceBook.Plains));
		}

		[Theory]
		[InlineData(ResourceBook.Meadows, ResourceBook.Plains, "Hildir")]
		[InlineData(ResourceBook.BlackForest, ResourceBook.Plains, "Haldor")]
		[InlineData(ResourceBook.Swamp, ResourceBook.Plains, "the Bog Witch")]
		[InlineData(-1, ResourceBook.Meadows, "Hildir")]
		[InlineData(-1, ResourceBook.BlackForest, "Haldor")]
		[InlineData(-1, ResourceBook.Mountain, "the Bog Witch")]
		public void TradersAreNamedByTheirCampsBiome(int biome, int village, string expected)
		{
			Assert.Equal(expected, QuestTargets.TraderName(biome, village));
		}

		[Fact]
		public void TheTraderIsNamedInTheLines()
		{
			Assert.Equal("The Bog Witch drives a hard bargain.", QuestSpeech.NameTrader("{trader} drives a hard bargain.", "the Bog Witch"));
			Assert.Equal("Ragna took our amber to Hildir.", QuestSpeech.NameTrader("Ragna took our amber to {trader}.", "Hildir"));
			Assert.Equal("No trader here.", QuestSpeech.NameTrader("No trader here.", "Hildir"));
			Assert.Null(QuestSpeech.NameTrader((string)null, "Hildir"));
		}
	}
}
