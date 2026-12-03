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
		/// Checks that of two stations, the one nearer to repairing the piece is the one told about
		/// </summary>
		[Fact]
		public void TheStationNearestARepairIsTold()
		{
			Assert.Equal(GearRepairRules.Block.Claimed, GearRepairRules.Nearer(GearRepairRules.Block.LowLevel, GearRepairRules.Block.Claimed));
			Assert.Equal(GearRepairRules.Block.None, GearRepairRules.Nearer(GearRepairRules.Block.None, GearRepairRules.Block.NoRoof));
			Assert.Equal(GearRepairRules.Block.NoStation, GearRepairRules.Nearer(GearRepairRules.Block.NoStation, GearRepairRules.Block.NoStation));
		}
	}
}
