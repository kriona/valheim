using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many of an item a quest can be expected to bring home, and which of several quests brings the most -
	/// a village's quest for resin going by it
	/// </summary>
	public class QuestYieldTests
	{
		/// <summary>
		/// Makes a creature's drops, each rolled on its own
		/// </summary>
		/// <param name="drops">The drops</param>
		/// <returns>The table</returns>
		private static LootTable Creature(params LootDrop[] drops)
		{
			return(new LootTable { Picks = false, Drops = new List<LootDrop>(drops) });
		}

		/// <summary>
		/// Gets what the game's greylings and greydwarfs drop of resin and wood
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>The table</returns>
		private static LootTable DropsOf(string prefab)
		{
			switch (prefab)
			{
				case "Greyling":
					return(Creature(new LootDrop { Item = "Resin" }));
				case "Greydwarf":
					return(Creature(new LootDrop { Item = "Wood" }, new LootDrop { Item = "Resin" }));
				case "Greydwarf_Shaman":
					return(Creature(new LootDrop { Item = "Wood" }, new LootDrop { Item = "Resin", Min = 1, Max = 2 }));
				default:
					return(Creature(new LootDrop { Item = "Wood", Min = 3, Max = 5 }));
			}
		}

		/// <summary>
		/// Works out how much resin a quest finds on average, going by the game's drops
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <returns>How much</returns>
		private static float Resin(QuestKind kind, int vikings)
		{
			return(QuestYield.FoundBy(QuestLoot.Sources(kind), vikings, DropsOf, "Resin"));
		}

		/// <summary>
		/// Checks that a drop rolled on its own counts by its chance and the middle of its amounts
		/// </summary>
		[Fact]
		public void ADropCountsByItsChanceAndAmount()
		{
			LootTable table = Creature(new LootDrop { Item = "Resin", Min = 1, Max = 3, Chance = 0.25f }, new LootDrop { Item = "Wood" });
			Assert.Equal(0.5f, QuestYield.AverageOf(table, "Resin"), 4);
			Assert.Equal(0f, QuestYield.AverageOf(table, "Stone"));
		}

		/// <summary>
		/// Checks that a table that picks its drops counts them by their weights, how many it picks and how likely it
		/// drops anything - a pine's resin, among its cones and feathers - along with the table rolled beside it
		/// </summary>
		[Fact]
		public void APickedDropCountsByItsWeight()
		{
			LootTable pine = new LootTable
			{
				Picks = true,
				PicksMin = 1,
				PicksMax = 2,
				Chance = 0.5f,
				Drops = new List<LootDrop> { new LootDrop { Item = "Resin" }, new LootDrop { Item = "Feathers", Weight = 0.25f }, new LootDrop { Item = "PineCone" } }
			};
			Assert.Equal(1f / 3f, QuestYield.AverageOf(pine, "Resin"), 4);
			pine.Also = Creature(new LootDrop { Item = "Resin", Min = 2, Max = 2 });
			Assert.Equal(2f + 1f / 3f, QuestYield.AverageOf(pine, "Resin"), 4);
		}

		/// <summary>
		/// Checks that a table that picks one of each drop at most counts each pick as made from what's left - of a heavy
		/// drop and two light ones, the second pick finds a light one more often than their weights alone give
		/// </summary>
		[Fact]
		public void APickedDropIsGoneForTheNextPick()
		{
			LootTable chest = new LootTable
			{
				Picks = true,
				OneOfEach = true,
				PicksMin = 2,
				PicksMax = 2,
				Drops = new List<LootDrop> { new LootDrop { Item = "Coins", Weight = 2f }, new LootDrop { Item = "Ruby" }, new LootDrop { Item = "Amber" } }
			};
			Assert.Equal(5f / 6f, QuestYield.AverageOf(chest, "Coins"), 4);
			Assert.Equal(7f / 12f, QuestYield.AverageOf(chest, "Ruby"), 4);
			chest.PicksMin = 1;
			Assert.Equal((0.5f + 5f / 6f) / 2f, QuestYield.AverageOf(chest, "Coins"), 4);
			chest.PicksMin = 5;
			chest.PicksMax = 7;
			Assert.Equal(1f, QuestYield.AverageOf(chest, "Coins"), 4);
			Assert.Equal(1f, QuestYield.AverageOf(chest, "Amber"), 4);
		}

		/// <summary>
		/// Checks that the average of a table that picks one of each at most matches what rolling it many times brings
		/// </summary>
		[Fact]
		public void TheAverageMatchesTheRolls()
		{
			LootTable chest = new LootTable
			{
				Picks = true,
				OneOfEach = true,
				PicksMin = 2,
				PicksMax = 4,
				Chance = 0.8f,
				Drops = new List<LootDrop> { new LootDrop { Item = "AncientCoin", Min = 5, Max = 11, Weight = 2f }, new LootDrop { Item = "Ruby", Weight = 0.2f }, new LootDrop { Item = "Copper", Min = 1, Max = 5 }, new LootDrop { Item = "Tin" }, new LootDrop { Item = "BlackCore", Weight = 0.5f } }
			};
			Dictionary<string, int> tally = new Dictionary<string, int>();
			System.Random rng = new System.Random(5);
			const int rolls = 200000;
			for (int i = 0; i < rolls; i++)
			{
				QuestSim.Roll(chest, rng, tally);
			}
			foreach (LootDrop drop in chest.Drops)
			{
				float average = QuestYield.AverageOf(chest, drop.Item);
				Assert.InRange(tally[drop.Item] / (float)rolls, average * 0.97f, average * 1.03f);
			}
		}

		/// <summary>
		/// Checks that a table with no drops, or none with any weight, gives nothing
		/// </summary>
		[Fact]
		public void AnEmptyTableGivesNothing()
		{
			Assert.Equal(0f, QuestYield.AverageOf(new LootTable { Picks = true }, "Resin"));
			Assert.Equal(0f, QuestYield.AverageOf(new LootTable { Picks = true, Drops = new List<LootDrop> { new LootDrop { Item = "Resin", Weight = 0f } } }, "Resin"));
		}

		/// <summary>
		/// Checks that a creature with no stars drops its average, and each star doubles it
		/// </summary>
		/// <param name="level">The creature's level</param>
		/// <param name="expected">How many it drops of what it drops 1.5 of with no stars</param>
		[Theory]
		[InlineData(0, 1.5f)]
		[InlineData(1, 1.5f)]
		[InlineData(2, 3f)]
		[InlineData(3, 6f)]
		public void EachStarDoublesTheDrops(int level, float expected)
		{
			Assert.Equal(expected, QuestYield.AtLevel(1.5f, level), 4);
		}

		/// <summary>
		/// Checks that 3 vikings after greydwarfs find more resin than the 2 after greylings, who find more than 2 after
		/// greydwarfs would, and that no one finds none
		/// </summary>
		[Fact]
		public void ResinGoesByWhoGoesAndWhatTheyFight()
		{
			Assert.Equal(16.5f, Resin(QuestKind.HuntGreydwarfs, 3), 4);
			Assert.Equal(16f, Resin(QuestKind.HuntGreylings, 2), 4);
			Assert.Equal(11f, Resin(QuestKind.HuntGreydwarfs, 2), 4);
			Assert.Equal(0f, Resin(QuestKind.HuntGreylings, 0));
		}

		/// <summary>
		/// Checks that the quest bringing the most is picked whatever order they're in, the next best when it's left out,
		/// the first of two bringing as many, and none when none brings any
		/// </summary>
		[Fact]
		public void PicksTheOneBringingTheMost()
		{
			KeyValuePair<string, float> greylings = new KeyValuePair<string, float>("greylings", 16f);
			KeyValuePair<string, float> greydwarfs = new KeyValuePair<string, float>("greydwarfs", 16.5f);
			KeyValuePair<string, float> trees = new KeyValuePair<string, float>("trees", 9f);
			Assert.Equal("greydwarfs", QuestYield.Most(new List<KeyValuePair<string, float>> { greylings, greydwarfs, trees }));
			Assert.Equal("greydwarfs", QuestYield.Most(new List<KeyValuePair<string, float>> { trees, greydwarfs, greylings }));
			Assert.Equal("greylings", QuestYield.Most(new List<KeyValuePair<string, float>> { trees, greylings }));
			Assert.Equal("trees", QuestYield.Most(new List<KeyValuePair<string, float>> { trees, new KeyValuePair<string, float>("others", 9f) }));
			Assert.Null(QuestYield.Most(new List<KeyValuePair<string, float>> { new KeyValuePair<string, float>("nothing", 0f) }));
			Assert.Null(QuestYield.Most(new List<KeyValuePair<string, float>>()));
		}
	}
}
