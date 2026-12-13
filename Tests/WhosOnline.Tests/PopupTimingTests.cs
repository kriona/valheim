using Xunit;

namespace WhosOnline.Tests
{
	/// <summary>
	/// Tests how the popup's slide animation is sped up or paused to stay on screen for the time set
	/// </summary>
	public class PopupTimingTests
	{
		[Fact]
		public void LongerTimePlaysAtOwnSpeedAndPausesForTheRest()
		{
			Assert.Equal(1f, PopupTiming.Speed(5f, 12f));
			Assert.Equal(7f, PopupTiming.Hold(5f, 12f), 3);
		}

		[Fact]
		public void ShorterTimePlaysFasterWithoutPausing()
		{
			Assert.Equal(2.5f, PopupTiming.Speed(5f, 2f), 3);
			Assert.Equal(0f, PopupTiming.Hold(5f, 2f));
		}

		[Fact]
		public void TimeOfTheAnimationsLengthLeavesItAsItIs()
		{
			Assert.Equal(1f, PopupTiming.Speed(5f, 5f));
			Assert.Equal(0f, PopupTiming.Hold(5f, 5f));
		}

		[Fact]
		public void UnknownLengthLeavesTheAnimationAsItIs()
		{
			Assert.Equal(1f, PopupTiming.Speed(0f, 10f));
			Assert.Equal(0f, PopupTiming.Hold(0f, 10f));
		}
	}
}
