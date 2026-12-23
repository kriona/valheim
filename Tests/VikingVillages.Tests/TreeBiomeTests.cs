using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which biome a quest cuts trees in - the village's own when its trees give the wood, or else the hardest
	/// easier biome that has them, or else where that wood usually grows
	/// </summary>
	public class TreeBiomeTests
	{
		/// <summary>
		/// Makes a check of which biomes grow trees giving each item, from a table
		/// </summary>
		/// <param name="table">The biomes each item's trees grow in, by item</param>
		/// <returns>The check</returns>
		private static System.Func<string, int, bool?> Grows(Dictionary<string, int[]> table)
		{
			return((string item, int biome) => table.TryGetValue(item, out int[] biomes) && System.Array.IndexOf(biomes, biome) >= 0);
		}

		/// <summary>
		/// The biomes the woods grow in, for the tests - fine wood's birches in the Meadows and the Plains
		/// </summary>
		private static readonly Dictionary<string, int[]> Woods = new Dictionary<string, int[]>
		{
			{ "Wood", new[] { ResourceBook.Meadows, ResourceBook.BlackForest, ResourceBook.Mountain } },
			{ "FineWood", new[] { ResourceBook.Meadows, ResourceBook.Plains } },
			{ "RoundLog", new[] { ResourceBook.BlackForest } }
		};

		/// <summary>
		/// Checks that a village whose own trees give the wood cuts them at home
		/// </summary>
		[Fact]
		public void StaysHomeWhenItsTreesGiveIt()
		{
			Assert.Equal(ResourceBook.Plains, QuestTargets.TreeBiome("FineWood", ResourceBook.Plains, Grows(Woods)));
			Assert.Equal(ResourceBook.Mountain, QuestTargets.TreeBiome("Wood", ResourceBook.Mountain, Grows(Woods)));
		}

		/// <summary>
		/// Checks that a village whose trees don't give the wood goes to the hardest easier biome that has them
		/// </summary>
		[Fact]
		public void GoesToTheHardestEasierBiomeWithThem()
		{
			Assert.Equal(ResourceBook.Mountain, QuestTargets.TreeBiome("Wood", ResourceBook.Plains, Grows(Woods)));
			Assert.Equal(ResourceBook.BlackForest, QuestTargets.TreeBiome("RoundLog", ResourceBook.Swamp, Grows(Woods)));
			Assert.Equal(ResourceBook.Meadows, QuestTargets.TreeBiome("FineWood", ResourceBook.Mountain, Grows(Woods)));
		}

		/// <summary>
		/// Checks that with no trees known, or none easier giving it, the wood's usual biome is used
		/// </summary>
		[Fact]
		public void FallsBackToTheUsualBiome()
		{
			System.Func<string, int, bool?> unknown = (string item, int biome) => null;
			Assert.Equal(ResourceBook.Meadows, QuestTargets.TreeBiome("FineWood", ResourceBook.Plains, unknown));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.TreeBiome("Wood", ResourceBook.Swamp, unknown));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.TreeBiome("ElderBark", ResourceBook.Plains, Grows(Woods)));
			Assert.Equal(ResourceBook.BlackForest, QuestTargets.UsualTreeBiome("Resin", ResourceBook.Plains));
			Assert.Equal(ResourceBook.Meadows, QuestTargets.UsualTreeBiome("Resin", ResourceBook.Meadows));
		}
	}
}
