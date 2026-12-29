using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the raids a village goes on for coins from the Mistlands on - infested mines, putrid holes' chests, charred
	/// fortresses and Mörkhalla - where each goes, what it takes and opens, and the treasure it brings home
	/// </summary>
	public class CoinRaidTests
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
		/// Checks that each raid goes to its own kind of place in its own biome, whatever the village's, and fights there
		/// </summary>
		/// <param name="kind">The quest, as its number</param>
		/// <param name="location">Part of the lowercase name of the place it goes to</param>
		/// <param name="biome">Its biome</param>
		[Theory]
		[InlineData((int)QuestKind.RaidInfestedMines, "dvergrtownentrance", ResourceBook.Mistlands)]
		[InlineData((int)QuestKind.RaidCharredFortresses, "charredfortress", ResourceBook.AshLands)]
		[InlineData((int)QuestKind.RaidMorkhalla, "morkborg", ResourceBook.DeepNorth)]
		public void EachRaidGoesToItsPlace(int kind, string location, int biome)
		{
			QuestKind quest = (QuestKind)kind;
			Assert.Equal(location, QuestTargets.LocationOf(quest));
			Assert.Equal(biome, Book().RuleOf(quest).MinBiome);
			Assert.Equal(biome, QuestTargets.BiomeOf(quest, ResourceBook.Coins, ResourceBook.DeepNorth));
			Assert.True(QuestLoot.Fights(quest));
			Assert.True(TripForage.OnlyHomeward(quest));
		}

		/// <summary>
		/// Checks that the raids underground take a light, and the charred fortress, out under the sky, doesn't
		/// </summary>
		[Fact]
		public void RaidsUndergroundTakeALight()
		{
			ResourceBook book = Book();
			Assert.True(book.RuleOf(QuestKind.RaidInfestedMines).NeedsLight);
			Assert.True(book.RuleOf(QuestKind.RaidMorkhalla).NeedsLight);
			Assert.False(book.RuleOf(QuestKind.RaidCharredFortresses).NeedsLight);
		}

		/// <summary>
		/// Checks that a charred fortress raid takes 4 vikings, one for each of the fortress's 4 chests, and never more
		/// </summary>
		[Fact]
		public void CharredFortressTakesOneVikingAChest()
		{
			QuestRule rule = Book().RuleOf(QuestKind.RaidCharredFortresses);
			Assert.Equal(4, rule.Vikings);
			Assert.Equal(4, rule.MaxVikings);
			QuestLoot.LootSource chest = QuestLoot.Sources(QuestKind.RaidCharredFortresses).Find((QuestLoot.LootSource source) => source.Prefab == "TreasureChest_charredfortress");
			Assert.Equal(4, chest.CountFor(4));
		}

		/// <summary>
		/// Checks that a putrid hole raid opens the hole's stone chests along with picking its molten cores
		/// </summary>
		[Fact]
		public void PutridHoleRaidOpensItsChests()
		{
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(QuestKind.RaidPutridHoles);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "TreasureChest_ashland_stone" && !source.Kill && source.CountFor(3) == 3);
		}

		/// <summary>
		/// Checks that an infested mine raid fights a whole mine's seekers, soldiers, ticks and broods however many go, and
		/// opens and picks its treasure without counting it as a fight
		/// </summary>
		/// <param name="vikings">How many go</param>
		[Theory]
		[InlineData(4)]
		[InlineData(5)]
		public void InfestedMineRaidFightsAWholeMine(int vikings)
		{
			List<KeyValuePair<string, int>> fought = QuestFightGame.Fought(QuestKind.RaidInfestedMines, vikings);
			Assert.Equal(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("Seeker", 16),
				new KeyValuePair<string, int>("SeekerBrute", 1),
				new KeyValuePair<string, int>("Tick", 22),
				new KeyValuePair<string, int>("SeekerBrood", 34)
			}, fought);
			Assert.Equal(3, QuestFightGame.PackOf(QuestKind.RaidInfestedMines));
		}

		/// <summary>
		/// Checks that an infested mine raid takes 4 vikings, or 5 when they can be spared, who find a whole mine's jelly
		/// and treasure between them, with a black core in place of each of the 2 sealbreaker fragments beside the 4 there
		/// </summary>
		[Fact]
		public void InfestedMineRaidTakesFourOrFive()
		{
			QuestRule rule = Book().RuleOf(QuestKind.RaidInfestedMines);
			Assert.Equal(4, rule.Vikings);
			Assert.Equal(4, rule.PlainsVikings);
			Assert.Equal(5, rule.MaxVikings);
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(QuestKind.RaidInfestedMines);
			Assert.Equal(7, sources.Find((QuestLoot.LootSource source) => source.Prefab == "Pickable_RoyalJelly").CountFor(5));
			Assert.Equal(2, sources.Find((QuestLoot.LootSource source) => source.Prefab == "TreasureChest_dvergrtown").CountFor(5));
			Assert.Equal(6, sources.Find((QuestLoot.LootSource source) => source.Prefab == "Pickable_BlackCoreStand").CountFor(5));
		}

		/// <summary>
		/// Checks that ticks and broods, which take a hit each, raise the vikings' skills a quarter as much as a creature
		/// that takes several
		/// </summary>
		/// <param name="prefab">The creature</param>
		/// <param name="count">How many they killed</param>
		/// <param name="expected">How many kills they count for</param>
		[Theory]
		[InlineData("Seeker", 16, 16)]
		[InlineData("Tick", 22, 6)]
		[InlineData("SeekerBrood", 34, 9)]
		public void SwarmsRaiseSkillsLess(string prefab, int count, int expected)
		{
			Assert.Equal(expected, QuestLoot.KillsWorth(prefab, count));
		}

		/// <summary>
		/// Checks that a Mörkhalla raid fights its captive fulings, Krigen, Hexen and shapeless pulps but never its Dvergr,
		/// whom only players anger
		/// </summary>
		[Fact]
		public void MorkhallaRaidLeavesItsDvergrBe()
		{
			List<KeyValuePair<string, int>> fought = QuestFightGame.Fought(QuestKind.RaidMorkhalla, 3);
			Assert.Contains(new KeyValuePair<string, int>("GoblinDeepNorth", 6), fought);
			Assert.Contains(new KeyValuePair<string, int>("JotunWarrior", 2), fought);
			Assert.Contains(new KeyValuePair<string, int>("JotunWitch", 1), fought);
			Assert.Contains(new KeyValuePair<string, int>("BlobMork", 3), fought);
			Assert.DoesNotContain(fought, (KeyValuePair<string, int> pair) => pair.Key.Contains("Dverger"));
		}

		/// <summary>
		/// Checks that the ancient coins and gemstones Mörkhalla's treasure is made of count as treasure, which the
		/// vikings sell and go for coins until it pays for what they want
		/// </summary>
		[Fact]
		public void AncientTreasureIsTreasure()
		{
			foreach (string item in new[] { "AncientCoin", "AncientGemstoneGreen", "AncientGemstoneOrange", "AncientGemstonePurple", "AncientGemstoneBlack" })
			{
				Assert.Contains(item, ResourceBook.Treasure);
				Assert.True(TraderStock.Treasure.ContainsKey(item));
			}
		}

		/// <summary>
		/// Checks that every raid for coins is one a village goes on when it's short of them
		/// </summary>
		[Fact]
		public void EveryRaidIsACoinQuest()
		{
			foreach (QuestKind kind in new[] { QuestKind.RaidInfestedMines, QuestKind.RaidPutridHoles, QuestKind.RaidCharredFortresses, QuestKind.RaidMorkhalla })
			{
				Assert.Contains(kind, ResourceBook.CoinQuests);
			}
		}

		/// <summary>
		/// Checks that a table rolls the table along with it too, the way a pickable gives its extra drops with its item
		/// </summary>
		[Fact]
		public void TableRollsTheOneAlongWithIt()
		{
			LootTable extra = new LootTable { Picks = true, PicksMin = 2, PicksMax = 2 };
			extra.Drops.Add(new LootDrop { Item = "Coins", Min = 10, Max = 10 });
			LootTable table = new LootTable { Picks = false, Also = extra };
			table.Drops.Add(new LootDrop { Item = "Coins", Min = 1, Max = 1 });
			Dictionary<string, int> tally = new Dictionary<string, int>();
			QuestSim.Roll(table, new System.Random(1), tally);
			Assert.Equal(21, tally["Coins"]);
		}

		/// <summary>
		/// Checks that a table with nothing of its own still rolls the one along with it
		/// </summary>
		[Fact]
		public void EmptyTableStillRollsTheOneAlongWithIt()
		{
			LootTable extra = new LootTable { Picks = false };
			extra.Drops.Add(new LootDrop { Item = "BlackCore", Min = 1, Max = 1 });
			Dictionary<string, int> tally = new Dictionary<string, int>();
			QuestSim.Roll(new LootTable { Also = extra }, new System.Random(1), tally);
			Assert.Equal(1, tally["BlackCore"]);
		}
	}
}
