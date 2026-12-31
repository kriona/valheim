using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much a village sells to a wandering merchant, and what it buys with its coins and the weight its viking
	/// can carry
	/// </summary>
	public class TraderVillageTests
	{
		/// <summary>
		/// Checks that a village sells all it holds past what it keeps, down to one
		/// </summary>
		[Fact]
		public void SellsAllPastWhatItKeeps()
		{
			Assert.Equal(60, TraderVillage.Surplus(160, 100));
			Assert.Equal(1, TraderVillage.Surplus(101, 100));
			Assert.Equal(0, TraderVillage.Surplus(100, 100));
			Assert.Equal(0, TraderVillage.Surplus(30, 100));
			Assert.Equal(3, TraderVillage.Surplus(3, 0));
		}

		/// <summary>
		/// Checks that a village sells only as much of a food as leaves it well stocked, and none when it isn't
		/// </summary>
		[Fact]
		public void SellsFoodOnlyWhileWellStocked()
		{
			Assert.Equal(60, TraderVillage.FoodSurplus(60, 200));
			Assert.Equal(19, TraderVillage.FoodSurplus(60, 19));
			Assert.Equal(0, TraderVillage.FoodSurplus(60, -40));
			Assert.Equal(0, TraderVillage.FoodSurplus(0, 200));
		}

		/// <summary>
		/// Checks that a village keeps no idols and two stacks of surtling cores, and that a city sells both the same way
		/// </summary>
		[Fact]
		public void KeepsNoIdolsAndTwoStacksOfCores()
		{
			foreach (string idol in new[] { "Upgrader0Armor", "Upgrader7Weapon" })
			{
				Assert.Equal(0, TraderVillage.Kept(idol, false, 20));
				Assert.Equal(3, CityTraderDeal.LootSale(idol, 3, 20));
			}
			Assert.Equal(20, TraderVillage.Kept("SurtlingCore", false, 10));
			Assert.Equal(0, CityTraderDeal.LootSale("SurtlingCore", 20, 10));
			Assert.Equal(3, CityTraderDeal.LootSale("SurtlingCore", 23, 10));
		}

		/// <summary>
		/// Checks that a village keeps two stacks of anything, and of trophies only the deer's two
		/// </summary>
		[Fact]
		public void KeepsTwoStacksAndTheDeerTrophies()
		{
			Assert.Equal(100, TraderVillage.Kept("Stone", false, 50));
			Assert.Equal(2, TraderVillage.Kept("TrophyDeer", true, 20));
			Assert.Equal(0, TraderVillage.Kept("TrophyBoar", true, 20));
		}

		/// <summary>
		/// Checks that a village sells nothing it holds back for its goal and trinkets, and that what it keeps anyway
		/// counts toward that
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="trophy">Whether it's a trophy</param>
		/// <param name="held">How many the chests hold</param>
		/// <param name="hold">How many the village holds back</param>
		/// <param name="sold">How many it sells</param>
		[Theory]
		[InlineData("TrophyGreydwarfShaman", true, 2, 2, 0)]
		[InlineData("TrophyGreydwarfShaman", true, 2, 1, 1)]
		[InlineData("TrophyGreydwarfShaman", true, 2, 10, 0)]
		[InlineData("TrophyGreydwarfShaman", true, 2, 0, 2)]
		[InlineData("TrophyDeer", true, 6, 1, 4)]
		[InlineData("TrophyDeer", true, 6, 5, 1)]
		[InlineData("Copper", false, 70, 100, 0)]
		[InlineData("Copper", false, 70, 20, 10)]
		public void SellsNothingItHoldsBack(string prefab, bool trophy, int held, int hold, int sold)
		{
			int count = TraderVillage.Surplus(held, TraderVillage.Kept(prefab, trophy, 30));
			Assert.Equal(sold, TraderVillage.PastHold(count, held, hold));
		}

		/// <summary>
		/// Checks that a village is low on arrows with fewer than 100 in its chests and on their way there, of every kind
		/// together, and that nothing else on its way counts
		/// </summary>
		[Fact]
		public void CountsArrowsOnTheirWayToTheChests()
		{
			Assert.True(TraderVillage.LowOnArrows(99, new Dictionary<string, int>()));
			Assert.False(TraderVillage.LowOnArrows(100, new Dictionary<string, int>()));
			Assert.False(TraderVillage.LowOnArrows(0, new Dictionary<string, int> { { "ArrowFlint", 100 } }));
			Assert.False(TraderVillage.LowOnArrows(40, new Dictionary<string, int> { { "ArrowFlint", 30 }, { "ArrowFire", 30 } }));
			Assert.True(TraderVillage.LowOnArrows(40, new Dictionary<string, int> { { "ArrowFlint", 30 }, { "ArrowFire", 29 } }));
			Assert.True(TraderVillage.LowOnArrows(99, new Dictionary<string, int> { { "Tin", 10 }, { "BoltBone", 100 } }));
		}

		/// <summary>
		/// Checks that a village buys the arrows that deal the most damage of those its coins pay for, wherever they're
		/// listed, and the cheaper of two that deal the same
		/// </summary>
		/// <param name="coins">The coins it has</param>
		/// <param name="arrows">The arrows it buys, or null for none</param>
		[Theory]
		[InlineData(1000, "ArrowFire")]
		[InlineData(200, "ArrowFire")]
		[InlineData(199, "ArrowWood")]
		[InlineData(99, null)]
		public void BuysTheBestArrowsItCanPayFor(int coins, string arrows)
		{
			List<TraderVillage.ArrowSet> sets = new List<TraderVillage.ArrowSet>
			{
				new TraderVillage.ArrowSet { Prefab = "ArrowWood", Price = 100, Damage = 22f },
				new TraderVillage.ArrowSet { Prefab = "ArrowFlint", Price = 200, Damage = 27f },
				new TraderVillage.ArrowSet { Prefab = "ArrowCostly", Price = 250, Damage = 33f },
				new TraderVillage.ArrowSet { Prefab = "ArrowFire", Price = 200, Damage = 33f },
				new TraderVillage.ArrowSet { Prefab = "ArrowBronze", Price = 300, Damage = 32f }
			};
			Assert.Equal(arrows, TraderVillage.BestArrows(sets, coins));
		}

		/// <summary>
		/// Makes the arrows an archer carries
		/// </summary>
		/// <param name="arrows">The damage and number of each stack, one after the other</param>
		/// <returns>The stacks</returns>
		private static List<VillageLife.ArrowStack> Quiver(params int[] arrows)
		{
			List<VillageLife.ArrowStack> quiver = new List<VillageLife.ArrowStack>();
			for (int i = 0; i < arrows.Length; i += 2)
			{
				quiver.Add(new VillageLife.ArrowStack(null, arrows[i], true, arrows[i + 1]));
			}
			return(quiver);
		}

		/// <summary>
		/// Checks that an archer would use arrows better than those it has enough of, or any once its quiver is running
		/// short, going by the best it has enough of when it carries several kinds
		/// </summary>
		/// <param name="uses">Whether it would use a set that deals 27 damage</param>
		/// <param name="arrows">The damage and number of each stack it carries, one after the other</param>
		[Theory]
		[InlineData(true)]
		[InlineData(true, 22, 100)]
		[InlineData(false, 27, 100)]
		[InlineData(false, 32, 100)]
		[InlineData(false, 32, 81)]
		[InlineData(true, 32, 80)]
		// Several kinds as good or better are enough together
		[InlineData(false, 32, 50, 33, 50)]
		// Too few good ones, however many worse
		[InlineData(true, 33, 10, 22, 90)]
		[InlineData(true, 32, 72, 22, 86)]
		public void ArchersUseBetterArrowsOrAnyWhenShort(bool uses, params int[] arrows)
		{
			TraderVillage.ArrowSet flint = new TraderVillage.ArrowSet { Prefab = "ArrowFlint", Price = 200, Damage = 27f };
			Assert.Equal(uses, TraderVillage.WouldUse(flint, Quiver(arrows), 80));
		}

		/// <summary>
		/// Checks that an archer leaves wooden arrows for training when it has any better, even while its quiver is
		/// running short
		/// </summary>
		[Fact]
		public void ArchersWithBetterArrowsLeaveWoodenOnes()
		{
			TraderVillage.ArrowSet wooden = new TraderVillage.ArrowSet { Prefab = "ArrowWood", Price = 100, Damage = 22f, Training = true };
			Assert.True(TraderVillage.WouldUse(wooden, Quiver(), 80));
			Assert.True(TraderVillage.WouldUse(wooden, Quiver(22, 80), 80));
			Assert.False(TraderVillage.WouldUse(wooden, Quiver(22, 100), 80));
			Assert.False(TraderVillage.WouldUse(wooden, Quiver(32, 10), 80));
		}

		/// <summary>
		/// Checks that a village buys only arrows one of its archers would use, judging each archer's quiver alone, and
		/// none without an archer
		/// </summary>
		[Fact]
		public void BuysOnlyArrowsAnArcherWouldUse()
		{
			List<TraderVillage.ArrowSet> sets = new List<TraderVillage.ArrowSet>
			{
				new TraderVillage.ArrowSet { Prefab = "ArrowFlint", Price = 200, Damage = 27f },
				new TraderVillage.ArrowSet { Prefab = "ArrowFire", Price = 250, Damage = 33f }
			};
			List<List<VillageLife.ArrowStack>> quivers = new List<List<VillageLife.ArrowStack>>();
			Assert.Empty(TraderVillage.UsefulArrows(sets, quivers, 80));
			quivers.Add(Quiver(33, 100));
			quivers.Add(Quiver(33, 95));
			Assert.Empty(TraderVillage.UsefulArrows(sets, quivers, 80));
			quivers.Add(Quiver(32, 100));
			// Only the fire arrows beat bronze, so coins for just the flint ones buy none
			Assert.Equal("ArrowFire", TraderVillage.BestArrows(TraderVillage.UsefulArrows(sets, quivers, 80), 250));
			Assert.Null(TraderVillage.BestArrows(TraderVillage.UsefulArrows(sets, quivers, 80), 200));
			quivers.Add(Quiver(33, 40));
			Assert.Equal("ArrowFlint", TraderVillage.BestArrows(TraderVillage.UsefulArrows(sets, quivers, 80), 200));
		}

		/// <summary>
		/// Checks that the coins left for arrows are those past what the village buys ahead of them, and that what it
		/// can't pay for or carry takes none
		/// </summary>
		[Fact]
		public void CountsTheCoinsLeftAfterWhatItBuys()
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Copper", Set = 10, Price = 100, Weight = 120f, Sets = 2 },
				new TraderVillage.Want { Prefab = "Tin", Set = 10, Price = 80, Weight = 80f, Sets = 1 }
			};
			Assert.Equal(20, TraderVillage.CoinsAfter(wants, 300, 1000f, 0.1f));
			Assert.Equal(10, TraderVillage.CoinsAfter(wants, 90, 1000f, 0.1f));
			Assert.Equal(200, TraderVillage.CoinsAfter(wants, 300, 150f, 0.1f));
			// Room for the copper but not the coins that pay for it, so it buys the tin
			Assert.Equal(220, TraderVillage.CoinsAfter(wants, 300, 125f, 0.1f));
			Assert.Equal(300, TraderVillage.CoinsAfter(new List<TraderVillage.Want>(), 300, 1000f, 0.1f));
		}

		/// <summary>
		/// Checks that a village buys what it wants most first, as far as its coins go
		/// </summary>
		[Fact]
		public void BuysInTurnAsFarAsTheCoinsGo()
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Iron", Set = 10, Price = 200, Weight = 120f, Sets = 1 },
				new TraderVillage.Want { Prefab = "HelmetDverger", Set = 1, Price = 620, Weight = 1f, Sets = 2 }
			};
			List<KeyValuePair<string, int>> bought = TraderVillage.Shop(wants, 700, 300f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 1) }, bought);
			bought = TraderVillage.Shop(wants, 1000, 300f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 1), new KeyValuePair<string, int>("HelmetDverger", 1) }, bought);
			bought = TraderVillage.Shop(wants, 1500, 300f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 1), new KeyValuePair<string, int>("HelmetDverger", 2) }, bought);
		}

		/// <summary>
		/// Checks that the wants of one round are bought a set of each in turn, so the coins go across them all, and that a
		/// later round only gets what the earlier one left
		/// </summary>
		[Fact]
		public void BuysARoundASetOfEachInTurn()
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Wood", Set = 50, Price = 50, Weight = 25f, Sets = 5, Round = 2 },
				new TraderVillage.Want { Prefab = "Stone", Set = 50, Price = 50, Weight = 50f, Sets = 1, Round = 2 },
				new TraderVillage.Want { Prefab = "Resin", Set = 50, Price = 100, Weight = 15f, Sets = 2, Round = 2 },
				new TraderVillage.Want { Prefab = "Honey", Set = 50, Price = 150, Weight = 5f, Sets = 2, Round = 3 }
			};
			List<KeyValuePair<string, int>> bought = TraderVillage.Shop(wants, 300, 1000f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 3), new KeyValuePair<string, int>("Stone", 1), new KeyValuePair<string, int>("Resin", 1) }, bought);
			bought = TraderVillage.Shop(wants, 700, 1000f);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 5), new KeyValuePair<string, int>("Stone", 1), new KeyValuePair<string, int>("Resin", 2), new KeyValuePair<string, int>("Honey", 1) }, bought);
		}

		/// <summary>
		/// Checks that a village buys no more than its viking can carry without being slowed
		/// </summary>
		[Fact]
		public void BuysNoMoreThanItCanCarry()
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Iron", Set = 10, Price = 200, Weight = 120f, Sets = 3 }
			};
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 2) }, TraderVillage.Shop(wants, 5000, 250f));
			Assert.Empty(TraderVillage.Shop(wants, 5000, 100f));
		}

		/// <summary>
		/// Checks that a village leaves its viking room for the coins it spends, however many more it has
		/// </summary>
		/// <param name="coins">The coins it has</param>
		/// <param name="weightRoom">How much more its viking can carry</param>
		/// <param name="sets">How many sets it buys</param>
		[Theory]
		[InlineData(5000, 285f, 2)]
		[InlineData(400, 285f, 2)]
		[InlineData(5000, 275f, 1)]
		[InlineData(5000, 135f, 0)]
		public void LeavesRoomForTheCoinsItSpends(int coins, float weightRoom, int sets)
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Iron", Set = 10, Price = 200, Weight = 120f, Sets = 3 }
			};
			List<KeyValuePair<string, int>> bought = TraderVillage.Shop(wants, coins, weightRoom, 0, 0.1f);
			Assert.Equal(sets, ((bought.Count > 0) ? bought[0].Value : 0));
		}

		/// <summary>
		/// Checks that the coins kept back are spent only on essential wants - food first, which may spend into them, and
		/// the rest only with what's past them - and that with none kept back everything is bought as before
		/// </summary>
		[Fact]
		public void KeepsCoinsBackForWhatsEssential()
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>
			{
				new TraderVillage.Want { Prefab = "Bread", Set = 20, Price = 500, Weight = 10f, Sets = 2, Round = 1, Essential = true },
				new TraderVillage.Want { Prefab = "Crystal", Set = 50, Price = 300, Weight = 50f, Sets = 1, Round = 2 },
				new TraderVillage.Want { Prefab = "Resin", Set = 50, Price = 100, Weight = 25f, Sets = 5, Round = 2 }
			};
			// No food to buy: 999 coins leave 499 past the reserve, a set of crystal and one of resin, a set at a time
			List<KeyValuePair<string, int>> bought = TraderVillage.Shop(wants.GetRange(1, 2), 999, 1000000f, 500);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Crystal", 1), new KeyValuePair<string, int>("Resin", 1) }, bought);
			// The bread spends into the reserve, leaving nothing past it for the rest
			bought = TraderVillage.Shop(wants, 999, 1000000f, 500);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Bread", 1) }, bought);
			// With fewer coins than the reserve, only bread could be bought, and they don't pay for a set of it
			bought = TraderVillage.Shop(wants, 499, 1000000f, 500);
			Assert.Empty(bought);
			bought = TraderVillage.Shop(wants.GetRange(1, 2), 450, 1000000f, 500);
			Assert.Empty(bought);
			// Nothing kept back buys as far as the coins go
			bought = TraderVillage.Shop(wants.GetRange(1, 2), 999, 1000000f, 0);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Crystal", 1), new KeyValuePair<string, int>("Resin", 5) }, bought);
		}
	}
}
