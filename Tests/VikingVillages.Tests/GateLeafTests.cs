using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests of how a viking walks around the open leaf of a wall gate in its way, and who a leaf swings through as it
	/// shuts
	/// </summary>
	public class GateLeafTests
	{
		/// <summary>
		/// Checks that the spot around a leaf lies on along the leaf's line past its free end, by the clearance, at the
		/// free end's height, whichever way the leaf swung
		/// </summary>
		[Fact]
		public void GoesPastTheLeafsFreeEnd()
		{
			Vector3 spot = VillageLife.GateLeafSpot(new Vector3(10f, 30f, 5f), new Vector3(8.33f, 30.5f, 5f), 1f);
			Assert.Equal(7.33f, spot.x, 3);
			Assert.Equal(30.5f, spot.y, 3);
			Assert.Equal(5f, spot.z, 3);
			spot = VillageLife.GateLeafSpot(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1.67f), 1.25f);
			Assert.Equal(0f, spot.x, 3);
			Assert.Equal(2.92f, spot.z, 3);
		}

		/// <summary>
		/// Checks that a house's door swung open into a room stands between a viking held up at it and their bed, but not
		/// between the bed and the spot past the leaf's end, even half a meter short of the spot, where the walk there can
		/// stop - with the spot far enough from the doorway for the door to be shut behind them. Positions are measured from
		/// the leaf's hinge
		/// </summary>
		/// <param name="tipX">How far along x the leaf's free end is, in meters</param>
		/// <param name="tipZ">How far along z it is</param>
		/// <param name="x">How far along x the viking stands</param>
		/// <param name="z">How far along z they stand</param>
		/// <param name="bedX">How far along x the bed's middle is</param>
		/// <param name="bedZ">How far along z it is</param>
		/// <param name="doorX">How far along x the doorway's middle is</param>
		/// <param name="doorZ">How far along z it is</param>
		[Theory]
		[InlineData(-0.77f, -1.86f, -0.25f, -1.6f, -3.45f, -0.7f, 0.5f, -0.2f)]
		[InlineData(-1.83f, -0.87f, -0.55f, -0.9f, -2.95f, 1.8f, 0.25f, -0.65f)]
		[InlineData(-1.83f, -0.87f, -0.65f, -0.9f, -2.95f, 1.8f, 0.25f, -0.65f)]
		public void ClearsTheWayToABedPastTheLeafsEnd(float tipX, float tipZ, float x, float z, float bedX, float bedZ, float doorX, float doorZ)
		{
			Vector3 tip = new Vector3(tipX, 0f, tipZ);
			Vector3 bed = new Vector3(bedX, 0f, bedZ);
			Vector3 stands = new Vector3(x, 0f, z);
			Vector3 spot = VillageLife.GateLeafSpot(Vector3.zero, tip, 1.24f);
			Vector3 shortOf = Vector3.MoveTowards(spot, stands, 0.5f);
			Assert.True(DoorGeometry.LeafBetween(Vector3.zero, tip, 0f, stands, bed));
			Assert.False(DoorGeometry.LeafBetween(Vector3.zero, tip, 0f, spot, bed));
			Assert.False(DoorGeometry.LeafBetween(Vector3.zero, tip, 0f, shortOf, bed));
			Assert.True(Vector3.Distance(shortOf, new Vector3(doorX, 0f, doorZ)) >= VikingDoors.CloseClearance);
		}

		/// <summary>
		/// Checks that a leaf with no length to it leaves the spot at its free end
		/// </summary>
		[Fact]
		public void StaysAtALeafWithNoLength()
		{
			Assert.Equal(new Vector3(1f, 2f, 3f), VillageLife.GateLeafSpot(new Vector3(1f, 0f, 3f), new Vector3(1f, 2f, 3f), 1f));
		}

		/// <summary>
		/// Checks that the free end found is the corner farthest from the hinge across the ground, its height left out,
		/// and the hinge itself when there are no corners
		/// </summary>
		[Fact]
		public void FindsTheCornerFarthestFromTheHinge()
		{
			List<Vector3> corners = new List<Vector3> { new Vector3(0f, 0f, 0.1f), new Vector3(-1.67f, 0f, 0.1f), new Vector3(-0.5f, 9f, 0f) };
			Assert.Equal(new Vector3(-1.67f, 0f, 0.1f), VillageLife.FarthestFrom(Vector3.zero, corners));
			Assert.Equal(new Vector3(4f, 5f, 6f), VillageLife.FarthestFrom(new Vector3(4f, 5f, 6f), new List<Vector3>()));
		}

		/// <summary>
		/// Checks who a leaf hinged at the origin, open along z and shutting toward x, swings through - someone between it
		/// and the doorway, but not behind it, past its end or through the gateway - and the same for a leaf hinged on the
		/// other side
		/// </summary>
		/// <param name="x">How far toward the doorway's middle they stand from the hinge, in meters</param>
		/// <param name="z">How far out they stand, in meters</param>
		/// <param name="swept">Whether the leaf swings through them</param>
		[Theory]
		[InlineData(1f, 1f, true)]
		[InlineData(0.5f, 1.8f, true)]
		[InlineData(-0.5f, 1f, false)]
		[InlineData(1f, -0.5f, false)]
		[InlineData(0.5f, 3f, false)]
		public void SweepsThoseBetweenLeafAndDoorway(float x, float z, bool swept)
		{
			Vector3 tip = new Vector3(0f, 0f, 2f);
			Assert.Equal(swept, DoorGeometry.InSwing(Vector3.zero, tip, new Vector3(2f, 0f, 0f), new Vector3(x, 0f, z), 0.5f));
			Assert.Equal(swept, DoorGeometry.InSwing(Vector3.zero, tip, new Vector3(-2f, 0f, 0f), new Vector3(-x, 0f, z), 0.5f));
		}

		/// <summary>
		/// Checks a real village gate, whose open leaf stands across the way along the wall - it shuts through a viking
		/// held up on its doorway side, and away from one on its other side
		/// </summary>
		[Fact]
		public void SweepsAVikingHeldUpAtAVillagesGate()
		{
			Vector3 hinge = new Vector3(-4892.6f, 41f, 5775.9f);
			Vector3 tip = new Vector3(-4890.7f, 41f, 5775.25f);
			Vector3 middle = new Vector3(-4891.6f, 41f, 5777.7f);
			Assert.True(DoorGeometry.InSwing(hinge, tip, middle, new Vector3(-4891.7f, 40.8f, 5776.5f), 0.5f));
			Assert.False(DoorGeometry.InSwing(hinge, tip, middle, new Vector3(-4891.9f, 40.8f, 5775.1f), 0.5f));
		}

		/// <summary>
		/// Checks a real village gate whose open leaf's end a viking's body caught on while its path passed clear of the
		/// leaf - the path brushes the leaf, though it doesn't cross it, and the spot beside the end has a way on to the
		/// path's next corner that doesn't
		/// </summary>
		[Fact]
		public void StepsClearOfALeafsEndCaughtOn()
		{
			Vector3 hinge = new Vector3(1124.55f, 99f, 2799.65f);
			Vector3 tip = new Vector3(1123.2f, 99f, 2798.3f);
			Vector3 stands = new Vector3(1122.9f, 98.7f, 2798f);
			Vector3 corner = new Vector3(1124.1f, 98.6f, 2798.4f);
			List<Vector3> line = new List<Vector3> { stands, corner };
			Assert.False(DoorGeometry.LeafBetween(hinge, tip, 0f, stands, corner));
			Assert.True(VillageLife.BrushesLeaf(line, hinge, tip, 0.5f));
			Vector3 spot = VillageLife.BesideLeafTip(hinge, tip, stands, corner, 0.85f);
			Assert.Equal(0.85f, Utils.DistanceXZ(spot, tip), 2);
			Assert.False(VillageLife.BrushesLeaf(new List<Vector3> { spot, corner }, hinge, tip, 0.5f));
		}

		/// <summary>
		/// Checks that the spot off the end of a leaf 2m long along z lies on the side the way passes, and out past the end
		/// when the way passes beyond it
		/// </summary>
		/// <param name="fromX">How far to the side of the leaf the way starts, in meters</param>
		/// <param name="fromZ">How far along the leaf from its hinge it starts</param>
		/// <param name="toX">How far to the side it ends</param>
		/// <param name="toZ">How far along the leaf it ends</param>
		/// <param name="spotX">How far to the side the spot is</param>
		/// <param name="spotZ">How far along the leaf the spot is</param>
		[Theory]
		[InlineData(0.3f, 2.4f, 0.6f, 0f, 0.85f, 2f)]
		[InlineData(-0.3f, 2.4f, -0.6f, 0f, -0.85f, 2f)]
		[InlineData(0.3f, 2.4f, -3f, 2.4f, 0f, 2.85f)]
		public void StepsToTheSideItsWayPasses(float fromX, float fromZ, float toX, float toZ, float spotX, float spotZ)
		{
			Vector3 spot = VillageLife.BesideLeafTip(Vector3.zero, new Vector3(0f, 0f, 2f), new Vector3(fromX, 0f, fromZ), new Vector3(toX, 0f, toZ), 0.85f);
			Assert.Equal(spotX, spot.x, 3);
			Assert.Equal(spotZ, spot.z, 3);
		}

		/// <summary>
		/// Checks that a way leading off from a leaf the body touches doesn't brush it, nor does a path with no corners
		/// </summary>
		[Fact]
		public void LeavesALeafItsWayLeadsOffFrom()
		{
			Vector3 tip = new Vector3(0f, 0f, 2f);
			Assert.False(VillageLife.BrushesLeaf(new List<Vector3> { new Vector3(0.4f, 0f, 1.8f), new Vector3(3f, 0f, 1.8f) }, Vector3.zero, tip, 0.5f));
			Assert.False(VillageLife.BrushesLeaf(new List<Vector3> { new Vector3(0.4f, 0f, 1.8f) }, Vector3.zero, tip, 0.5f));
		}

		/// <summary>
		/// Checks that the spot out of a pair of gates' swing is clear of both open leaves on either side of the gateway, no
		/// farther out than it has to be, and that leaves reaching too far leave none
		/// </summary>
		/// <param name="side">1 or -1 for the side the leaves are open on</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(-1f)]
		public void FindsASpotOutOfBothLeavesSwing(float side)
		{
			Vector3 left = new Vector3(-2f, 0f, 0f);
			Vector3 right = new Vector3(2f, 0f, 0f);
			Vector3 outward = new Vector3(0f, 0f, side);
			List<(Vector3 Hinge, Vector3 Tip)> leaves = new List<(Vector3 Hinge, Vector3 Tip)> { (left, left + outward * 1.9f), (right, right + outward * 1.9f) };
			Assert.True(DoorGeometry.OutOfSwing(Vector3.zero, outward, leaves, 0.5f, out Vector3 spot));
			Assert.Equal(0f, spot.x, 3);
			Assert.InRange(spot.z * side, 1.4f, 1.7f);
			foreach ((Vector3 Hinge, Vector3 Tip) leaf in leaves)
			{
				Assert.False(DoorGeometry.InSwing(leaf.Hinge, leaf.Tip, Vector3.zero, spot, 0.5f));
			}
			List<(Vector3 Hinge, Vector3 Tip)> tooLong = new List<(Vector3 Hinge, Vector3 Tip)> { (left, left + outward * 6f) };
			Assert.False(DoorGeometry.OutOfSwing(Vector3.zero, outward, tooLong, 0.5f, out Vector3 _));
		}

		/// <summary>
		/// Checks that someone pressed against the back of a leaf stands at it however far out from the wall, and someone a
		/// step off doesn't
		/// </summary>
		/// <param name="x">How far behind the leaf they stand, in meters</param>
		/// <param name="z">How far out from the wall they stand, in meters</param>
		/// <param name="at">Whether they're at it</param>
		[Theory]
		[InlineData(-0.5f, 0.8f, true)]
		[InlineData(-0.5f, 1.4f, true)]
		[InlineData(-1f, 1.4f, false)]
		[InlineData(0f, 3f, false)]
		public void KnowsWhoStandsAtALeaf(float x, float z, bool at)
		{
			Assert.Equal(at, DoorGeometry.AtLeaf(Vector3.zero, new Vector3(0f, 0f, 1.9f), new Vector3(x, 0f, z), 0.5f));
		}

		/// <summary>
		/// Checks that a real village's pair of gates is in reach of vikings held up behind its open leaf, each farther
		/// from the gateway's middle than UnstickReach but near enough to be looked at, and out of reach without the leaf
		/// to go by or for someone off behind it
		/// </summary>
		/// <param name="x">Where they stand along x</param>
		/// <param name="z">Where they stand along z</param>
		/// <param name="inReach">Whether the gate is in reach by its leaf</param>
		[Theory]
		[InlineData(1168.4f, 2789.5f, true)]
		[InlineData(1168.3f, 2789.6f, true)]
		[InlineData(1168.4f, 2789.6f, true)]
		[InlineData(1167.9f, 2789.6f, false)]
		public void ReachesAGateFromBehindItsLeaf(float x, float z, bool inReach)
		{
			Vector3 middle = new Vector3(1171.05f, 97f, 2789.65f);
			List<(Vector3 Hinge, Vector3 Tip)> leaves = new List<(Vector3 Hinge, Vector3 Tip)> { (new Vector3(1169.58f, 98f, 2788.7f), new Vector3(1168.55f, 98f, 2790.3f)) };
			Vector3 stands = new Vector3(x, 96.8f, z);
			Assert.InRange(Utils.DistanceXZ(stands, middle), VikingDoors.UnstickReach + 0.1f, VikingDoors.UnstickLook);
			Assert.Equal(inReach, DoorGeometry.UnstickDistance(stands, middle, leaves, 0.5f) <= VikingDoors.UnstickReach);
			Assert.False(DoorGeometry.UnstickDistance(stands, middle, null, 0.5f) <= VikingDoors.UnstickReach);
		}

		/// <summary>
		/// Checks that a door within UnstickReach counts as far off as its doorway's middle, whether or not the viking
		/// stands at its leaf, so it comes before one in reach only by its leaf
		/// </summary>
		[Fact]
		public void MeasuresADoorInReachToItsMiddle()
		{
			List<(Vector3 Hinge, Vector3 Tip)> leaves = new List<(Vector3 Hinge, Vector3 Tip)> { (new Vector3(1.8f, 0f, 0f), new Vector3(1.8f, 0f, 1.9f)) };
			Assert.Equal(2.3f, DoorGeometry.UnstickDistance(new Vector3(2.3f, 0f, 0f), Vector3.zero, leaves, 0.5f), 3);
			Assert.Equal(2.3f, DoorGeometry.UnstickDistance(new Vector3(2.3f, 0f, 0f), Vector3.zero, null, 0.5f), 3);
		}

		/// <summary>
		/// Checks when a house gate's open leaf, hinged 0.69m to the side of its doorway and reaching 1.67m out, stands
		/// between someone and the point 1.2m out in front of the doorway - for one behind it, even level with its end, but
		/// not for one in front of the doorway, out past its end or on the doorway's other side
		/// </summary>
		/// <param name="x">How far to the hinge's side of the doorway's middle they stand, in meters</param>
		/// <param name="z">How far out they stand, in meters</param>
		/// <param name="between">Whether the leaf is between them</param>
		[Theory]
		[InlineData(1.22f, 1.93f, true)]
		[InlineData(1.3f, 0.8f, true)]
		[InlineData(1.29f, 1.52f, true)]
		[InlineData(0f, 2f, false)]
		[InlineData(0.69f, 2.92f, false)]
		[InlineData(1.2f, 3f, false)]
		[InlineData(-1.22f, 1.93f, false)]
		public void StandsBetweenTheDoorAndThoseBehindTheLeaf(float x, float z, bool between)
		{
			Assert.Equal(between, DoorGeometry.LeafBetween(new Vector3(0.69f, 5f, 0f), new Vector3(0.69f, 5.5f, 1.67f), 0.49f, new Vector3(x, 4f, z), new Vector3(0f, 5f, 1.2f)));
			Assert.Equal(between, DoorGeometry.LeafBetween(new Vector3(-0.69f, 5f, 0f), new Vector3(-0.69f, 5.5f, 1.67f), 0.49f, new Vector3(-x, 4f, z), new Vector3(0f, 5f, 1.2f)));
		}

		/// <summary>
		/// Checks when a forge house's double door has an open leaf, hinged 1.69m to the side of its doorway's middle and
		/// reaching 1.67m in, between two points - from where a viking was caught on it to the spot in front of the forge
		/// beyond it, and from that spot to the point before the doorway, but not from the spot past the leaf's end to the
		/// doorway
		/// </summary>
		/// <param name="fromX">How far to the hinge's side of the doorway's middle the way starts, in meters</param>
		/// <param name="fromZ">How far in it starts, in meters</param>
		/// <param name="toX">How far to the hinge's side it ends, in meters</param>
		/// <param name="toZ">How far in it ends, in meters</param>
		/// <param name="between">Whether the leaf is between them</param>
		[Theory]
		[InlineData(1.13f, 0.94f, 3.06f, 0.97f, true)]
		[InlineData(3.06f, 0.97f, 0f, 1.2f, true)]
		[InlineData(1.69f, 2.85f, 0f, 1.2f, false)]
		public void StandsAcrossTheWayPastADoubleDoor(float fromX, float fromZ, float toX, float toZ, bool between)
		{
			Vector3 from = new Vector3(fromX, 0f, fromZ);
			Vector3 to = new Vector3(toX, 0f, toZ);
			Assert.Equal(between, DoorGeometry.LeafBetween(new Vector3(1.69f, 1f, 0f), new Vector3(1.69f, 1f, 1.67f), 0.49f, from, to));
		}

		/// <summary>
		/// Checks how near a leaf comes to the way up a ladder along z, and where that puts it against a ladder a meter
		/// wide - beside it at its edge, over it, clear of it, across it, and past the way's end, at any height
		/// </summary>
		/// <param name="hingeX">How far to the side of the ladder's middle the leaf's hinge is, in meters</param>
		/// <param name="hingeZ">How far along the way its hinge is</param>
		/// <param name="tipX">How far to the side its free end is</param>
		/// <param name="tipZ">How far along the way its free end is</param>
		/// <param name="gap">How near it comes, in meters</param>
		/// <param name="place">Where that puts it</param>
		[Theory]
		[InlineData(0.5f, 2f, 0.5f, 0.3f, 0.5f, "along the ladder's edge")]
		[InlineData(-0.45f, 2f, -0.6f, 0.3f, 0.45f, "along the ladder's edge")]
		[InlineData(0.5f, 2f, 0.2f, 0.4f, 0.2f, "over the ladder")]
		[InlineData(1f, 2f, 1f, 0.3f, 1f, "clear of the ladder")]
		[InlineData(1f, 1f, -1f, 1f, 0f, "over the ladder")]
		[InlineData(0f, 4f, 0f, 6f, 1f, "clear of the ladder")]
		public void MeasuresALeafAgainstALadder(float hingeX, float hingeZ, float tipX, float tipZ, float gap, string place)
		{
			float found = DoorGeometry.LeafGap(new Vector3(hingeX, 5f, hingeZ), new Vector3(tipX, 6f, tipZ), new Vector3(0f, 1f, 0f), new Vector3(0f, 3f, 3f));
			Assert.Equal(gap, found, 3);
			Assert.Equal(place, DoorGeometry.LeafPlace(found, 0.5f));
		}

		/// <summary>
		/// Checks that the gap between a leaf and a single point is its distance from the leaf
		/// </summary>
		[Fact]
		public void MeasuresALeafAgainstAPoint()
		{
			Vector3 point = new Vector3(0.4f, 0f, 1f);
			Assert.Equal(0.4f, DoorGeometry.LeafGap(Vector3.zero, new Vector3(0f, 0f, 2f), point, point), 3);
		}

		/// <summary>
		/// Checks which way a leaf lies against the way up a ladder - back toward its foot, on past its head, or across it,
		/// as when it's shut
		/// </summary>
		[Fact]
		public void TellsWhichWayALeafSwung()
		{
			Vector3 hinge = new Vector3(0.5f, 1f, 2f);
			Assert.Equal(-1, DoorGeometry.SwungAlong(hinge, hinge + new Vector3(0.1f, 0f, -1.7f), Vector3.forward));
			Assert.Equal(1, DoorGeometry.SwungAlong(hinge, hinge + new Vector3(0.1f, 0f, 1.7f), Vector3.forward));
			Assert.Equal(0, DoorGeometry.SwungAlong(hinge, hinge + new Vector3(-1.7f, 0f, 0.1f), Vector3.forward));
		}

		/// <summary>
		/// Checks which ways pass where either leaf of a forge house's double door swings, hinged 1.69m to each side of
		/// its doorway's middle and 1.67m long - those between the open leaves and through the doorway do, and those
		/// farther into the room or off beside the door don't, whether the leaves stand open or shut
		/// </summary>
		/// <param name="fromX">How far to the side of the doorway's middle the way starts, in meters</param>
		/// <param name="fromZ">How far in it starts, in meters</param>
		/// <param name="toX">How far to the side it ends, in meters</param>
		/// <param name="toZ">How far in it ends, in meters</param>
		/// <param name="near">Whether a leaf swings there</param>
		[Theory]
		[InlineData(0.63f, 1.69f, 0.21f, 0.56f, true)]
		[InlineData(0.81f, -0.7f, 0.88f, 0.5f, true)]
		[InlineData(0.52f, 0.04f, 1.03f, 1.21f, true)]
		[InlineData(0.12f, 0.53f, 0.05f, -0.68f, true)]
		[InlineData(0.5f, 2.5f, -0.5f, 2.5f, false)]
		[InlineData(4f, 0.5f, 4f, 1.7f, false)]
		public void SwingsAcrossTheWaysAtADoubleDoor(float fromX, float fromZ, float toX, float toZ, bool near)
		{
			Vector3 from = new Vector3(fromX, 0f, fromZ);
			Vector3 to = new Vector3(toX, 0f, toZ);
			Vector3 right = new Vector3(1.69f, 1f, 0f);
			Vector3 left = new Vector3(-1.69f, 1f, 0f);
			bool open = DoorGeometry.NearSwing(right, new Vector3(1.69f, 1f, 1.67f), 0.4f, from, to) || DoorGeometry.NearSwing(left, new Vector3(-1.69f, 1f, 1.67f), 0.4f, from, to);
			bool shut = DoorGeometry.NearSwing(right, new Vector3(0.02f, 1f, 0f), 0.4f, from, to) || DoorGeometry.NearSwing(left, new Vector3(-0.02f, 1f, 0f), 0.4f, from, to);
			Assert.Equal(near, open);
			Assert.Equal(near, shut);
		}

		/// <summary>
		/// Checks that an open door's leaf stands on the side it's swung toward, and a shut door's on neither
		/// </summary>
		/// <param name="doorState">The door's state</param>
		/// <param name="side">The side looked at</param>
		/// <param name="onSide">Whether its leaf stands there</param>
		[Theory]
		[InlineData(1, 1, true)]
		[InlineData(1, -1, false)]
		[InlineData(-1, -1, true)]
		[InlineData(-1, 1, false)]
		[InlineData(0, 1, false)]
		[InlineData(0, -1, false)]
		public void StandsOnTheSideItsSwungToward(int doorState, int side, bool onSide)
		{
			Assert.Equal(onSide, DoorGeometry.LeafOnSide(doorState, side));
		}

		/// <summary>
		/// Checks that the stretch of path looked along goes on past a corner right by the viking and is cut off at its
		/// reach, measured across the ground
		/// </summary>
		[Fact]
		public void LooksPastTheNextCornerUpToItsReach()
		{
			List<Vector3> line = new List<Vector3> { Vector3.one };
			VillageLife.PathAhead(Vector3.zero, new List<Vector3> { new Vector3(1f, 5f, 0f), new Vector3(1f, 5f, 10f), new Vector3(9f, 5f, 10f) }, 4f, line);
			Assert.Equal(3, line.Count);
			Assert.Equal(Vector3.zero, line[0]);
			Assert.Equal(new Vector3(1f, 5f, 0f), line[1]);
			Assert.Equal(3f, line[2].z, 3);
		}

		/// <summary>
		/// Checks which paths of two corners run through a gateway 3.8 meters wide in the world's middle, walked from 6
		/// meters in front of it, within 12 meters along them - not one that ends short of it, crosses the wall beside
		/// it, passes over it or gets to it the long way
		/// </summary>
		/// <param name="x1">The first corner's place along the wall, in meters</param>
		/// <param name="z1">How far in front of the wall it is, in meters</param>
		/// <param name="x2">The second corner's place along the wall, in meters</param>
		/// <param name="z2">How far in front of the wall it is, in meters</param>
		/// <param name="height">How high both corners are above the gateway's floor, in meters</param>
		/// <param name="crosses">Whether the path runs through the gateway</param>
		[Theory]
		[InlineData(0f, 3f, 0f, -3f, 0f, true)]
		[InlineData(1.5f, 0.2f, 1.5f, -0.3f, 0f, true)]
		[InlineData(0f, 3f, 0f, 1f, 0f, false)]
		[InlineData(5f, 3f, 5f, -3f, 0f, false)]
		[InlineData(0f, 3f, 0f, -3f, 4f, false)]
		[InlineData(10f, 6f, 0f, -1f, 0f, false)]
		public void FindsPathsThroughAGateway(float x1, float z1, float x2, float z2, float height, bool crosses)
		{
			VikingDoors.DoorInfo gate = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f), HalfWidth = 1.9f };
			List<Vector3> path = new List<Vector3> { new Vector3(x1, height, z1), new Vector3(x2, height, z2) };
			Assert.Equal(crosses, DoorGeometry.PathCrosses(gate, new Vector3(0f, height, 6f), path, 12f));
		}

		/// <summary>
		/// Checks that a viking with no path isn't on its way through a gateway
		/// </summary>
		[Fact]
		public void FindsNoWayThroughWithoutAPath()
		{
			VikingDoors.DoorInfo gate = new VikingDoors.DoorInfo { Floor = Vector3.zero, Facing = new Vector3(0f, 0f, 1f) };
			Assert.False(DoorGeometry.PathCrosses(gate, new Vector3(0f, 0f, 6f), null, 12f));
			Assert.False(DoorGeometry.PathCrosses(gate, new Vector3(0f, 0f, 6f), new List<Vector3>(), 12f));
		}

		/// <summary>
		/// Checks which ways out through a gateway cross its open leaf, hinged at the gateway's side and reaching 1.9
		/// meters in from the wall - from behind the leaf or right past its free end, but not from the gateway's side of
		/// it or well past its end
		/// </summary>
		/// <param name="x">How far to the leaf's far side the viking stands, in meters</param>
		/// <param name="z">How far in from the wall it stands, in meters</param>
		/// <param name="crosses">Whether its way crosses the leaf</param>
		[Theory]
		[InlineData(1f, 1f, true)]
		[InlineData(0.6f, 2.4f, true)]
		[InlineData(-0.5f, 1.5f, false)]
		[InlineData(-0.5f, 2.7f, false)]
		[InlineData(0f, 3.15f, false)]
		public void FindsWaysOutAcrossALeaf(float x, float z, bool crosses)
		{
			List<Vector3> line = new List<Vector3> { new Vector3(x, 0f, z), new Vector3(-0.5f, 0f, 0f), new Vector3(3f, 0f, -20f) };
			Assert.Equal(crosses, VillageLife.CrossesLeaf(line, Vector3.zero, new Vector3(0f, 0f, 1.9f), 0.5f));
		}

		/// <summary>
		/// Checks that a leaf across a later stretch of the path is found, and that a path with no stretches crosses none
		/// </summary>
		[Fact]
		public void FindsALeafPastTheNextCorner()
		{
			Vector3 tip = new Vector3(0f, 0f, 1.9f);
			Assert.True(VillageLife.CrossesLeaf(new List<Vector3> { new Vector3(3f, 0f, 3f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) }, Vector3.zero, tip, 0.5f));
			Assert.False(VillageLife.CrossesLeaf(new List<Vector3> { new Vector3(1f, 0f, 1f) }, Vector3.zero, tip, 0.5f));
		}

		/// <summary>
		/// Checks that only a path found lately and ending near the enemy, its height left out, counts as leading to it
		/// </summary>
		[Fact]
		public void KnowsAPathToTheEnemy()
		{
			List<Vector3> path = new List<Vector3> { new Vector3(1f, 0f, 0f), new Vector3(20f, 0f, 0f) };
			Assert.True(VillageLife.LeadsTo(path, 0.5f, new Vector3(22f, 9f, 0f)));
			Assert.False(VillageLife.LeadsTo(path, 0.5f, new Vector3(24f, 0f, 0f)));
			Assert.False(VillageLife.LeadsTo(path, 0.5f, new Vector3(1f, 0f, 0f)));
			Assert.False(VillageLife.LeadsTo(path, 6f, new Vector3(20f, 0f, 0f)));
			Assert.False(VillageLife.LeadsTo(new List<Vector3>(), 0.5f, Vector3.zero));
			Assert.False(VillageLife.LeadsTo(null, 0.5f, Vector3.zero));
		}

		/// <summary>
		/// Checks that a path shorter than the reach is looked along to its end, and one with no corners not at all
		/// </summary>
		[Fact]
		public void LooksToTheEndOfAShortPath()
		{
			List<Vector3> line = new List<Vector3>();
			VillageLife.PathAhead(Vector3.zero, new List<Vector3> { new Vector3(1f, 0f, 0f) }, 4f, line);
			Assert.Equal(new List<Vector3> { Vector3.zero, new Vector3(1f, 0f, 0f) }, line);
			VillageLife.PathAhead(Vector3.zero, new List<Vector3>(), 4f, line);
			Assert.Single(line);
		}
	}
}
