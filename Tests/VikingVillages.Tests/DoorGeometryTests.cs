using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a PC viking works out where it stands against a door, which side of it is a room, and when it
	/// walks through, opens, waits at and is through a door
	/// </summary>
	public class DoorGeometryTests
	{
		/// <summary>
		/// How far a wooden door's frame stands from its doorway's middle, a gate wide enough to keep right through, and a
		/// viking's body radius - a player's - in meters
		/// </summary>
		private const float WoodDoorClearHalf = 0.7f;
		private const float WideGateClearHalf = 1.5f;
		private const float Body = 0.49f;

		/// <summary>
		/// How far the posts of a pair of 2 meter wooden gates, like a barracks' front doors, stand from their doorway's
		/// middle, in meters
		/// </summary>
		private const float PairedGatesClearHalf = 1.9f;

		/// <summary>
		/// Builds a door on the floor at a point, facing a level direction
		/// </summary>
		/// <param name="floor">The floor in the middle of the doorway</param>
		/// <param name="facing">The door's forward direction, level and of length 1</param>
		/// <returns>The door</returns>
		private static VikingDoors.DoorInfo MakeDoor(Vector3 floor, Vector3 facing)
		{
			return(new VikingDoors.DoorInfo { Floor = floor, Facing = facing });
		}

		/// <summary>
		/// Builds a door at the world's middle facing north, so its front is +z and its plane runs along x with +x to
		/// the right as it's seen from behind
		/// </summary>
		/// <returns>The door</returns>
		private static VikingDoors.DoorInfo NorthDoor()
		{
			return(MakeDoor(Vector3.zero, new Vector3(0f, 0f, 1f)));
		}

		/// <summary>
		/// Checks that two points are the same to within float rounding
		/// </summary>
		/// <param name="expected">The point it should be</param>
		/// <param name="actual">The point it is</param>
		private static void AssertNear(Vector3 expected, Vector3 actual)
		{
			Assert.Equal(expected.x, actual.x, 4);
			Assert.Equal(expected.y, actual.y, 4);
			Assert.Equal(expected.z, actual.z, 4);
		}

		/// <summary>
		/// Checks that a point in front of a door is out from it toward the front and short of it toward the back, by
		/// its level distance from the door's plane
		/// </summary>
		[Fact]
		public void AlongIsPositiveTowardTheSideThePointIsOn()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 point = new Vector3(0.3f, 5f, 2f);
			Assert.Equal(2f, DoorGeometry.Along(door, 1, point), 4);
			Assert.Equal(-2f, DoorGeometry.Along(door, -1, point), 4);
		}

		/// <summary>
		/// Checks that a point a storey above a door's floor, like a bed upstairs in a tavern, is brought straight down to
		/// the floor's height, keeping where it stands seen from above
		/// </summary>
		[Fact]
		public void OverFloorBringsAnUpperFloorPointDown()
		{
			Vector3 floor = new Vector3(1f, 41.1f, -396.8f);
			Assert.True(DoorGeometry.OverFloor(new Vector3(3381.7f, 45.4f, -392.9f), floor, out Vector3 down));
			AssertNear(new Vector3(3381.7f, 41.1f, -392.9f), down);
		}

		/// <summary>
		/// Checks that a point on the door's own floor, a step or a stair's landing above it, or below it, like the
		/// ground outside a raised house, isn't on an upper floor, and is left as it is
		/// </summary>
		/// <param name="rise">How far above the door's floor the point is, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(1f)]
		[InlineData(1.9f)]
		[InlineData(-0.9f)]
		public void OverFloorLeavesPointsNearTheFloor(float rise)
		{
			Vector3 point = new Vector3(4f, 41.1f + rise, 9f);
			Assert.False(DoorGeometry.OverFloor(point, new Vector3(1f, 41.1f, 7f), out Vector3 down));
			AssertNear(point, down);
		}

		/// <summary>
		/// Checks that how far to the side of a doorway's middle a point is changes sign across the middle
		/// </summary>
		[Fact]
		public void LateralChangesSignAcrossTheMiddle()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Assert.Equal(-0.5f, DoorGeometry.Lateral(door, new Vector3(-0.5f, 0f, 1f)), 4);
			Assert.Equal(0.5f, DoorGeometry.Lateral(door, new Vector3(0.5f, 0f, 1f)), 4);
			Assert.Equal(0f, DoorGeometry.Lateral(door, new Vector3(0f, 2f, 3f)), 4);
		}

		/// <summary>
		/// Checks the distances from a door away from the world's middle facing east, ignoring height
		/// </summary>
		[Fact]
		public void DistancesFollowTheDoor()
		{
			VikingDoors.DoorInfo door = MakeDoor(new Vector3(10f, 2f, -4f), new Vector3(1f, 0f, 0f));
			Vector3 point = new Vector3(11.5f, 3f, -3f);
			Assert.Equal(1.5f, DoorGeometry.Along(door, 1, point), 4);
			Assert.Equal(-1f, DoorGeometry.Lateral(door, point), 4);
		}

		/// <summary>
		/// Checks that the points either side of a door stand 1.2 meters out from its floor, behind it for side -1
		/// </summary>
		[Fact]
		public void SidePointsStandOutFromTheFloor()
		{
			VikingDoors.DoorInfo door = MakeDoor(new Vector3(10f, 2f, -4f), new Vector3(0f, 0f, 1f));
			AssertNear(new Vector3(10f, 2f, -5.2f), DoorGeometry.SidePoint(door, -1));
			AssertNear(new Vector3(10f, 2f, -2.8f), DoorGeometry.SidePoint(door, 1));
			Assert.Equal(1.2f, DoorGeometry.Along(door, -1, DoorGeometry.SidePoint(door, -1)), 4);
		}

		/// <summary>
		/// Checks that a pen is looked across at a point on its own floor or lower only along the line that height above
		/// the point
		/// </summary>
		[Fact]
		public void PenSightToALowerPointFollowsIt()
		{
			Vector3[] ends = new Vector3[2];
			Vector3 inside = new Vector3(0f, 10f, 0f);
			Assert.Equal(1, DoorGeometry.PenSightEnds(inside, new Vector3(3f, 10f, 4f), 0.5f, ends));
			AssertNear(new Vector3(3f, 10.5f, 4f), ends[0]);
			Assert.Equal(1, DoorGeometry.PenSightEnds(inside, new Vector3(3f, 8f, 4f), 0.25f, ends));
			AssertNear(new Vector3(3f, 8.25f, 4f), ends[0]);
		}

		/// <summary>
		/// Checks that a pen is looked across at a point higher than the floor inside its gate both along the line that
		/// height above the point and along the one that height above the gate's floor
		/// </summary>
		[Fact]
		public void PenSightToAHigherPointAlsoRunsLevel()
		{
			Vector3[] ends = new Vector3[2];
			Vector3 inside = new Vector3(0f, 10f, 0f);
			Assert.Equal(2, DoorGeometry.PenSightEnds(inside, new Vector3(3f, 12f, 4f), 0.8f, ends));
			AssertNear(new Vector3(3f, 12.8f, 4f), ends[0]);
			AssertNear(new Vector3(3f, 10.8f, 4f), ends[1]);
		}

		/// <summary>
		/// Checks, with a carrot field's numbers, that ground outside a field's 1 meter fence 1.8 meters above the
		/// field's floor is seen over the fence along the line following the ground, and not along the level one, at
		/// every one of the heights a pen is looked across at
		/// </summary>
		[Fact]
		public void PenSightLevelLineMeetsAFenceTheGroundOutsideRisesOver()
		{
			Vector3[] ends = new Vector3[2];
			Vector3 inside = new Vector3(2843.4f, 46.6f, 1463.3f);
			Vector3 point = new Vector3(2851f, 48.4f, 1467f);
			const float fenceAlong = 0.48f;
			const float fenceTop = 47.56f;
			foreach (float height in VikingDoors.PenSightHeights)
			{
				Vector3 from = inside + Vector3.up * height;
				Assert.Equal(2, DoorGeometry.PenSightEnds(inside, point, height, ends));
				Assert.True(Vector3.Lerp(from, ends[0], fenceAlong).y > fenceTop);
				Assert.True(Vector3.Lerp(from, ends[1], fenceAlong).y < fenceTop);
			}
		}

		/// <summary>
		/// Checks that a body is looked at in its middle and at its shoulders, a body radius to either side across the
		/// line to it seen from above, at its own height
		/// </summary>
		[Fact]
		public void BodySightPointsStandAtTheShouldersAcrossTheLine()
		{
			Vector3[] points = new Vector3[3];
			Vector3 from = new Vector3(0f, 5f, 0f);
			Vector3 to = new Vector3(3f, 7f, 4f);
			Assert.Equal(3, DoorGeometry.BodySightPoints(from, to, Body, points));
			AssertNear(to, points[0]);
			AssertNear(new Vector3(2.608f, 7f, 4.294f), points[1]);
			AssertNear(new Vector3(3.392f, 7f, 3.706f), points[2]);
		}

		/// <summary>
		/// Checks that a body standing at the point it's looked at from is looked at only in its middle
		/// </summary>
		[Fact]
		public void BodySightPointsAtTheSamePointGiveOnlyTheMiddle()
		{
			Vector3[] points = new Vector3[3];
			Vector3 from = new Vector3(2f, 5f, 3f);
			Assert.Equal(1, DoorGeometry.BodySightPoints(from, new Vector3(2f, 6f, 3f), Body, points));
			AssertNear(new Vector3(2f, 6f, 3f), points[0]);
		}

		/// <summary>
		/// Checks, with a Barracks' training room's numbers, that the lines from just inside its door to a viking's
		/// shoulders pass a sign on a pole that its middle's line meets 0.4 meters to either side, so the viking stays in
		/// the room behind it
		/// </summary>
		[Fact]
		public void BodySightShouldersPassASignInTheMiddlesLine()
		{
			Vector3[] points = new Vector3[3];
			Vector3 inside = new Vector3(-4274.8f, 42.4f, 3602.0f);
			Vector3 viking = new Vector3(-4283.0f, 42.4f, 3608.0f);
			const float signX = -4280.6f;
			Assert.Equal(3, DoorGeometry.BodySightPoints(inside, viking, Body, points));
			float middle = CrossingZ(inside, points[0], signX);
			Assert.True(middle - CrossingZ(inside, points[1], signX) > 0.35f);
			Assert.True(CrossingZ(inside, points[2], signX) - middle > 0.35f);
		}

		/// <summary>
		/// Works out where a line seen from above crosses a line of constant x
		/// </summary>
		/// <param name="from">The start of the line</param>
		/// <param name="to">The end of the line</param>
		/// <param name="x">The x it crosses at</param>
		/// <returns>The z it crosses at</returns>
		private static float CrossingZ(Vector3 from, Vector3 to, float x)
		{
			float along = (x - from.x) / (to.x - from.x);
			return(from.z + (to.z - from.z) * along);
		}

		/// <summary>
		/// Checks that a viking waits 1.3 meters to the side of the point before the door, on the side of the doorway it
		/// stands on already, and to the right when it stands in line with the middle
		/// </summary>
		/// <param name="x">How far to the right of the doorway's middle the viking stands, in meters</param>
		/// <param name="expectedX">How far to the right the spot is</param>
		[Theory]
		[InlineData(0.2f, 1.3f)]
		[InlineData(-0.2f, -1.3f)]
		[InlineData(3f, 1.3f)]
		[InlineData(0f, 1.3f)]
		public void WaitSpotStaysOnTheVikingsSide(float x, float expectedX)
		{
			Vector3 spot = DoorGeometry.WaitSpot(NorthDoor(), -1, new Vector3(x, 0f, -2f), 0);
			AssertNear(new Vector3(expectedX, 0f, -1.2f), spot);
		}

		/// <summary>
		/// Checks that a viking waits on the side of the doorway away from the door's open leaf, whichever side it stands on
		/// </summary>
		/// <param name="x">How far to the right of the doorway's middle the viking stands, in meters</param>
		/// <param name="away">Which way is away from the leaf</param>
		/// <param name="expectedX">How far to the right the spot is</param>
		[Theory]
		[InlineData(1.3f, -1, -1.3f)]
		[InlineData(-1.3f, -1, -1.3f)]
		[InlineData(-1.3f, 1, 1.3f)]
		[InlineData(1.3f, 1, 1.3f)]
		public void WaitSpotIsClearOfTheOpenLeaf(float x, int away, float expectedX)
		{
			Vector3 spot = DoorGeometry.WaitSpot(NorthDoor(), -1, new Vector3(x, 0f, -2f), away);
			AssertNear(new Vector3(expectedX, 0f, -1.2f), spot);
		}

		/// <summary>
		/// Checks which scores make a side of a door a room - 8 or more, or 6 or more when the other side scores 3 or
		/// less
		/// </summary>
		/// <param name="score">The side's score</param>
		/// <param name="otherScore">The other side's score</param>
		/// <param name="expected">Whether it's a room</param>
		[Theory]
		[InlineData(8, 9, true)]
		[InlineData(9, 0, true)]
		[InlineData(6, 3, true)]
		[InlineData(6, 0, true)]
		[InlineData(6, 4, false)]
		[InlineData(7, 7, false)]
		[InlineData(5, 0, false)]
		[InlineData(0, 0, false)]
		public void IsRoomNeedsWallsAndARoof(int score, int otherScore, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.IsRoom(score, otherScore));
		}

		/// <summary>
		/// Checks that with one side of a shut door reaching the open ground and the other not, the other side is the
		/// room however both score - as for a door set back in a roofed porch, whose porch scores as walled in as the
		/// house behind it
		/// </summary>
		/// <param name="frontScore">The score of the side the door faces</param>
		/// <param name="backScore">The score of the side behind it</param>
		/// <param name="frontReachesOpen">Whether the side it faces reaches the open ground</param>
		/// <param name="expectedFront">Whether the side it faces is a room</param>
		/// <param name="expectedBack">Whether the side behind it is a room</param>
		[Theory]
		[InlineData(8, 8, true, false, true)]
		[InlineData(8, 7, true, false, true)]
		[InlineData(8, 7, false, true, false)]
		[InlineData(0, 0, false, true, false)]
		[InlineData(9, 0, true, false, true)]
		public void RoomSidesPutsTheRoomOnTheSideCutOffFromTheOpenGround(int frontScore, int backScore, bool frontReachesOpen, bool expectedFront, bool expectedBack)
		{
			DoorGeometry.RoomSides(frontScore, backScore, frontReachesOpen, !frontReachesOpen, out bool frontRoom, out bool backRoom);
			Assert.Equal(expectedFront, frontRoom);
			Assert.Equal(expectedBack, backRoom);
		}

		/// <summary>
		/// Checks that with both sides of a door reaching the open ground, or neither, each side goes by its score (see
		/// IsRoom) - as for a door with another door of its house open, or one between two rooms of a house
		/// </summary>
		/// <param name="frontScore">The score of the side the door faces</param>
		/// <param name="backScore">The score of the side behind it</param>
		/// <param name="reachesOpen">Whether both sides reach the open ground, or else neither</param>
		[Theory]
		[InlineData(8, 7, true)]
		[InlineData(8, 7, false)]
		[InlineData(8, 8, false)]
		[InlineData(7, 7, true)]
		[InlineData(6, 2, false)]
		[InlineData(2, 6, true)]
		public void RoomSidesGoesByScoresWhenBothSidesReachTheOpenGroundOrNeither(int frontScore, int backScore, bool reachesOpen)
		{
			DoorGeometry.RoomSides(frontScore, backScore, reachesOpen, reachesOpen, out bool frontRoom, out bool backRoom);
			Assert.Equal(DoorGeometry.IsRoom(frontScore, backScore), frontRoom);
			Assert.Equal(DoorGeometry.IsRoom(backScore, frontScore), backRoom);
		}

		/// <summary>
		/// Checks that a shut door with both sides reaching the open ground isn't settled, keeping the rooms found while it
		/// was shut before or going by its scores without any, while one with a side cut off is settled by that whatever
		/// was found before - as for a barracks' front door whose yard scores as walled in and whose hall doesn't
		/// </summary>
		/// <param name="frontReachesOpen">Whether the side it faces reaches the open ground</param>
		/// <param name="backReachesOpen">Whether the side behind it does</param>
		/// <param name="foundBefore">Whether rooms were found before, the side it faces the room</param>
		/// <param name="expectedSettled">Whether its rooms are settled</param>
		/// <param name="expectedFront">Whether the side it faces is a room</param>
		/// <param name="expectedBack">Whether the side behind it is a room</param>
		[Theory]
		[InlineData(true, true, true, false, true, false)]
		[InlineData(true, true, false, false, false, true)]
		[InlineData(false, true, false, true, true, false)]
		[InlineData(true, false, true, true, false, true)]
		[InlineData(false, false, false, true, false, true)]
		[InlineData(false, false, true, true, false, true)]
		public void ShutRoomSidesSettlesNothingWhenBothSidesReachTheOpenGround(bool frontReachesOpen, bool backReachesOpen, bool foundBefore, bool expectedSettled, bool expectedFront, bool expectedBack)
		{
			bool settled = DoorGeometry.ShutRoomSides(6, 8, frontReachesOpen, backReachesOpen, foundBefore, foundBefore, false, out bool frontRoom, out bool backRoom);
			Assert.Equal(expectedSettled, settled);
			Assert.Equal(expectedFront, frontRoom);
			Assert.Equal(expectedBack, backRoom);
		}

		/// <summary>
		/// Checks which side of a door is its house when it's a house's outer door - the one side that's a room, unless
		/// that side is a pen - and that a door with rooms on both sides or neither, or a pen's gate, is no outer door
		/// </summary>
		/// <param name="frontRoom">Whether the side the door faces is a room</param>
		/// <param name="backRoom">Whether the side behind it is a room</param>
		/// <param name="frontPen">Whether the side it faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <param name="expected">The side its house is on, or 0</param>
		[Theory]
		[InlineData(true, false, false, false, 1)]
		[InlineData(false, true, false, false, -1)]
		[InlineData(true, true, false, false, 0)]
		[InlineData(false, false, false, false, 0)]
		[InlineData(true, false, true, false, 0)]
		[InlineData(false, true, false, true, 0)]
		[InlineData(true, false, false, true, 1)]
		public void OuterRoomSideIsTheOneRoomThatIsNoPen(bool frontRoom, bool backRoom, bool frontPen, bool backPen, int expected)
		{
			Assert.Equal(expected, DoorGeometry.OuterRoomSide(frontRoom, backRoom, frontPen, backPen));
		}

		/// <summary>
		/// Checks why a door is named as no outer door - rooms on both sides or neither, or a pen's gate - and that a
		/// house's outer door, which OuterRoomSide gives a side for, gets no why
		/// </summary>
		/// <param name="frontRoom">Whether the side the door faces is a room</param>
		/// <param name="backRoom">Whether the side behind it is a room</param>
		/// <param name="frontPen">Whether the side it faces is a pen</param>
		/// <param name="backPen">Whether the side behind it is a pen</param>
		/// <param name="expected">The why, or null for an outer door</param>
		[Theory]
		[InlineData(true, false, false, false, null)]
		[InlineData(false, true, false, false, null)]
		[InlineData(true, false, false, true, null)]
		[InlineData(true, true, false, false, "a room on both sides")]
		[InlineData(false, false, false, false, "a room on neither side")]
		[InlineData(true, false, true, false, "a pen's gate")]
		[InlineData(false, true, false, true, "a pen's gate")]
		public void NamesWhyADoorIsNoOuterDoor(bool frontRoom, bool backRoom, bool frontPen, bool backPen, string expected)
		{
			Assert.Equal(expected, DoorGeometry.NotOuterWhy(frontRoom, backRoom, frontPen, backPen));
			Assert.Equal(expected == null, DoorGeometry.OuterRoomSide(frontRoom, backRoom, frontPen, backPen) != 0);
		}

		/// <summary>
		/// Checks when a viking's way leaves the room it's in - only from a room, and not when its target is in a room it
		/// stands over upstairs, or in a room whose door it walks to without leaving its house, like a bedroom upstairs
		/// </summary>
		/// <param name="inRoom">Whether the viking is in a room</param>
		/// <param name="targetInRoom">Whether the target is in a room</param>
		/// <param name="targetOver">Whether the target stands over the viking's room</param>
		/// <param name="doorInHouse">Whether the target's room's door is walked to without leaving the house</param>
		/// <param name="expected">Whether it leaves</param>
		[Theory]
		[InlineData(false, true, false, true, false)]
		[InlineData(true, false, false, false, true)]
		[InlineData(true, true, false, false, true)]
		[InlineData(true, true, true, false, false)]
		[InlineData(true, true, false, true, false)]
		[InlineData(true, false, false, true, true)]
		public void LeavesTheRoomUnlessTheTargetsRoomIsInTheHouse(bool inRoom, bool targetInRoom, bool targetOver, bool doorInHouse, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.Leaves(inRoom, targetInRoom, targetOver, doorInHouse));
		}

		/// <summary>
		/// Checks that a viking or its target is in a pen when a room of either is on its gate's pen side, whichever side
		/// that is, and not when it's on the gate's other side or both are only in a house's rooms
		/// </summary>
		/// <param name="frontPen">Whether the pen is on the side the gate faces, rather than behind it</param>
		/// <param name="side">The side of the gate the room is on</param>
		/// <param name="expected">Whether it's in the pen</param>
		[Theory]
		[InlineData(true, 1, true)]
		[InlineData(true, -1, false)]
		[InlineData(false, -1, true)]
		[InlineData(false, 1, false)]
		public void EitherInPenGoesByTheGatesPenSide(bool frontPen, int side, bool expected)
		{
			VikingDoors.DoorInfo gate = NorthDoor();
			gate.FrontPen = frontPen;
			gate.BackPen = !frontPen;
			List<VikingDoors.Room> house = TwoRooms(false);
			List<VikingDoors.Room> pen = new List<VikingDoors.Room> { house[0], new VikingDoors.Room { Info = gate, Side = side } };
			Assert.Equal(expected, DoorGeometry.EitherInPen(pen, house));
			Assert.Equal(expected, DoorGeometry.EitherInPen(house, pen));
			Assert.False(DoorGeometry.EitherInPen(house, house));
			Assert.False(DoorGeometry.EitherInPen(new List<VikingDoors.Room>(), new List<VikingDoors.Room>()));
		}

		/// <summary>
		/// Checks, with a city's onion fields' numbers, that a viking in one field sees a spot in another over the stone
		/// fence at the heights a room is looked across at, while the fence stands in the way of every line a pen is
		/// looked across along
		/// </summary>
		[Fact]
		public void PenSightMeetsTheFenceBetweenFieldsThatRoomSightPassesOver()
		{
			Vector3[] ends = new Vector3[2];
			Vector3 viking = new Vector3(4207.5f, 41f, -1370f);
			Vector3 spot = new Vector3(4185.2f, 41f, -1414.6f);
			const float fenceAlong = 0.02f;
			const float fenceTop = 41.97f;
			foreach (float height in VikingDoors.SightHeights)
			{
				Assert.True(Vector3.Lerp(viking + Vector3.up * height, spot + Vector3.up * height, fenceAlong).y > fenceTop);
			}
			foreach (float height in VikingDoors.PenSightHeights)
			{
				int count = DoorGeometry.PenSightEnds(viking, spot, height, ends);
				Assert.Equal(1, count);
				Assert.True(Vector3.Lerp(viking + Vector3.up * height, ends[0], fenceAlong).y < fenceTop);
			}
		}

		/// <summary>
		/// Checks when a viking going in looks to the house's outer doors - only going in, to a target seen in rooms, once
		/// every one of their doors was left out, like a bed on a tavern's top floor seen only through a loft's door
		/// </summary>
		/// <param name="leaving">Whether its way leaves the room it's in</param>
		/// <param name="seenIn">How many rooms the target was seen in</param>
		/// <param name="left">How many of them are left once the doors it can't use are taken out</param>
		/// <param name="expected">Whether it looks to the house's outer doors</param>
		[Theory]
		[InlineData(false, 1, 0, true)]
		[InlineData(false, 2, 0, true)]
		[InlineData(false, 1, 1, false)]
		[InlineData(false, 0, 0, false)]
		[InlineData(true, 1, 0, false)]
		public void TriesHouseDoorsOnlyOnceEveryRoomSeenIsLeftOut(bool leaving, int seenIn, int left, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.TriesHouseDoors(leaving, seenIn, left));
		}

		/// <summary>
		/// Checks how a door's side reaching the open ground is named, and that only a whole path or a long search counts
		/// as reaching it, not a path through a doorway
		/// </summary>
		[Fact]
		public void OpenWayNamesHowASideReachedTheOpenGround()
		{
			Assert.Equal("a long search", VikingDoors.OpenWayNote(VikingDoors.OpenWay.LongSearch));
			Assert.Equal("a whole path", VikingDoors.OpenWayNote(VikingDoors.OpenWay.WholePath));
			Assert.Equal("a path only through another door", VikingDoors.OpenWayNote(VikingDoors.OpenWay.ThroughOther));
			Assert.Equal("a path only through its own doorway", VikingDoors.OpenWayNote(VikingDoors.OpenWay.ThroughOwn));
			Assert.Equal("no way", VikingDoors.OpenWayNote(VikingDoors.OpenWay.None));
			Assert.True(VikingDoors.IsOpen(VikingDoors.OpenWay.LongSearch));
			Assert.True(VikingDoors.IsOpen(VikingDoors.OpenWay.WholePath));
			Assert.False(VikingDoors.IsOpen(VikingDoors.OpenWay.ThroughOther));
			Assert.False(VikingDoors.IsOpen(VikingDoors.OpenWay.ThroughOwn));
			Assert.False(VikingDoors.IsOpen(VikingDoors.OpenWay.None));
		}

		/// <summary>
		/// Checks when a viking coming from behind a door is ready to walk straight through it - within 1.5 meters
		/// height of its floor, no more than 0.3 meters past its plane, and within 1.5 meters of the point before it or
		/// in the doorway, within 1.5 meters out and 0.9 meters to the side
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="y">Where it stands, up</param>
		/// <param name="z">Where it stands, toward the door's front</param>
		/// <param name="expected">Whether it's ready</param>
		[Theory]
		[InlineData(0f, 0f, -1.2f, true)]
		[InlineData(0f, 1.5f, -1.2f, true)]
		[InlineData(0f, 1.6f, -1.2f, false)]
		[InlineData(0f, -1.6f, -1.2f, false)]
		[InlineData(0f, 0f, 0.25f, true)]
		[InlineData(0f, 0f, 0.35f, false)]
		[InlineData(1.4f, 0f, -1.2f, true)]
		[InlineData(1.6f, 0f, -1.2f, false)]
		[InlineData(0.9f, 0f, 0.2f, true)]
		[InlineData(-0.9f, 0f, 0.2f, true)]
		[InlineData(0.95f, 0f, 0.2f, false)]
		[InlineData(0f, 0f, -2.8f, false)]
		public void ReadyToCrossNearTheDoor(float x, float y, float z, bool expected)
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Assert.Equal(expected, DoorGeometry.ReadyToCross(door, -1, new Vector3(x, y, z), DoorGeometry.SidePoint(door, -1)));
		}

		/// <summary>
		/// Checks when a door is ahead of a viking walking into it - within 1.5 meters of its plane and its floor's
		/// height, 0.9 meters of the doorway's middle, and heading through it from either side within 60 degrees
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="y">Where it stands, up</param>
		/// <param name="z">Where it stands, toward the door's front</param>
		/// <param name="headingX">The way it walks, to the right</param>
		/// <param name="headingZ">The way it walks, toward the door's front</param>
		/// <param name="expected">Whether the door is ahead</param>
		[Theory]
		[InlineData(0f, 0f, 1f, 0f, -1f, true)]
		[InlineData(0f, 0f, 1f, 0f, 1f, false)]
		[InlineData(0f, 0f, -1f, 0f, 1f, true)]
		[InlineData(0f, 0f, -1f, 0f, -1f, false)]
		[InlineData(0f, 0f, 1f, 0.866f, -0.5f, true)]
		[InlineData(0f, 0f, 1f, 0.88f, -0.475f, false)]
		[InlineData(0f, 0f, 1f, 1f, 0f, false)]
		[InlineData(0f, 0f, 1.5f, 0f, -1f, true)]
		[InlineData(0f, 0f, 1.6f, 0f, -1f, false)]
		[InlineData(0f, 0f, -1.6f, 0f, 1f, false)]
		[InlineData(0.95f, 0f, 1f, 0f, -1f, false)]
		[InlineData(0f, 1.6f, 1f, 0f, -1f, false)]
		public void IsAheadWhenHeadingThrough(float x, float y, float z, float headingX, float headingZ, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.IsAhead(NorthDoor(), new Vector3(x, y, z), new Vector3(headingX, 0f, headingZ)));
		}

		/// <summary>
		/// Builds the rooms behind two doors facing north, at the world's middle and 10 meters east of it
		/// </summary>
		/// <param name="eastFirst">Whether the east door's room comes first</param>
		/// <returns>The rooms</returns>
		private static List<VikingDoors.Room> TwoRooms(bool eastFirst)
		{
			VikingDoors.Room west = new VikingDoors.Room { Info = NorthDoor(), Side = -1 };
			VikingDoors.Room east = new VikingDoors.Room { Info = MakeDoor(new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 1f)), Side = -1 };
			return((eastFirst ? new List<VikingDoors.Room> { east, west } : new List<VikingDoors.Room> { west, east }));
		}

		/// <summary>
		/// Checks that a viking leaving a room for a target out to the northeast goes out of the east door, the
		/// shorter walk, from the room's side, whichever order the doors come in
		/// </summary>
		/// <param name="eastFirst">Whether the east door's room comes first</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void PickRouteLeavesByTheShortestWalk(bool eastFirst)
		{
			List<VikingDoors.Room> rooms = TwoRooms(eastFirst);
			int pick = DoorGeometry.PickRoute(rooms, new Vector3(2f, 0f, -3f), new Vector3(12f, 0f, 5f), true, out int routeSide);
			Assert.Equal(10f, rooms[pick].Info.Floor.x);
			Assert.Equal(-1, routeSide);
		}

		/// <summary>
		/// Checks that a viking leaving a room for a target out to the northwest goes out of the west door
		/// </summary>
		[Fact]
		public void PickRouteLeavesByTheNearerDoor()
		{
			List<VikingDoors.Room> rooms = TwoRooms(false);
			int pick = DoorGeometry.PickRoute(rooms, new Vector3(1f, 0f, -2f), new Vector3(-2f, 0f, 6f), true, out int routeSide);
			Assert.Equal(0, pick);
			Assert.Equal(-1, routeSide);
		}

		/// <summary>
		/// Checks that a viking going into a room for a target inside near the east door goes in by the east door,
		/// from the side away from the room
		/// </summary>
		/// <param name="eastFirst">Whether the east door's room comes first</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void PickRouteEntersFromTheOtherSide(bool eastFirst)
		{
			List<VikingDoors.Room> rooms = TwoRooms(eastFirst);
			int pick = DoorGeometry.PickRoute(rooms, new Vector3(2f, 0f, 5f), new Vector3(11f, 0f, -3f), false, out int routeSide);
			Assert.Equal(10f, rooms[pick].Info.Floor.x);
			Assert.Equal(1, routeSide);
		}

		/// <summary>
		/// Checks that no rooms pick no door
		/// </summary>
		[Fact]
		public void PickRouteWithNoRoomsPicksNone()
		{
			Assert.Equal(-1, DoorGeometry.PickRoute(new List<VikingDoors.Room>(), Vector3.zero, Vector3.one, true, out int routeSide));
			Assert.Equal(0, routeSide);
		}

		/// <summary>
		/// Checks when a viking that opened a door from its front is through it - behind its plane and 2.5 meters or
		/// more from the doorway's middle
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="z">Where it stands, toward the door's front</param>
		/// <param name="expected">Whether it's through</param>
		[Theory]
		[InlineData(0f, -2.5f, true)]
		[InlineData(0f, -2.4f, false)]
		[InlineData(1.5f, -2f, true)]
		[InlineData(0f, 2.5f, false)]
		[InlineData(0f, 6f, false)]
		[InlineData(3f, 0f, false)]
		public void IsThroughPastTheClearance(float x, float z, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.IsThrough(NorthDoor(), 1, new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that a viking that opened a door from behind is through once it's 2.5 meters out in front
		/// </summary>
		[Fact]
		public void IsThroughFromBehind()
		{
			Assert.True(DoorGeometry.IsThrough(NorthDoor(), -1, new Vector3(0f, 0f, 2.5f)));
			Assert.False(DoorGeometry.IsThrough(NorthDoor(), -1, new Vector3(0f, 0f, -2.5f)));
		}

		/// <summary>
		/// Checks that a crossing toward a door's back counts as taking the viking through only once it's past the door's
		/// plane on that side - not held up 0.7m out on the side it came from, against the frame's corner beside the
		/// doorway, where a crossing ran out every 6 seconds and started again
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="z">Where it stands, toward the door's front</param>
		/// <param name="expected">Whether it got through</param>
		[Theory]
		[InlineData(0f, -1.2f, true)]
		[InlineData(0.4f, -0.1f, true)]
		[InlineData(0f, 0f, false)]
		[InlineData(-0.57f, 0.7f, false)]
		[InlineData(0f, 1.2f, false)]
		public void CrossedThroughPastThePlane(float x, float z, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.CrossedThrough(NorthDoor(), -1, new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that a viking is clear of a pen's gate 1.9 meters or more from its middle on either side, and to the side
		/// of it, whichever side it opened the gate from
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="z">Where it stands, toward the gate's front</param>
		/// <param name="expected">Whether it's clear</param>
		[Theory]
		[InlineData(0f, 1.95f, true)]
		[InlineData(0f, -1.95f, true)]
		[InlineData(0f, 1.8f, false)]
		[InlineData(0f, -1.8f, false)]
		[InlineData(1.5f, 1.5f, true)]
		[InlineData(3f, 0f, true)]
		[InlineData(1f, -1f, false)]
		public void ClearOfDoorwayOnEitherSide(float x, float z, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.ClearOfDoorway(NorthDoor(), new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that a viking is clear of a double gate only 2.5 meters or more from its middle, past where its doorway
		/// ends to the sides
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="z">Where it stands, toward the gates' front</param>
		/// <param name="expected">Whether it's clear</param>
		[Theory]
		[InlineData(1.9f, 0f, false)]
		[InlineData(0f, 2f, false)]
		[InlineData(0f, -2.5f, true)]
		[InlineData(2.6f, 0f, true)]
		public void ClearOfADoubleGateFartherOut(float x, float z, bool expected)
		{
			VikingDoors.DoorInfo gates = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), HalfWidth = 1.9f };
			Assert.Equal(expected, DoorGeometry.ClearOfDoorway(gates, new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that a viking against the far fence of the narrowest lane between two of a city farm's fields is clear
		/// of the gate it came out of, whose doorway stands in the middle of its own fence, and no longer holds it open
		/// </summary>
		[Fact]
		public void ClearOfAGateAcrossAFarmLane()
		{
			Vector3 across = new Vector3(0f, 0f, FarmPlots.FenceReach + CityFarms.Gap - VikingDoors.BodyRadius);
			Assert.True(DoorGeometry.ClearOfDoorway(NorthDoor(), across));
			Assert.False(DoorGeometry.HoldsDoorway(NorthDoor(), across, false));
		}

		/// <summary>
		/// Checks that a viking steps clear only of a single gate standing open toward the side it came out on
		/// </summary>
		/// <param name="gate">Whether the door is a pen's or field's gate</param>
		/// <param name="halfWidth">Half the doorway's width</param>
		/// <param name="crossSide">The side the viking came out on</param>
		/// <param name="doorState">The door's state</param>
		/// <param name="expected">Whether it steps clear</param>
		[Theory]
		[InlineData(true, VikingDoors.DoorwayHalfWidth, 1, 1, true)]
		[InlineData(true, VikingDoors.DoorwayHalfWidth, -1, -1, true)]
		[InlineData(true, VikingDoors.DoorwayHalfWidth, 1, -1, false)]
		[InlineData(true, VikingDoors.DoorwayHalfWidth, 1, 0, false)]
		[InlineData(true, 1.9f, 1, 1, false)]
		[InlineData(false, VikingDoors.DoorwayHalfWidth, 1, 1, false)]
		public void StepsClearOfASingleGateOpenTowardIt(bool gate, float halfWidth, int crossSide, int doorState, bool expected)
		{
			VikingDoors.DoorInfo door = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), Gate = gate, HalfWidth = halfWidth };
			Assert.Equal(expected, DoorGeometry.StepsClear(door, crossSide, doorState, new Vector3(-8f, 0f, crossSide * 1.5f)));
		}

		/// <summary>
		/// Checks that a viking heading for a spot right by the gate goes on to it without stepping clear first
		/// </summary>
		[Fact]
		public void StaysByTheGateForASpotBesideIt()
		{
			VikingDoors.DoorInfo door = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), Gate = true };
			Assert.False(DoorGeometry.StepsClear(door, 1, 1, new Vector3(1.5f, 0f, 1.5f)));
		}

		/// <summary>
		/// Checks that the side away from an open gate's leaf is the one it doesn't hang on, and neither when it hangs in
		/// the middle
		/// </summary>
		/// <param name="leaf">How far to the side the leaf hangs</param>
		/// <param name="expected">The side away from it</param>
		[Theory]
		[InlineData(-0.8f, 1)]
		[InlineData(0.8f, -1)]
		[InlineData(0.05f, 0)]
		public void AwayFromTheSideTheLeafHangsOn(float leaf, int expected)
		{
			Assert.Equal(expected, DoorGeometry.AwayFromLeaf(leaf));
		}

		/// <summary>
		/// Checks that a viking stepping clear of a gate, whose leaf is hinged a meter to the side of its middle and 2
		/// meters long, keeps between the fences of a city farm's lane, and is out of the leaf's reach by the time it's far
		/// enough from the gateway for the gate to shut
		/// </summary>
		/// <param name="side">The side of the gate it came out on</param>
		/// <param name="away">Which way is away from the hinge</param>
		[Theory]
		[InlineData(1, 1)]
		[InlineData(1, -1)]
		[InlineData(-1, 1)]
		[InlineData(-1, -1)]
		public void StepsClearOutOfTheLeafsReach(int side, int away)
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 from = new Vector3(0f, 0f, side * (VikingDoors.StepOut - 0.3f));
			Vector3 to = DoorGeometry.StepClearPoint(door, side, away);
			Vector3 hinge = new Vector3(-away, 0f, 0f);
			Assert.True(Mathf.Abs(to.z) <= FarmPlots.FenceReach + CityFarms.Gap - VikingDoors.BodyRadius);
			Assert.True(DoorGeometry.ClearOfDoorway(door, to));
			for (int step = 0; step <= 100; step++)
			{
				Vector3 position = Vector3.Lerp(from, to, step / 100f);
				if (DoorGeometry.ClearOfDoorway(door, position))
				{
					Assert.True(Vector3.Distance(position, hinge) > 2f + VikingDoors.BodyRadius);
				}
			}
		}

		/// <summary>
		/// Checks that a point is in a doorway itself within 0.6 meters of the door's plane and 0.9 meters of its middle
		/// </summary>
		/// <param name="x">Where the point is, to the right</param>
		/// <param name="z">Where it is, toward the door's front</param>
		/// <param name="expected">Whether it's in the doorway</param>
		[Theory]
		[InlineData(0f, 0f, true)]
		[InlineData(0.9f, 0.5f, true)]
		[InlineData(-0.9f, -0.5f, true)]
		[InlineData(0f, 0.6f, false)]
		[InlineData(0f, -0.7f, false)]
		[InlineData(1f, 0f, false)]
		public void InDoorwayWithinItsDepthAndWidth(float x, float z, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.InDoorway(NorthDoor(), new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that anyone within 1.5 meters of a house door's middle holds it open, and a person at a pen's gate
		/// too, while an animal holds a gate open only in the gateway itself
		/// </summary>
		/// <param name="x">Where they stand, to the right</param>
		/// <param name="z">Where they stand, toward the door's front</param>
		/// <param name="gate">Whether the door is a pen's gate</param>
		/// <param name="animal">Whether they're an animal</param>
		/// <param name="expected">Whether they hold it open</param>
		[Theory]
		[InlineData(0f, 1.2f, false, true, true)]
		[InlineData(0f, 1.2f, false, false, true)]
		[InlineData(0f, 1.2f, true, false, true)]
		[InlineData(0f, 1.2f, true, true, false)]
		[InlineData(0f, -1.2f, true, true, false)]
		[InlineData(0.5f, 0.3f, true, true, true)]
		[InlineData(0f, 1.6f, false, false, false)]
		[InlineData(0f, 1.6f, true, false, false)]
		public void HoldsDoorwayLeavesAnimalsBesideAGateOut(float x, float z, bool gate, bool animal, bool expected)
		{
			VikingDoors.DoorInfo door = NorthDoor();
			door.Gate = gate;
			Assert.Equal(expected, DoorGeometry.HoldsDoorway(door, new Vector3(x, 0f, z), animal));
		}

		/// <summary>
		/// Checks that a door opens to state -1 for someone in front of it or level with it and 1 for someone behind it,
		/// as the game's Door.Open does
		/// </summary>
		/// <param name="forwardX">The door's forward direction, east</param>
		/// <param name="forwardZ">The door's forward direction, north</param>
		/// <param name="x">Where the user stands, east</param>
		/// <param name="z">Where the user stands, north</param>
		/// <param name="expected">The door's state once open</param>
		[Theory]
		[InlineData(0f, 1f, 5f, 7f, -1)]
		[InlineData(0f, 1f, 5f, 3f, 1)]
		[InlineData(0f, 1f, 7f, 5f, -1)]
		[InlineData(1f, 0f, 6f, 5f, -1)]
		[InlineData(1f, 0f, 4f, 5f, 1)]
		public void OpenStateOpensAwayFromTheUser(float forwardX, float forwardZ, float x, float z, int expected)
		{
			Assert.Equal(expected, DoorGeometry.OpenState(new Vector3(forwardX, 0f, forwardZ), new Vector3(5f, 1f, 5f), new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks the side a door is opened from - its front, counting its plane, or behind it
		/// </summary>
		/// <param name="x">Where the viking stands, to the right</param>
		/// <param name="z">Where it stands, toward the door's front</param>
		/// <param name="expected">1 for the front or -1 for behind</param>
		[Theory]
		[InlineData(0f, 0.5f, 1)]
		[InlineData(0f, -0.5f, -1)]
		[InlineData(0.4f, 0f, 1)]
		[InlineData(-2f, -3f, -1)]
		public void OpenedSideIsTheVikingsSide(float x, float z, int expected)
		{
			Assert.Equal(expected, DoorGeometry.OpenedSide(NorthDoor(), new Vector3(x, 0f, z)));
		}

		/// <summary>
		/// Checks that a door a viking opens again from behind counts it through once it's out in front, which it
		/// wouldn't by the side it was first opened from
		/// </summary>
		[Fact]
		public void ReopenedFromBehindIsThroughInFront()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 outInFront = new Vector3(0f, 0f, 3f);
			int side = DoorGeometry.OpenedSide(door, new Vector3(0f, 0f, -1f));
			Assert.Equal(-1, side);
			Assert.True(DoorGeometry.IsThrough(door, side, outInFront));
			Assert.False(DoorGeometry.IsThrough(door, 1, outInFront));
		}

		/// <summary>
		/// Checks that a viking waiting at a door goes through once it's waited 5 seconds since its wait started
		/// </summary>
		[Fact]
		public void WaitedEnoughAfterTheFullWait()
		{
			float since = -1f;
			float last = 0f;
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 10f));
			Assert.Equal(10f, since);
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 12f));
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 14f));
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 14.5f));
			Assert.True(DoorGeometry.WaitedEnough(ref since, ref last, true, 15f));
			Assert.Equal(10f, since);
			Assert.Equal(15f, last);
		}

		/// <summary>
		/// Checks that a wait starts over after more than 3 seconds without waiting, but not after exactly 3
		/// </summary>
		[Fact]
		public void WaitedEnoughStartsOverAfterAGap()
		{
			float since = -1f;
			float last = 0f;
			DoorGeometry.WaitedEnough(ref since, ref last, true, 10f);
			DoorGeometry.WaitedEnough(ref since, ref last, true, 13f);
			Assert.Equal(10f, since);
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 16.5f));
			Assert.Equal(16.5f, since);
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 18f));
		}

		/// <summary>
		/// Checks that a wait starts over at another door
		/// </summary>
		[Fact]
		public void WaitedEnoughStartsOverAtAnotherDoor()
		{
			float since = -1f;
			float last = 0f;
			DoorGeometry.WaitedEnough(ref since, ref last, true, 10f);
			DoorGeometry.WaitedEnough(ref since, ref last, true, 12f);
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, false, 14f));
			Assert.Equal(14f, since);
			DoorGeometry.WaitedEnough(ref since, ref last, true, 16f);
			Assert.False(DoorGeometry.WaitedEnough(ref since, ref last, true, 18f));
			DoorGeometry.WaitedEnough(ref since, ref last, true, 20f);
			Assert.True(DoorGeometry.WaitedEnough(ref since, ref last, true, 22f));
		}

		/// <summary>
		/// Checks that crossings of the same door toward the same side count up from the first, and that only the 3rd is
		/// the one the log notes
		/// </summary>
		[Fact]
		public void CountCrossingNotesTheThirdTheSameWay()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, false, 1, 10f, out bool counted));
			Assert.True(counted);
			Assert.Equal(1, count);
			Assert.Equal(10f, since);
			Assert.Equal(1, side);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 18f, out counted));
			Assert.Equal(2, count);
			Assert.True(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 26f, out counted));
			Assert.Equal(3, count);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 34f, out counted));
			Assert.Equal(4, count);
			Assert.Equal(10f, since);
		}

		/// <summary>
		/// Checks that a viking going in through a door for one thing and back out for another, over and over, starts
		/// the count over at each crossing, each on the way to another target, so it's never noted
		/// </summary>
		[Fact]
		public void CountCrossingStartsOverInAndOutForOtherTargets()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			for (int i = 0; i < 6; i++)
			{
				int crossSide = ((i % 2 == 0) ? 1 : -1);
				Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, false, crossSide, 10f + i * 5f, out bool counted));
				Assert.True(counted);
				Assert.Equal(1, count);
				Assert.Equal(crossSide, side);
			}
		}

		/// <summary>
		/// Checks that a crossing of another door, or on the way to another target, starts the count over, toward that
		/// crossing's side
		/// </summary>
		[Fact]
		public void CountCrossingStartsOverAtAnotherDoor()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			DoorGeometry.CountCrossing(ref count, ref since, ref side, false, 1, 10f, out bool counted);
			DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 15f, out counted);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, false, -1, 20f, out counted));
			Assert.True(counted);
			Assert.Equal(1, count);
			Assert.Equal(20f, since);
			Assert.Equal(-1, side);
			DoorGeometry.CountCrossing(ref count, ref since, ref side, true, -1, 25f, out counted);
			Assert.True(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, -1, 30f, out counted));
		}

		/// <summary>
		/// Checks that a viking going straight back and forth through a door has its crossings back the other way left
		/// out without starting the count over, so its third crossing toward the first side is noted
		/// </summary>
		[Fact]
		public void CountCrossingNotesGoingStraightBackAndForth()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, false, 1, 10f, out bool counted));
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, -1, 15f, out counted));
			Assert.False(counted);
			Assert.Equal(1, count);
			Assert.Equal(1, side);
			Assert.Equal(10f, since);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 20f, out counted));
			Assert.True(counted);
			Assert.Equal(2, count);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, -1, 25f, out counted));
			Assert.False(counted);
			Assert.True(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 30f, out counted));
			Assert.Equal(3, count);
		}

		/// <summary>
		/// Checks that a crossing back the other way once the window has passed starts the count over toward its own side
		/// </summary>
		[Fact]
		public void CountCrossingStartsOverBackTheOtherWayAfterTheWindow()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			DoorGeometry.CountCrossing(ref count, ref since, ref side, false, 1, 10f, out bool counted);
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, -1, 80f, out counted));
			Assert.True(counted);
			Assert.Equal(1, count);
			Assert.Equal(80f, since);
			Assert.Equal(-1, side);
		}

		/// <summary>
		/// Checks that a viking that walked on to a target once is only given up on for the same target, and only until
		/// that has run out
		/// </summary>
		[Fact]
		public void LoopsAgainOnlyTowardTheSameTargetInTime()
		{
			Assert.True(DoorGeometry.LoopsAgain(true, 200f, 199f));
			Assert.False(DoorGeometry.LoopsAgain(false, 200f, 199f));
			Assert.False(DoorGeometry.LoopsAgain(true, 200f, 200f));
			Assert.False(DoorGeometry.LoopsAgain(true, 0f, 0f));
		}

		/// <summary>
		/// Checks that a viking going back and forth through a door for good, however fast, is noted a second time while
		/// having walked on the first time still counts, even with the door left out of its way for a while in between -
		/// so its walk to a target a shut door doesn't get it to always ends
		/// </summary>
		/// <param name="step">How long there is between one crossing and the next back the other way, in seconds</param>
		/// <param name="pause">How long the door is left out of its way after it's first noted, in seconds</param>
		[Theory]
		[InlineData(2f, 0f)]
		[InlineData(8f, 0f)]
		[InlineData(15f, 0f)]
		[InlineData(2f, VikingDoors.LoopWindow)]
		[InlineData(15f, VikingDoors.LoopWindow)]
		public void NotesGoingBackAndForthAgainInTime(float step, float pause)
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			float now = 10f;
			float first = -1f;
			float second = -1f;
			for (int i = 0; i < 1000 && second < 0f; i++)
			{
				bool loop = DoorGeometry.CountCrossing(ref count, ref since, ref side, i > 0, ((i % 2 == 0) ? 1 : -1), now, out bool _);
				if (loop && first < 0f)
				{
					first = now;
					now += pause;
				}
				else if (loop)
				{
					second = now;
				}
				now += step;
			}
			Assert.True(first > 0f && second > 0f);
			Assert.True(DoorGeometry.LoopsAgain(true, first + VikingDoors.KeepOnLife, second));
		}

		/// <summary>
		/// Checks that the count starts over once more than 60 seconds have passed since it started, but not at exactly
		/// 60, so a viking going back and forth for good is noted about once a minute
		/// </summary>
		[Fact]
		public void CountCrossingStartsOverAfterTheWindow()
		{
			int count = 0;
			float since = 0f;
			int side = 0;
			DoorGeometry.CountCrossing(ref count, ref since, ref side, false, 1, 10f, out bool counted);
			DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 40f, out counted);
			Assert.True(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 70f, out counted));
			Assert.False(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 70.5f, out counted));
			Assert.Equal(1, count);
			Assert.Equal(70.5f, since);
			DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 80f, out counted);
			Assert.True(DoorGeometry.CountCrossing(ref count, ref since, ref side, true, 1, 90f, out counted));
		}

		/// <summary>
		/// Checks that a gate's pen is looked across at several heights, all above the ground and below the top of the
		/// lowest fence a pen or field is built with - a stone fence, a meter high - so the pen's fence always stands in
		/// the way of a spot outside it
		/// </summary>
		[Fact]
		public void PenSightStaysBelowTheFenceTop()
		{
			Assert.True(VikingDoors.PenSightHeights.Length >= 2);
			foreach (float height in VikingDoors.PenSightHeights)
			{
				Assert.InRange(height, 0.1f, 0.9f);
			}
		}

		/// <summary>
		/// Checks that a path from inside a room behind a door leads back out through the doorway when it crosses the
		/// door's plane near the doorway's middle on its floor and goes on out - straight through, or by a corner just
		/// past the doorway - and not when it stays in the room, crosses the plane past the house's wall well to the
		/// side, crosses it on another floor, or only steps past the plane and comes back in
		/// </summary>
		[Fact]
		public void TellsAPathLeadingBackOutThroughTheDoorway()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 inside = new Vector3(0f, 0f, -1.2f);
			Assert.False(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(2f, 0f, -3f), new Vector3(3f, 0f, -1f) }));
			Assert.True(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(-1f, 0f, -2f), new Vector3(0.2f, 0f, -0.1f), new Vector3(0.3f, 0f, 1.5f), new Vector3(5f, 0f, 3f) }));
			Assert.True(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(0f, 0f, 0.2f), new Vector3(3f, 0f, 2f) }));
			Assert.False(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(4f, 0f, -1f), new Vector3(4f, 0f, 1f) }));
			Assert.False(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(0f, 3f, -0.5f), new Vector3(0f, 3f, 1f) }));
			Assert.False(DoorGeometry.LeadsBackOut(door, -1, new List<Vector3> { inside, new Vector3(0.5f, 0f, 0.2f), new Vector3(1f, 0f, -1f) }));
		}

		/// <summary>
		/// Checks that a path counts as leading back out toward whichever side the room is on, so a room in front of a
		/// door is left the other way
		/// </summary>
		[Fact]
		public void LeadsBackOutFromARoomOnEitherSide()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			List<Vector3> outward = new List<Vector3> { new Vector3(0f, 0f, 1.2f), new Vector3(0f, 0f, -2f) };
			Assert.True(DoorGeometry.LeadsBackOut(door, 1, outward));
			Assert.False(DoorGeometry.LeadsBackOut(door, -1, outward));
		}

		/// <summary>
		/// Checks that a viking's path out of a room goes out through a pair of wooden gates wherever it crosses their
		/// doorway, 1.8 meters to the side of its middle as much as through it, and not when it leaves the room 10
		/// meters along the wall, as by the passage under a barracks' stairs, or when it stays in the room
		/// </summary>
		[Fact]
		public void TellsAPathLeavingThroughAWideDoorway()
		{
			VikingDoors.DoorInfo gates = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), HalfWidth = 2f };
			Vector3 inside = new Vector3(0f, 0f, -3f);
			Assert.True(DoorGeometry.LeavesThrough(gates, -1, new List<Vector3> { inside, new Vector3(0f, 0f, 2f) }));
			Assert.True(DoorGeometry.LeavesThrough(gates, -1, new List<Vector3> { inside, new Vector3(1.8f, 0f, -0.5f), new Vector3(1.8f, 0f, 2f) }));
			Assert.False(DoorGeometry.LeadsBackOut(gates, -1, new List<Vector3> { inside, new Vector3(1.8f, 0f, -0.5f), new Vector3(1.8f, 0f, 2f) }));
			Assert.False(DoorGeometry.LeavesThrough(gates, -1, new List<Vector3> { inside, new Vector3(10f, 0f, -1f), new Vector3(10f, 0f, 3f), new Vector3(0f, 4f, 5f) }));
			Assert.False(DoorGeometry.LeavesThrough(gates, -1, new List<Vector3> { inside, new Vector3(5f, 0f, -4f) }));
		}

		/// <summary>
		/// Checks that a narrow doorway's path out through it is judged within the 1.5 meters a path back out is, as
		/// LeadsBackOut judges it
		/// </summary>
		[Fact]
		public void TellsAPathLeavingThroughANarrowDoorway()
		{
			VikingDoors.DoorInfo door = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), HalfWidth = 0.5f };
			Vector3 inside = new Vector3(0f, 0f, -1.2f);
			Assert.True(DoorGeometry.LeavesThrough(door, -1, new List<Vector3> { inside, new Vector3(1.4f, 0f, -0.2f), new Vector3(1.4f, 0f, 1f) }));
			Assert.False(DoorGeometry.LeavesThrough(door, -1, new List<Vector3> { inside, new Vector3(1.7f, 0f, -0.2f), new Vector3(1.7f, 0f, 1f) }));
		}

		/// <summary>
		/// Checks that a viking's path goes into its target's room another way than the door when it climbs stairs on the
		/// room's side of it, as from the foot of a barracks' stairs to the loft over its training room, or crosses the
		/// door's plane 10 meters along the wall - and not when it comes in through the doorway, or doesn't reach the target
		/// </summary>
		[Fact]
		public void TellsAPathGoingIntoARoomAnotherWay()
		{
			VikingDoors.DoorInfo gates = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), HalfWidth = 2f };
			List<Vector3> upStairs = new List<Vector3> { new Vector3(-6f, 0f, 10f), new Vector3(-11f, 0f, 10f), new Vector3(-11f, 4f, 7f), new Vector3(3f, 4f, 9f) };
			List<Vector3> aroundTheWall = new List<Vector3> { new Vector3(0f, 0f, -3f), new Vector3(10f, 0f, -1f), new Vector3(10f, 0f, 3f), new Vector3(0f, 4f, 5f) };
			List<Vector3> throughTheDoor = new List<Vector3> { new Vector3(0f, 0f, -3f), new Vector3(1f, 0f, 2f), new Vector3(0f, 4f, 5f) };
			Assert.True(DoorGeometry.GoesInAnotherWay(gates, 1, true, upStairs));
			Assert.False(DoorGeometry.GoesInAnotherWay(gates, 1, false, upStairs));
			Assert.True(DoorGeometry.GoesInAnotherWay(gates, 1, true, aroundTheWall));
			Assert.False(DoorGeometry.GoesInAnotherWay(gates, 1, true, throughTheDoor));
		}

		/// <summary>
		/// Checks that a viking on the far side of a shut door goes in through it, while one on the room's side of it, or
		/// at an open door on either side, can go in another way
		/// </summary>
		[Fact]
		public void OnlyGoesInPastAShutDoorFromTheRoomsSide()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 front = new Vector3(-6f, 0f, 10f);
			Vector3 behind = new Vector3(-6f, 0f, -10f);
			Assert.True(DoorGeometry.CanGoInAnotherWay(door, 1, false, front));
			Assert.False(DoorGeometry.CanGoInAnotherWay(door, 1, false, behind));
			Assert.True(DoorGeometry.CanGoInAnotherWay(door, -1, false, behind));
			Assert.True(DoorGeometry.CanGoInAnotherWay(door, 1, true, behind));
		}

		/// <summary>
		/// Checks that the corner a path leads back out through the doorway at is the first one more than 0.3 meters
		/// past the door's plane after going through the doorway, and that a path from past the door that runs along
		/// the outside of the house and crosses the plane 8 meters to the side has none, though its corners stand on the
		/// side it left
		/// </summary>
		[Fact]
		public void BackOutCornerIsTheFirstPastTheDoorway()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 past = new Vector3(0f, 0f, 1.2f);
			Assert.Equal(2, DoorGeometry.BackOutCorner(door, 1, new List<Vector3> { past, new Vector3(0.2f, 0f, -0.2f), new Vector3(0.3f, 0f, -2f), new Vector3(1f, 0f, -4f) }));
			Assert.Equal(-1, DoorGeometry.BackOutCorner(door, 1, new List<Vector3> { past, new Vector3(8f, 0f, 2f), new Vector3(8.6f, 0f, -3f), new Vector3(8.6f, 0f, -11f) }));
			Assert.Equal(-1, DoorGeometry.BackOutCorner(door, 1, new List<Vector3> { past, new Vector3(3f, 0f, 4f) }));
		}

		/// <summary>
		/// Checks that a viking keeping right goes through on its own right - heading south through a north-facing door
		/// from its front, its right is west, and heading north from behind it, east - on both sides of the door
		/// </summary>
		[Fact]
		public void KeepingRightIsOnTheVikingsRight()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			float southward = DoorGeometry.KeepRightLane(1, WideGateClearHalf, Body);
			float northward = DoorGeometry.KeepRightLane(-1, WideGateClearHalf, Body);
			AssertNear(new Vector3(-VikingDoors.KeepRight, 0f, VikingDoors.StepOut), DoorGeometry.LanePoint(door, 1, southward));
			AssertNear(new Vector3(-VikingDoors.KeepRight, 0f, -VikingDoors.StepOut), DoorGeometry.LanePoint(door, -1, southward));
			AssertNear(new Vector3(VikingDoors.KeepRight, 0f, -VikingDoors.StepOut), DoorGeometry.LanePoint(door, -1, northward));
			Assert.Equal(-VikingDoors.KeepRight, DoorGeometry.Lateral(door, DoorGeometry.LanePoint(door, 1, southward)), 4);
		}

		/// <summary>
		/// Checks that two vikings going through a doorway opposite ways keeping right are out of each other's way, while
		/// someone standing in the doorway's middle is in the way of both
		/// </summary>
		[Fact]
		public void OppositeLanesLeaveRoom()
		{
			float southward = DoorGeometry.KeepRightLane(1, WideGateClearHalf, Body);
			float northward = DoorGeometry.KeepRightLane(-1, WideGateClearHalf, Body);
			Assert.False(DoorGeometry.InLane(southward, northward));
			Assert.False(DoorGeometry.InLane(northward, southward));
			Assert.True(DoorGeometry.InLane(southward, southward));
			Assert.True(DoorGeometry.InLane(0f, southward));
			Assert.True(DoorGeometry.InLane(0f, northward));
			Assert.True(DoorGeometry.InLane(0f, 0f));
		}

		/// <summary>
		/// Checks that a viking keeping right starts straight through from its way or inside it, but steps in front of
		/// the doorway first from wide of its way toward the doorway's edge - as one did 0.72m off the middle of a door kept
		/// right at 0.45m, walking into the door frame at a slant three times over
		/// </summary>
		[Fact]
		public void WideOfAKeptRightWayStepsInFront()
		{
			float lane = DoorGeometry.KeepRightLane(1, WideGateClearHalf, Body);
			Assert.True(DoorGeometry.LinedUp(lane, lane));
			Assert.True(DoorGeometry.LinedUp(lane * 0.5f, lane));
			Assert.True(DoorGeometry.LinedUp(lane * 1.2f, lane));
			Assert.False(DoorGeometry.LinedUp(-0.72f, lane));
			Assert.False(DoorGeometry.LinedUp(0.72f, DoorGeometry.KeepRightLane(-1, WideGateClearHalf, Body)));
		}

		/// <summary>
		/// Checks that a wooden door, whose frame stands 0.7m from its middle, is gone through its middle with anyone
		/// around - kept right at 0.45m, the vikings walked into its frame's corner and stood there 0.7m out and 0.9m
		/// from its middle until they gave up on the chests behind it
		/// </summary>
		[Fact]
		public void AWoodenDoorIsGoneThroughItsMiddle()
		{
			Assert.Equal(0f, DoorGeometry.KeepRightLane(1, WoodDoorClearHalf, Body));
			Assert.Equal(0f, DoorGeometry.KeepRightLane(-1, WoodDoorClearHalf, Body));
			Assert.False(DoorGeometry.LinedUp(-0.57f, DoorGeometry.KeepRightLane(1, WoodDoorClearHalf, Body)));
		}

		/// <summary>
		/// Checks that a gate wide enough keeps a viking the whole of KeepRight to its right, and that a doorway in
		/// between keeps it only as far right as leaves its body LeafRoom and FrameMargin from the frame
		/// </summary>
		[Fact]
		public void KeepingRightLeavesTheBodyClearOfTheFrame()
		{
			Assert.Equal(-VikingDoors.KeepRight, DoorGeometry.KeepRightLane(1, WideGateClearHalf, Body), 4);
			Assert.Equal(VikingDoors.KeepRight, DoorGeometry.KeepRightLane(-1, WideGateClearHalf, Body), 4);
			float clearHalf = 0.95f;
			float lane = Mathf.Abs(DoorGeometry.KeepRightLane(1, clearHalf, Body));
			Assert.True(lane >= VikingDoors.KeepRightMin);
			Assert.True(lane < VikingDoors.KeepRight);
			Assert.Equal(clearHalf - VikingDoors.LeafRoom - VikingDoors.FrameMargin, lane + Body, 4);
		}

		/// <summary>
		/// Checks that a doorway leaving a viking's body less than KeepRightMin of room to its right is gone through its
		/// middle rather than a little off it
		/// </summary>
		[Fact]
		public void TooLittleRoomGoesThroughTheMiddle()
		{
			float barely = Body + VikingDoors.LeafRoom + VikingDoors.FrameMargin + VikingDoors.KeepRightMin * 0.5f;
			Assert.Equal(0f, DoorGeometry.KeepRightLane(1, barely, Body));
			float enough = Body + VikingDoors.LeafRoom + VikingDoors.FrameMargin + VikingDoors.KeepRightMin + 0.01f;
			Assert.Equal(-(VikingDoors.KeepRightMin + 0.01f), DoorGeometry.KeepRightLane(1, enough, Body), 4);
		}

		/// <summary>
		/// Checks that through a doorway's middle a viking starts straight through from within LineUpWidth of it, to
		/// either side
		/// </summary>
		[Fact]
		public void ThroughTheMiddleLinesUpWithinTheWidth()
		{
			Assert.True(DoorGeometry.LinedUp(0.35f, 0f));
			Assert.True(DoorGeometry.LinedUp(-0.35f, 0f));
			Assert.False(DoorGeometry.LinedUp(0.5f, 0f));
		}

		/// <summary>
		/// Checks that a viking crossing a doorway lines up again once it's drifted well to either side of its way
		/// through, but not while it's a little off it, once its body is in the doorway or past the door - and that one
		/// that has drifted is never still lined up, so it steps in front rather than walking on
		/// </summary>
		/// <param name="side">The side of the door it comes from</param>
		/// <param name="lateral">How far to the side of the doorway's middle it stands</param>
		/// <param name="along">How far out from the door it stands on that side</param>
		/// <param name="lane">How far to the side its way through runs</param>
		/// <param name="drifted">Whether it lines up again</param>
		[Theory]
		[InlineData(1, 0.77f, 0.62f, 0f, true)]
		[InlineData(-1, -0.79f, 0.8f, 0f, true)]
		[InlineData(1, -0.4f, 0.8f, 0.3f, true)]
		[InlineData(1, 0.5f, 0.8f, 0f, false)]
		[InlineData(1, 0.8f, 0.8f, 0.3f, false)]
		[InlineData(1, 0.77f, 0.3f, 0f, false)]
		[InlineData(-1, 0.77f, -0.8f, 0f, false)]
		public void LinesUpAgainOnceDriftedAside(int side, float lateral, float along, float lane, bool drifted)
		{
			// Lateral counts toward +x for a door facing +z
			VikingDoors.DoorInfo door = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f) };
			Assert.Equal(drifted, DoorGeometry.DriftedAside(door, side, new Vector3(lateral, 0f, along * side), lane));
			Assert.False(drifted && DoorGeometry.LinedUp(lateral, lane));
		}

		/// <summary>
		/// Checks that two doors pair as a double door's wings only facing opposite ways, beside each other in one
		/// plane and at one height, 1.6 to 2.4 meters apart, each to the other's left as it faces - the pairs of wooden
		/// gates in the Meadows Workbench 1C and House 1C blueprints, either way around, and not two gates facing the
		/// same way, with their posts between them, too far apart or too close, out of each other's plane, above each
		/// other or at right angles
		/// </summary>
		/// <param name="x">Where the first door stands, east</param>
		/// <param name="z">Where it stands, north</param>
		/// <param name="forwardX">The way it faces, east</param>
		/// <param name="forwardZ">The way it faces, north</param>
		/// <param name="otherX">Where the second door stands, east</param>
		/// <param name="otherY">How far above the first it stands</param>
		/// <param name="otherZ">Where it stands, north</param>
		/// <param name="otherForwardX">The way it faces, east</param>
		/// <param name="otherForwardZ">The way it faces, north</param>
		/// <param name="expected">Whether they pair</param>
		[Theory]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0f, 7f, -1f, 0f, true)]
		[InlineData(14f, 7f, -1f, 0f, 14f, 0f, 5f, 1f, 0f, true)]
		[InlineData(5f, 14f, 0f, -1f, 7f, 0f, 14f, 0f, 1f, true)]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0f, 7f, 1f, 0f, false)]
		[InlineData(14f, 5f, -1f, 0f, 14f, 0f, 7f, 1f, 0f, false)]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0f, 8f, -1f, 0f, false)]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0f, 6.2f, -1f, 0f, false)]
		[InlineData(14f, 5f, 1f, 0f, 14.5f, 0f, 7f, -1f, 0f, false)]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0.5f, 7f, -1f, 0f, false)]
		[InlineData(14f, 5f, 1f, 0f, 14f, 0f, 7f, 0f, 1f, false)]
		public void PairsWithTheOtherWingOfADoubleDoor(float x, float z, float forwardX, float forwardZ, float otherX, float otherY, float otherZ, float otherForwardX, float otherForwardZ, bool expected)
		{
			Vector3 position = new Vector3(x, 1f, z);
			Vector3 other = new Vector3(otherX, 1f + otherY, otherZ);
			Assert.Equal(expected, DoorGeometry.PairsWith(position, new Vector3(forwardX, 0f, forwardZ), other, new Vector3(otherForwardX, 0f, otherForwardZ)));
		}

		/// <summary>
		/// Builds a double door of two wings 2 meters apart, its middle at the world's middle facing north, so its
		/// doorway reaches 1.9 meters to either side of its middle
		/// </summary>
		/// <returns>The door</returns>
		private static VikingDoors.DoorInfo NorthDoubleDoor()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			door.HalfWidth = VikingDoors.DoorwayHalfWidth + 1f;
			return(door);
		}

		/// <summary>
		/// Checks that a point 1.5 meters to the side of a doorway's middle is in a double door's doorway but not a
		/// single door's, and 2 meters to the side is in neither
		/// </summary>
		[Fact]
		public void ADoubleDoorsDoorwayIsWider()
		{
			Assert.True(DoorGeometry.InDoorway(NorthDoubleDoor(), new Vector3(1.5f, 0f, 0.2f)));
			Assert.True(DoorGeometry.InDoorway(NorthDoubleDoor(), new Vector3(-1.5f, 0f, -0.2f)));
			Assert.False(DoorGeometry.InDoorway(NorthDoor(), new Vector3(1.5f, 0f, 0.2f)));
			Assert.False(DoorGeometry.InDoorway(NorthDoubleDoor(), new Vector3(2f, 0f, 0.2f)));
		}

		/// <summary>
		/// Checks that a viking walking into a double door in front of one of its wings has it ahead, as it doesn't a
		/// single door's frame that far to the side
		/// </summary>
		[Fact]
		public void ADoubleDoorIsAheadInFrontOfEitherWing()
		{
			Vector3 heading = new Vector3(0f, 0f, -1f);
			Assert.True(DoorGeometry.IsAhead(NorthDoubleDoor(), new Vector3(1.5f, 0f, 1f), heading));
			Assert.True(DoorGeometry.IsAhead(NorthDoubleDoor(), new Vector3(-1.5f, 0f, 1f), heading));
			Assert.False(DoorGeometry.IsAhead(NorthDoor(), new Vector3(1.5f, 0f, 1f), heading));
		}

		/// <summary>
		/// Checks that a viking in a double door's doorway in front of one of its wings, too far from the point before
		/// the door to start from there, is ready to cross, as it isn't beside a single door
		/// </summary>
		[Fact]
		public void ADoubleDoorIsCrossedFromInFrontOfEitherWing()
		{
			VikingDoors.DoorInfo pair = NorthDoubleDoor();
			VikingDoors.DoorInfo single = NorthDoor();
			Vector3 position = new Vector3(1.7f, 0f, 0.2f);
			Assert.True(DoorGeometry.ReadyToCross(pair, -1, position, DoorGeometry.SidePoint(pair, -1)));
			Assert.False(DoorGeometry.ReadyToCross(single, -1, position, DoorGeometry.SidePoint(single, -1)));
		}

		/// <summary>
		/// Checks that a whole path always reaches its point, and one ending short only on the point's own floor within
		/// a bed's length of it - as from inside a tavern's door to the foot of a bed upstairs, whose spot stands on the
		/// bed - and not under it on the floor below, or out of reach on its floor
		/// </summary>
		[Fact]
		public void PathEndsNearOnlyOnTheSpotsFloor()
		{
			Vector3 bed = new Vector3(-2074.0f, 50.5f, 5232.0f);
			Assert.True(DoorGeometry.EndsNear(true, new Vector3(-2093.8f, 45.9f, 5227.0f), bed));
			Assert.True(DoorGeometry.EndsNear(false, new Vector3(-2074.2f, 50.1f, 5230.2f), bed));
			Assert.False(DoorGeometry.EndsNear(false, new Vector3(-2074.0f, 45.3f, 5234.7f), bed));
			Vector3 barracksBed = new Vector3(3726.0f, 52.0f, 2624.8f);
			Assert.False(DoorGeometry.EndsNear(false, new Vector3(3726.0f, 47.5f, 2624.8f), barracksBed));
			Vector3 bedroomBed = new Vector3(3678.0f, 51.7f, 2627.6f);
			Assert.False(DoorGeometry.EndsNear(false, new Vector3(3678.0f, 51.3f, 2624.4f), bedroomBed));
			Assert.True(DoorGeometry.EndsNear(false, bed + new Vector3(VikingDoors.SpotReach, 0f, 0f), bed));
		}

		/// <summary>
		/// Checks that a target seen from inside a farmhouse's shut door is only walked to from outside when the path
		/// from inside ends behind the low wall and the one from outside ends by it - as for the beehive behind the
		/// north Farmhouse in Plains-22 - and not when the path from inside reaches it, as for a chest in the room
		/// against that wall, or when neither path does
		/// </summary>
		[Fact]
		public void TargetIsOnlyReachedFromOutsideWhenTheInsidePathFallsShort()
		{
			Vector3 hive = new Vector3(4110.3f, 48.8f, 4806.3f);
			Vector3 behindWall = new Vector3(4110.3f, 48.6f, 4795.8f);
			Vector3 byHive = new Vector3(4109.5f, 48.6f, 4805.4f);
			Assert.True(DoorGeometry.ReachedOnlyFromOutside(behindWall, byHive, hive));
			Vector3 chest = new Vector3(4110.3f, 49.1f, 4796.8f);
			Vector3 outsideWall = new Vector3(4110.3f, 48.6f, 4798.2f);
			Assert.False(DoorGeometry.ReachedOnlyFromOutside(behindWall, outsideWall, chest));
			Vector3 farOff = new Vector3(4104.0f, 47.6f, 4798.7f);
			Assert.False(DoorGeometry.ReachedOnlyFromOutside(behindWall, farOff, hive));
			Assert.False(DoorGeometry.ReachedOnlyFromOutside(byHive, byHive, hive));
		}

		/// <summary>
		/// Checks that a spot out past a broken wall is past the house its door's room is in, and one inside or within the
		/// padding of the walls isn't, turned the way the house is - nor is any spot for a door's side outside the house,
		/// as with another house standing close by
		/// </summary>
		/// <param name="across">How far the spot is across the house from its middle, in meters</param>
		/// <param name="along">How far it is along the house from its middle, in meters</param>
		/// <param name="insideAlong">How far along the house the point just inside the door is, in meters</param>
		/// <param name="expected">Whether the spot is past the house</param>
		[Theory]
		[InlineData(7.5f, -2f, -5f, true)]
		[InlineData(0f, -9f, -5f, true)]
		[InlineData(3.5f, -2f, -5f, false)]
		[InlineData(4.8f, -2f, -5f, false)]
		[InlineData(5.2f, -2f, -5f, true)]
		[InlineData(7.5f, -2f, -7f, false)]
		public void SpotPastABrokenWallIsPastTheHouse(float across, float along, float insideAlong, bool expected)
		{
			foreach (float yaw in new[] { 0f, 22.5f, 90f, 200f })
			{
				VillagePaths.House house = new VillagePaths.House { Center = new Vector3(3205f, 31f, -237f), HalfSize = 6f, Half = new Vector2(4f, 6f), Yaw = yaw };
				Assert.Equal(expected, DoorGeometry.PastHouse(house, InHouseAt(house, 0f, insideAlong), InHouseAt(house, across, along), 1f));
			}
		}

		/// <summary>
		/// Works out where a spot in or by a house is from how far it is across and along the house, the other way around
		/// from Village.HouseLocal
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="across">How far across it from its middle, in meters</param>
		/// <param name="along">How far along it from its middle, in meters</param>
		/// <returns>The spot</returns>
		private static Vector3 InHouseAt(VillagePaths.House house, float across, float along)
		{
			float yaw = house.Yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(yaw);
			float sin = Mathf.Sin(yaw);
			return(house.Center + new Vector3(across * cos + along * sin, 0f, along * cos - across * sin));
		}

		/// <summary>
		/// Checks that a viking in the yard just outside a farmhouse's window, seen through it from inside the shut door,
		/// is only walked to from outside - as behind the Meadows House A 4 in Meadows-11 - and one on the floor inside
		/// isn't, whether the ground outside reaches it too through a gap in the walls or not
		/// </summary>
		[Fact]
		public void VikingOutsideAWindowIsOnlyReachedFromOutside()
		{
			Vector3 byWindow = new Vector3(-1619.9f, 35.8f, 694.4f);
			Vector3 pastDoor = new Vector3(-1608.0f, 35.7f, 699.5f);
			foreach (Vector3 inYard in new[] { new Vector3(-1622.3f, 35.8f, 692.3f), new Vector3(-1622.9f, 35.8f, 693.4f), new Vector3(-1622.0f, 35.7f, 692.0f) })
			{
				Assert.True(DoorGeometry.ReachedOnlyFromOutside(byWindow, inYard, inYard));
			}
			Vector3 indoors = new Vector3(-1614.2f, 35.7f, 695.7f);
			Assert.False(DoorGeometry.ReachedOnlyFromOutside(indoors, pastDoor, indoors));
			Assert.False(DoorGeometry.ReachedOnlyFromOutside(indoors, indoors, indoors));
		}

		/// <summary>
		/// Checks that a door's doorway middle is found halfway between the ends of its snap points along its width, from
		/// the game's doors' own snap points - in the middle for the wooden door, the iron gate and both gates, though the
		/// gates have more snap points at one end than the other, and a meter along from the ashwood door's position,
		/// which stands at one end of its frame
		/// </summary>
		[Fact]
		public void DoorwayMiddleIsHalfwayBetweenTheSnapPointsEnds()
		{
			Assert.Equal(0f, DoorGeometry.SpanMiddle(new List<float> { 1f, -1f, 1f, -1f, 1f, 1f, -1f, -1f }), 3);
			Assert.Equal(0f, DoorGeometry.SpanMiddle(new List<float> { 1f, -1f, 1f, -1f }), 3);
			Assert.Equal(0f, DoorGeometry.SpanMiddle(new List<float> { 1f, 1f, 1f, -1f }), 3);
			Assert.Equal(0f, DoorGeometry.SpanMiddle(new List<float> { 1f, -1f, 1f, -1f, 1f }), 3);
			Assert.Equal(-1f, DoorGeometry.SpanMiddle(new List<float> { -2f, 0f, -2f, 0f }), 3);
		}

		/// <summary>
		/// Checks that a door with no snap points has its doorway middle at its position
		/// </summary>
		[Fact]
		public void DoorwayMiddleWithNoSnapPointsIsThePosition()
		{
			Assert.Equal(0f, DoorGeometry.SpanMiddle(new List<float>()));
		}

		/// <summary>
		/// Checks that a viking's doings at doors count as going on only within WaitGap of when it last worked out its way
		/// through them, and never before it has - so a wait left from a walk it stopped to talk isn't shown as running
		/// past its limit
		/// </summary>
		[Fact]
		public void DoorDoingsAreCurrentOnlyWhileSteeredLately()
		{
			Assert.False(DoorGeometry.SteeredLately(-1f, 100f));
			Assert.True(DoorGeometry.SteeredLately(100f, 100f));
			Assert.True(DoorGeometry.SteeredLately(100f, 100f + VikingDoors.WaitGap));
			Assert.False(DoorGeometry.SteeredLately(100f, 100.1f + VikingDoors.WaitGap));
			Assert.False(DoorGeometry.SteeredLately(100f, 113f));
		}

		/// <summary>
		/// Checks that a door with one side inside a laid-out pen or field is a gate into it, on that side, whatever the
		/// rays say about either side - like a gate opening onto a narrow gap between farm plots, which looks fenced in too
		/// </summary>
		/// <param name="plotFront">Whether the side the door faces lies inside a laid-out pen or field</param>
		/// <param name="fencedFront">Whether the side it faces is fenced in</param>
		/// <param name="fencedBack">Whether the side behind it is fenced in</param>
		[Theory]
		[InlineData(true, true, true)]
		[InlineData(true, false, false)]
		[InlineData(true, true, false)]
		[InlineData(false, true, true)]
		[InlineData(false, false, false)]
		[InlineData(false, true, false)]
		public void PenSidesGoesByTheLaidOutPlot(bool plotFront, bool fencedFront, bool fencedBack)
		{
			bool gate = DoorGeometry.PenSides(plotFront, !plotFront, fencedFront, fencedBack, out bool frontPen, out bool backPen);
			Assert.True(gate);
			Assert.Equal(plotFront, frontPen);
			Assert.Equal(!plotFront, backPen);
		}

		/// <summary>
		/// Checks that a door between two laid-out plots, or between two spots neither in one, is no gate when both its
		/// sides are judged alike
		/// </summary>
		/// <param name="plots">Whether both sides lie inside a laid-out pen or field, or else neither</param>
		/// <param name="fenced">Whether both sides are fenced in, or else neither</param>
		[Theory]
		[InlineData(true, true)]
		[InlineData(true, false)]
		[InlineData(false, true)]
		[InlineData(false, false)]
		public void PenSidesFindsNoGateWithBothSidesAlike(bool plots, bool fenced)
		{
			bool gate = DoorGeometry.PenSides(plots, plots, fenced, fenced, out bool frontPen, out bool backPen);
			Assert.False(gate);
			Assert.False(frontPen);
			Assert.False(backPen);
		}

		/// <summary>
		/// Checks that with neither side in a laid-out plot, as for a pen a player built, the one side fenced in is the
		/// pen
		/// </summary>
		/// <param name="fencedFront">Whether the side the door faces is fenced in, the side behind it being the other way</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void PenSidesFallsBackOnWhichSideIsFencedIn(bool fencedFront)
		{
			bool gate = DoorGeometry.PenSides(false, false, fencedFront, !fencedFront, out bool frontPen, out bool backPen);
			Assert.True(gate);
			Assert.Equal(fencedFront, frontPen);
			Assert.Equal(!fencedFront, backPen);
		}

		/// <summary>
		/// Checks that a fenced-in side with its own way to the open ground is the outside of a house when the door's other
		/// side is roofed, like a stilt house's front door among its neighbors, while a balcony, whose way there is through
		/// a door, and a yard with no roof behind its gate are pens
		/// </summary>
		/// <param name="roofedBehind">Whether the door's other side is roofed</param>
		/// <param name="way">How the fenced-in side reaches the open ground, as an OpenWay's name</param>
		/// <param name="shut">Whether the door is shut</param>
		/// <param name="foundBefore">Whether the side was found to be outside a house before</param>
		/// <param name="expected">Whether it's outside a house</param>
		[Theory]
		[InlineData(true, "WholePath", true, false, true)]
		[InlineData(true, "WholePath", false, false, true)]
		[InlineData(true, "LongSearch", true, false, true)]
		[InlineData(true, "LongSearch", false, false, false)]
		[InlineData(true, "LongSearch", false, true, true)]
		[InlineData(true, "None", true, false, false)]
		[InlineData(true, "None", true, true, true)]
		[InlineData(true, "None", false, true, true)]
		[InlineData(true, "ThroughOwn", false, false, false)]
		[InlineData(true, "ThroughOwn", false, true, false)]
		[InlineData(true, "ThroughOther", true, true, false)]
		[InlineData(false, "WholePath", true, false, false)]
		[InlineData(false, "WholePath", true, true, false)]
		public void OutsideHouseNeedsARoofBehindAndItsOwnWayOut(bool roofedBehind, string way, bool shut, bool foundBefore, bool expected)
		{
			VikingDoors.OpenWay openWay = System.Enum.Parse<VikingDoors.OpenWay>(way);
			Assert.Equal(expected, DoorGeometry.OutsideHouse(roofedBehind, openWay, shut, foundBefore));
		}

		/// <summary>
		/// Checks that a way into a room through a gate is only taken from the pen's side by a viking standing in that
		/// pen, like the gate onto a house's balcony upstairs, which a viking climbing up inside the house goes in by
		/// another way
		/// </summary>
		/// <param name="frontPen">Whether the side the gate faces is the pen, the side behind it being the other way</param>
		/// <param name="roomSide">The side of the gate the room is on</param>
		/// <param name="inPen">Whether the viking stands in the pen</param>
		/// <param name="expected">Whether the way in is left out</param>
		[Theory]
		[InlineData(true, -1, false, true)]
		[InlineData(false, 1, false, true)]
		[InlineData(true, -1, true, false)]
		[InlineData(false, 1, true, false)]
		[InlineData(true, 1, false, false)]
		[InlineData(false, -1, false, false)]
		public void EntersFromPenOnlyFromAPenItStandsIn(bool frontPen, int roomSide, bool inPen, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.EntersFromPen(frontPen, !frontPen, roomSide, inPen));
		}

		/// <summary>
		/// Checks that a door that's no pen's gate is never left out for coming from a pen
		/// </summary>
		/// <param name="roomSide">The side of the door the room is on</param>
		[Theory]
		[InlineData(1)]
		[InlineData(-1)]
		public void EntersFromPenNeverForADoorWithNoPen(int roomSide)
		{
			Assert.False(DoorGeometry.EntersFromPen(false, false, roomSide, false));
		}

		/// <summary>
		/// Checks that a way out of a room through a gate into the pen past it is only taken to a target in that pen, so
		/// a viking upstairs heading down doesn't go out onto a balcony past a gate
		/// </summary>
		/// <param name="frontPen">Whether the side the gate faces is the pen, the side behind it being the other way</param>
		/// <param name="roomSide">The side of the gate the viking's room is on</param>
		/// <param name="targetInPen">Whether the target is in the pen</param>
		/// <param name="expected">Whether the way out is left out</param>
		[Theory]
		[InlineData(true, -1, false, true)]
		[InlineData(false, 1, false, true)]
		[InlineData(true, -1, true, false)]
		[InlineData(false, 1, true, false)]
		[InlineData(true, 1, false, false)]
		[InlineData(false, -1, false, false)]
		public void LeavesIntoPenOnlyForATargetOutsideIt(bool frontPen, int roomSide, bool targetInPen, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.LeavesIntoPen(frontPen, !frontPen, roomSide, targetInPen));
		}

		/// <summary>
		/// Checks that a door that's no pen's gate is never left out for leading into a pen
		/// </summary>
		/// <param name="roomSide">The side of the door the viking's room is on</param>
		[Theory]
		[InlineData(1)]
		[InlineData(-1)]
		public void LeavesIntoPenNeverForADoorWithNoPen(int roomSide)
		{
			Assert.False(DoorGeometry.LeavesIntoPen(false, false, roomSide, false));
		}

		/// <summary>
		/// Checks that a way out of a room through a door into a dead end is left out, so a viking upstairs in a tavern
		/// doesn't go out onto its closed-in balcony, while one standing in the dead end can come back in, and one in a
		/// room that's a dead end too can still try the door
		/// </summary>
		/// <param name="frontDeadEnd">Whether the side the door faces is a dead end</param>
		/// <param name="backDeadEnd">Whether the side behind it is</param>
		/// <param name="roomSide">The side of the door the viking's room is on</param>
		/// <param name="expected">Whether the way out is left out</param>
		[Theory]
		[InlineData(true, false, -1, true)]
		[InlineData(false, true, 1, true)]
		[InlineData(true, false, 1, false)]
		[InlineData(false, true, -1, false)]
		[InlineData(true, true, 1, false)]
		[InlineData(true, true, -1, false)]
		[InlineData(false, false, 1, false)]
		[InlineData(false, false, -1, false)]
		public void LeavesIntoDeadEndOnlyFromARoomWithAnotherWay(bool frontDeadEnd, bool backDeadEnd, int roomSide, bool expected)
		{
			Assert.Equal(expected, DoorGeometry.LeavesIntoDeadEnd(frontDeadEnd, backDeadEnd, roomSide));
		}

		/// <summary>
		/// Checks that a house's doors count as the same in any order, and as changed once one is added, gone or replaced
		/// </summary>
		[Fact]
		public void SameDoorsInAnyOrder()
		{
			List<int> doors = new List<int> { 1, 2, 3 };
			Assert.True(DoorGeometry.SameDoors(doors, new List<int> { 3, 1, 2 }));
			Assert.True(DoorGeometry.SameDoors(new List<int>(), new List<int>()));
			Assert.False(DoorGeometry.SameDoors(doors, new List<int> { 1, 2, 3, 4 }));
			Assert.False(DoorGeometry.SameDoors(doors, new List<int> { 1, 2 }));
			Assert.False(DoorGeometry.SameDoors(doors, new List<int> { 1, 2, 4 }));
		}

		/// <summary>
		/// Checks that only a doorway with room for a lane LaneSpacing to either side of its middle is wide - a pair of
		/// wooden gates, but not a wooden door or a gate merely wide enough to keep right through
		/// </summary>
		[Fact]
		public void OnlyPairedGatesAreWide()
		{
			Assert.False(DoorGeometry.WideDoorway(WoodDoorClearHalf, Body));
			Assert.False(DoorGeometry.WideDoorway(WideGateClearHalf, Body));
			Assert.True(DoorGeometry.WideDoorway(PairedGatesClearHalf, Body));
		}

		/// <summary>
		/// Checks that with no one around a viking goes through a doorway's middle, and with company through a narrower
		/// doorway it keeps right as before, whether anyone's coming the other way or not
		/// </summary>
		[Fact]
		public void NarrowDoorwaysHaveOneLane()
		{
			List<float> lanes = new List<float>();
			DoorGeometry.DoorLanes(1, PairedGatesClearHalf, Body, false, true, lanes);
			Assert.Equal(new List<float> { 0f }, lanes);
			DoorGeometry.DoorLanes(1, WideGateClearHalf, Body, true, true, lanes);
			Assert.Single(lanes);
			Assert.Equal(DoorGeometry.KeepRightLane(1, WideGateClearHalf, Body), lanes[0], 4);
			DoorGeometry.DoorLanes(-1, WoodDoorClearHalf, Body, true, false, lanes);
			Assert.Equal(new List<float> { 0f }, lanes);
		}

		/// <summary>
		/// Checks that through a pair of wooden gates with no one coming the other way there are three lanes, LaneSpacing
		/// apart across the middle, each leaving the viking's body clear of the posts
		/// </summary>
		[Fact]
		public void PairedGatesTakeThreeAbreastOneWay()
		{
			List<float> lanes = new List<float>();
			DoorGeometry.DoorLanes(1, PairedGatesClearHalf, Body, true, true, lanes);
			Assert.Equal(3, lanes.Count);
			Assert.Equal(VikingDoors.LaneSpacing, lanes[0], 4);
			Assert.Equal(0f, lanes[1], 4);
			Assert.Equal(-VikingDoors.LaneSpacing, lanes[2], 4);
			foreach (float lane in lanes)
			{
				Assert.True(Mathf.Abs(lane) + Body + VikingDoors.LeafRoom <= PairedGatesClearHalf);
			}
		}

		/// <summary>
		/// Checks that through a pair of wooden gates with someone coming the other way a viking's lanes are on its own
		/// right only - heading south from the door's front, west of the middle, and heading north, east of it - so the
		/// two ways' lanes are out of each other's way
		/// </summary>
		[Fact]
		public void PairedGatesKeepRightBothWays()
		{
			List<float> southward = new List<float>();
			List<float> northward = new List<float>();
			DoorGeometry.DoorLanes(1, PairedGatesClearHalf, Body, true, false, southward);
			DoorGeometry.DoorLanes(-1, PairedGatesClearHalf, Body, true, false, northward);
			Assert.Equal(new List<float> { -VikingDoors.KeepRight }, southward);
			Assert.Equal(new List<float> { VikingDoors.KeepRight }, northward);
			Assert.False(DoorGeometry.InLane(southward[0], northward[0]));
		}

		/// <summary>
		/// Checks that the lanes through a pair of wooden gates going one way are out of each other's way, so those in
		/// them don't wait for each other
		/// </summary>
		[Fact]
		public void OneWayLanesLeaveRoom()
		{
			List<float> lanes = new List<float>();
			DoorGeometry.DoorLanes(-1, PairedGatesClearHalf, Body, true, true, lanes);
			for (int i = 1; i < lanes.Count; i++)
			{
				Assert.False(DoorGeometry.InLane(lanes[i - 1], lanes[i]));
			}
		}

		/// <summary>
		/// Checks that a viking picks the free lane nearest where it stands across the doorway, and the nearest lane when
		/// every one is taken
		/// </summary>
		[Fact]
		public void PickLaneTakesTheNearestFreeLane()
		{
			List<float> lanes = new List<float> { -1.1f, 0f, 1.1f };
			Assert.Equal(2, DoorGeometry.PickLane(lanes, 0.8f, new List<bool> { false, false, false }));
			Assert.Equal(1, DoorGeometry.PickLane(lanes, 0.8f, new List<bool> { false, false, true }));
			Assert.Equal(0, DoorGeometry.PickLane(lanes, 0.8f, new List<bool> { false, true, true }));
			Assert.Equal(2, DoorGeometry.PickLane(lanes, 0.8f, new List<bool> { true, true, true }));
		}

		/// <summary>
		/// Checks that a viking waiting for its lane through a wide doorway waits behind the lane's point before the door,
		/// WaitBack farther out on its own side
		/// </summary>
		[Fact]
		public void WaitBehindStandsBackInTheLane()
		{
			AssertNear(new Vector3(1.1f, 0f, -VikingDoors.StepOut - VikingDoors.WaitBack), DoorGeometry.WaitBehind(NorthDoor(), -1, 1.1f));
			AssertNear(new Vector3(-1.1f, 0f, VikingDoors.StepOut + VikingDoors.WaitBack), DoorGeometry.WaitBehind(NorthDoor(), 1, -1.1f));
		}

		/// <summary>
		/// Checks that a path through a doorway either way goes through it, while one crossing the door's plane 3 meters
		/// to the side, one on the floor above and one that stays on one side don't
		/// </summary>
		[Fact]
		public void CrossesDoorwayOnlyThroughTheDoorway()
		{
			VikingDoors.DoorInfo door = MakeDoor(new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 1f));
			Assert.True(DoorGeometry.CrossesDoorway(door, new List<Vector3> { new Vector3(-5f, 0f, 4f), new Vector3(0.5f, 0f, 1f), new Vector3(0.6f, 0f, -3f) }));
			Assert.True(DoorGeometry.CrossesDoorway(door, new List<Vector3> { new Vector3(1f, 0f, -2f), new Vector3(-1f, 0f, 2f) }));
			Assert.False(DoorGeometry.CrossesDoorway(door, new List<Vector3> { new Vector3(3f, 0f, 2f), new Vector3(3f, 0f, -2f) }));
			Assert.False(DoorGeometry.CrossesDoorway(door, new List<Vector3> { new Vector3(0f, 4f, 2f), new Vector3(0f, 4f, -2f) }));
			Assert.False(DoorGeometry.CrossesDoorway(door, new List<Vector3> { new Vector3(-4f, 0f, 1f), new Vector3(4f, 0f, 0.5f) }));
		}

		/// <summary>
		/// Checks that a path from the point just inside a door goes through its doorway when it leads out through it, and
		/// not when it leads off through the house, and that one from the point just outside leading away doesn't
		/// </summary>
		[Fact]
		public void CrossesDoorwayTellsAPathOutFromJustInsideTheDoor()
		{
			VikingDoors.DoorInfo door = NorthDoor();
			Vector3 inside = DoorGeometry.SidePoint(door, 1);
			Vector3 outside = DoorGeometry.SidePoint(door, -1);
			Assert.True(DoorGeometry.CrossesDoorway(door, new List<Vector3> { inside, outside, outside + new Vector3(8f, 0f, -8f) }));
			Assert.False(DoorGeometry.CrossesDoorway(door, new List<Vector3> { inside, inside + new Vector3(6f, 0f, 1f), inside + new Vector3(6f, 0f, -10f) }));
			Assert.False(DoorGeometry.CrossesDoorway(door, new List<Vector3> { outside, outside + new Vector3(8f, 0f, -8f) }));
		}
	}
}
