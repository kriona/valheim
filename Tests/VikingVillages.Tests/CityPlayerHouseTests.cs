using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who the Jarl sells a city's Player House to (see CityPlayerHouse)
	/// </summary>
	public class CityPlayerHouseTests
	{
		/// <summary>
		/// Checks that a player has to have met at least half the city's Vikings, rounded up
		/// </summary>
		[Fact]
		public void SellsOnceHalfTheCityIsMet()
		{
			Assert.True(CityPlayerHouse.MetEnough(10, 20));
			Assert.False(CityPlayerHouse.MetEnough(9, 20));
			Assert.True(CityPlayerHouse.MetEnough(11, 21));
			Assert.False(CityPlayerHouse.MetEnough(10, 21));
			Assert.True(CityPlayerHouse.MetEnough(0, 0));
		}
	}
}
