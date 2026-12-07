using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's hub portals are still to be joined, and when one the server found no village for is
	/// asked about again
	/// </summary>
	public class CityHubTests
	{
		/// <summary>
		/// Checks that every portal whose bit isn't set is listed, in order, and none past the hub's portals
		/// </summary>
		/// <param name="done">The bits of the portals joined</param>
		/// <param name="count">How many portals the hub has</param>
		/// <param name="expected">The portals still to be joined</param>
		[Theory]
		[InlineData(0, 4, new[] { 0, 1, 2, 3 })]
		[InlineData(0b0101, 4, new[] { 1, 3 })]
		[InlineData(0b1111, 4, new int[0])]
		[InlineData(0b0001, 2, new[] { 1 })]
		[InlineData(0, 0, new int[0])]
		public void ListsThePortalsNotJoined(int done, int count, int[] expected)
		{
			Assert.Equal(expected, CityHub.Unjoined(done, count));
		}

		/// <summary>
		/// Checks that a portal never turned down is asked about at once
		/// </summary>
		[Fact]
		public void AsksAtOnceBeforeAnyFailure()
		{
			Assert.True(CityHub.AsksAgain(0, 0f, 0f));
			Assert.True(CityHub.AsksAgain(0, 500f, 100f));
		}

		/// <summary>
		/// Checks that a portal the server found no village for waits until its retry time before it's asked about again
		/// </summary>
		[Fact]
		public void WaitsUntilTheRetryTime()
		{
			float due = 100f + CityHub.RetryDelay;
			Assert.False(CityHub.AsksAgain(1, due, 100f));
			Assert.False(CityHub.AsksAgain(1, due, due - 1f));
			Assert.True(CityHub.AsksAgain(1, due, due));
			Assert.True(CityHub.AsksAgain(CityHub.MaxTries - 1, due, due + 1f));
		}

		/// <summary>
		/// Checks that a portal is given up on once the server found no village for it MaxTries times
		/// </summary>
		[Fact]
		public void GivesUpAfterMaxTries()
		{
			Assert.False(CityHub.AsksAgain(CityHub.MaxTries, 0f, 10000f));
			Assert.False(CityHub.AsksAgain(CityHub.MaxTries + 1, 0f, 10000f));
		}
	}
}
