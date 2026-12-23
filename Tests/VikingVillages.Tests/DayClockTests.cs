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

		/// <summary>
		/// Checks that undoing the game's rescaling for the sun puts the clock's 6:00 and 18:00 at the world's 15% and 85%
		/// of the day, and midnight and noon where they are
		/// </summary>
		/// <param name="clock">The time of day on the clock</param>
		/// <param name="expected">How far through the day the world's time is</param>
		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(0.25f, 0.15f)]
		[InlineData(0.5f, 0.5f)]
		[InlineData(0.75f, 0.85f)]
		[InlineData(1f, 1f)]
		[InlineData(0.125f, 0.075f)]
		public void UnscalesTheClock(float clock, float expected)
		{
			Assert.Equal(expected, DayClock.Unscaled(clock), 4);
			Assert.Equal(clock, DayClock.Scaled(expected), 4);
		}

		/// <summary>
		/// Checks the world's time some of the clock's hours after a moment, by day, by night, from one into the other and
		/// past midnight, late in a long played world
		/// </summary>
		/// <param name="hour">The hour on the clock at the moment</param>
		/// <param name="hours">How many of the clock's hours later</param>
		/// <param name="expected">How many seconds later that is</param>
		[Theory]
		[InlineData(9f, 1f, 105.0)]
		[InlineData(3f, 1f, 45.0)]
		[InlineData(17f, 3f, 195.0)]
		[InlineData(23f, 2f, 90.0)]
		public void FindsTheWorldsTimeHoursLater(float hour, float hours, double expected)
		{
			double seconds = (1000.0 + DayClock.Unscaled(hour / 24f)) * DayLength;
			Assert.Equal(seconds + expected, DayClock.Later(seconds, hours, DayLength), 1);
		}

		/// <summary>
		/// Checks that an hour by day lasts 105 seconds of an 1800-second day and one by night 45, and that a span past
		/// midnight adds up across it
		/// </summary>
		/// <param name="fromHour">The hour on the clock it starts at</param>
		/// <param name="hours">How many of the clock's hours</param>
		/// <param name="expected">The seconds</param>
		[Theory]
		[InlineData(16f, 1f, 105f)]
		[InlineData(16.5f, 0.5f, 52.5f)]
		[InlineData(2f, 1f, 45f)]
		[InlineData(17f, 2f, 150f)]
		[InlineData(23f, 2f, 90f)]
		[InlineData(10f, 0f, 0f)]
		[InlineData(0f, 24f, 1800f)]
		public void CountsTheSecondsUntilLaterOnTheClock(float fromHour, float hours, float expected)
		{
			Assert.Equal(expected, DayClock.SecondsUntil(fromHour, hours, DayLength), 2);
		}
	}
}
