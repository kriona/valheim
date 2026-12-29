using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which dying vikings leave only what players gave them, and what counts as given
	/// </summary>
	public class NoLootTests
	{
		private const int Meadows = 0;
		private const int Plains = 4;
		private const int Mistlands = 5;
		private const int Ashlands = 6;
		private const int NoVillage = -1;

		/// <summary>
		/// Checks that a viking away from home keeps its own things only in an easier biome than its own or its village's
		/// </summary>
		/// <param name="own">The viking's biome</param>
		/// <param name="home">Its village's biome</param>
		/// <param name="ground">The biome it dies in</param>
		/// <param name="expected">Whether it leaves only what it was given</param>
		[Theory]
		[InlineData(Ashlands, Ashlands, Plains, true)]
		[InlineData(Ashlands, NoVillage, Plains, true)]
		[InlineData(Plains, Ashlands, Mistlands, true)]
		[InlineData(Ashlands, Ashlands, Ashlands, false)]
		[InlineData(Plains, Plains, Mistlands, false)]
		[InlineData(Meadows, Meadows, Meadows, false)]
		public void KeepsItsOwnThingsInAnEasierBiome(int own, int home, int ground, bool expected)
		{
			Assert.Equal(expected, NoLoot.OutOfBiome(own, home, false, ground));
		}

		/// <summary>
		/// Checks that a village on easier ground counts as its own biome, so its vikings leave their things at home, but
		/// one from a harder biome than the village still doesn't
		/// </summary>
		[Fact]
		public void HomeCountsAsTheVillagesBiome()
		{
			Assert.False(NoLoot.OutOfBiome(Mistlands, Mistlands, true, Plains));
			Assert.False(NoLoot.OutOfBiome(Mistlands, Mistlands, true, Meadows));
			Assert.True(NoLoot.OutOfBiome(Ashlands, Plains, true, Plains));
		}

		/// <summary>
		/// Checks that a viking who won't part with something is named in the message that says so
		/// </summary>
		[Fact]
		public void RefusalNamesTheViking()
		{
			Assert.Equal("Alice does not want to give that to you.", NoLoot.Refusal("Alice"));
		}

		/// <summary>
		/// Checks that an item counts as given once a player hands it over or when a player crafted it, and otherwise not
		/// </summary>
		[Fact]
		public void KnowsWhatCameFromPlayers()
		{
			ItemDrop.ItemData item = new ItemDrop.ItemData();
			Assert.False(NoLoot.IsGiven(item));
			NoLoot.NoteGiven(item);
			Assert.True(NoLoot.IsGiven(item));
			Assert.True(NoLoot.IsGiven(item.Clone()));
			NoLoot.ForgetGiven(item);
			Assert.False(NoLoot.IsGiven(item));
			item.m_crafterID = 7L;
			Assert.True(NoLoot.IsGiven(item));
		}
	}
}
