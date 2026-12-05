using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's PC Vikings call the rest up for too few fighting (see CityAlarm)
	/// </summary>
	public class CityAlarmTests
	{
		/// <summary>
		/// Checks that they call only while some fight, no more than 5, and some sleep
		/// </summary>
		[Theory]
		[InlineData(1, 10, true)]
		[InlineData(5, 1, true)]
		[InlineData(6, 10, false)]
		[InlineData(0, 10, false)]
		[InlineData(3, 0, false)]
		public void CallsWhenTooFewFight(int fighting, int asleep, bool calls)
		{
			Assert.Equal(calls, CityAlarm.Calls(fighting, asleep));
		}
	}
}
