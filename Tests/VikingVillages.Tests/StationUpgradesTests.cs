using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the levels a village's crafting stations are upgraded to in each biome, and which upgrades a station is
	/// given to get there
	/// </summary>
	public class StationUpgradesTests
	{
		/// <summary>
		/// Finds a station by its prefab, failing the test when there's none
		/// </summary>
		/// <param name="prefab">The station's prefab</param>
		/// <returns>The station</returns>
		private static StationUpgrades.Station Get(string prefab)
		{
			Assert.True(StationUpgrades.Find(prefab, out StationUpgrades.Station station));
			return(station);
		}

		/// <summary>
		/// Checks that every station has a level for each of VikingGear's biomes, never falling from one biome to the
		/// next, with enough upgrades listed to reach its highest level and none above the 4 the game repairs up to
		/// </summary>
		[Fact]
		public void EveryStationReachesItsLevels()
		{
			foreach (StationUpgrades.Station station in StationUpgrades.Stations)
			{
				Assert.Equal(8, station.Levels.Length);
				for (int i = 0; i < station.Levels.Length; i++)
				{
					Assert.InRange(station.Levels[i], 1, 4);
					if (i > 0)
					{
						Assert.True(station.Levels[i] >= station.Levels[i - 1], station.Prefab + " falls a level in biome " + i);
					}
				}
				Assert.True(station.Extensions.Length >= station.Levels[station.Levels.Length - 1] - 1, station.Prefab + " lists too few upgrades");
			}
		}

		/// <summary>
		/// Checks the levels the gear of each biome needs to be repaired - leather a level 2 workbench in the Meadows and
		/// the bone tower shield level 3 from the Black Forest on, iron a level 2 forge, silver 3 and black metal 4, the
		/// Ashlands a level 4 black forge and level 2 galdr table, and the Deep North a level 4 galdr table
		/// </summary>
		[Fact]
		public void LevelsFollowTheGear()
		{
			Assert.Equal(2, StationUpgrades.Level(Get("piece_workbench"), 0));
			Assert.Equal(3, StationUpgrades.Level(Get("piece_workbench"), 1));
			Assert.Equal(1, StationUpgrades.Level(Get("forge"), 1));
			Assert.Equal(2, StationUpgrades.Level(Get("forge"), 2));
			Assert.Equal(3, StationUpgrades.Level(Get("forge"), 3));
			Assert.Equal(4, StationUpgrades.Level(Get("forge"), 4));
			Assert.Equal(1, StationUpgrades.Level(Get("blackforge"), 5));
			Assert.Equal(4, StationUpgrades.Level(Get("blackforge"), 6));
			Assert.Equal(2, StationUpgrades.Level(Get("piece_magetable"), 6));
			Assert.Equal(4, StationUpgrades.Level(Get("piece_magetable"), 7));
		}

		/// <summary>
		/// Checks that a biome past the table's ends counts as the nearest one in it
		/// </summary>
		[Fact]
		public void BiomesOutsideTheTableAreClamped()
		{
			Assert.Equal(2, StationUpgrades.Level(Get("piece_workbench"), -1));
			Assert.Equal(4, StationUpgrades.Level(Get("forge"), 20));
		}

		/// <summary>
		/// Checks that a station with no upgrades gets the first of its upgrades, as many as its level needs
		/// </summary>
		[Fact]
		public void MissingUpgradesComeInOrder()
		{
			List<string> missing = StationUpgrades.Missing(Get("forge"), 4, new HashSet<string>());
			Assert.Equal(new List<string> { "forge_ext1", "forge_ext2", "forge_ext3" }, missing);
		}

		/// <summary>
		/// Checks that the upgrades a station already has are skipped, and count toward its level whichever they are
		/// </summary>
		[Fact]
		public void PresentUpgradesCount()
		{
			Assert.Equal(new List<string> { "forge_ext1", "forge_ext3" }, StationUpgrades.Missing(Get("forge"), 4, new HashSet<string> { "forge_ext2" }));
			Assert.Equal(new List<string> { "forge_ext1" }, StationUpgrades.Missing(Get("forge"), 4, new HashSet<string> { "forge_ext5", "forge_ext6" }));
		}

		/// <summary>
		/// Checks that a station already at its level, or past it, gets nothing
		/// </summary>
		[Fact]
		public void NothingPastTheLevel()
		{
			Assert.Empty(StationUpgrades.Missing(Get("forge"), 0, new HashSet<string>()));
			Assert.Empty(StationUpgrades.Missing(Get("piece_workbench"), 0, new HashSet<string> { "piece_workbench_ext3" }));
			Assert.Empty(StationUpgrades.Missing(Get("piece_workbench"), 0, new HashSet<string> { "piece_workbench_ext1", "piece_workbench_ext2", "piece_workbench_ext4" }));
		}

		/// <summary>
		/// Checks the level a station is left at - 1 with no upgrades, and one more for each it had or was given
		/// </summary>
		[Fact]
		public void ReachedCountsEveryUpgrade()
		{
			Assert.Equal(1, StationUpgrades.Reached(new HashSet<string>(), 0));
			Assert.Equal(2, StationUpgrades.Reached(new HashSet<string> { "forge_ext2" }, 0));
			Assert.Equal(3, StationUpgrades.Reached(new HashSet<string>(), 2));
			Assert.Equal(4, StationUpgrades.Reached(new HashSet<string> { "forge_ext2" }, 2));
		}

		/// <summary>
		/// Checks that a station given every upgrade it was missing stands at its biome's level, whichever it had
		/// </summary>
		[Fact]
		public void EveryMissingUpgradeReachesTheLevel()
		{
			List<HashSet<string>> haves = new List<HashSet<string>> { new HashSet<string>(), new HashSet<string> { "forge_ext2" }, new HashSet<string> { "piece_workbench_ext1" } };
			foreach (StationUpgrades.Station station in StationUpgrades.Stations)
			{
				for (int biome = 0; biome < station.Levels.Length; biome++)
				{
					foreach (HashSet<string> present in haves)
					{
						if (present.Count >= station.Levels[biome])
						{
							continue;
						}
						int placed = StationUpgrades.Missing(station, biome, present).Count;
						Assert.Equal(StationUpgrades.Level(station, biome), StationUpgrades.Reached(present, placed));
					}
				}
			}
		}

		/// <summary>
		/// Gets how far from its station an upgrade can go, as the game has it less the 0.1 meters furnishing keeps
		/// inside it - the forge's bellows 1.9 meters and the rest 4.9
		/// </summary>
		/// <param name="upgrade">The upgrade's prefab</param>
		/// <returns>The distance, in meters</returns>
		private static float Reach(string upgrade)
		{
			return((upgrade == "forge_ext1") ? 1.9f : 4.9f);
		}

		/// <summary>
		/// Checks that the forge goes first wherever it needs its bellows - from the Swamp on - and the workbench first
		/// in the Meadows and the Black Forest, where the forge needs no upgrades
		/// </summary>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <param name="first">The station laid out first</param>
		[Theory]
		[InlineData(0, "piece_workbench")]
		[InlineData(1, "piece_workbench")]
		[InlineData(2, "forge")]
		[InlineData(3, "forge")]
		[InlineData(4, "forge")]
		public void StationWithTheNearestUpgradeGoesFirst(int biome, string first)
		{
			List<string> order = StationUpgrades.LayOutOrder(new List<string> { "piece_workbench", "forge" }, biome, Reach);
			Assert.Equal(first, order[0]);
			Assert.Equal(2, order.Count);
		}

		/// <summary>
		/// Checks that among stations whose upgrades reach as far, the one with more upgrades goes first, and that
		/// stations with no upgrades keep their order after them
		/// </summary>
		[Fact]
		public void MoreUpgradesFirstThenTheGivenOrder()
		{
			List<string> stations = new List<string> { "piece_preptable", "piece_workbench", "piece_oven", "piece_magetable" };
			Assert.Equal(new List<string> { "piece_magetable", "piece_workbench", "piece_preptable", "piece_oven" }, StationUpgrades.LayOutOrder(stations, 7, Reach));
		}

		/// <summary>
		/// Checks that a prefab that isn't one of the stations isn't found
		/// </summary>
		[Fact]
		public void OtherPrefabsAreNotStations()
		{
			Assert.False(StationUpgrades.Find("piece_cauldron", out StationUpgrades.Station _));
		}
	}
}
