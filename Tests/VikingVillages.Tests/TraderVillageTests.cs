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
		/// Checks that a village sells only whole sets of what it holds past what it keeps
		/// </summary>
		[Fact]
		public void SellsWholeSetsPastWhatItKeeps()
		{
			Assert.Equal(1, TraderVillage.SurplusSets(160, 100, 50));
			Assert.Equal(0, TraderVillage.SurplusSets(140, 100, 50));
			Assert.Equal(0, TraderVillage.SurplusSets(30, 100, 50));
			Assert.Equal(3, TraderVillage.SurplusSets(3, 0, 1));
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
	}
}
