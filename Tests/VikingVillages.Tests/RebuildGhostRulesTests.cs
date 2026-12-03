using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a player's aim snaps their placement ghost onto a village piece waiting to be built back
	/// </summary>
	public class RebuildGhostRulesTests
	{
		/// <summary>
		/// Checks that a copy in front of whatever the aim hits, or with nothing hit, is aimed at within reach
		/// </summary>
		[Fact]
		public void ACopyInFrontIsAimedAt()
		{
			Assert.True(RebuildGhostRules.Aimed(4f, true, 6f, 3f, 5f));
			Assert.True(RebuildGhostRules.Aimed(4f, false, 0f, 3f, 5f));
		}

		/// <summary>
		/// Checks that a copy just inside the surface hit still counts, and one behind a wall doesn't
		/// </summary>
		[Fact]
		public void ACopyBehindAWallIsNot()
		{
			Assert.True(RebuildGhostRules.Aimed(6.2f, true, 6f, 3f, 5f));
			Assert.False(RebuildGhostRules.Aimed(7f, true, 6f, 3f, 5f));
		}

		/// <summary>
		/// Checks that a copy past the player's building reach isn't aimed at, even with nothing in the way
		/// </summary>
		[Fact]
		public void ACopyOutOfReachIsNot()
		{
			Assert.False(RebuildGhostRules.Aimed(9f, false, 0f, 5f, 5f));
		}

		/// <summary>
		/// Checks that the copy nearest along the aim is picked
		/// </summary>
		[Fact]
		public void TheNearestCopyIsPicked()
		{
			Assert.True(RebuildGhostRules.Better(4f, -1f));
			Assert.True(RebuildGhostRules.Better(3f, 4f));
			Assert.False(RebuildGhostRules.Better(5f, 4f));
		}
	}
}
