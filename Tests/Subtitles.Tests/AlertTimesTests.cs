namespace Subtitles.Tests
{
	/// <summary>
	/// Tests telling a creature that just became alert from one that already was
	/// </summary>
	public class AlertTimesTests
	{
		private readonly AlertTimes<string> times = new AlertTimes<string>();

		[Fact]
		public void IsNewForASecondAfterBecomingAlert()
		{
			times.Note("bear", false, 10f);
			// Alert since it was last noted
			Assert.True(times.IsNew("bear", true, 10.1f));
			times.Note("bear", true, 10.25f);
			times.Note("bear", true, 10.5f);
			Assert.True(times.IsNew("bear", true, 11f));
			Assert.False(times.IsNew("bear", true, 11.5f));
		}

		[Fact]
		public void IsNewAgainAfterCalmingDown()
		{
			times.Note("bear", false, 0f);
			times.Note("bear", true, 1f);
			times.Note("bear", false, 20f);
			Assert.False(times.IsNew("bear", false, 20f));
			Assert.True(times.IsNew("bear", true, 20.1f));
		}

		[Fact]
		public void OneFirstSeenAlertIsntNew()
		{
			Assert.False(times.IsNew("bear", true, 0f));
			times.Note("bear", true, 0f);
			Assert.False(times.IsNew("bear", true, 0.1f));
		}

		[Fact]
		public void ForgetsThoseThatAreGone()
		{
			times.Note("bear", false, 0f);
			times.Note("troll", false, 0f);
			times.Forget((string creature) => creature == "bear");
			Assert.False(times.IsNew("bear", true, 0.1f));
			Assert.True(times.IsNew("troll", true, 0.1f));
		}
	}
}
