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

		/// <summary>
		/// Checks that a game is settled enough to ask where a portal leads with any frame rate measured, so long as no
		/// frame took much too long
		/// </summary>
		/// <param name="worst">The longest frame, in seconds, -1 for none measured</param>
		/// <param name="expected">Whether it's ready</param>
		[Theory]
		[InlineData(0.03f, true)]
		[InlineData(0.3f, true)]
		[InlineData(0.5f, true)]
		[InlineData(0.6f, false)]
		[InlineData(-1f, false)]
		public void ReadyNeedsNoFrameMuchTooLong(float worst, bool expected)
		{
			Assert.Equal(expected, PortalVillageQueue.ReadyFrames(worst));
		}

		/// <summary>
		/// Checks that a set-up village's area keeps running only while it's still putting up its crafting stations, and
		/// no longer than 10 minutes from when it started running
		/// </summary>
		/// <param name="stationsSettled">Whether the village is done putting up its stations</param>
		/// <param name="ran">How long its area has run, in seconds</param>
		/// <param name="expected">Whether it keeps running</param>
		[Theory]
		[InlineData(false, 20f, true)]
		[InlineData(false, 599f, true)]
		[InlineData(false, 600f, false)]
		[InlineData(true, 20f, false)]
		[InlineData(true, 700f, false)]
		public void SetUpVillageRunsOnForItsStations(bool stationsSettled, float ran, bool expected)
		{
			Assert.Equal(expected, PortalVillageQueue.KeepsRunning(stationsSettled, ran));
		}
	}
}
