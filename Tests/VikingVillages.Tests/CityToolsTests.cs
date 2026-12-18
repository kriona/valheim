using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the farm tools a city keeps for its Farmhouses (see CityTools)
	/// </summary>
	public class CityToolsTests
	{
		/// <summary>
		/// Checks how many of each farm tool a Farmhouse keeps, and that anything else isn't one
		/// </summary>
		[Fact]
		public void KeepsEachToolPerFarm()
		{
			Assert.Equal(2, CityTools.PerFarm(VillageLife.ScythePrefab));
			Assert.Equal(3, CityTools.PerFarm(VillageLife.CultivatorPrefab));
			Assert.Equal(1, CityTools.PerFarm(VillageLife.ButcherKnifePrefab));
			Assert.Equal(0, CityTools.PerFarm("Hammer"));
		}

		/// <summary>
		/// Checks that a city with two farms is short of a tool until it has what both Farmhouses keep - the scythes
		/// first - and short of nothing once it has them, tools carried by its vikings counted by the caller
		/// </summary>
		[Fact]
		public void FindsToolsShort()
		{
			Dictionary<string, int> held = new Dictionary<string, int>
			{
				{ VillageLife.ScythePrefab, 3 },
				{ VillageLife.CultivatorPrefab, 6 }
			};
			Assert.Equal(new List<string> { VillageLife.ScythePrefab, VillageLife.ButcherKnifePrefab }, CityTools.Short(held, 2));
			held[VillageLife.ScythePrefab] = 4;
			held[VillageLife.CultivatorPrefab] = 5;
			held[VillageLife.ButcherKnifePrefab] = 2;
			Assert.Equal(new List<string> { VillageLife.CultivatorPrefab }, CityTools.Short(held, 2));
			held[VillageLife.CultivatorPrefab] = 6;
			Assert.Empty(CityTools.Short(held, 2));
			Assert.Equal(new List<string> { VillageLife.ScythePrefab, VillageLife.CultivatorPrefab, VillageLife.ButcherKnifePrefab }, CityTools.Short(new Dictionary<string, int>(), 1));
		}
	}
}
