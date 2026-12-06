using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a game counts as quiet enough to set up the village a portal leads to
	/// </summary>
	public class PortalVillageQueueTests
	{
		/// <summary>
		/// Checks that a game is quiet only with a steady frame rate measured - enough frames a second and no long frame
		/// </summary>
		/// <param name="fps">The average frames a second</param>
		/// <param name="worst">The longest frame, in seconds, -1 for none measured</param>
		/// <param name="expected">Whether it's quiet</param>
		[Theory]
		[InlineData(60f, 0.03f, true)]
		[InlineData(30f, 0.2f, true)]
		[InlineData(29f, 0.05f, false)]
		[InlineData(60f, 0.25f, false)]
		[InlineData(0f, -1f, false)]
		public void QuietNeedsASteadyFrameRate(float fps, float worst, bool expected)
		{
			Assert.Equal(expected, PortalVillageQueue.QuietFrames(fps, worst));
		}
	}
}
