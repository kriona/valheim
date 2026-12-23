using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the quests a village goes on for resin for its torches - hunting greylings in the Meadows and greydwarfs
	/// from the Black Forest on, or chopping trees when it's low on wood too
	/// </summary>
	public class ResinQuestTests
	{
		/// <summary>
		/// Checks that a Meadows village hunts greylings and one of the Black Forest or harder hunts greydwarfs
		/// </summary>
		[Fact]
		public void VillageHuntsTheResinOfItsBiome()
		{
			Assert.Equal(QuestKind.HuntGreylings, VillageQuests.ResinQuest(ResourceBook.Meadows, false));
			Assert.Equal(QuestKind.HuntGreydwarfs, VillageQuests.ResinQuest(ResourceBook.BlackForest, false));
			Assert.Equal(QuestKind.HuntGreydwarfs, VillageQuests.ResinQuest(ResourceBook.Mistlands, false));
		}

		/// <summary>
		/// Checks that a village low on wood as well cuts trees, which bring resin home with the wood
		/// </summary>
		[Fact]
		public void VillageLowOnWoodTooCutsTrees()
		{
			Assert.Equal(QuestKind.ChopTrees, VillageQuests.ResinQuest(ResourceBook.Meadows, true));
			Assert.Equal(QuestKind.ChopTrees, VillageQuests.ResinQuest(ResourceBook.Plains, true));
		}

		/// <summary>
		/// Checks that both quests bring resin home, greydwarfs their eyes too, and that greylings can be hunted from the
		/// Meadows and greydwarfs only from the Black Forest
		/// </summary>
		[Fact]
		public void BothQuestsBringResin()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			List<ResourceSource> resin = book.SourcesOf("Resin");
			Assert.Contains(resin, (ResourceSource source) => source.Quest == QuestKind.HuntGreylings && source.MinBiome == ResourceBook.Meadows);
			Assert.Contains(resin, (ResourceSource source) => source.Quest == QuestKind.HuntGreydwarfs && source.MinBiome == ResourceBook.BlackForest);
			Assert.Contains(book.SourcesOf("GreydwarfEye"), (ResourceSource source) => source.Quest == QuestKind.HuntGreydwarfs);
			Assert.Equal(ResourceBook.Meadows, book.RuleOf(QuestKind.HuntGreylings).MinBiome);
			Assert.Equal(ResourceBook.BlackForest, book.RuleOf(QuestKind.HuntGreydwarfs).MinBiome);
		}

		/// <summary>
		/// Checks that a city can chop trees for resin too, with any axe, its Woodcutters going while its Adventurers hunt
		/// </summary>
		[Fact]
		public void TreesAreCutForResinByTheWoodcutters()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf("Resin"), (ResourceSource source) => source.Quest == QuestKind.ChopTrees && source.Tool == ToolKind.Axe);
			Assert.True(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Woodcutter));
			Assert.False(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.HuntGreydwarfs, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.HuntGreylings, CityProfessions.Profession.Adventurer));
		}

		/// <summary>
		/// Checks that each quest fights the creatures of its own biome, there
		/// </summary>
		[Fact]
		public void EachQuestFightsItsOwnCreatures()
		{
			Assert.True(QuestLoot.Fights(QuestKind.HuntGreylings));
			Assert.True(QuestLoot.Fights(QuestKind.HuntGreydwarfs));
			Assert.All(QuestLoot.Sources(QuestKind.HuntGreylings), (QuestLoot.LootSource source) => Assert.Equal("Greyling", source.Prefab));
			Assert.Contains(QuestLoot.Sources(QuestKind.HuntGreydwarfs), (QuestLoot.LootSource source) => source.Prefab == "Greydwarf");
			Assert.Equal(ResourceBook.Meadows, QuestTargets.BiomeOf(QuestKind.HuntGreylings, "Resin", ResourceBook.Plains));
			Assert.Equal(ResourceBook.BlackForest, QuestTargets.BiomeOf(QuestKind.HuntGreydwarfs, "Resin", ResourceBook.Plains));
		}
	}
}
