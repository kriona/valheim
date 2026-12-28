using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which biome a viking's gear is good enough for, and which quests harder than its biome a village can go on
	/// with vikings in better gear
	/// </summary>
	public class GearBiomesTests
	{
		/// <summary>
		/// What some of the biomes' pieces are worth, for the tests that measure a piece no viking starts with
		/// </summary>
		private static readonly Dictionary<string, float> Values = new Dictionary<string, float>
		{
			{ "SwordBronze", 30f },
			{ "AxeBronze", 50f },
			{ "SwordBlackmetal", 90f },
			{ "AxeBlackMetal", 110f },
			{ "ArmorTrollLeatherChest", 6f },
			{ "ArmorBronzeChest", 8f },
			{ "ArmorPaddedCuirass", 26f }
		};

		/// <summary>
		/// Gets what a piece is worth (see Values)
		/// </summary>
		/// <param name="name">Its prefab name</param>
		/// <returns>Its armor or damage, or null when it isn't one of them</returns>
		private static float? ValueOf(string name)
		{
			return(Values.TryGetValue(name, out float value) ? value : (float?)null);
		}

		/// <summary>
		/// Makes the holdings of a village with vikings geared for some biomes
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="vikings">How many vikings it has</param>
		/// <param name="gear">The biome each of its PC vikings is geared for</param>
		/// <returns>The holdings</returns>
		private static VillageHoldings Holdings(int biome, int vikings, params int[] gear)
		{
			VillageHoldings holdings = new VillageHoldings { Biome = biome, Vikings = vikings };
			holdings.GearBiomes.AddRange(gear);
			return(holdings);
		}

		/// <summary>
		/// Gets a quest's rule
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The rule</returns>
		private static QuestRule Rule(QuestKind kind)
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			return(book.RuleOf(kind));
		}

		/// <summary>
		/// Checks that the weakest of the armor and weapon counts, but never less than the gear a viking came with
		/// </summary>
		[Fact]
		public void TheWeakestPartCounts()
		{
			Assert.Equal(ResourceBook.Plains, GearBiomes.Of(ResourceBook.Meadows, ResourceBook.Plains, ResourceBook.Mistlands, ResourceBook.Plains));
			Assert.Equal(ResourceBook.Meadows, GearBiomes.Of(ResourceBook.Meadows, ResourceBook.Plains, ResourceBook.Plains, ResourceBook.Meadows));
			Assert.Equal(ResourceBook.Swamp, GearBiomes.Of(ResourceBook.Swamp, 0, 0, 0));
		}

		/// <summary>
		/// Checks that a piece vikings start with counts as their biome's, whatever it's worth, a mage's included
		/// </summary>
		[Fact]
		public void AStartingPieceIsItsBiomes()
		{
			Assert.Equal(ResourceBook.Plains, GearBiomes.PieceBiome("KnifeBlackMetal", GearPart.Weapon, 1f, ValueOf));
			Assert.Equal(ResourceBook.Plains, GearBiomes.PieceBiome("ArmorPaddedGreaves", GearPart.Legs, 1f, ValueOf));
			Assert.Equal(ResourceBook.Mistlands, GearBiomes.PieceBiome("ArmorMageChest", GearPart.Chest, 1f, ValueOf));
			Assert.Equal(ResourceBook.Mistlands, GearBiomes.PieceBiome("StaffFireball", GearPart.Weapon, 1f, ValueOf));
		}

		/// <summary>
		/// Checks that a piece no viking starts with is measured against those they do - a weapon by the average and
		/// armor by the weakest
		/// </summary>
		/// <param name="weapon">Whether it's a weapon rather than chest armor</param>
		/// <param name="value">Its damage or armor</param>
		/// <param name="expected">The biome it counts as</param>
		[Theory]
		[InlineData(true, 39f, ResourceBook.Meadows)]
		[InlineData(true, 40f, ResourceBook.BlackForest)]
		[InlineData(true, 100f, ResourceBook.Plains)]
		[InlineData(false, 5f, ResourceBook.Meadows)]
		[InlineData(false, 6f, ResourceBook.BlackForest)]
		[InlineData(false, 26f, ResourceBook.Plains)]
		public void AnotherPieceIsMeasured(bool weapon, float value, int expected)
		{
			Assert.Equal(expected, GearBiomes.PieceBiome("SomeModsPiece", (weapon ? GearPart.Weapon : GearPart.Chest), value, ValueOf));
		}

		/// <summary>
		/// Checks that a Meadows village raids frost caves only with three vikings geared for the Mountains and two more to
		/// stay home
		/// </summary>
		[Fact]
		public void EnoughGearedVikingsReachAHarderQuest()
		{
			QuestRule caves = Rule(QuestKind.RaidFrostCaves);
			Assert.False(Holdings(ResourceBook.Meadows, 5, 0, 0, 0, 0, 0).Reaches(caves, null));
			Assert.False(Holdings(ResourceBook.Meadows, 5, ResourceBook.Plains, ResourceBook.Plains, ResourceBook.Swamp).Reaches(caves, null));
			Assert.False(Holdings(ResourceBook.Meadows, 4, ResourceBook.Plains, ResourceBook.Plains, ResourceBook.Plains).Reaches(caves, null));
			Assert.True(Holdings(ResourceBook.Meadows, 5, ResourceBook.Plains, ResourceBook.Plains, ResourceBook.Mountain).Reaches(caves, null));
			Assert.True(Holdings(ResourceBook.Mountain, 1).Reaches(caves, null));
		}

		/// <summary>
		/// Checks that a trip to a trader takes only one viking geared for it, and that an item harder to get than its
		/// quest takes gear for the item
		/// </summary>
		[Fact]
		public void TradingTakesOneAndItemsCount()
		{
			Assert.True(Holdings(ResourceBook.Meadows, 4, ResourceBook.BlackForest, 0).Reaches(Rule(QuestKind.BuyBelt), null));
			ResourceSource fangs = new ResourceSource { Kind = SourceKind.Quest, Quest = QuestKind.Hunt, MinBiome = ResourceBook.Mountain };
			Assert.True(Holdings(ResourceBook.Meadows, 4, 0, 0).Reaches(Rule(QuestKind.Hunt), null));
			Assert.False(Holdings(ResourceBook.Meadows, 4, 0, 0).Reaches(Rule(QuestKind.Hunt), fangs));
			Assert.True(Holdings(ResourceBook.Meadows, 4, ResourceBook.Mountain).Reaches(Rule(QuestKind.Hunt), fangs));
		}

		/// <summary>
		/// Checks that a quest for coins past the village's biome takes no stations, and any other takes its own
		/// </summary>
		[Fact]
		public void OnlyHarderQuestsForCoinsNeedNoStations()
		{
			QuestRule goblins = Rule(QuestKind.HuntGoblins);
			Assert.Null(Holdings(ResourceBook.Meadows, 6).LacksStation(goblins, null, ResourceBook.Coins));
			Assert.NotNull(Holdings(ResourceBook.Meadows, 6).LacksStation(goblins, null, "BlackMetalScrap"));
			Assert.NotNull(Holdings(ResourceBook.Plains, 6).LacksStation(goblins, null, ResourceBook.Coins));
		}

		/// <summary>
		/// Checks that what the vikings are geared for reads back as it was written and is copied, and that nothing
		/// written leaves it as it is
		/// </summary>
		[Fact]
		public void GearReadsBack()
		{
			VillageHoldings read = Holdings(ResourceBook.Meadows, 2, 1);
			read.ReadGear("");
			Assert.Equal("2,1", read.WriteGear());
			read.ReadGear(Holdings(ResourceBook.Meadows, 5, 4, 4, 0).WriteGear());
			Assert.Equal(5, read.Copy().Vikings);
			Assert.Equal(new List<int> { 4, 4, 0 }, read.Copy().GearBiomes);
			read.ReadGear(Holdings(ResourceBook.Meadows, 3).WriteGear());
			Assert.Empty(read.GearBiomes);
		}
	}
}
