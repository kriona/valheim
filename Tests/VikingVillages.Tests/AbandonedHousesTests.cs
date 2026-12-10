using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the order the tier A designs are tried in for an abandoned house rebuilt from a blueprint
	/// </summary>
	public class AbandonedHousesTests
	{
		/// <summary>
		/// Checks that the design drawn comes first, then the rest not yet used, then those used already, each once
		/// </summary>
		[Fact]
		public void DrawnFirstThenUnusedThenUsed()
		{
			List<string> all = new List<string> { "1A", "2A", "3A", "4A" };
			List<string> unused = new List<string> { "2A", "4A", "3A" };
			Assert.Equal(new List<string> { "4A", "2A", "3A", "1A" }, AbandonedHouses.TryOrder(unused, all, 1));
		}

		/// <summary>
		/// Checks that every design is tried when none has been used yet, the drawn one first
		/// </summary>
		[Fact]
		public void EveryDesignIsTriedOnce()
		{
			List<string> all = new List<string> { "1A", "2A" };
			Assert.Equal(new List<string> { "2A", "1A" }, AbandonedHouses.TryOrder(new List<string>(all), all, 1));
			Assert.Equal(new List<string> { "1A", "2A" }, AbandonedHouses.TryOrder(new List<string>(all), all, 0));
		}
	}
}
