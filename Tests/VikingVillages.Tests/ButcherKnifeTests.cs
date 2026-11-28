using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages keep a butcher knife for their NPC vikings to slaughter with, and when one goes about
	/// getting another
	/// </summary>
	public class ButcherKnifeTests
	{
		/// <summary>
		/// Checks that a village keeps a butcher knife from the Mountains on, and not before
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="expected">Whether it keeps one</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.BlackForest, false)]
		[InlineData(ResourceBook.Swamp, false)]
		[InlineData(ResourceBook.Mountain, true)]
		[InlineData(ResourceBook.Plains, true)]
		[InlineData(ResourceBook.Mistlands, true)]
		[InlineData(ResourceBook.AshLands, true)]
		[InlineData(ResourceBook.DeepNorth, true)]
		public void KeptFromTheMountainsOn(int biome, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsButcherKnife(biome));
		}

		/// <summary>
		/// Checks that a village that keeps a butcher knife only wants one once it has none left
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="held">How many butcher knives it has</param>
		/// <param name="expected">Whether it wants one</param>
		[Theory]
		[InlineData(ResourceBook.Mountain, 0, true)]
		[InlineData(ResourceBook.Mountain, 1, false)]
		[InlineData(ResourceBook.DeepNorth, 2, false)]
		[InlineData(ResourceBook.Swamp, 0, false)]
		public void WantedOnlyWhenLost(int biome, int held, bool expected)
		{
			Assert.Equal(expected, VillageLife.WantsButcherKnife(biome, held));
		}
	}
}
