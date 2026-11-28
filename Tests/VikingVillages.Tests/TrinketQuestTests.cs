using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the quests a village goes on for what the trinkets its vikings wear take (see AdrenalineTrinkets) - the
	/// biome each goes to, what it fights and what it brings home
	/// </summary>
	public class TrinketQuestTests
	{
		/// <summary>
		/// Makes a book with the quests in it
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook Book()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			return(book);
		}

		/// <summary>
		/// Checks that an item comes from a quest, for a village of a biome or harder
		/// </summary>
		/// <param name="book">The book</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="kind">The quest</param>
		/// <param name="biome">The easiest biome a village going for it can be</param>
		private static void AssertBrings(ResourceBook book, string item, QuestKind kind, int biome)
		{
			Assert.Contains(book.SourcesOf(item), (ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == kind && source.MinBiome == biome);
		}

		/// <summary>
		/// Checks that every new quest brings home what the trinkets take, from its own biome on
		/// </summary>
		[Fact]
		public void QuestsBringWhatTrinketsTake()
		{
			ResourceBook book = Book();
			AssertBrings(book, "AncientSeed", QuestKind.RaidGreydwarfNests, ResourceBook.BlackForest);
			AssertBrings(book, "TrophyGreydwarfShaman", QuestKind.RaidGreydwarfNests, ResourceBook.BlackForest);
			AssertBrings(book, "TrophyFenring", QuestKind.HuntFenrings, ResourceBook.Mountain);
			AssertBrings(book, "TrophySGolem", QuestKind.HuntGolems, ResourceBook.Mountain);
			AssertBrings(book, "Mandible", QuestKind.HuntSeekers, ResourceBook.Mistlands);
			AssertBrings(book, "TrophySeeker", QuestKind.HuntSeekers, ResourceBook.Mistlands);
			AssertBrings(book, "MoltenCore", QuestKind.RaidPutridHoles, ResourceBook.AshLands);
			AssertBrings(book, "TrophyMorgen", QuestKind.RaidPutridHoles, ResourceBook.AshLands);
			AssertBrings(book, "SulfurStone", QuestKind.HuntLavaBlobs, ResourceBook.AshLands);
			AssertBrings(book, "NornThread", QuestKind.HuntJotnar, ResourceBook.DeepNorth);
			AssertBrings(book, "TrophyJotunWitch", QuestKind.HuntJotnar, ResourceBook.DeepNorth);
			AssertBrings(book, "MoleClaws", QuestKind.HuntMoles, ResourceBook.DeepNorth);
		}

		/// <summary>
		/// Checks that what a hunt already brings home from prey it hunts covers the leech, lox and moose trophies, wolf
		/// fangs and scale hide
		/// </summary>
		[Fact]
		public void HuntsBringTrophiesOfTheirPrey()
		{
			ResourceBook book = Book();
			AssertBrings(book, "TrophyLeech", QuestKind.Hunt, ResourceBook.Swamp);
			AssertBrings(book, "WolfFang", QuestKind.Hunt, ResourceBook.Mountain);
			AssertBrings(book, "TrophyLox", QuestKind.Hunt, ResourceBook.Plains);
			AssertBrings(book, "ScaleHide", QuestKind.Hunt, ResourceBook.Mistlands);
			AssertBrings(book, "TrophyMoose", QuestKind.Hunt, ResourceBook.DeepNorth);
		}

		/// <summary>
		/// Checks that each new quest has a rule no easier than its biome, and goes to that biome whatever the village's
		/// </summary>
		[Fact]
		public void EachQuestGoesToItsBiome()
		{
			ResourceBook book = Book();
			Dictionary<QuestKind, int> biomes = new Dictionary<QuestKind, int>
			{
				{ QuestKind.RaidGreydwarfNests, ResourceBook.BlackForest },
				{ QuestKind.HuntFenrings, ResourceBook.Mountain },
				{ QuestKind.HuntGolems, ResourceBook.Mountain },
				{ QuestKind.HuntSeekers, ResourceBook.Mistlands },
				{ QuestKind.RaidPutridHoles, ResourceBook.AshLands },
				{ QuestKind.HuntLavaBlobs, ResourceBook.AshLands },
				{ QuestKind.HuntJotnar, ResourceBook.DeepNorth },
				{ QuestKind.HuntMoles, ResourceBook.DeepNorth }
			};
			foreach (KeyValuePair<QuestKind, int> entry in biomes)
			{
				Assert.Equal(entry.Value, book.RuleOf(entry.Key).MinBiome);
				Assert.Equal(entry.Value, QuestTargets.BiomeOf(entry.Key, "", ResourceBook.DeepNorth));
				Assert.True(QuestLoot.Fights(entry.Key));
			}
		}

		/// <summary>
		/// Checks that a putrid hole raid goes into the Ashlands' putrid holes and takes a light, picking their molten
		/// core stands and fighting their Morgen
		/// </summary>
		[Fact]
		public void PutridHoleRaidGoesUnderground()
		{
			Assert.Equal("morgenhole", QuestTargets.LocationOf(QuestKind.RaidPutridHoles));
			Assert.True(Book().RuleOf(QuestKind.RaidPutridHoles).NeedsLight);
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(QuestKind.RaidPutridHoles);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "Pickable_MoltenCoreStand" && !source.Kill);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "Morgen" && source.Kill);
		}

		/// <summary>
		/// Checks that a nest raid breaks nests without counting them as a fight, and fights the greydwarfs there
		/// </summary>
		[Fact]
		public void NestRaidBreaksNests()
		{
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(QuestKind.RaidGreydwarfNests);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "Spawner_GreydwarfNest" && !source.Kill);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "Greydwarf_Shaman" && source.Kill);
		}
	}
}
