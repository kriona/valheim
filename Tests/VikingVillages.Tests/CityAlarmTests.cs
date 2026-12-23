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
		[InlineData(1, 3, 10, true)]
		[InlineData(1, 2, 10, false)]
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
		/// A lone fuling, which draws 2, doesn't call the city up however few fight it, but two do with one fighting them,
		/// and four with 3
		/// </summary>
		[Fact]
		public void OneFulingCallsNoOne()
		{
			for (int fighting = 1; fighting <= CityAlarm.TooFew; fighting++)
			{
				Assert.False(CityAlarm.Calls(fighting, VillageLife.HelpWanted(1), 1));
			}
			Assert.True(CityAlarm.Calls(1, 2 * VillageLife.HelpWanted(1), 1));
			Assert.True(CityAlarm.Calls(3, 4 * VillageLife.HelpWanted(1), 1));
		}

		/// <summary>
		/// A lone tough monster it takes 2 to fight calls the city up with one or two fighting it, but not with 3
		/// </summary>
		[Fact]
		public void OneToughMonsterCalls()
		{
			Assert.True(CityAlarm.Calls(1, VillageLife.HelpWanted(2), 1));
			Assert.True(CityAlarm.Calls(2, VillageLife.HelpWanted(2), 1));
			Assert.False(CityAlarm.Calls(3, VillageLife.HelpWanted(2), 1));
		}
	}
}
