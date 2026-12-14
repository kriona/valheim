using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking gives up the livestock it's slaughtering because its swings keep landing on the village's
	/// pieces
	/// </summary>
	public class SlaughterBlockedTests
	{
		/// <summary>
		/// Checks that the swings only count as blocked once one has landed on a piece and SlaughterBlockedTime seconds
		/// have passed since
		/// </summary>
		/// <param name="since">When the first swing landed on a piece, or -1 when none has</param>
		/// <param name="now">The time now</param>
		/// <param name="expected">Whether the swings count as blocked</param>
		[Theory]
		[InlineData(-1f, 100f, false)]
		[InlineData(95f, 100f, false)]
		[InlineData(90.5f, 100f, false)]
		[InlineData(90f, 100f, true)]
		[InlineData(20f, 100f, true)]
		[InlineData(0f, 10f, true)]
		public void BlockedAfterTheirTime(float since, float now, bool expected)
		{
			Assert.Equal(expected, VillageLife.SwingsBlocked(since, now));
		}

		/// <summary>
		/// Checks that a viking whose swings have only just started landing on pieces keeps going for the animal
		/// </summary>
		[Fact]
		public void NotBlockedAtFirst()
		{
			Assert.False(VillageLife.SwingsBlocked(50f, 50f));
			Assert.True(VillageLife.SwingsBlocked(50f, 50f + VillageLife.SlaughterBlockedTime));
		}
	}
}
