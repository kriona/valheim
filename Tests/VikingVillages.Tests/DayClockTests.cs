namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the time of day worked out from the world's time, on the same clock as the game's day count
	/// </summary>
	public class DayClockTests
	{
		/// <summary>
		/// The game's default day length, in seconds
		/// </summary>
		private const long DayLength = 1800L;

		/// <summary>
		/// Checks that a day's first moment reads as its start, and its last as its end
		/// </summary>
		[Fact]
		public void ReadsADaysStartAndEnd()
		{
			Assert.Equal(0f, DayClock.Fraction(0.0, DayLength));
			Assert.Equal(0f, DayClock.Fraction(22.0 * DayLength, DayLength));
			Assert.InRange(DayClock.Fraction(22.0 * DayLength + 1.0, DayLength), 0f, 0.001f);
			Assert.InRange(DayClock.Fraction(22.0 * DayLength - 1.0, DayLength), 0.999f, 1f);
			Assert.Equal(0.5f, DayClock.Fraction(22.5 * DayLength, DayLength), 4);
		}

		/// <summary>
		/// Checks that the time of day starts over just as the day's count, worked out as EnvMan.GetDay does, ticks over
		/// </summary>
		[Fact]
		public void StartsOverWithTheDaysCount()
		{
			long lastDay = 0L;
			for (double seconds = 0.0; seconds < 5.0 * DayLength; seconds += 0.25)
			{
				long day = (long)(seconds / DayLength);
				float fraction = DayClock.Fraction(seconds, DayLength);
				if (day != lastDay)
				{
					Assert.InRange(fraction, 0f, 0.001f);
					lastDay = day;
				}
				Assert.Equal(seconds / DayLength - day, fraction, 0.0001);
			}
		}

		/// <summary>
		/// Checks that an event rolled for in a day's first seconds still gets a time in its window
		/// </summary>
		[Fact]
		public void ADaysFirstRollFindsItsWindowOpen()
		{
			float now = DayClock.Fraction(22.0 * DayLength + 2.0, DayLength);
			Assert.InRange(EventRules.StartAt(now, 9f / 24f, 11f / 24f, 0.5f), 9f / 24f, 11f / 24f);
		}

		/// <summary>
		/// Checks that a day with no length reads as its start rather than dividing by nothing
		/// </summary>
		[Fact]
		public void ADayWithNoLengthReadsAsItsStart()
		{
			Assert.Equal(0f, DayClock.Fraction(1234.0, 0L));
		}
	}
}
