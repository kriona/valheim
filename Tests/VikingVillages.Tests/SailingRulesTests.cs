namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules the Sailing event goes by - when the world rolls for it, where a ship may come, how many Vikings
	/// sail and from which biome, and when an event put off tries again
	/// </summary>
	public class SailingRulesTests
	{
		/// <summary>
		/// How long a game day lasts in these tests, in seconds
		/// </summary>
		private const long Day = 1800L;

		/// <summary>
		/// Checks that a ship comes up on a roll below 15% and not on one at or above it
		/// </summary>
		/// <param name="roll">The roll</param>
		/// <param name="expected">Whether it comes up</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(0.149f, true)]
		[InlineData(0.15f, false)]
		[InlineData(0.9f, false)]
		public void HappensOnFifteenPercent(float roll, bool expected)
		{
			Assert.Equal(expected, SailingRules.Happens(roll));
		}

		/// <summary>
		/// Checks that the world rolls once a day, never while a ship waits, and with a day between ships - one that came
		/// on day 10 lets the world roll again on day 12, not 11
		/// </summary>
		/// <param name="rolledDay">The day it last rolled</param>
		/// <param name="lastDay">The day a ship last came</param>
		/// <param name="pending">Whether a ship waits</param>
		/// <param name="today">Today</param>
		/// <param name="expected">Whether it rolls</param>
		[Theory]
		[InlineData(-1L, -1L, false, 0L, true)]
		[InlineData(5L, -1L, false, 5L, false)]
		[InlineData(5L, -1L, false, 6L, true)]
		[InlineData(5L, -1L, true, 6L, false)]
		[InlineData(10L, 10L, false, 11L, false)]
		[InlineData(11L, 10L, false, 12L, true)]
		public void RollsOnceADayOffCooldown(long rolledDay, long lastDay, bool pending, long today, bool expected)
		{
			Assert.Equal(expected, SailingRules.Rolls(rolledDay, lastDay, pending, today));
		}

		/// <summary>
		/// Checks that a ship comes within 8,500 meters of the middle of the world, out of the Ashlands and the Deep North
		/// </summary>
		/// <param name="x">The player's x</param>
		/// <param name="z">The player's z</param>
		/// <param name="ashlands">Whether they're in the Ashlands</param>
		/// <param name="deepNorth">Whether they're in the Deep North</param>
		/// <param name="expected">Whether a ship may come</param>
		[Theory]
		[InlineData(0f, 0f, false, false, true)]
		[InlineData(8500f, 0f, false, false, true)]
		[InlineData(8501f, 0f, false, false, false)]
		[InlineData(6100f, 6100f, false, false, false)]
		[InlineData(6000f, 6000f, false, false, true)]
		[InlineData(100f, -4000f, true, false, false)]
		[InlineData(100f, 4000f, false, true, false)]
		public void ComesInsideTheEdgeBandOutOfTheFarBiomes(float x, float z, bool ashlands, bool deepNorth, bool expected)
		{
			Assert.Equal(expected, SailingRules.AllowedAt(x, z, ashlands, deepNorth));
		}

		/// <summary>
		/// Checks that a ship carries 5 to 10 Vikings, both ends reached
		/// </summary>
		[Fact]
		public void CrewIsFiveToTen()
		{
			Assert.Equal(5, SailingRules.CrewSize(0f));
			Assert.Equal(10, SailingRules.CrewSize(0.999f));
			Assert.Equal(10, SailingRules.CrewSize(1f));
			for (float roll = 0f; roll <= 1f; roll += 0.01f)
			{
				int crew = SailingRules.CrewSize(roll);
				Assert.InRange(crew, 5, 10);
			}
		}

		/// <summary>
		/// Checks that a ship's Vikings come from the Mountains to the Deep North, each as likely
		/// </summary>
		[Fact]
		public void BiomesAreMountainsToDeepNorth()
		{
			int[] counts = new int[8];
			for (int i = 0; i < 1000; i++)
			{
				counts[SailingRules.PickBiome((i + 0.5f) / 1000f)]++;
			}
			Assert.Equal(0, counts[0] + counts[1] + counts[2]);
			for (int biome = 3; biome <= 7; biome++)
			{
				Assert.Equal(200, counts[biome]);
			}
		}

		/// <summary>
		/// Checks that a ship sailing by unseen tries again from an hour on to the end of the next day
		/// </summary>
		[Fact]
		public void RetriesLaterTodayOrTomorrow()
		{
			double now = 10 * Day + 900.0;
			Assert.Equal(now + Day / 24.0, SailingRules.RetryAt(now, Day, 0f), 3);
			Assert.Equal(12 * Day, SailingRules.RetryAt(now, Day, 1f), 3);
			double middle = SailingRules.RetryAt(now, Day, 0.5f);
			Assert.InRange(middle, now + Day / 24.0, 12.0 * Day);
		}

		/// <summary>
		/// Checks that an event with no way to sail tries again from the start of the next day
		/// </summary>
		[Fact]
		public void TomorrowIsTheNextDaysStart()
		{
			Assert.Equal(11 * Day, SailingRules.Tomorrow(10 * Day + 5.0, Day), 3);
			Assert.Equal(11 * Day, SailingRules.Tomorrow(10 * Day, Day), 3);
		}
	}
}
