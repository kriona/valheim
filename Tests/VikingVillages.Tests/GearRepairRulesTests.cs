using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the test log says keeps a viking from repairing a worn piece of its gear
	/// </summary>
	public class GearRepairRulesTests
	{
		/// <summary>
		/// Checks that the piece is looked at before its recipe, its recipe before its station, and its station's kind
		/// before whether the village has one
		/// </summary>
		[Fact]
		public void ThePieceComesBeforeTheStation()
		{
			Assert.Equal(GearRepairRules.Block.CantRepair, GearRepairRules.ForPiece(false, false, false, false));
			Assert.Equal(GearRepairRules.Block.NoRecipe, GearRepairRules.ForPiece(true, false, true, true));
			Assert.Equal(GearRepairRules.Block.OtherStation, GearRepairRules.ForPiece(true, true, false, true));
			Assert.Equal(GearRepairRules.Block.NoStation, GearRepairRules.ForPiece(true, true, true, false));
			Assert.Equal(GearRepairRules.Block.None, GearRepairRules.ForPiece(true, true, true, true));
		}

		/// <summary>
		/// Checks that a station's level comes first, then its roof, its fire, the viking leaving it alone and another
		/// viking holding it
		/// </summary>
		[Fact]
		public void AStationsLevelComesFirst()
		{
			Assert.Equal(GearRepairRules.Block.LowLevel, GearRepairRules.ForStation(false, false, false, true, true));
			Assert.Equal(GearRepairRules.Block.NoRoof, GearRepairRules.ForStation(true, false, false, true, true));
			Assert.Equal(GearRepairRules.Block.NoFire, GearRepairRules.ForStation(true, true, false, true, true));
			Assert.Equal(GearRepairRules.Block.Avoided, GearRepairRules.ForStation(true, true, true, true, true));
			Assert.Equal(GearRepairRules.Block.Claimed, GearRepairRules.ForStation(true, true, true, false, true));
			Assert.Equal(GearRepairRules.Block.None, GearRepairRules.ForStation(true, true, true, false, false));
		}

		/// <summary>
		/// Checks that a farm's station is told as one before the viking's range, and its range before the gates
		/// </summary>
		[Fact]
		public void AFarmsStationComesBeforeTheRangeAndTheGates()
		{
			Assert.Equal(GearRepairRules.Block.FarmStation, GearRepairRules.ForPlace(false, false, true));
			Assert.Equal(GearRepairRules.Block.OutOfRange, GearRepairRules.ForPlace(true, false, true));
			Assert.Equal(GearRepairRules.Block.PastGates, GearRepairRules.ForPlace(true, true, true));
			Assert.Equal(GearRepairRules.Block.None, GearRepairRules.ForPlace(true, true, false));
		}

		/// <summary>
		/// Checks that a station the viking could go to is told about before one it can't, even when its level is too low
		/// </summary>
		[Fact]
		public void AStationItCanGoToIsToldFirst()
		{
			Assert.Equal(GearRepairRules.Block.LowLevel, GearRepairRules.Nearer(GearRepairRules.Block.LowLevel, GearRepairRules.Block.FarmStation));
			Assert.Equal(GearRepairRules.Block.LowLevel, GearRepairRules.Nearer(GearRepairRules.Block.OutOfRange, GearRepairRules.Block.LowLevel));
			Assert.Equal(GearRepairRules.Block.LowLevel, GearRepairRules.Nearer(GearRepairRules.Block.PastGates, GearRepairRules.Block.LowLevel));
		}

		/// <summary>
		/// Checks that of two stations, the one nearer to repairing the piece is the one told about
		/// </summary>
		[Fact]
		public void TheStationNearestARepairIsTold()
		{
			Assert.Equal(GearRepairRules.Block.Claimed, GearRepairRules.Nearer(GearRepairRules.Block.LowLevel, GearRepairRules.Block.Claimed));
			Assert.Equal(GearRepairRules.Block.None, GearRepairRules.Nearer(GearRepairRules.Block.None, GearRepairRules.Block.NoRoof));
			Assert.Equal(GearRepairRules.Block.NoStation, GearRepairRules.Nearer(GearRepairRules.Block.NoStation, GearRepairRules.Block.NoStation));
		}

		/// <summary>
		/// Checks that a station repairs only up to the level it's at, and that a level past 4 counts as 4, the way the
		/// game decides for a player
		/// </summary>
		[Fact]
		public void AStationsLevelHasToReachTheRecipes()
		{
			Assert.False(VillageLife.LevelRepairs(1, 2));
			Assert.True(VillageLife.LevelRepairs(2, 2));
			Assert.True(VillageLife.LevelRepairs(7, 4));
			Assert.False(VillageLife.LevelRepairs(7, 5));
		}

		/// <summary>
		/// Checks that a miss names the station and level needed, and each station seen with its level and what keeps it
		/// from repairing the tool
		/// </summary>
		[Fact]
		public void AMissNamesTheLevelsSeen()
		{
			List<string> seen = new List<string>
			{
				GearRepairRules.StationSeen("forge", "(1 2 3)", 1, GearRepairRules.Block.LowLevel),
				GearRepairRules.StationSeen("forge", "(4 5 6)", 7, GearRepairRules.Block.NoRoof)
			};
			Assert.Equal("no station it can use repairs it - forge level 2 needed, the village's: forge at (1 2 3) level 1, station too low a level; forge at (4 5 6) level 7, station not under a roof", GearRepairRules.StationMiss("forge", 2, seen));
			Assert.Equal("forge at (1 2 3) level 3", GearRepairRules.StationSeen("forge", "(1 2 3)", 3, GearRepairRules.Block.None));
			Assert.Equal("no station it can use repairs it - forge level 2 needed, the village has none loaded", GearRepairRules.StationMiss("forge", 2, new List<string>()));
		}
	}
}
