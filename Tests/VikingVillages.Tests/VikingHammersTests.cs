using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the level of the hammer a viking starts with by its biome
	/// </summary>
	public class VikingHammersTests
	{
		/// <summary>
		/// A Meadows viking starts with a level 1 hammer half the time
		/// </summary>
		[Fact]
		public void MeadowsVikingHasOneHalfTheTime()
		{
			Assert.Equal(1, VikingHammers.StartQuality(ResourceBook.Meadows, false, 0.49f));
			Assert.Equal(0, VikingHammers.StartQuality(ResourceBook.Meadows, false, 0.5f));
		}

		/// <summary>
		/// A Meadows viking of a village with no hammer, like its first viking, always starts with one
		/// </summary>
		[Fact]
		public void MeadowsVikingOfAVillageWithNoHammerHasOne()
		{
			Assert.Equal(1, VikingHammers.StartQuality(ResourceBook.Meadows, true, 0.99f));
		}

		/// <summary>
		/// A Black Forest viking always starts with a level 2 hammer
		/// </summary>
		[Fact]
		public void BlackForestVikingHasLevelTwo()
		{
			Assert.Equal(2, VikingHammers.StartQuality(ResourceBook.BlackForest, false, 0.99f));
			Assert.Equal(2, VikingHammers.StartQuality(ResourceBook.BlackForest, true, 0f));
		}

		/// <summary>
		/// A viking from the Swamp on always starts with a level 3 hammer
		/// </summary>
		[Fact]
		public void SwampOnVikingHasLevelThree()
		{
			for (int biome = ResourceBook.Swamp; biome < 8; biome++)
			{
				Assert.Equal(3, VikingHammers.StartQuality(biome, false, 0.99f));
			}
		}
	}
}
