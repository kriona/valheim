using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how far a kissing viking leans in and which of the pair shows the heart (see KissPose)
	/// </summary>
	public class KissPoseTests
	{
		/// <summary>
		/// Checks that each leans in for its head to come half the way, up to the most it leans, and not at all when the
		/// heads already meet
		/// </summary>
		[Fact]
		public void LeansInToMeet()
		{
			// 0.8 apart, a 0.2 gap and the head 0.05 ahead leaves 0.25 to cover with a 0.5 reach - 30 degrees
			Assert.Equal(30f, KissPose.LeanFor(0.8f, 0.05f, 0.5f, 0.2f, 45f), 3);
			Assert.Equal(20f, KissPose.LeanFor(0.8f, 0.05f, 0.5f, 0.2f, 20f), 3);
			Assert.Equal(0f, KissPose.LeanFor(0.2f, 0.05f, 0.5f, 0.2f, 45f));
			Assert.Equal(0f, KissPose.LeanFor(0.8f, 0.05f, 0f, 0.2f, 45f));
		}

		/// <summary>
		/// Checks that only one of the pair shows the heart, whichever way round it's asked
		/// </summary>
		[Fact]
		public void ShowsOneHeart()
		{
			ZDOID first = new ZDOID(5L, 10u);
			ZDOID second = new ZDOID(5L, 11u);
			ZDOID other = new ZDOID(3L, 99u);
			Assert.True(KissPose.ShowsHeart(first, second));
			Assert.False(KissPose.ShowsHeart(second, first));
			Assert.True(KissPose.ShowsHeart(other, first));
			Assert.False(KissPose.ShowsHeart(first, other));
			Assert.True(KissPose.ShowsHeart(first, ZDOID.None));
		}
	}
}
