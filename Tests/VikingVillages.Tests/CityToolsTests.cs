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

		/// <summary>
		/// Checks which farm tools each profession keeps through its workday - the Farmer a cultivator and a scythe, the
		/// Farm Guard and the Weaver a cultivator, and no one the butcher knife or anything else
		/// </summary>
		[Fact]
		public void KeepsToolsByProfession()
		{
			Assert.True(CityTools.Keeps(CityProfessions.Profession.Farmer, VillageLife.CultivatorPrefab));
			Assert.True(CityTools.Keeps(CityProfessions.Profession.Farmer, VillageLife.ScythePrefab));
			Assert.True(CityTools.Keeps(CityProfessions.Profession.FarmGuard, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.Keeps(CityProfessions.Profession.FarmGuard, VillageLife.ScythePrefab));
			Assert.True(CityTools.Keeps(CityProfessions.Profession.Weaver, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.Keeps(CityProfessions.Profession.Weaver, VillageLife.ScythePrefab));
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				Assert.False(CityTools.Keeps(profession, VillageLife.ButcherKnifePrefab));
				Assert.False(CityTools.Keeps(profession, "Hammer"));
				if (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard && profession != CityProfessions.Profession.Weaver)
				{
					Assert.False(CityTools.Keeps(profession, VillageLife.CultivatorPrefab));
					Assert.False(CityTools.Keeps(profession, VillageLife.ScythePrefab));
				}
			}
		}

		/// <summary>
		/// Checks that a Farmhouse keeps at least as many of each tool as the professions keeping one take, even with a
		/// Farmer, a Farm Guard and a Weaver to each farm
		/// </summary>
		[Fact]
		public void AFarmhouseKeepsWhatItsKeepersTake()
		{
			CityProfessions.Profession[] keepers = { CityProfessions.Profession.Farmer, CityProfessions.Profession.FarmGuard, CityProfessions.Profession.Weaver };
			foreach (string tool in CityTools.Tools)
			{
				int kept = 0;
				foreach (CityProfessions.Profession keeper in keepers)
				{
					kept += (CityTools.Keeps(keeper, tool) ? 1 : 0);
				}
				Assert.True(kept <= CityTools.PerFarm(tool), tool);
			}
		}
	}
}
