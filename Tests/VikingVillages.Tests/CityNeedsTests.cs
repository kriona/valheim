using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's crafters want its quests to go for (see CityNeeds)
	/// </summary>
	public class CityNeedsTests
	{
		/// <summary>
		/// Checks that only the Vikings away on quests to freezing biomes count as having taken wolf capes
		/// </summary>
		[Fact]
		public void CountsCapesAwayInTheCold()
		{
			List<QuestRecord> records = new List<QuestRecord>
			{
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "a", "b" } },
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.DeepNorth, Members = new List<string> { "c" } },
				new QuestRecord { Phase = QuestPhase.Waiting, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "d" } },
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.Plains, Members = new List<string> { "e" } }
			};
			Assert.Equal(3, CityNeeds.CapesOut(records));
		}

		/// <summary>
		/// Checks that the capes out on quests are taken off the capes wanted at home, never below none
		/// </summary>
		[Fact]
		public void WantsTheCapesNotAway()
		{
			Assert.Equal(5, CityNeeds.CapesWanted(8, 3));
			Assert.Equal(0, CityNeeds.CapesWanted(2, 3));
		}

		/// <summary>
		/// Checks that an item is wanted only while fewer are held than are kept, for as many as are kept in all
		/// </summary>
		[Fact]
		public void WantsWhatsShort()
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			CityNeeds.Want(wanted, "Tankard", 10, 10);
			Assert.Empty(wanted);
			CityNeeds.Want(wanted, "Tankard", 10, 4);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Tankard", 10) }, wanted);
		}
	}
}
