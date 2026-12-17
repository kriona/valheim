using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking gives up the livestock it's slaughtering because its swings haven't hurt it
	/// </summary>
	public class SlaughterBlockedTests
	{
		/// <summary>
		/// Checks that the swings only count as blocked once one has started without the animal losing health since, and
		/// SlaughterBlockedTime seconds have passed
		/// </summary>
		/// <param name="since">When the first swing since the animal last lost health started, or -1 when none has</param>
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
		/// Checks that a viking whose swings have only just started missing the animal keeps going for it
		/// </summary>
		[Fact]
		public void NotBlockedAtFirst()
		{
			Assert.False(VillageLife.SwingsBlocked(50f, 50f));
			Assert.True(VillageLife.SwingsBlocked(50f, 50f + VillageLife.SlaughterBlockedTime));
		}
	}
}
