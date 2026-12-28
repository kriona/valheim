using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many trees a quest chopping trees fells for the wood it cuts, which its other loot is rolled for,
	/// which forages pick only as many as the village wants, and when a viking is short of what it's to take along
	/// </summary>
	public class QuestGameTests
	{
		/// <summary>
		/// Checks that the trees felled are the wood cut over what a whole tree gives, rounded, and at least one once any
		/// is cut
		/// </summary>
		/// <param name="units">How much wood was cut</param>
		/// <param name="perTree">How much a whole tree gives</param>
		/// <param name="expected">How many trees</param>
		[Theory]
		[InlineData(100, 20f, 5)]
		[InlineData(110, 20f, 6)]
		[InlineData(90, 20f, 4)]
		[InlineData(5, 20f, 1)]
		[InlineData(1, 20f, 1)]
		public void FellsATreeForEachTreesWorthOfWood(int units, float perTree, int expected)
		{
			Assert.Equal(expected, QuestGame.TreesFor(units, perTree));
		}

		/// <summary>
		/// Checks that no trees are felled when no wood was cut, or when a tree gives none of what was cut
		/// </summary>
		[Fact]
		public void FellsNoneWithoutWoodOrATreeThatGivesIt()
		{
			Assert.Equal(0, QuestGame.TreesFor(0, 20f));
			Assert.Equal(0, QuestGame.TreesFor(50, 0f));
		}

		/// <summary>
		/// Checks that a forage for a plant the village wants a number of picks only that many, while a forage for food or
		/// flint, or a stranded village's forage for wood, brings home all it finds, as does any other quest
		/// </summary>
		[Fact]
		public void CapsOnlyAForageForAPlantItWantsANumberOf()
		{
			Assert.True(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Forage, Item = "Cloudberry", Amount = 300 }));
			Assert.False(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Forage, Item = "", Amount = 0 }));
			Assert.False(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Forage, Item = "Cloudberry", Amount = 0 }));
			Assert.False(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Forage, Item = QuestLoot.BranchWood, Amount = 5 }));
			Assert.False(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Forage, Item = QuestLoot.Flint, Amount = 2 }));
			Assert.False(QuestGame.CapsForage(new QuestRecord { Kind = QuestKind.Hunt, Item = "LoxPelt", Amount = 10 }));
		}

		/// <summary>
		/// Checks that a viking is short of what it's to take along while it carries less than all of any one thing, and
		/// never with nothing to take
		/// </summary>
		[Fact]
		public void IsShortUntilItCarriesAllOfEverything()
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("AncientSeed", 3), new KeyValuePair<string, int>("TrophyDeer", 2) };
			Assert.True(QuestGame.ShortOf(wanted, new Dictionary<string, int>()));
			Assert.True(QuestGame.ShortOf(wanted, new Dictionary<string, int> { { "AncientSeed", 3 } }));
			Assert.True(QuestGame.ShortOf(wanted, new Dictionary<string, int> { { "AncientSeed", 2 }, { "TrophyDeer", 5 } }));
			Assert.False(QuestGame.ShortOf(wanted, new Dictionary<string, int> { { "AncientSeed", 3 }, { "TrophyDeer", 5 } }));
			Assert.False(QuestGame.ShortOf(new List<KeyValuePair<string, int>>(), new Dictionary<string, int>()));
		}
	}
}
