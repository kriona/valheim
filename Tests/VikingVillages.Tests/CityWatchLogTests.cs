using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests of the test log's day of a city's watch (see CityWatchLog)
	/// </summary>
	public class CityWatchLogTests
	{
		/// <summary>
		/// Checks that a shift's tally averages those on watch and at work over its time, and keeps the fewest on watch
		/// and the time it was short
		/// </summary>
		[Fact]
		public void AveragesAShiftsWatch()
		{
			CityWatchLog.ShiftTally tally = new CityWatchLog.ShiftTally();
			CityWatchLog.Add(tally, 6, 6, 6, 30.0);
			CityWatchLog.Add(tally, 6, 3, 5, 10.0);
			tally.Vikings.UnionWith(new[] { "Alice", "Jane" });
			Assert.Equal(40.0, tally.Seconds, 6);
			Assert.Equal(10.0, tally.Short, 6);
			Assert.Equal(3, tally.Fewest);
			CityWatchLog.ShiftTally[] shifts = { new CityWatchLog.ShiftTally(), tally, new CityWatchLog.ShiftTally(), new CityWatchLog.ShiftTally() };
			Assert.Equal("Day shift 5.2 of 6 on watch on average, 3 at the fewest, short 25% of the time, 5.8 at work, 2 vikings seen", CityWatchLog.Describe(6, shifts));
		}

		/// <summary>
		/// Checks that a day with no shift on watch while the city was loaded writes nothing
		/// </summary>
		[Fact]
		public void DescribesNothingWithNoWatch()
		{
			CityWatchLog.ShiftTally[] shifts = { new CityWatchLog.ShiftTally(), new CityWatchLog.ShiftTally(), new CityWatchLog.ShiftTally(), new CityWatchLog.ShiftTally() };
			Assert.Equal("", CityWatchLog.Describe(6, shifts));
		}

		/// <summary>
		/// Checks which jobs keep the watch
		/// </summary>
		[Fact]
		public void KnowsTheWatchJobs()
		{
			Assert.True(CityWatchLog.OnWatch("WatchPost"));
			Assert.True(CityWatchLog.OnWatch("GateWork"));
			Assert.False(CityWatchLog.OnWatch("Idle"));
			Assert.False(CityWatchLog.OnWatch("no job"));
		}

		/// <summary>
		/// Checks when each shift's watch is on, by its schedule
		/// </summary>
		[Fact]
		public void FindsEachShiftsWatch()
		{
			Assert.True(CityWatchLog.OnDuty(CityProfessions.Shift.Morning, 3f));
			Assert.False(CityWatchLog.OnDuty(CityProfessions.Shift.Morning, 13f));
			Assert.True(CityWatchLog.OnDuty(CityProfessions.Shift.Day, 7f));
			Assert.True(CityWatchLog.OnDuty(CityProfessions.Shift.Afternoon, 20f));
			Assert.True(CityWatchLog.OnDuty(CityProfessions.Shift.Night, 2f));
			Assert.False(CityWatchLog.OnDuty(CityProfessions.Shift.Night, 12f));
		}
	}
}
