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

		/// <summary>
		/// Checks that a door off a tavern's upper landing, both its sides about 3 meters over a viking walking to a bed
		/// on the ground floor, as Svart's way was routed through in Plains-16, stands wholly on another floor
		/// </summary>
		[Fact]
		public void DoorUpstairsOverAWalkAcrossTheGroundFloor()
		{
			Assert.True(DoorGeometry.SidesOnOtherFloor(56f, 56.9f, 59.4f, 59.4f));
			Assert.True(DoorGeometry.SidesOnOtherFloor(56f, 56.9f, 52.9f, 52.5f));
		}

		/// <summary>
		/// Checks that a door isn't wholly on another floor when either of its sides is on the viking's own floor, like a
		/// door at the top of a stair, or when the target is on another floor, which the door's way may lead up or down to
		/// </summary>
		[Fact]
		public void DoorWithASideOnTheVikingsFloorOrATargetElsewhere()
		{
			Assert.False(DoorGeometry.SidesOnOtherFloor(56f, 56.9f, 59.4f, 57.5f));
			Assert.False(DoorGeometry.SidesOnOtherFloor(56f, 56.9f, 56.1f, 56.1f));
			Assert.False(DoorGeometry.SidesOnOtherFloor(56f, 59.6f, 59.4f, 59.4f));
			Assert.False(DoorGeometry.SidesOnOtherFloor(59.4f, 56f, 56.1f, 56.1f));
		}
	}
}
