using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when the point before a door stands on another floor than a viking heading through it
	/// </summary>
	public class DoorOtherFloorTests
	{
		/// <summary>
		/// Checks that the point before a door 8 meters up, like one off a tavern's top landing over a viking on its ground
		/// floor, is on another floor, as is one as far down
		/// </summary>
		[Fact]
		public void FloorAboveOrBelow()
		{
			Assert.True(DoorGeometry.OnOtherFloor(39.2f, 47.3f));
			Assert.True(DoorGeometry.OnOtherFloor(47.3f, 39.2f));
		}

		/// <summary>
		/// Checks that a point within UpperFloorRise above or below, like a step or a stair's landing, is on the viking's
		/// own floor
		/// </summary>
		[Fact]
		public void StepOrLandingIsTheSameFloor()
		{
			Assert.False(DoorGeometry.OnOtherFloor(39.2f, 39.2f));
			Assert.False(DoorGeometry.OnOtherFloor(39.2f, 39.2f + VikingDoors.UpperFloorRise));
			Assert.False(DoorGeometry.OnOtherFloor(39.2f, 39.2f - VikingDoors.UpperFloorRise));
			Assert.True(DoorGeometry.OnOtherFloor(39.2f, 39.2f + VikingDoors.UpperFloorRise + 0.1f));
		}
	}
}
