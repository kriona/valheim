using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the charred bones an Ashlands city keeps for its shield generators (see CityShields)
	/// </summary>
	public class CityShieldsTests
	{
		/// <summary>
		/// Checks that a generator takes a bone once it's short of a whole one
		/// </summary>
		/// <param name="fuel">The fuel it has</param>
		/// <param name="bones">How many bones it has room for</param>
		[Theory]
		[InlineData(0f, 10)]
		[InlineData(8.5f, 1)]
		[InlineData(9f, 1)]
		[InlineData(9.1f, 0)]
		[InlineData(10f, 0)]
		[InlineData(12f, 0)]
		public void TakesOnlyWholeBones(float fuel, int bones)
		{
			Assert.Equal(bones, CityShields.ToAdd(fuel, 10));
		}

		/// <summary>
		/// Checks that the city raids a fortress once it has room for what a raid brings home, and ahead of its goal while
		/// it's low
		/// </summary>
		/// <param name="held">The bones it has</param>
		/// <param name="wanted">How many it raids for</param>
		/// <param name="isLow">Whether it's low on them</param>
		[Theory]
		[InlineData(0, 100, true)]
		[InlineData(29, 71, true)]
		[InlineData(30, 70, false)]
		[InlineData(76, 24, false)]
		[InlineData(77, 0, false)]
		[InlineData(200, 0, false)]
		public void RaidsForWhatItIsShortOf(int held, int wanted, bool isLow)
		{
			Assert.Equal(wanted, CityShields.ToRaidFor(held, out bool low));
			Assert.Equal(isLow, low);
		}

		/// <summary>
		/// Checks that one of the city's chests keeps its bones, and that its Adventurers go to a fortress for more
		/// </summary>
		[Fact]
		public void TheCityKeepsAndFetchesBones()
		{
			Assert.Contains(CityChests.AshlandsRoles[CityChests.FarmingChest], (CityChests.Kept kept) => kept.Item == CityShields.Fuel && kept.Count == CityShields.Kept);
			Assert.True(CityQuests.Goes(QuestKind.RaidCharredFortresses, CityProfessions.Profession.Adventurer));
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(CityShields.Fuel), (ResourceSource source) => source.Quest == QuestKind.RaidCharredFortresses && source.MinBiome == ResourceBook.AshLands);
		}
	}
}
