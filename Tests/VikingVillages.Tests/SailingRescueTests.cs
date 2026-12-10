namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules a Sailing rescue goes by - how much stamina a player uses swimming, how far they can swim on what
	/// they have, when they're stranded, and where the rescuers come from
	/// </summary>
	public class SailingRescueTests
	{
		/// <summary>
		/// Checks that swimming uses the game's most stamina at no skill and least at the top, raised by what's worn
		/// </summary>
		[Fact]
		public void DrainFollowsSkillAndEquipment()
		{
			Assert.Equal(5f, SailingRules.SwimDrain(5f, 2f, 0f, 0f), 3);
			Assert.Equal(2f, SailingRules.SwimDrain(5f, 2f, 1f, 0f), 3);
			Assert.Equal(3.5f, SailingRules.SwimDrain(5f, 2f, 0.5f, 0f), 3);
			Assert.Equal(6f, SailingRules.SwimDrain(5f, 2f, 0f, 0.2f), 3);
		}

		/// <summary>
		/// Checks that a player swims as far as their stamina lasts at their speed, none with none left, and without end
		/// when swimming uses none
		/// </summary>
		[Fact]
		public void ReachLastsAsLongAsStamina()
		{
			Assert.Equal(40f, SailingRules.SwimReach(100f, 5f, 2f), 3);
			Assert.Equal(0f, SailingRules.SwimReach(0f, 5f, 2f), 3);
			Assert.Equal(0f, SailingRules.SwimReach(-3f, 5f, 2f), 3);
			Assert.Equal(float.MaxValue, SailingRules.SwimReach(100f, 0f, 2f));
		}

		/// <summary>
		/// Checks that a player is stranded with the nearest shore or boat past what they can swim less the margin kept
		/// back, or none in sight
		/// </summary>
		/// <param name="refuge">How far the nearest shore or boat is</param>
		/// <param name="reach">How far they can swim</param>
		/// <param name="expected">Whether they're stranded</param>
		[Theory]
		[InlineData(30f, 100f, false)]
		[InlineData(80f, 100f, false)]
		[InlineData(81f, 100f, true)]
		[InlineData(float.MaxValue, 100f, true)]
		[InlineData(5f, 0f, true)]
		public void StrandedPastReach(float refuge, float reach, bool expected)
		{
			Assert.Equal(expected, SailingRules.Stranded(refuge, reach));
		}

		/// <summary>
		/// Checks that rescuers in the Ashlands and the Deep North come from there, and elsewhere from any biome from the
		/// Mountains on
		/// </summary>
		[Fact]
		public void RescuersFromTheirWaters()
		{
			Assert.Equal(SailingRules.AshlandsBiome, SailingRules.RescueBiome(SailingRules.AshlandsBiome, 0f));
			Assert.Equal(SailingRules.DeepNorthBiome, SailingRules.RescueBiome(SailingRules.DeepNorthBiome, 0.9f));
			for (int i = 0; i <= 10; i++)
			{
				Assert.InRange(SailingRules.RescueBiome(0, i / 10f), SailingRules.FirstBiome, SailingRules.LastBiome);
			}
		}
	}
}
