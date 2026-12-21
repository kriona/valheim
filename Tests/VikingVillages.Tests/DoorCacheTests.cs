using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how long what's worked out about doors is kept and which of a viking's spots share it
	/// </summary>
	public class DoorCacheTests
	{
		/// <summary>
		/// Checks that a door's info is kept for DoorRefresh give or take DoorRefreshSpread of it, from the lowest roll to
		/// the highest, with a middle roll keeping it for DoorRefresh itself
		/// </summary>
		[Fact]
		public void InfoLifeSpreadsAroundDoorRefresh()
		{
			float least = VikingDoors.DoorRefresh * (1f - VikingDoors.DoorRefreshSpread);
			float most = VikingDoors.DoorRefresh * (1f + VikingDoors.DoorRefreshSpread);
			Assert.Equal(least, DoorGeometry.InfoLife(0f), 3);
			Assert.Equal(VikingDoors.DoorRefresh, DoorGeometry.InfoLife(0.5f), 3);
			Assert.Equal(most, DoorGeometry.InfoLife(1f), 3);
		}

		/// <summary>
		/// Checks that rolls past either end keep a door's info no shorter or longer than the ends do
		/// </summary>
		[Fact]
		public void InfoLifeStaysInItsSpread()
		{
			Assert.Equal(DoorGeometry.InfoLife(0f), DoorGeometry.InfoLife(-1f), 3);
			Assert.Equal(DoorGeometry.InfoLife(1f), DoorGeometry.InfoLife(2f), 3);
			Assert.True(DoorGeometry.InfoLife(0.2f) < DoorGeometry.InfoLife(0.8f));
		}

		/// <summary>
		/// Checks that a path through a doorway that leads back is kept for BackPathLife however soon after the door
		/// opened it was worked out
		/// </summary>
		[Fact]
		public void PathLeadingBackIsKeptLong()
		{
			Assert.Equal(VikingDoors.BackPathLife, DoorGeometry.ThroughPathLife(true, 0f));
			Assert.Equal(VikingDoors.BackPathLife, DoorGeometry.ThroughPathLife(true, 30f));
		}

		/// <summary>
		/// Checks that a path through a doorway that doesn't lead back is kept for NoBackPathLife just after the door
		/// opened or closed, and for BackPathLife once the door has stood as it is that long
		/// </summary>
		[Fact]
		public void PathNotLeadingBackIsKeptLongOnceTheDoorHasSettled()
		{
			Assert.Equal(VikingDoors.NoBackPathLife, DoorGeometry.ThroughPathLife(false, 0f));
			Assert.Equal(VikingDoors.NoBackPathLife, DoorGeometry.ThroughPathLife(false, VikingDoors.NoBackPathLife - 0.1f));
			Assert.Equal(VikingDoors.BackPathLife, DoorGeometry.ThroughPathLife(false, VikingDoors.NoBackPathLife));
			Assert.Equal(VikingDoors.BackPathLife, DoorGeometry.ThroughPathLife(false, 30f));
		}

		/// <summary>
		/// Checks that a door's path whose search was given up, which found no path at all, is kept only NoBackPathLife
		/// however long the door has stood as it is, while one that wasn't is kept as before
		/// </summary>
		[Fact]
		public void GivenUpPathIsKeptShort()
		{
			Assert.Equal(VikingDoors.NoBackPathLife, DoorGeometry.ThroughPathLife(false, true, 30f));
			Assert.Equal(VikingDoors.NoBackPathLife, DoorGeometry.ThroughPathLife(false, true, 0f));
			Assert.Equal(VikingDoors.BackPathLife, DoorGeometry.ThroughPathLife(false, false, 30f));
			Assert.Equal(VikingDoors.NoBackPathLife, DoorGeometry.ThroughPathLife(false, false, 0f));
		}

		/// <summary>
		/// Checks that a door out of a room is judged by the way to the open ground only when the target's path search
		/// was given up and the target isn't in the room past the door
		/// </summary>
		[Fact]
		public void OpenGroundStandsInForATargetWithNoPath()
		{
			Assert.True(DoorGeometry.ChecksOpenGround(true, false));
			Assert.False(DoorGeometry.ChecksOpenGround(false, false));
			Assert.False(DoorGeometry.ChecksOpenGround(true, true));
			Assert.False(DoorGeometry.ChecksOpenGround(false, true));
		}

		/// <summary>
		/// Checks that a viking's spot a few steps on along the same floor, up a step or down a ramp, shares what was
		/// worked out for where it stood
		/// </summary>
		[Fact]
		public void StepsOnTheSameFloorAreTheSameWalk()
		{
			Vector3 before = new Vector3(120f, 38.5f, -42f);
			Assert.True(DoorGeometry.SameWalk(before, before));
			Assert.True(DoorGeometry.SameWalk(before, before + new Vector3(2.5f, 0.4f, 2.5f)));
			Assert.True(DoorGeometry.SameWalk(before, before + new Vector3(0f, -VikingDoors.FloorReach, VikingDoors.WalkReuse)));
		}

		/// <summary>
		/// Checks that a spot farther than WalkReuse along, or on another floor right above or below, like after a fall
		/// from a landing, doesn't share it
		/// </summary>
		[Fact]
		public void FarSpotsOrOtherFloorsAreNotTheSameWalk()
		{
			Vector3 before = new Vector3(120f, 38.5f, -42f);
			Assert.False(DoorGeometry.SameWalk(before, before + new Vector3(VikingDoors.WalkReuse + 0.1f, 0f, 0f)));
			Assert.False(DoorGeometry.SameWalk(before, before + new Vector3(3f, 0f, 3f)));
			Assert.False(DoorGeometry.SameWalk(before, before + new Vector3(0f, VikingDoors.FloorReach + 0.1f, 0f)));
			Assert.False(DoorGeometry.SameWalk(before, before + new Vector3(0.5f, -4f, 0f)));
		}
	}
}
