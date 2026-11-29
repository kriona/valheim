namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the game's weathers the vikings call foggy
	/// </summary>
	public class VikingWeatherTests
	{
		/// <summary>
		/// Checks that the misty weathers and the Mistlands' are foggy
		/// </summary>
		/// <param name="name">The weather's name</param>
		[Theory]
		[InlineData("Misty")]
		[InlineData("Ashlands_misty")]
		[InlineData("Mistlands_clear")]
		[InlineData("Mistlands_rain")]
		public void CallsMistyWeatherFoggy(string name)
		{
			Assert.True(VikingWeather.FoggyWeather(name));
		}

		/// <summary>
		/// Checks that the Black Forest's everyday weather, the thunderstorm with no fog and the other weathers aren't
		/// foggy, nor is no weather at all
		/// </summary>
		/// <param name="name">The weather's name</param>
		[Theory]
		[InlineData("DeepForest Mist")]
		[InlineData("nofogts")]
		[InlineData("Clear")]
		[InlineData("Heath clear")]
		[InlineData("SwampRain")]
		[InlineData("Snow")]
		[InlineData("")]
		[InlineData(null)]
		public void LeavesOtherWeatherClear(string name)
		{
			Assert.False(VikingWeather.FoggyWeather(name));
		}
	}
}
