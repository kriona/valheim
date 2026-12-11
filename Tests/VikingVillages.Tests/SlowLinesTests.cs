namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which slow lists and updates the test log writes - the first after a quiet stretch at once, then the
	/// slowest of those in the stretch after it
	/// </summary>
	public class SlowLinesTests
	{
		/// <summary>
		/// Checks that the first slow update is written at once, and the next within the quiet stretch isn't
		/// </summary>
		[Fact]
		public void FirstIsWrittenAtOnce()
		{
			SlowLines lines = new SlowLines(10f, "slow updates");
			Assert.Equal(SlowLines.Outcome.Write, lines.Note(0.02, 0f));
			Assert.Equal(SlowLines.Outcome.Keep, lines.Note(0.02, 1f));
		}

		/// <summary>
		/// Checks that only an update slower than the one kept is kept in its place
		/// </summary>
		[Fact]
		public void OnlyASlowerOneIsKept()
		{
			SlowLines lines = new SlowLines(10f, "slow updates");
			lines.Note(0.02, 0f);
			Assert.Equal(SlowLines.Outcome.Keep, lines.Note(0.05, 1f));
			lines.Keep(0.05, "Slow: B took 50ms", " - parts");
			Assert.Equal(SlowLines.Outcome.Count, lines.Note(0.03, 2f));
			Assert.Equal(SlowLines.Outcome.Keep, lines.Note(0.24, 3f));
			lines.Keep(0.24, "Slow: C took 240ms", " - parts");
			Assert.Equal(SlowLines.Outcome.Count, lines.Note(0.01, 4f));
			Assert.Equal("Slow: C took 240ms, the slowest of 4 slow updates since the last line - parts", lines.Take(10f, false));
		}

		/// <summary>
		/// Checks that the kept line waits out the quiet stretch, unless forced as the run ends
		/// </summary>
		[Fact]
		public void KeptLineWaitsOutTheQuietStretch()
		{
			SlowLines lines = new SlowLines(10f, "slow lists");
			lines.Note(0.1, 0f);
			lines.Note(0.2, 5f);
			lines.Keep(0.2, "Slow: list took 200ms", "");
			Assert.Null(lines.Take(9.9f, false));
			Assert.Equal("Slow: list took 200ms", lines.Take(9.9f, true));
			Assert.Null(lines.Take(30f, true));
		}

		/// <summary>
		/// Checks that taking the kept line starts a new quiet stretch, so the next slow update is kept rather than
		/// written, and one after that stretch with nothing kept is written at once
		/// </summary>
		[Fact]
		public void TakingStartsANewQuietStretch()
		{
			SlowLines lines = new SlowLines(10f, "slow updates");
			lines.Note(0.02, 0f);
			lines.Note(0.03, 1f);
			lines.Keep(0.03, "Slow: A took 30ms", "");
			Assert.Equal("Slow: A took 30ms", lines.Take(12f, false));
			Assert.Equal(SlowLines.Outcome.Keep, lines.Note(0.02, 15f));
			lines.Keep(0.02, "Slow: B took 20ms", "");
			Assert.Equal("Slow: B took 20ms", lines.Take(22f, false));
			Assert.Equal(SlowLines.Outcome.Write, lines.Note(0.02, 40f));
		}
	}
}
