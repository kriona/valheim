namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which pieces are lowered onto the ground when they're left floating, how far, and when the ground is too
	/// far down to lower one onto, and how many stone blocks a column under a piece takes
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
		/// Checks that a section whose bottom is in the ground isn't raised, which would lift it off where it was noted
		/// </summary>
		[Fact]
		public void NeverRaisesASection()
		{
			Assert.Equal(0f, FarmSupport.DropOnto(45.5f, 45.55f), 4);
			Assert.Equal(0f, FarmSupport.DropOnto(45.0f, 46.1f), 4);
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

		/// <summary>
		/// Checks that a piece whose bottom is already in the ground gets no column, like the house piece 0.25 meters
		/// into the ground that got a block wholly under it
		/// </summary>
		[Fact]
		public void NoColumnUnderAPieceInTheGround()
		{
			Assert.Equal(0, FarmSupport.ColumnBlocks(47.2f, 47.45f));
			Assert.Equal(0, FarmSupport.ColumnBlocks(10f, 10.5f));
		}

		/// <summary>
		/// Checks that a column stops at the block reaching into the ground, with no block wholly under it
		/// </summary>
		[Fact]
		public void ColumnStopsAtTheGround()
		{
			Assert.Equal(1, FarmSupport.ColumnBlocks(10.05f, 10f));
			Assert.Equal(1, FarmSupport.ColumnBlocks(10.75f, 10f));
			Assert.Equal(2, FarmSupport.ColumnBlocks(10.95f, 10f));
			Assert.Equal(4, FarmSupport.ColumnBlocks(13.5f, 10f));
		}

		/// <summary>
		/// Checks that no column is stacked when the ground is more than 4 meters down
		/// </summary>
		[Fact]
		public void NoColumnOverGroundTooFarDown()
		{
			Assert.Equal(0, FarmSupport.ColumnBlocks(14.5f, 10f));
		}

		/// <summary>
		/// Checks over a range of heights that a column's lowest block reaches into the ground with its top within the
		/// 0.15 meters past it the game looks for the ground, so the ground holds it up
		/// </summary>
		[Fact]
		public void LowestBlockTouchesTheGround()
		{
			const float ground = 10f;
			for (int step = -50; step <= 400; step++)
			{
				float bottom = ground + step * 0.01f + 0.005f;
				int blocks = FarmSupport.ColumnBlocks(bottom, ground);
				if (blocks == 0)
				{
					Assert.True(bottom < ground || bottom - ground > 4f, "no column under a bottom at " + bottom);
					continue;
				}
				float lowestTop = bottom - (blocks - 1);
				Assert.True(lowestTop > ground - 0.15f, "lowest block's top at " + lowestTop + " under a bottom at " + bottom);
				Assert.True(lowestTop - 1f <= ground, "lowest block's bottom at " + (lowestTop - 1f) + " under a bottom at " + bottom);
			}
		}
	}
}
