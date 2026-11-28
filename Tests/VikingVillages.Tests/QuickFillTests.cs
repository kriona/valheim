namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many items a viking puts in each time it reaches in, with Quick Fill and without
	/// </summary>
	public class QuickFillTests
	{
		/// <summary>
		/// Checks that without Quick Fill a viking puts in one at a time
		/// </summary>
		[Fact]
		public void OneAtATimeWithout()
		{
			Assert.Equal(1, QuickFill.PerReach(10, 6, false));
			Assert.Equal(1, QuickFill.PerReach(1, 6, false));
		}

		/// <summary>
		/// Checks that with Quick Fill a viking puts in all it carries that fits
		/// </summary>
		[Fact]
		public void AllThatFitsWith()
		{
			Assert.Equal(6, QuickFill.PerReach(10, 6, true));
			Assert.Equal(4, QuickFill.PerReach(4, 6, true));
		}

		/// <summary>
		/// Checks that a viking puts in nothing when it carries none or none fits, either way
		/// </summary>
		[Fact]
		public void NoneWhenNothingFits()
		{
			Assert.Equal(0, QuickFill.PerReach(0, 6, true));
			Assert.Equal(0, QuickFill.PerReach(5, 0, true));
			Assert.Equal(0, QuickFill.PerReach(5, -2, false));
		}
	}
}
