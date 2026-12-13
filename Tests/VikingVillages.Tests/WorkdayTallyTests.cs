namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city viking's Workday line says it did (see WorkdayTally)
	/// </summary>
	public class WorkdayTallyTests
	{
		/// <summary>
		/// Checks that time at work is split by job, with the jobs picked for want of work counted as no work, and the
		/// rest of the schedule listed apart
		/// </summary>
		[Fact]
		public void SplitsWorkByJobAndCountsNoWork()
		{
			WorkdayTally tally = new WorkdayTally();
			tally.Begin(42, "06:00");
			tally.AddTime("Work", "Hunt", 360.0);
			tally.AddTime("Work", "Idle", 120.0);
			tally.AddTime("Work", "no job", 60.0);
			tally.AddTime("Free", "Stroll", 240.0);
			Assert.Equal(540.0, tally.WorkSeconds);
			Assert.Equal(180.0, tally.NoWorkSeconds);
			Assert.Equal("9 minutes at work, 3 of them with no work; at work: Hunt 6, Idle 2, no job 1; other time: Free 4", tally.Describe());
		}

		/// <summary>
		/// Checks that jobs ended, outputs and kills are listed the largest first, outputs in the order of their totals,
		/// and that a total that isn't an output is left out
		/// </summary>
		[Fact]
		public void ListsEndedJobsOutputsAndKills()
		{
			WorkdayTally tally = new WorkdayTally();
			tally.Begin(42, "06:00");
			tally.AddTime("Work", "Hunt", 90.0);
			tally.AddEnded("Hunt", true);
			tally.AddEnded("Loot", true);
			tally.AddEnded("Loot", true);
			tally.AddEnded("Hunt", false);
			Assert.True(tally.AddOutput("Hunted", "Deer", 2.0));
			Assert.True(tally.AddOutput("Put in chests", "Raw meat", 4.0));
			Assert.True(tally.AddOutput("Put in chests", "Deer hide", 4.0));
			Assert.False(tally.AddOutput("Meters walked, by job", "Hunt", 30.0));
			tally.AddKill("Deer");
			tally.AddKill("Deer");
			tally.AddKill("Neck");
			Assert.Equal("1.5 minutes at work, 0 of them with no work; at work: Hunt 1.5; finished: Loot 2, Hunt 1; stopped: Hunt 1; put in chests: Deer hide 4, Raw meat 4; hunted: Deer 2; killed: Deer 2, Neck 1", tally.Describe());
		}

		/// <summary>
		/// Checks that a workday with no time at work says so, and that clearing it starts the next from nothing
		/// </summary>
		[Fact]
		public void ClearStartsOver()
		{
			WorkdayTally tally = new WorkdayTally();
			Assert.False(tally.Started);
			tally.Begin(42, "06:00");
			tally.DayProfession = "Woodcutter";
			tally.AddTime("Tavern", "Gather", 60.0);
			tally.AddOutput("Crafted", "Arrow", 20.0);
			Assert.True(tally.Started);
			Assert.Equal("0 minutes at work, 0 of them with no work; at work: nothing; crafted: Arrow 20; other time: Tavern 1", tally.Describe());
			tally.Clear();
			Assert.False(tally.Started);
			Assert.Equal("", tally.DayProfession);
			Assert.Equal("0 minutes at work, 0 of them with no work; at work: nothing", tally.Describe());
		}

		/// <summary>
		/// Checks that every output total has a label of its own, so no two are merged on the line
		/// </summary>
		[Fact]
		public void OutputLabelsAreUnique()
		{
			System.Collections.Generic.HashSet<string> labels = new System.Collections.Generic.HashSet<string>();
			foreach (System.Collections.Generic.KeyValuePair<string, string> output in WorkdayTally.Outputs)
			{
				Assert.True(labels.Add(output.Value), output.Value);
			}
		}
	}
}
