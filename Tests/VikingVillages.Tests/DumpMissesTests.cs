namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the log's description of why a viking found nowhere outside its village to drop loot
	/// </summary>
	public class DumpMissesTests
	{
		/// <summary>
		/// Checks that the reasons and the enemies are each listed with the commonest first
		/// </summary>
		[Fact]
		public void DescribesTheCommonestFirst()
		{
			DumpMisses misses = new DumpMisses();
			misses.Add(DumpMisses.DeepWater);
			misses.Add(DumpMisses.Enemy, "Draugr");
			misses.Add(DumpMisses.Enemy, "Leech");
			misses.Add(DumpMisses.Enemy, "Leech");
			Assert.Equal(DumpMisses.Enemy, misses.Main());
			Assert.Equal("an enemy near 3, in deep water 1 - enemies near: Leech 2, Draugr 1", misses.Describe());
		}

		/// <summary>
		/// Checks that the enemies are left out with none near
		/// </summary>
		[Fact]
		public void LeavesOutEnemiesWithNoneNear()
		{
			DumpMisses misses = new DumpMisses();
			misses.Add(DumpMisses.NoGround);
			Assert.Equal("nowhere to stand 1", misses.Describe());
		}

		/// <summary>
		/// Checks that a look that noted nothing says so
		/// </summary>
		[Fact]
		public void SaysWhenNoSpotsWereLookedAt()
		{
			DumpMisses misses = new DumpMisses();
			Assert.Equal("no spots looked at", misses.Main());
			Assert.Equal("no spots looked at", misses.Describe());
		}
	}
}
