namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a player stands close enough to someone, turned toward them, to start a handshake or kiss
	/// </summary>
	public class PartnerEmotesTests
	{
		/// <summary>
		/// Checks that one near enough and turned toward the other reaches them
		/// </summary>
		[Fact]
		public void NearAndFacingReaches()
		{
			Assert.True(PartnerEmotes.Reaches(0.8f, 0.9f, 20f, 60f));
			Assert.True(PartnerEmotes.Reaches(0.9f, 0.9f, 60f, 60f));
		}

		/// <summary>
		/// Checks that one too far off doesn't reach, however they're turned
		/// </summary>
		[Fact]
		public void TooFarDoesNotReach()
		{
			Assert.False(PartnerEmotes.Reaches(1.2f, 0.9f, 0f, 60f));
		}

		/// <summary>
		/// Checks that one turned away doesn't reach, unless they stand right on top of the other, where there's no way
		/// to be turned
		/// </summary>
		[Fact]
		public void TurnedAwayDoesNotReach()
		{
			Assert.False(PartnerEmotes.Reaches(0.5f, 0.9f, 120f, 60f));
			Assert.True(PartnerEmotes.Reaches(0f, 0.9f, 120f, 60f));
		}
	}
}
