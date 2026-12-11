using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests fitting a fire's path blocker to its flames
	/// </summary>
	public class FireBlockersTests
	{
		/// <summary>
		/// Checks that a floor brazier's 2 meter blocker is fitted to its 0.6 meter flames, BlockerMargin past them
		/// </summary>
		[Fact]
		public void BrazierBlockerFitsItsFlames()
		{
			Assert.True(FireBlockers.Fit(2f, 0.6f, out float radius));
			Assert.Equal(0.6f + FireBlockers.BlockerMargin, radius, 4);
		}

		/// <summary>
		/// Checks that a blocker no bigger than its flame's fitted one is kept as the game has it, like the small one
		/// inside a brazier's bowl
		/// </summary>
		[Fact]
		public void SmallBlockerIsKept()
		{
			Assert.False(FireBlockers.Fit(0.5f, 0.6f, out float radius));
			Assert.Equal(0.5f, radius);
			Assert.False(FireBlockers.Fit(0.6f + FireBlockers.BlockerMargin, 0.6f, out radius));
			Assert.Equal(0.6f + FireBlockers.BlockerMargin, radius);
		}

		/// <summary>
		/// Checks that a fire with no flames that burn keeps its blocker
		/// </summary>
		[Fact]
		public void NoFlamesKeepsTheBlocker()
		{
			Assert.False(FireBlockers.Fit(2f, 0f, out float radius));
			Assert.Equal(2f, radius);
		}
	}
}
