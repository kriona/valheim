namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which pieces are lowered onto the ground when they're left floating, how far, and when the ground is too
	/// far down to lower one onto
	/// </summary>
	public class FarmSupportTests
	{
		/// <summary>
		/// Checks that fence sections and gates are fences, whatever their case, and other pieces aren't
		/// </summary>
		[Fact]
		public void FencesAreToldApart()
		{
			Assert.True(FarmSupport.IsFence("wood_fence"));
			Assert.True(FarmSupport.IsFence("stone_fence"));
			Assert.True(FarmSupport.IsFence("wood_fence_gate"));
			Assert.True(FarmSupport.IsFence("Wood_Fence"));
			Assert.False(FarmSupport.IsFence("wood_wall_half"));
			Assert.False(FarmSupport.IsFence("stone_wall_1x1"));
		}

		/// <summary>
		/// Checks that fence sections, gates and beehives settle onto the ground, whatever their case, and other pieces
		/// don't
		/// </summary>
		[Fact]
		public void FencesAndHivesSettleOnTheGround()
		{
			Assert.True(FarmSupport.SettlesOnGround("wood_fence"));
			Assert.True(FarmSupport.SettlesOnGround("wood_fence_gate"));
			Assert.True(FarmSupport.SettlesOnGround("piece_beehive"));
			Assert.True(FarmSupport.SettlesOnGround("Piece_Beehive"));
			Assert.False(FarmSupport.SettlesOnGround("wood_wall_half"));
			Assert.False(FarmSupport.SettlesOnGround("piece_chest_barrel"));
		}

		/// <summary>
		/// Checks that a section is lowered until its bottom meets the ground, a little into it
		/// </summary>
		[Fact]
		public void DropMeetsTheGround()
		{
			Assert.Equal(1.45f, FarmSupport.DropOnto(36.9f, 35.5f), 4);
			Assert.Equal(0.05f, FarmSupport.DropOnto(35.5f, 35.5f), 4);
		}

		/// <summary>
		/// Checks that a section is lowered up to 2 meters, and not past that
		/// </summary>
		[Fact]
		public void LowersUpToTwoMeters()
		{
			Assert.True(FarmSupport.Lowers(0.05f));
			Assert.True(FarmSupport.Lowers(1.45f));
			Assert.True(FarmSupport.Lowers(2f));
			Assert.False(FarmSupport.Lowers(2.01f));
		}
	}
}
