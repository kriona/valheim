using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that the quests already fighting or looting what drops the materials the vikings' gear takes are listed as
	/// bringing them home, so a village's goal can go on them for those materials
	/// </summary>
	public class GearQuestTests
	{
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
		/// Checks that hunts bring home what the gear takes from the prey they already hunt
		/// </summary>
		[Fact]
		public void HuntsBringGearMaterials()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			AssertBrings(book, "FreezeGland", QuestKind.Hunt, ResourceBook.Mountain);
			AssertBrings(book, "TrophyWolf", QuestKind.Hunt, ResourceBook.Mountain);
			AssertBrings(book, "Needle", QuestKind.Hunt, ResourceBook.Plains);
			AssertBrings(book, "AskHide", QuestKind.Hunt, ResourceBook.AshLands);
			AssertBrings(book, "MooseHide", QuestKind.Hunt, ResourceBook.DeepNorth);
			AssertBrings(book, "MooseSinew", QuestKind.Hunt, ResourceBook.DeepNorth);
			AssertBrings(book, "SealHide", QuestKind.Hunt, ResourceBook.DeepNorth);
		}

		/// <summary>
		/// Checks that raids and fights bring home what the gear takes from the creatures and chests they already loot,
		/// the one bringing home the most first where two do
		/// </summary>
		[Fact]
		public void RaidsBringGearMaterials()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			AssertBrings(book, "Ooze", QuestKind.RaidCrypts, ResourceBook.Swamp);
			AssertBrings(book, "Chain", QuestKind.RaidCrypts, ResourceBook.Swamp);
			AssertBrings(book, "TrophyDraugrElite", QuestKind.RaidCrypts, ResourceBook.Swamp);
			AssertBrings(book, "Carapace", QuestKind.HuntSeekers, ResourceBook.Mistlands);
			AssertBrings(book, "Carapace", QuestKind.RaidInfestedMines, ResourceBook.Mistlands);
			AssertBrings(book, "CharredBone", QuestKind.RaidCharredFortresses, ResourceBook.AshLands);
			AssertBrings(book, "CharredBone", QuestKind.RaidPutridHoles, ResourceBook.AshLands);
			AssertBrings(book, "FlametalOreNew", QuestKind.RaidCharredFortresses, ResourceBook.AshLands);
			AssertBrings(book, "MorgenSinew", QuestKind.RaidPutridHoles, ResourceBook.AshLands);
			AssertBrings(book, "MorgenHeart", QuestKind.RaidPutridHoles, ResourceBook.AshLands);
			Assert.Equal(QuestKind.HuntSeekers, book.SourcesOf("Carapace")[0].Quest);
			Assert.Equal(QuestKind.RaidCharredFortresses, book.SourcesOf("CharredBone")[0].Quest);
		}

		/// <summary>
		/// Checks that hunting the jotnar, before raiding Mörkhalla, brings home the Krigen's leather straps and every
		/// mold of their armor
		/// </summary>
		[Fact]
		public void JotnarQuestsBringKrigenDrops()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(7, ResourceBook.KrigenDrops.Length);
			foreach (string item in ResourceBook.KrigenDrops)
			{
				AssertBrings(book, item, QuestKind.HuntJotnar, ResourceBook.DeepNorth);
				AssertBrings(book, item, QuestKind.RaidMorkhalla, ResourceBook.DeepNorth);
				Assert.Equal(QuestKind.HuntJotnar, book.SourcesOf(item)[0].Quest);
			}
		}
	}
}
