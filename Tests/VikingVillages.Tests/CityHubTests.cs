using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's hub portals are still to be joined
	/// </summary>
	public class CityHubTests
	{
		/// <summary>
		/// Checks that every portal whose bit isn't set is listed, in order, and none past the hub's portals
		/// </summary>
		/// <param name="done">The bits of the portals joined or given up on</param>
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
	}
}
