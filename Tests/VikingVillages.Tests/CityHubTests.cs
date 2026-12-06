using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the names a city's hub portals go by until they're joined, and when a game counts as quiet enough to set
	/// up the village one leads to
	/// </summary>
	public class CityHubTests
	{
		/// <summary>
		/// Checks that each portal is named after its city and its number, counting from 1
		/// </summary>
		[Fact]
		public void WaitingNameIsTheCityAndNumber()
		{
			Assert.Equal("Birka #1", CityHub.WaitingTag("Birka", 0, new string[0]));
			Assert.Equal("Birka #4", CityHub.WaitingTag("Birka", 3, new string[0]));
		}

		/// <summary>
		/// Checks that a long city name is cut short so the name fits in a portal's name
		/// </summary>
		[Fact]
		public void LongCityNameIsCutShort()
		{
			string tag = CityHub.WaitingTag("Ravensholm", 1, new string[0]);
			Assert.Equal("Ravensh #2", tag);
			Assert.True(tag.Length <= VillagePortals.TagMax);
		}

		/// <summary>
		/// Checks that a name another portal has, whatever its case, gives way to the first number past the hub's
		/// portals that no portal has
		/// </summary>
		[Fact]
		public void TakenNameCountsPastTheHub()
		{
			Assert.Equal("Ravensh #5", CityHub.WaitingTag("Ravensholm", 0, new[] { "RAVENSH #1" }));
			Assert.Equal("Ravensh #6", CityHub.WaitingTag("Ravenshold", 0, new[] { "Ravensh #1", "Ravensh #5" }));
		}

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
			Assert.Equal(expected, CityHub.QuietFrames(fps, worst));
		}
	}
}
