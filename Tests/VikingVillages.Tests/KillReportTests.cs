namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a kill command words what it spared
	/// </summary>
	public class KillReportTests
	{
		/// <summary>
		/// Checks that the vikings and training dummies spared are each counted, one or many, and only when there are any
		/// </summary>
		[Theory]
		[InlineData(1, 0, "Spared 1 Viking")]
		[InlineData(3, 0, "Spared 3 Vikings")]
		[InlineData(0, 1, "Spared 1 training dummy")]
		[InlineData(0, 2, "Spared 2 training dummies")]
		[InlineData(3, 1, "Spared 3 Vikings and 1 training dummy")]
		public void SparedIsWordedByWhatItSpared(int vikings, int dummies, string expected)
		{
			Assert.Equal(expected, VikingKillReportPatch.SparedMessage(vikings, dummies));
		}
	}
}
