namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which heights count as on a house's floor for a spot picked on it to rest, shelter or talk on
	/// </summary>
	public class FloorSpotTests
	{
		/// <summary>
		/// Checks that a spot within a meter above or below the house's middle is on its floor, and the water's surface
		/// at the sea's level under a house standing higher isn't
		/// </summary>
		/// <param name="height">The spot's height</param>
		/// <param name="floor">The house's middle's height</param>
		/// <param name="expected">Whether it's on the floor</param>
		[Theory]
		[InlineData(36.2f, 36f, true)]
		[InlineData(37.3f, 36.5f, true)]
		[InlineData(35f, 36f, true)]
		[InlineData(34.9f, 36f, false)]
		[InlineData(37.1f, 36f, false)]
		[InlineData(30f, 36f, false)]
		[InlineData(30f, 31.8f, false)]
		public void OnFloorWithinAMeter(float height, float floor, bool expected)
		{
			Assert.Equal(expected, VillageLife.OnHouseFloor(height, floor));
		}
	}
}
