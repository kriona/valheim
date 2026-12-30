using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that a quest brings home each material the vikings' gear takes - those fighting or looting what drops it,
	/// mining or chopping it, or buying it from Haldor - so a village's goal can go on them for those materials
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

		/// <summary>
		/// Checks that the quests going for what nothing else brings home - each biome's monsters, Haldor's Ymir flesh and
		/// the Ashlands sea's serpents - bring it home, and that each one fighting has creatures to fight
		/// </summary>
		[Fact]
		public void NewQuestsBringGearMaterials()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			AssertBrings(book, "BjornHide", QuestKind.HuntBears, ResourceBook.BlackForest);
			AssertBrings(book, "BjornPaw", QuestKind.HuntBears, ResourceBook.BlackForest);
			AssertBrings(book, "BjornHide", QuestKind.HuntViles, ResourceBook.Plains);
			AssertBrings(book, "UndeadBjornRibcage", QuestKind.HuntViles, ResourceBook.Plains);
			AssertBrings(book, "Root", QuestKind.HuntAbominations, ResourceBook.Swamp);
			AssertBrings(book, "Guck", QuestKind.HuntAbominations, ResourceBook.Swamp);
			AssertBrings(book, "WrithanRoots", QuestKind.HuntWrithans, ResourceBook.Swamp);
			AssertBrings(book, "Bilebag", QuestKind.HuntGjall, ResourceBook.Mistlands);
			AssertBrings(book, "ElakingHairBundle", QuestKind.HuntElaking, ResourceBook.DeepNorth);
			AssertBrings(book, "BarkaBranch", QuestKind.HuntBarka, ResourceBook.DeepNorth);
			AssertBrings(book, "BonemawSerpentTooth", QuestKind.HuntSerpents, ResourceBook.AshLands);
			AssertBrings(book, "WolfHairBundle", QuestKind.RaidFrostCaves, ResourceBook.Mountain);
			AssertBrings(book, "GemstoneRed", QuestKind.RaidCharredFortresses, ResourceBook.AshLands);
			AssertBrings(book, ResourceBook.YmirFlesh, QuestKind.BuyYmirFlesh, ResourceBook.BlackForest);
			// The bear hunt goes before the vile hunt, which a village of the Plains on could go on for the same hides
			Assert.Equal(QuestKind.HuntBears, book.SourcesOf("BjornHide")[0].Quest);
			Assert.True(ResourceBook.IsPurchase(QuestKind.BuyYmirFlesh));
			Assert.Equal(QuestKind.BuyYmirFlesh, ResourceBook.PurchaseOf(ResourceBook.YmirFlesh));
			foreach (QuestKind kind in new[] { QuestKind.HuntBears, QuestKind.HuntViles, QuestKind.HuntAbominations, QuestKind.HuntWrithans, QuestKind.HuntGjall, QuestKind.HuntElaking, QuestKind.HuntBarka, QuestKind.HuntSerpents, QuestKind.RaidDeepNorthRuins })
			{
				Assert.Contains(QuestLoot.Sources(kind), (QuestLoot.LootSource source) => source.Kill);
			}
		}

		/// <summary>
		/// Checks that only vikings with a ranged attack hunt a gjall, which flies out of reach, and that anyone fit to
		/// fight goes on the hunts and raids for what walks
		/// </summary>
		[Fact]
		public void OnlyGjallHuntsTakeRangedAttacks()
		{
			Assert.True(ResourceBook.TakesRanged(QuestKind.HuntGjall));
			foreach (QuestKind kind in new[] { QuestKind.Hunt, QuestKind.HuntSeekers, QuestKind.HuntTrolls, QuestKind.RaidInfestedMines, QuestKind.KillQueen })
			{
				Assert.False(ResourceBook.TakesRanged(kind));
			}
		}

		/// <summary>
		/// Checks that the quests that take a ranged attack are those that fight a creature that flies out of reach
		/// </summary>
		[Fact]
		public void RangedQuestsFightWhatFliesOutOfReach()
		{
			foreach (QuestKind kind in System.Enum.GetValues<QuestKind>())
			{
				Assert.Equal(QuestFightGame.Fought(kind, 3).Exists((KeyValuePair<string, int> fought) => QuestFightGame.FliesOutOfReach(fought.Key)), ResourceBook.TakesRanged(kind));
			}
		}

		/// <summary>
		/// Checks that a gjall hunt fights one gjall and the 3 ticks from its eggs, which melee weapons reach, and that
		/// the ticks raise the vikings' skills as one more kill
		/// </summary>
		/// <param name="vikings">How many go</param>
		[Theory]
		[InlineData(3)]
		[InlineData(4)]
		public void GjallHuntFightsItsTicks(int vikings)
		{
			Assert.Equal(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("Gjall", 1),
				new KeyValuePair<string, int>("Tick", 3)
			}, QuestFightGame.Fought(QuestKind.HuntGjall, vikings));
			Assert.False(QuestFightGame.FliesOutOfReach("Tick"));
			Assert.Equal(1, QuestLoot.KillsWorth("Tick", 3));
		}

		/// <summary>
		/// Checks that soft tissue is mined from giant brains with a pickaxe, and ashwood and timberwood chopped, each in
		/// its own biome
		/// </summary>
		[Fact]
		public void MinesAndChopsGearMaterials()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf("Softtissue"), (ResourceSource source) => source.Quest == QuestKind.MineSoftTissue && source.Tool == ToolKind.Pickaxe && source.ToolTarget == "giant_brain" && source.MinBiome == ResourceBook.Mistlands);
			Assert.Contains(book.SourcesOf("Blackwood"), (ResourceSource source) => source.Quest == QuestKind.ChopTrees && source.Tool == ToolKind.Axe && source.MinBiome == ResourceBook.AshLands);
			Assert.Contains(book.SourcesOf("Frostwood"), (ResourceSource source) => source.Quest == QuestKind.ChopTrees && source.Tool == ToolKind.Axe && source.MinBiome == ResourceBook.DeepNorth);
			Assert.Contains(ResourceBook.EitrRefinery, book.RuleOf(QuestKind.MineSoftTissue).Stations);
			Assert.Equal(ResourceBook.AshLands, QuestTargets.UsualTreeBiome("Blackwood", ResourceBook.Meadows));
			Assert.Equal(ResourceBook.DeepNorth, QuestTargets.UsualTreeBiome("Frostwood", ResourceBook.Meadows));
		}

		/// <summary>
		/// Checks that raiding the Deep North's ruins brings home every mold of its weapons and shields, and goes to each
		/// kind of ruin by its location's name, the holes with timber halls apart from the darkest holes
		/// </summary>
		[Fact]
		public void RuinRaidBringsWeaponMolds()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(15, ResourceBook.RuinMolds.Length);
			foreach (string mold in ResourceBook.RuinMolds)
			{
				AssertBrings(book, mold, QuestKind.RaidDeepNorthRuins, ResourceBook.DeepNorth);
			}
			Assert.True(QuestTargets.Matches("northmemorialplace", QuestTargets.RuinSites[0]));
			Assert.True(QuestTargets.Matches("thedarkesthole", QuestTargets.RuinSites[1]));
			Assert.True(QuestTargets.Matches("thehole01", QuestTargets.RuinSites[2]));
			Assert.False(QuestTargets.Matches("thedarkesthole", QuestTargets.RuinSites[2]));
		}

		/// <summary>
		/// Checks that a trip to Haldor for what a goal takes buys enough stacks for it, no more than the coins pay for,
		/// and at least one
		/// </summary>
		[Fact]
		public void GoalPurchasesBuyEnoughStacks()
		{
			Assert.Equal(1, VillageQuests.GoalPurchases(1, 10, 1000, 100));
			Assert.Equal(1, VillageQuests.GoalPurchases(10, 10, 1000, 100));
			Assert.Equal(2, VillageQuests.GoalPurchases(11, 10, 1000, 100));
			Assert.Equal(3, VillageQuests.GoalPurchases(30, 10, 350, 100));
			Assert.Equal(3, VillageQuests.GoalPurchases(40, 10, 350, 100));
			Assert.Equal(1, VillageQuests.GoalPurchases(40, 10, 50, 100));
			Assert.Equal(4, VillageQuests.GoalPurchases(4, 0, 1000, 0));
		}
	}
}
