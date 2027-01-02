using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that villages and cities leave what summons a boss for players to find (see BossItems)
	/// </summary>
	public class BossItemsTests
	{
		/// <summary>
		/// Makes the book of ways to get items, without the game's recipes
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
		/// Checks that everything a boss but Eikthyr is summoned with is one of them, while no drop kept in the hidden store
		/// is, since quests still go for those, nor what the vikings summon Eikthyr or blast gold with
		/// </summary>
		[Fact]
		public void HasWhatSummonsBosses()
		{
			foreach (string item in new[] { "AncientSeed", "WitheredBone", "DragonEgg", "GoblinTotem", "DvergrKey", "Bell" })
			{
				Assert.True(BossItems.Has(item), item);
			}
			Assert.False(BossItems.Has(MakeBook().RuleOf(QuestKind.KillEikthyr).Offering));
			foreach (string drop in BossStore.Drops)
			{
				Assert.False(BossItems.Has(drop), drop);
			}
			Assert.False(BossItems.Has(MakeBook().RuleOf(QuestKind.BlastGold).Offering));
			Assert.False(BossItems.Has(null));
		}

		/// <summary>
		/// Checks that a village short of a boss's drop goes to face the boss with nothing to summon it
		/// </summary>
		[Fact]
		public void VikingsFaceBossesWithoutThem()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Mistlands };
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "YagluthDrop", 1);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.KillYagluth, step.Quest);
			holdings.Put(ResourceBook.Torch, 1);
			Assert.Equal(QuestKind.KillQueen, ResourcePlanner.Next(MakeBook(), holdings, "QueenDrop", 1).Quest);
		}

		/// <summary>
		/// Checks that a quest comes home with what a Plains trader pays for each totem it finds, on top of its other coins
		/// </summary>
		[Fact]
		public void TotemsBringCoins()
		{
			TraderStock.Line bought = TraderStock.CityLinesFor(TraderStock.Plains, false).Find((TraderStock.Line line) => line.Prefab == BossItems.Totem);
			Assert.Equal(BossItems.TotemCoins, bought.Price);
			Dictionary<string, int> found = new Dictionary<string, int> { { BossItems.Totem, 2 }, { ResourceBook.Coins, 29 } };
			BossItems.SellTotems(found);
			Assert.False(found.ContainsKey(BossItems.Totem));
			Assert.Equal(229, found[ResourceBook.Coins]);
			BossItems.SellTotems(found);
			Assert.Equal(229, found[ResourceBook.Coins]);
		}

		/// <summary>
		/// Checks that a village can't plan on getting any of them but ancient seeds, which it breaks greydwarf nests for,
		/// though it uses those it was given
		/// </summary>
		[Fact]
		public void VikingsGoOnlyForSeeds()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.DeepNorth };
			foreach (string item in BossItems.Items)
			{
				PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, item, 1);
				Assert.Equal(item != BossStore.Seed, BossItems.NeverGathered(item));
				Assert.Equal(((item == BossStore.Seed) ? StepKind.Quest : StepKind.Impossible), step.Kind);
				if (item == BossStore.Seed)
				{
					Assert.Equal(QuestKind.RaidGreydwarfNests, step.Quest);
				}
				holdings.Put(item, 1);
				Assert.Equal(StepKind.Ready, ResourcePlanner.Next(MakeBook(), holdings, item, 1).Kind);
			}
			Assert.False(BossItems.NeverGathered(null));
		}

		/// <summary>
		/// Checks that only a nest raid brings ancient seeds home, no more than one Heart of the Forest takes past what the
		/// village has, and that they go into the hidden store rather than into a viking's hands
		/// </summary>
		[Fact]
		public void SeedsComeHomeForOneTrinket()
		{
			ResourceBook book = MakeBook();
			Assert.Equal(0, BossStore.SeedRoom(QuestKind.RaidGreydwarfNests, book, 0));
			AddSeedTrinket(book);
			Assert.Equal(5, BossStore.SeedRoom(QuestKind.RaidGreydwarfNests, book, 0));
			Assert.Equal(1, BossStore.SeedRoom(QuestKind.RaidGreydwarfNests, book, 4));
			Assert.Equal(0, BossStore.SeedRoom(QuestKind.RaidGreydwarfNests, book, 7));
			Assert.Equal(0, BossStore.SeedRoom(QuestKind.HuntGreydwarfs, book, 0));
			Assert.Equal(0, BossStore.SeedRoom(QuestKind.RaidGreydwarfNests, null, 0));
			Dictionary<string, int> found = new Dictionary<string, int> { { BossStore.Seed, 4 }, { "Wood", 14 } };
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(BossStore.Seed, 4) }, QuestGame.TakeBossDrops(found));
			Assert.Single(found);
		}

		/// <summary>
		/// Adds Heart of the Forest's recipe to a book, taking 5 ancient seeds
		/// </summary>
		/// <param name="book">The book</param>
		private static void AddSeedTrinket(ResourceBook book)
		{
			ResourceSource trinket = new ResourceSource { Kind = SourceKind.Craft };
			trinket.Ingredients.Add(new KeyValuePair<string, int>("Bronze", 5));
			trinket.Ingredients.Add(new KeyValuePair<string, int>(BossStore.Seed, 5));
			book.Add(BossStore.SeedTrinket, trinket);
		}

		/// <summary>
		/// Checks that those the vikings picked up are all sold, but for the seeds one Heart of the Forest takes
		/// </summary>
		[Fact]
		public void PickedUpOnesAreSold()
		{
			ResourceBook book = MakeBook();
			AddSeedTrinket(book);
			Assert.Equal(1, BossItems.Sale(BossItems.Totem, 1, book));
			Assert.Equal(2, BossItems.Sale("DragonEgg", 2, null));
			Assert.Equal(29, BossItems.Sale("WitheredBone", 29, book));
			Assert.Equal(0, BossItems.Sale(BossStore.Seed, 5, book));
			Assert.Equal(1, BossItems.Sale(BossStore.Seed, 6, book));
		}

		/// <summary>
		/// Checks that a village wants ancient seeds for only one trinket however many its vikings want, so it never wants
		/// one it would sell, and all of anything else they take
		/// </summary>
		[Fact]
		public void WantsSeedsForOneTrinket()
		{
			ResourceBook book = MakeBook();
			Assert.Equal(0, BossItems.Needed(BossStore.Seed, 50, book));
			AddSeedTrinket(book);
			Assert.Equal(5, BossItems.Needed(BossStore.Seed, 5, book));
			Assert.Equal(5, BossItems.Needed(BossStore.Seed, 50, book));
			Assert.Equal(0, BossItems.Sale(BossStore.Seed, BossItems.Needed(BossStore.Seed, 50, book), book));
			Assert.Equal(10, BossItems.Needed("TrophyGreydwarfShaman", 10, book));
		}

		/// <summary>
		/// Checks that swamp keys and wishbones are all sold too, that a trader buys them, and that the other boss drops
		/// aren't sold this way
		/// </summary>
		[Fact]
		public void SellsKeysAndWishbones()
		{
			foreach (string item in BossItems.Unneeded)
			{
				Assert.True(BossItems.Sells(item), item);
				Assert.False(BossItems.Has(item), item);
				Assert.Equal(1, BossItems.Sale(item, 1, MakeBook()));
				Assert.Contains(Enumerable.Range(TraderStock.Meadows, TraderStock.DeepNorth - TraderStock.Meadows + 1), (int biome) => TraderStock.LinesFor(biome, false).Exists((TraderStock.Line line) => line.Prefab == item));
			}
			Assert.True(BossItems.Sells("DragonEgg"));
			Assert.False(BossItems.Sells("YagluthDrop"));
			Assert.False(BossItems.Sells("AxeBronze"));
			Assert.False(BossItems.Sells(null));
		}

		/// <summary>
		/// Checks that no trader comes with any of them to sell, so one only has what it was sold
		/// </summary>
		[Fact]
		public void NoTraderBringsThem()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				foreach (CityKind city in new[] { null, CityKind.Plains, CityKind.Mistlands, CityKind.Ashlands, CityKind.DeepNorth })
				{
					foreach (TraderStock.Line line in TraderStock.LinesFor(biome, false, city))
					{
						Assert.True(line.BuyOnly || !BossItems.Has(line.Prefab), line.Prefab);
					}
				}
			}
		}

		/// <summary>
		/// Checks that no city chest keeps one by its name, so the Merchant never buys one to fill it
		/// </summary>
		[Fact]
		public void NoCityChestKeepsThem()
		{
			foreach (string item in BossItems.Items)
			{
				Assert.False(CityChests.HasNamedHome(item), item);
			}
		}

		/// <summary>
		/// Checks that no line vikings say about a quest, in a village or a city, speaks of taking or bringing home what
		/// summons a boss
		/// </summary>
		[Fact]
		public void QuestLinesLeaveThemOut()
		{
			string[] words = { "seeds", "withered bones", "totems", "sealbreaker", "bells for", "her own eggs", "drakes' eggs", "her eggs", "for his altar", "the key at last" };
			List<string[]> talks = new List<string[]>();
			foreach (Dictionary<QuestKind, string[][]> by in new[] { QuestSpeech.GoingTalks, QuestSpeech.FellowTalks, QuestSpeech.SeeOffTalks, QuestSpeech.StayingTalks, QuestSpeech.AwayTalks, QuestSpeech.BackTalks })
			{
				AddBossTalks(talks, by);
			}
			foreach (Dictionary<QuestKind, string[]> by in new[] { QuestSpeech.GoingAnswers, QuestSpeech.StayingAnswers, QuestSpeech.AwayAnswers, QuestSpeech.BackAnswers })
			{
				foreach (QuestKind kind in Kinds)
				{
					if (by.TryGetValue(kind, out string[] lines))
					{
						talks.AddRange(System.Array.ConvertAll(lines, (string line) => new[] { line }));
					}
				}
			}
			Assert.NotEmpty(talks);
			foreach (string[] talk in talks)
			{
				string said = string.Join(" ", talk) + " " + string.Join(" ", CityLines.For(talk, talk[0], true, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Watch));
				Assert.DoesNotContain(words, (string word) => said.Contains(word));
			}
		}

		/// <summary>
		/// The quests to the bosses but Eikthyr, and the one that breaks nests holding ancient seeds
		/// </summary>
		private static readonly QuestKind[] Kinds = { QuestKind.KillElder, QuestKind.KillBonemass, QuestKind.KillModer, QuestKind.KillYagluth, QuestKind.KillQueen, QuestKind.KillFader, QuestKind.RaidGreydwarfNests };

		/// <summary>
		/// Adds the talks about the quests in Kinds
		/// </summary>
		/// <param name="talks">The talks, added to</param>
		/// <param name="by">Talks by quest</param>
		private static void AddBossTalks(List<string[]> talks, Dictionary<QuestKind, string[][]> by)
		{
			foreach (QuestKind kind in Kinds)
			{
				if (by.TryGetValue(kind, out string[][] own))
				{
					talks.AddRange(own);
				}
			}
		}
	}
}
