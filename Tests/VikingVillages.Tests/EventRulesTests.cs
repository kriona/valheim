using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules villages' events go by - whether an event's roll has it happen, when one is off its cooldown, the time it
	/// starts, the biomes it happens in and how its times are written
	/// </summary>
	public class EventRulesTests
	{
		/// <summary>
		/// Checks that an event happens on a roll below its chance and not on one at or above it
		/// </summary>
		/// <param name="chance">The event's chance</param>
		/// <param name="roll">Its roll</param>
		/// <param name="expected">Whether it happens</param>
		[Theory]
		[InlineData(0.1f, 0f, true)]
		[InlineData(0.1f, 0.09f, true)]
		[InlineData(0.1f, 0.1f, false)]
		[InlineData(0.1f, 1f, false)]
		[InlineData(1f, 0.99f, true)]
		public void HappensBelowItsChance(float chance, float roll, bool expected)
		{
			Assert.Equal(expected, EventRules.Happens(chance, roll));
		}

		/// <summary>
		/// Checks that an event with no chance never happens, even on the lowest roll
		/// </summary>
		[Fact]
		public void AnEventWithNoChanceNeverHappens()
		{
			Assert.False(EventRules.Happens(0f, 0f));
			Assert.False(EventRules.Happens(-1f, 0f));
		}

		/// <summary>
		/// Checks that a roll is worded with the roll and the chance both as percentages, the roll to a tenth so one just
		/// past the chance doesn't read as the same number
		/// </summary>
		[Fact]
		public void WordsARollInPercent()
		{
			Assert.Equal("Traveling Viking 47.0% (needed under 10%)", EventRules.DescribeRoll("Traveling Viking", 0.1f, 0.47f));
			Assert.Equal("Wandering Trader 10.5% (needed under 10%)", EventRules.DescribeRoll("Wandering Trader", 0.1f, 0.105f));
			Assert.Equal("Traveling Viking 3.2% (needed under 66%)", EventRules.DescribeRoll("Traveling Viking", 0.66f, 0.032f));
		}
		/// <summary>
		/// Checks that an event that never started is off its cooldown, and one that did is off it once its cooldown's
		/// days have passed since the day it started
		/// </summary>
		/// <param name="lastDay">The day it last started, or -1</param>
		/// <param name="today">Today</param>
		/// <param name="expected">Whether it's off its cooldown</param>
		[Theory]
		[InlineData(-1L, 0L, true)]
		[InlineData(-1L, 40L, true)]
		[InlineData(10L, 10L, false)]
		[InlineData(10L, 15L, false)]
		[InlineData(10L, 16L, true)]
		[InlineData(10L, 30L, true)]
		public void CooldownCountsFromTheDayItStarted(long lastDay, long today, bool expected)
		{
			Assert.Equal(expected, EventRules.OffCooldown(lastDay, 6, today));
		}

		/// <summary>
		/// Checks that an event starts within its window, from now once its window has opened, and not at all once it
		/// has closed
		/// </summary>
		/// <param name="now">The time of day</param>
		/// <param name="roll">The roll</param>
		/// <param name="expected">The time it starts, or -1</param>
		[Theory]
		[InlineData(0.1f, 0f, 0.5f)]
		[InlineData(0.1f, 1f, 0.6f)]
		[InlineData(0.1f, 0.5f, 0.55f)]
		[InlineData(0.55f, 0f, 0.55f)]
		[InlineData(0.55f, 0.5f, 0.575f)]
		[InlineData(0.6f, 0.5f, -1f)]
		[InlineData(0.9f, 0.5f, -1f)]
		public void StartAtIsWithinTheWindow(float now, float roll, float expected)
		{
			Assert.Equal(expected, EventRules.StartAt(now, 0.5f, 0.6f, roll), 4);
		}

		/// <summary>
		/// Checks that an event rolled in its window's last moments, before the next check, is due at the first check
		/// after the window closes - at the window's end or a check later - so it gets a try before it's missed
		/// </summary>
		/// <param name="now">The time of day it's rolled</param>
		/// <param name="roll">The roll for its time</param>
		[Theory]
		[InlineData(0.3299f, 0f)]
		[InlineData(0.3299f, 0.5f)]
		[InlineData(0.3299f, 1f)]
		[InlineData(0.27f, 1f)]
		[InlineData(0.1f, 1f)]
		public void LateRolledEventIsDueAfterItsWindow(float now, float roll)
		{
			float at = EventRules.StartAt(now, 0.27f, 0.33f, roll);
			Assert.InRange(at, 0.27f, 0.33f);
			Assert.True(EventRules.Due(0.33f, at, false));
			Assert.True(EventRules.Due(0.33f + 2f / 1200f, at, false));
		}

		/// <summary>
		/// Checks that an event is due once its time has come, and at once when it was set from the console
		/// </summary>
		[Fact]
		public void DueOnceItsTimeHasCome()
		{
			Assert.False(EventRules.Due(0.29f, 0.3f, false));
			Assert.True(EventRules.Due(0.3f, 0.3f, false));
			Assert.True(EventRules.Due(0.31f, 0.3f, false));
			Assert.True(EventRules.Due(0.29f, 0.3f, true));
		}

		/// <summary>
		/// Checks that the traveler comes from noon to two game hours before dusk
		/// </summary>
		[Fact]
		public void TravelerArrivesInTheAfternoon()
		{
			Assert.Equal(0.5f, TravelerEvent.ArriveFrom);
			Assert.Equal(VillageLife.DuskStart - 2f / 24f, TravelerEvent.ArriveUntil, 4);
			Assert.True(TravelerEvent.ArriveUntil > TravelerEvent.ArriveFrom);
		}

		/// <summary>
		/// Checks that an event only happens from its easiest biome to its hardest
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether it happens there</param>
		[Theory]
		[InlineData(0, true)]
		[InlineData(4, true)]
		[InlineData(5, false)]
		[InlineData(7, false)]
		[InlineData(-1, false)]
		public void InBiomesKeepsToTheRange(int biome, bool expected)
		{
			Assert.Equal(expected, EventRules.InBiomes(biome, 0, 4));
		}

		/// <summary>
		/// Checks that times of day are written as hours and minutes
		/// </summary>
		/// <param name="fraction">The time of day</param>
		/// <param name="expected">How it's written</param>
		[Theory]
		[InlineData(0f, "00:00")]
		[InlineData(0.5f, "12:00")]
		[InlineData(0.625f, "15:00")]
		[InlineData(0.6271f, "15:03")]
		[InlineData(0.9999f, "23:59")]
		[InlineData(1f, "00:00")]
		public void ClockWritesHoursAndMinutes(float fraction, string expected)
		{
			Assert.Equal(expected, EventRules.Clock(fraction));
		}

		/// <summary>
		/// Checks that a city's guests arrive a gap apart, and that one leaving too near another's time leaves a gap after
		/// it, past every other guest's
		/// </summary>
		[Fact]
		public void GuestsArriveAndLeaveApart()
		{
			Assert.True(EventRules.Staggered(-1f, 0.4f, EventRules.ArrivalGap));
			Assert.False(EventRules.Staggered(0.4f, 0.41f, EventRules.ArrivalGap));
			Assert.True(EventRules.Staggered(0.4f, 0.4f + EventRules.ArrivalGap, EventRules.ArrivalGap));
			Assert.Equal(1000L, EventRules.StaggerLeave(1000L, new List<long> { 500L, 1500L }, 100L));
			Assert.Equal(1100L, EventRules.StaggerLeave(1050L, new List<long> { 1000L }, 100L));
			Assert.Equal(1200L, EventRules.StaggerLeave(1050L, new List<long> { 1100L, 1000L }, 100L));
		}

		/// <summary>
		/// Checks that the biome a visitor's event picked is kept for its tries on the day it was picked, and not on a later
		/// day or once it has been let go of
		/// </summary>
		/// <param name="origin">The biome kept</param>
		/// <param name="day">The day it was picked on</param>
		/// <param name="today">Today</param>
		/// <param name="expected">The biome the next try comes from, or -1 to pick again</param>
		[Theory]
		[InlineData(3, 12L, 12L, 3)]
		[InlineData(0, 12L, 12L, 0)]
		[InlineData(3, 11L, 12L, -1)]
		[InlineData(-1, 12L, 12L, -1)]
		[InlineData(3, -1L, 12L, -1)]
		public void KeepsAnOriginForTheDayItWasPicked(int origin, long day, long today, int expected)
		{
			Assert.Equal(expected, EventRules.HeldOrigin(origin, day, today));
		}
	}
}
