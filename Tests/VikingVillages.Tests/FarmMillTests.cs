namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages get a windmill and the ground it takes
	/// </summary>
	public class FarmMillTests
	{
		/// <summary>
		/// Checks that only a village from the Plains on gets a windmill, taking in more ground for it, and an easier one
		/// none
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether it gets one</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.Mountain, false)]
		[InlineData(ResourceBook.Plains, true)]
		[InlineData(ResourceBook.DeepNorth, true)]
		public void PlainsVillagesGetAWindmill(int biome, bool expected)
		{
			Assert.Equal(expected, FarmMill.GetsMill(biome));
			Assert.Equal(expected, FarmMill.ExtraArea(biome) > 0f);
		}

		/// <summary>
		/// Checks that the windmill's base reaches the ground, where it's held up fully, rather than resting only on its
		/// stone floors, which can't hold up a stone windmill - and that it sits on the floors rather than in them, which
		/// themselves stay in the ground
		/// </summary>
		[Fact]
		public void WindmillReachesTheGround()
		{
			float baseBottom = FarmMill.MillLift + FarmMill.MillBaseBottom;
			Assert.True(baseBottom - FarmMill.SupportReach < 0f);
			Assert.True(FarmMill.FloorLift + FarmMill.FloorHalfHeight <= baseBottom + 0.001f);
			Assert.True(FarmMill.FloorLift + FarmMill.FloorHalfHeight > 0f);
			Assert.True(FarmMill.FloorLift - FarmMill.FloorHalfHeight < 0f);
		}

		/// <summary>
		/// Checks that a windmill design stands on its lowest piece, like stairs up to its floors, as it stood where it was
		/// made, and on its lowest floor when nothing reaches below it
		/// </summary>
		[Fact]
		public void WindmillDesignStandsOnItsLowestPiece()
		{
			VillageBlueprints.Design design = VillageBlueprints.Parse("Windmill.blueprint", new[]
			{
				"#Pieces",
				"stone_stair;BuildingStonecutter;1;0;1;0;0;0;1;\"\";1;1;1",
				"stone_floor_2x2;BuildingStonecutter;1;0.5;3;0;0;0;1;\"\";1;1;1",
				"windmill;BuildingStonecutter;1;1.05;3;0;0;0;1;\"\";1;1;1"
			});
			Assert.Equal(-0.5f, FarmMill.LowestPiece(design.Parts), 4);
			design.Parts.RemoveAt(0);
			Assert.Equal(0f, FarmMill.LowestPiece(design.Parts), 4);
		}
	}
}
