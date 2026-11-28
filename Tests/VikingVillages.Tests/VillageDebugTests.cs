using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's debug summary counts what it lists
	/// </summary>
	public class VillageDebugTests
	{
		/// <summary>
		/// Checks that kinds are counted most first, ties by name
		/// </summary>
		[Fact]
		public void CountsKindsMostFirst()
		{
			List<string> kinds = new List<string> { "Leech", "ZombieViking", "Draugr", "ZombieViking", "Abomination", "ZombieViking" };
			Assert.Equal("ZombieViking 3, Abomination 1, Draugr 1, Leech 1", VillageDebug.KindCounts(kinds));
		}

		/// <summary>
		/// Checks that no kinds count as nothing
		/// </summary>
		[Fact]
		public void CountsNoKindsAsNothing()
		{
			Assert.Equal("", VillageDebug.KindCounts(new List<string>()));
		}
	}
}
