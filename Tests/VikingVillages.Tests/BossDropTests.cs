using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the boss drops a village builds with - its hidden store of them, how a piece's cost splits into wood, the
	/// rest and boss drops, what a quest finds of them, and the boss quests that bring them home
	/// </summary>
	public class BossDropTests
	{
		/// <summary>
		/// Makes a book with what the vikings gather and the quests
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeBook()
		{
			ResourceBook book = new ResourceBook();
			book.AddGathered();
			book.AddQuests();
			return(book);
		}

		/// <summary>
		/// Makes what a pair of items comes to
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>The pair</returns>
		private static KeyValuePair<string, int> Of(string item, int count)
		{
			return(new KeyValuePair<string, int>(item, count));
		}

		/// <summary>
		/// Checks that a store reads back what's written of it, in order of the drops' names and leaving out those at 0
		/// </summary>
		[Fact]
		public void StoreReadsWhatItWrites()
		{
			Dictionary<string, int> kept = new Dictionary<string, int> { { "YagluthDrop", 2 }, { "FaderDrop", 1 }, { "QueenDrop", 0 } };
			string written = BossStore.Format(kept);
			Assert.Equal("FaderDrop:1;YagluthDrop:2", written);
			Dictionary<string, int> read = BossStore.Parse(written);
			Assert.Equal(2, read.Count);
			Assert.Equal(1, read["FaderDrop"]);
			Assert.Equal(2, read["YagluthDrop"]);
			Assert.Equal("", BossStore.Format(new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that reading a store skips what isn't a count of a drop
		/// </summary>
		[Fact]
		public void StoreSkipsWhatItCantRead()
		{
			Assert.Empty(BossStore.Parse(""));
			Assert.Empty(BossStore.Parse(null));
			Dictionary<string, int> read = BossStore.Parse("FaderDrop:x;:3;YagluthDrop;QueenDrop:-1;DragonTear:2");
			Assert.Single(read);
			Assert.Equal(2, read["DragonTear"]);
		}

		/// <summary>
		/// Checks how the debug display describes a store
		/// </summary>
		[Fact]
		public void StoreIsDescribed()
		{
			Assert.Equal("empty", BossStore.Describe(new Dictionary<string, int>()));
			Assert.Equal("FaderDrop 1, YagluthDrop 2", BossStore.Describe(new Dictionary<string, int> { { "YagluthDrop", 2 }, { "FaderDrop", 1 } }));
		}

		/// <summary>
		/// Checks that every boss with a quest to kill it has its drop kept in the store, but Eikthyr's antlers, the
		/// trophies and anything else aren't
		/// </summary>
		[Fact]
		public void OnlyBossDropsAreStored()
		{
			foreach (string drop in new[] { "CryptKey", "Wishbone", "DragonTear", "YagluthDrop", "QueenDrop", "FaderDrop" })
			{
				Assert.True(BossStore.IsBossDrop(drop), drop + " isn't stored");
			}
			Assert.False(BossStore.IsBossDrop("HardAntler"));
			Assert.False(BossStore.IsBossDrop("TrophyFader"));
			Assert.False(BossStore.IsBossDrop("Stone"));
			Assert.False(BossStore.IsBossDrop(null));
		}

		/// <summary>
		/// Checks that a piece's cost splits into its wood, the rest of what it takes and its boss drops - the Eternal
		/// Pyre's stone and kindled ribs, and a barrel's wood and hoop
		/// </summary>
		[Fact]
		public void CostSplitsThreeWays()
		{
			List<KeyValuePair<string, int>> pyre = new List<KeyValuePair<string, int>> { Of("Stone", 10), Of("FaderDrop", 1) };
			Assert.Equal(0, PieceCosts.Wood(pyre));
			Assert.Equal(new List<KeyValuePair<string, int>> { Of("Stone", 10) }, PieceCosts.Others(pyre));
			Assert.Equal(new List<KeyValuePair<string, int>> { Of("FaderDrop", 1) }, PieceCosts.BossDrops(pyre));
			List<KeyValuePair<string, int>> barrel = new List<KeyValuePair<string, int>> { Of("Wood", 10), Of(ResourceBook.BarrelHoops, 1) };
			Assert.Equal(10, PieceCosts.Wood(barrel));
			Assert.Equal(new List<KeyValuePair<string, int>> { Of(ResourceBook.BarrelHoops, 1) }, PieceCosts.Others(barrel));
			Assert.Empty(PieceCosts.BossDrops(barrel));
		}

		/// <summary>
		/// Checks that a bridge of several floors takes each floor's cost
		/// </summary>
		[Fact]
		public void FloorsTakeTheirCostEach()
		{
			List<KeyValuePair<string, int>> floor = new List<KeyValuePair<string, int>> { Of("Grausten", 4) };
			Assert.Equal(new List<KeyValuePair<string, int>> { Of("Grausten", 12) }, PieceCosts.Times(floor, 3));
			Assert.Equal(new List<KeyValuePair<string, int>> { Of("Grausten", 0) }, PieceCosts.Times(floor, -1));
		}

		/// <summary>
		/// Checks that a quest's boss drops are taken out of what it carries home, leaving the rest
		/// </summary>
		[Fact]
		public void QuestCarriesNoBossDrops()
		{
			Dictionary<string, int> found = new Dictionary<string, int> { { "FaderDrop", 1 }, { "Coins", 30 }, { "CryptKey", 1 } };
			List<KeyValuePair<string, int>> drops = QuestGame.TakeBossDrops(found);
			Assert.Equal(new List<KeyValuePair<string, int>> { Of("CryptKey", 1), Of("FaderDrop", 1) }, drops);
			Assert.Single(found);
			Assert.Equal(30, found["Coins"]);
		}

		/// <summary>
		/// Checks that each boss drop comes from the quest that kills its boss, from the boss's own biome on, and that
		/// each such quest fights just its boss at its own place
		/// </summary>
		/// <param name="drop">The drop</param>
		/// <param name="quest">The quest, as its QuestKind's number</param>
		/// <param name="boss">The boss's prefab</param>
		/// <param name="biome">The boss's biome, by VikingGear's order</param>
		/// <param name="location">The boss's place</param>
		[Theory]
		[InlineData("CryptKey", (int)QuestKind.KillElder, "gd_king", ResourceBook.BlackForest, "gdking")]
		[InlineData("Wishbone", (int)QuestKind.KillBonemass, "Bonemass", ResourceBook.Swamp, "bonemass")]
		[InlineData("DragonTear", (int)QuestKind.KillModer, "Dragon", ResourceBook.Mountain, "dragonqueen")]
		[InlineData("YagluthDrop", (int)QuestKind.KillYagluth, "GoblinKing", ResourceBook.Plains, "goblinking")]
		[InlineData("QueenDrop", (int)QuestKind.KillQueen, "SeekerQueen", ResourceBook.Mistlands, "dvergrbossentrance")]
		[InlineData("FaderDrop", (int)QuestKind.KillFader, "Fader", ResourceBook.AshLands, "faderlocation")]
		public void EachBossDropHasItsQuest(string drop, int quest, string boss, int biome, string location)
		{
			QuestKind kind = (QuestKind)quest;
			ResourceBook book = MakeBook();
			Assert.Contains(book.SourcesOf(drop), (ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == kind && source.MinBiome == biome);
			Assert.Equal(biome, book.RuleOf(kind).MinBiome);
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(kind);
			Assert.Single(sources);
			Assert.Equal(boss, sources[0].Prefab);
			Assert.True(sources[0].Kill);
			Assert.Equal(location, QuestTargets.LocationOf(kind));
			Assert.True(QuestRules.WorthTalkingAbout(kind));
		}

		/// <summary>
		/// Checks that each boss is summoned with what the game's altar takes, and that only the Queen's sealbreaker comes
		/// home again
		/// </summary>
		[Fact]
		public void BossesAreSummonedAsTheGameHasIt()
		{
			ResourceBook book = MakeBook();
			Assert.Equal("AncientSeed", book.RuleOf(QuestKind.KillElder).Offering);
			Assert.Equal(3, book.RuleOf(QuestKind.KillElder).OfferingCount);
			Assert.Equal("WitheredBone", book.RuleOf(QuestKind.KillBonemass).Offering);
			Assert.Equal(10, book.RuleOf(QuestKind.KillBonemass).OfferingCount);
			Assert.Equal("", book.RuleOf(QuestKind.KillModer).Offering);
			Assert.Equal("GoblinTotem", book.RuleOf(QuestKind.KillYagluth).Offering);
			Assert.Equal(3, book.RuleOf(QuestKind.KillYagluth).OfferingCount);
			Assert.Equal("DvergrKey", book.RuleOf(QuestKind.KillQueen).Offering);
			Assert.True(book.RuleOf(QuestKind.KillQueen).OfferingKept);
			Assert.True(book.RuleOf(QuestKind.KillQueen).NeedsLight);
			Assert.Equal("Bell", book.RuleOf(QuestKind.KillFader).Offering);
			Assert.Equal(3, book.RuleOf(QuestKind.KillFader).OfferingCount);
			foreach (QuestKind kind in new[] { QuestKind.KillElder, QuestKind.KillBonemass, QuestKind.KillYagluth, QuestKind.KillFader })
			{
				Assert.False(book.RuleOf(kind).OfferingKept, kind + " keeps its offering");
			}
		}

		/// <summary>
		/// Checks that a village short of the kindled ribs for its pyre goes to face Fader once it has the bells, and
		/// can't from a biome easier than the Ashlands
		/// </summary>
		[Fact]
		public void PyreSendsTheVillageToFader()
		{
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>> { Of("Stone", 10), Of("FaderDrop", 1) };
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.DeepNorth };
			holdings.Put("Stone", 10);
			holdings.Put("Bell", 3);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, needs);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.KillFader, step.Quest);
			holdings.Put("FaderDrop", 1);
			Assert.Equal(StepKind.Ready, ResourcePlanner.Next(MakeBook(), holdings, needs).Kind);
			VillageHoldings easy = new VillageHoldings { Biome = ResourceBook.Mistlands };
			easy.Put("Bell", 3);
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(MakeBook(), easy, "FaderDrop", 1).Kind);
		}

		/// <summary>
		/// Checks that hunting fulings brings home the totems Yagluth is summoned with, from their totem poles
		/// </summary>
		[Fact]
		public void FulingsGiveTotems()
		{
			Assert.Contains(MakeBook().SourcesOf("GoblinTotem"), (ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == QuestKind.HuntGoblins);
			Assert.Contains(QuestLoot.Sources(QuestKind.HuntGoblins), (QuestLoot.LootSource source) => source.Prefab == "goblin_totempole" && !source.Kill);
		}
	}
}
