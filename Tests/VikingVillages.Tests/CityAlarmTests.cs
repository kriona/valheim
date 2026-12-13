using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's PC Vikings call the rest up for too few fighting (see CityAlarm)
	/// </summary>
	public class CityAlarmTests
	{
		/// <summary>
		/// Checks that they call only while some fight, no more than 5 and fewer than the enemies take, and some sleep
		/// </summary>
		/// <param name="fighting">How many are awake and fighting</param>
		/// <param name="needed">How many the enemies take</param>
		/// <param name="asleep">How many are asleep</param>
		/// <param name="calls">Whether they call</param>
		[Theory]
		[InlineData(1, 2, 10, true)]
		[InlineData(5, 8, 1, true)]
		[InlineData(6, 12, 10, false)]
		[InlineData(0, 2, 10, false)]
		[InlineData(3, 8, 0, false)]
		[InlineData(2, 2, 10, false)]
		[InlineData(3, 2, 1, false)]
		public void CallsWhenTooFewFight(int fighting, int needed, int asleep, bool calls)
		{
			Assert.Equal(calls, CityAlarm.Calls(fighting, needed, asleep));
		}

		/// <summary>
		/// A lone fuling, which draws 2, doesn't call the city up while 3 fight it, but four of them do
		/// </summary>
		[Fact]
		public void OneFulingCallsNoOne()
		{
			Assert.False(CityAlarm.Calls(3, VillageLife.HelpWanted(1), 1));
			Assert.True(CityAlarm.Calls(3, 4 * VillageLife.HelpWanted(1), 1));
		}
	}
}
