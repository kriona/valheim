using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how long the test log waits for a new village's vikings before counting it
	/// </summary>
	public class VillageCountWaitTests
	{
		/// <summary>
		/// Checks that a village is counted only once its vikings moved in a while ago
		/// </summary>
		[Fact]
		public void CountedAWhileAfterItsVikingsMoveIn()
		{
			VillageCountWait.Wait wait = new VillageCountWait.Wait();
			Assert.False(wait.Ready(true, false, 100f));
			Assert.False(wait.Ready(true, false, 104f));
			Assert.False(wait.Ready(true, true, 105f));
			Assert.False(wait.Ready(true, true, 104f + VillageCountWait.MovedInDelay - 0.5f));
			Assert.True(wait.Ready(true, true, 104f + VillageCountWait.MovedInDelay));
		}

		/// <summary>
		/// Checks that a village that never gets its vikings is still counted
		/// </summary>
		[Fact]
		public void CountedWithoutVikingsOnceItHasWaitedLongEnough()
		{
			VillageCountWait.Wait wait = new VillageCountWait.Wait();
			Assert.False(wait.Ready(true, false, 100f));
			Assert.False(wait.Ready(true, false, 100f + VillageCountWait.WaitMax - 1f));
			Assert.True(wait.Ready(true, false, 100f + VillageCountWait.WaitMax));
		}

		/// <summary>
		/// Checks that the longest wait runs from when the village settled, not from when it was first seen
		/// </summary>
		[Fact]
		public void LongestWaitStartsOnceSettled()
		{
			VillageCountWait.Wait wait = new VillageCountWait.Wait();
			Assert.False(wait.Ready(false, false, 0f));
			Assert.False(wait.Ready(false, false, 750f));
			Assert.False(wait.Ready(true, false, 760f));
			Assert.False(wait.Ready(true, false, 760f + VillageCountWait.WaitMax - 1f));
			Assert.True(wait.Ready(true, false, 760f + VillageCountWait.WaitMax));
		}

		/// <summary>
		/// Checks that a village that unloads partway starts its longest wait again once it's back
		/// </summary>
		[Fact]
		public void LongestWaitStartsAgainAfterUnloading()
		{
			VillageCountWait.Wait wait = new VillageCountWait.Wait();
			Assert.False(wait.Ready(true, false, 0f));
			Assert.False(wait.Ready(false, false, 200f));
			Assert.False(wait.Ready(true, false, 400f));
			Assert.True(wait.Ready(true, false, 400f + VillageCountWait.WaitMax));
		}

		/// <summary>
		/// Checks that a village isn't counted while part of it isn't loaded, and is as soon as it all is when its vikings
		/// moved in long before
		/// </summary>
		[Fact]
		public void NeverCountedWhileUnsettled()
		{
			VillageCountWait.Wait wait = new VillageCountWait.Wait();
			Assert.False(wait.Ready(false, false, 0f));
			Assert.False(wait.Ready(false, true, 1000f));
			Assert.True(wait.Ready(true, true, 1001f));
		}
	}
}
