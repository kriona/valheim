using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where someone getting up from a chair tries to stand, and which floor they can stand on
	/// </summary>
	public class ChairStandTests
	{
		/// <summary>
		/// Checks that the spots are beside the seat, right then left, nearer first, and behind it last - never in front,
		/// where the table is
		/// </summary>
		[Fact]
		public void SpotsAreBesideThenBehind()
		{
			Vector3 seat = new Vector3(10f, 2f, 5f);
			List<Vector3> spots = ChairStand.Spots(seat, Vector3.right, Vector3.forward);
			Assert.Equal(5, spots.Count);
			Assert.True(spots[0].x > seat.x && spots[0].z == seat.z);
			Assert.True(spots[1].x < seat.x && spots[1].z == seat.z);
			Assert.True(spots[2].x > spots[0].x);
			Assert.True(spots[3].x < spots[1].x);
			Assert.True(spots[4].z < seat.z && spots[4].x == seat.x);
			foreach (Vector3 spot in spots)
			{
				Assert.True(spot.z <= seat.z);
				Assert.Equal(seat.y, spot.y);
			}
		}

		/// <summary>
		/// Checks that a player heads where their movement keys take them with the camera turned as it is, and the way the
		/// camera faces with no key held
		/// </summary>
		[Fact]
		public void HeadingFollowsTheKeysAndTheCamera()
		{
			// A quarter turn to the right
			Quaternion lookRight = new Quaternion(0f, Mathf.Sqrt(0.5f), 0f, Mathf.Sqrt(0.5f));
			AssertNear(Vector3.forward, ChairStand.Heading(Quaternion.identity, Vector3.zero));
			AssertNear(Vector3.right, ChairStand.Heading(Quaternion.identity, Vector3.right));
			AssertNear(Vector3.right, ChairStand.Heading(lookRight, Vector3.zero));
			AssertNear(Vector3.right, ChairStand.Heading(lookRight, Vector3.forward * 0.4f));
			AssertNear(Vector3.back, ChairStand.Heading(lookRight, Vector3.right));
		}

		/// <summary>
		/// Checks that a player heading forward tries in front of the seat first, then beside it, and behind it only after
		/// every nearer side
		/// </summary>
		[Fact]
		public void HeadingForwardTriesTheFrontFirst()
		{
			Vector3 seat = new Vector3(10f, 2f, 5f);
			List<Vector3> spots = ChairStand.SpotsToward(seat, Vector3.right, Vector3.forward, Vector3.forward);
			Assert.Equal(7, spots.Count);
			AssertNear(seat + Vector3.forward * 0.9f, spots[0]);
			AssertNear(seat + Vector3.forward * 0.9f, spots[1]);
			AssertNear(seat + Vector3.right * 0.9f, spots[2]);
			AssertNear(seat + Vector3.left * 0.9f, spots[3]);
			AssertNear(seat + Vector3.back * 0.9f, spots[4]);
		}

		/// <summary>
		/// Checks that a player heading to one side tries both spots on that side, the farther past the next seat of a
		/// bench, before any other, and the opposite side's farther spot last
		/// </summary>
		[Fact]
		public void HeadingToOneSideTriesAllOfItFirst()
		{
			Vector3 seat = new Vector3(10f, 2f, 5f);
			List<Vector3> spots = ChairStand.SpotsToward(seat, Vector3.right, Vector3.forward, Vector3.left);
			AssertNear(seat + Vector3.left * 0.9f, spots[0]);
			AssertNear(seat + Vector3.left * 0.9f, spots[1]);
			AssertNear(seat + Vector3.left * 1.75f, spots[2]);
			AssertNear(seat + Vector3.right * 1.75f, spots[6]);
		}

		/// <summary>
		/// Checks that a player heading between the front and the left tries that very way first, and the left before the
		/// right with no room in front
		/// </summary>
		[Fact]
		public void HeadingBetweenSidesPrefersTheNearerOne()
		{
			Vector3 seat = new Vector3(10f, 2f, 5f);
			Vector3 heading = new Vector3(-0.5f, 0f, 1f).normalized;
			List<Vector3> spots = ChairStand.SpotsToward(seat, Vector3.right, Vector3.forward, heading);
			AssertNear(seat + heading * 0.9f, spots[0]);
			AssertNear(seat + Vector3.forward * 0.9f, spots[1]);
			AssertNear(seat + Vector3.left * 0.9f, spots[2]);
			AssertNear(seat + Vector3.right * 0.9f, spots[3]);
		}

		/// <summary>
		/// Checks that two points are in the same place, but for rounding
		/// </summary>
		/// <param name="expected">Where it should be</param>
		/// <param name="actual">Where it is</param>
		private static void AssertNear(Vector3 expected, Vector3 actual)
		{
			Assert.True((expected - actual).magnitude < 0.001f, "Expected " + expected + " but was " + actual);
		}

		/// <summary>
		/// Checks that a floor about level with where the sitter is held can be stood on - every seat holds its sitter at
		/// their feet, a chair's a tenth of a meter above its floor and a bench's level with it - but not the next seat of
		/// a bench, half a meter up, nor ground off a drop
		/// </summary>
		[Fact]
		public void OnlyAFloorLevelWithTheFeetFits()
		{
			Assert.True(ChairStand.FloorFits(1f, 1f));
			Assert.True(ChairStand.FloorFits(1.1f, 1f));
			Assert.True(ChairStand.FloorFits(1f, 1.2f));
			Assert.True(ChairStand.FloorFits(1f, 0.2f));
			Assert.False(ChairStand.FloorFits(1f, 1.45f));
			Assert.False(ChairStand.FloorFits(1f, 2f));
			Assert.False(ChairStand.FloorFits(1f, -0.5f));
		}
	}
}
