using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much of their idle time a city's Jarl may spend delivering food (see CityIdleShare)
	/// </summary>
	public class CityIdleShareTests
	{
		/// <summary>
		/// Checks that a trip starts only once some time has been idled, may run over the idle time, and that the next
		/// waits until idling has passed what was spent delivering
		/// </summary>
		[Fact]
		public void DeliversNoLongerThanItIdles()
		{
			CityIdleShare share = new CityIdleShare();
			Assert.False(share.Allows(3));
			share.Add(3, true, false, 20);
			Assert.True(share.Allows(3));
			share.Add(3, false, true, 90);
			Assert.False(share.Allows(3));
			share.Add(3, true, false, 70);
			Assert.False(share.Allows(3));
			share.Add(3, true, false, 1);
			Assert.True(share.Allows(3));
		}

		/// <summary>
		/// Checks that time on their own work counts as neither idling nor delivering, and a delivery never as idling
		/// </summary>
		[Fact]
		public void OwnWorkCountsAsNeither()
		{
			CityIdleShare share = new CityIdleShare();
			share.Add(3, false, false, 500);
			Assert.False(share.Allows(3));
			share.Add(3, true, true, 10);
			Assert.Equal(0, share.Idle);
			Assert.Equal(10, share.Delivering);
		}

		/// <summary>
		/// Checks that each day starts over, for the time idled as for the time delivered
		/// </summary>
		[Fact]
		public void StartsOverEachDay()
		{
			CityIdleShare share = new CityIdleShare();
			share.Add(3, true, false, 100);
			share.Add(3, false, true, 300);
			Assert.False(share.Allows(4));
			share.Add(4, true, false, 5);
			Assert.True(share.Allows(4));
			Assert.Equal(5, share.Idle);
			Assert.Equal(0, share.Delivering);
		}
	}
}
