using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's Watch viking climbs toward its spot up on the walls - when its climbing path is searched
	/// again or kept (see VillageLife.ClimbPathKept), which corner it walks toward (see VillageLife.DropPassedCorners),
	/// and how its progress is measured (see VillageLife.WalkDistance)
	/// </summary>
	public class WatchClimbTests
	{
		/// <summary>
		/// Where the spot up top is in the tests
		/// </summary>
		private static readonly Vector3 Spot = new Vector3(10f, 5f, 10f);

		/// <summary>
		/// Checks that a path is fresh under a second after it was searched for the same spot, and not after that or
		/// once the spot moved a meter
		/// </summary>
		[Fact]
		public void KeepsAPathFreshForASecond()
		{
			Assert.True(VillageLife.ClimbPathFresh(10f, Spot, 10.5f, Spot));
			Assert.False(VillageLife.ClimbPathFresh(10f, Spot, 11f, Spot));
			Assert.False(VillageLife.ClimbPathFresh(10f, Spot, 10.5f, Spot + Vector3.right));
		}

		/// <summary>
		/// Checks that a viking on a ladder's rungs keeps a path that found a way to its spot however old it is, while
		/// one off the ladders, or with no way found, or climbing toward another spot, searches again once it's stale
		/// </summary>
		/// <param name="onLadder">Whether the viking stands on a ladder's rungs</param>
		/// <param name="found">Whether the path's search found a way</param>
		/// <param name="spotMove">How far the spot moved since the search, in meters</param>
		/// <param name="expected">Whether the path is kept</param>
		[Theory]
		[InlineData(true, true, 0f, true)]
		[InlineData(true, true, 0.5f, true)]
		[InlineData(true, true, 1f, false)]
		[InlineData(true, false, 0f, false)]
		[InlineData(false, true, 0f, false)]
		public void KeepsAStalePathOnlyOnALadder(bool onLadder, bool found, float spotMove, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbPathKept(10f, Spot, 30f, Spot + Vector3.right * spotMove, onLadder, found, true));
		}

		/// <summary>
		/// Checks that a viking off the ladders keeps the path it's following for 5 seconds, so it isn't turned back by a
		/// new search on stairs across a navmesh tile's edge, and searches again after a second when it doesn't follow the
		/// path, the path found no way or the spot moved a meter
		/// </summary>
		/// <param name="age">How long ago the path was searched for, in seconds</param>
		/// <param name="found">Whether its search found a way</param>
		/// <param name="follows">Whether the viking is following it</param>
		/// <param name="spotMove">How far the spot moved since the search, in meters</param>
		/// <param name="expected">Whether the path is kept</param>
		[Theory]
		[InlineData(1f, true, true, 0f, true)]
		[InlineData(4.9f, true, true, 0.5f, true)]
		[InlineData(5f, true, true, 0f, false)]
		[InlineData(1f, true, false, 0f, false)]
		[InlineData(1f, false, true, 0f, false)]
		[InlineData(1f, true, true, 1f, false)]
		public void KeepsAPathItFollows(float age, bool found, bool follows, float spotMove, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbPathKept(10f, Spot, 10f + age, Spot + Vector3.right * spotMove, false, found, follows));
		}

		/// <summary>
		/// Checks that a viking on a stair is on its path between the stair's ends and a step off either, and off it once
		/// it has fallen to the floor below or been pushed well to its side
		/// </summary>
		/// <param name="x">Where the viking stands along the stair, in meters from its foot</param>
		/// <param name="y">How far above the stair's foot it stands, in meters</param>
		/// <param name="z">How far to the stair's side it stands, in meters</param>
		/// <param name="expected">Whether it's off its path</param>
		[Theory]
		[InlineData(0f, 0f, 0f, false)]
		[InlineData(2f, 1f, 0.5f, false)]
		[InlineData(-1f, 0f, 0f, false)]
		[InlineData(4f, 0f, 0f, true)]
		[InlineData(2f, 1f, 1.6f, true)]
		[InlineData(-1.6f, 0f, 0f, true)]
		public void TellsWhenItsOffItsPath(float x, float y, float z, bool expected)
		{
			Assert.Equal(expected, VillageLife.OffClimbPath(new Vector3(x, y, z), Vector3.zero, new Vector3(4f, 2f, 0f)));
		}

		/// <summary>
		/// Checks that a stretch of no length, as where a path was searched from right by its first corner, is measured
		/// from that point
		/// </summary>
		[Fact]
		public void MeasuresAStretchOfNoLength()
		{
			Assert.False(VillageLife.OffClimbPath(Vector3.right, Vector3.zero, Vector3.zero));
			Assert.True(VillageLife.OffClimbPath(Vector3.right * 2f, Vector3.zero, Vector3.zero));
		}

		/// <summary>
		/// Checks that a fresh path is kept on or off a ladder, found or not
		/// </summary>
		[Fact]
		public void KeepsAFreshPath()
		{
			Assert.True(VillageLife.ClimbPathKept(10f, Spot, 10.5f, Spot, false, false, false));
			Assert.True(VillageLife.ClimbPathKept(10f, Spot, 10.5f, Spot, true, true, false));
		}

		/// <summary>
		/// Checks that a walk after a climb finds a new path when its AI's was found before the climb ended and at least a
		/// second ago - and not once it has searched since, within a second of the last search, or for a viking that
		/// hasn't climbed
		/// </summary>
		/// <param name="foundAt">When the AI last searched for its path</param>
		/// <param name="climbedAt">When the viking last climbed</param>
		/// <param name="expected">Whether a new path is found</param>
		[Theory]
		[InlineData(7f, 9.9f, true)]
		[InlineData(9f, 9.9f, true)]
		[InlineData(9.5f, 9.9f, false)]
		[InlineData(8f, 7f, false)]
		[InlineData(0f, -1f, false)]
		public void FindsANewPathOnceAfterAClimb(float foundAt, float climbedAt, bool expected)
		{
			Assert.Equal(expected, VillageLife.PathFromBeforeClimb(foundAt, climbedAt, 10f));
		}

		/// <summary>
		/// Checks that the first corner a viking isn't within reach of yet is found, seen from above, and none when it's
		/// within reach of them all
		/// </summary>
		[Fact]
		public void FindsTheFirstCornerPast()
		{
			List<Vector3> corners = new List<Vector3> { Vector3.zero, new Vector3(0.3f, 2f, 0f), new Vector3(2f, 2f, 0f) };
			Assert.Equal(2, VillageLife.FirstCornerPast(corners, Vector3.zero, 0.5f));
			Assert.Equal(-1, VillageLife.FirstCornerPast(new List<Vector3> { Vector3.zero, new Vector3(0.2f, 3f, 0.2f) }, Vector3.zero, 0.5f));
		}

		/// <summary>
		/// Checks that a viking that walked on from the corner it searched its path from walks toward the next corner
		/// rather than turning back to that one, as the corners it passed are dropped
		/// </summary>
		[Fact]
		public void NeverTurnsBackToACornerPassed()
		{
			List<Vector3> corners = new List<Vector3> { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(4f, 2f, 0f) };
			Assert.True(VillageLife.DropPassedCorners(corners, Vector3.zero, 0.5f));
			Assert.Equal(new Vector3(2f, 0f, 0f), corners[0]);
			Vector3 walkedOn = new Vector3(0.8f, 0f, 0f);
			Assert.True(VillageLife.DropPassedCorners(corners, walkedOn, 0.5f));
			Assert.Equal(new Vector3(2f, 0f, 0f), corners[0]);
			Assert.True(VillageLife.DropPassedCorners(corners, new Vector3(1.8f, 0f, 0f), 0.5f));
			Assert.Equal(new Vector3(4f, 2f, 0f), corners[0]);
			Assert.Single(corners);
		}

		/// <summary>
		/// Checks that a viking within reach of every corner has none to walk toward, and its path is left as it was
		/// for the log
		/// </summary>
		[Fact]
		public void LeavesThePathWhenEveryCornerIsReached()
		{
			List<Vector3> corners = new List<Vector3> { Vector3.zero, new Vector3(0.2f, 3f, 0f) };
			Assert.False(VillageLife.DropPassedCorners(corners, Vector3.zero, 0.5f));
			Assert.Equal(2, corners.Count);
		}

		/// <summary>
		/// Checks that a viking climbs toward a spot well above it within 6 meters of it seen from above, and walks to one
		/// further off or only 2 meters above it
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters</param>
		/// <param name="across">How far it is seen from above, in meters</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(4.5f, 0f, true)]
		[InlineData(4.5f, 6f, true)]
		[InlineData(4.5f, 6.1f, false)]
		[InlineData(2f, 1f, false)]
		[InlineData(2.1f, 1f, true)]
		public void ClimbsNearBelowASpot(float above, float across, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsToward(above, across, false, false));
		}

		/// <summary>
		/// Checks that a viking climbing toward a spot lately keeps on climbing as its path to the stairs leads it out
		/// past 6 meters, up to 10, so it doesn't flip between climbing and walking at the edge, but not once it's no
		/// longer below the spot
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters</param>
		/// <param name="across">How far it is seen from above, in meters</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(4.5f, 6.1f, true)]
		[InlineData(4.5f, 10f, true)]
		[InlineData(4.5f, 10.1f, false)]
		[InlineData(1.5f, 3f, false)]
		public void KeepsClimbingPastTheEdgeWhileClimbingLately(float above, float across, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsToward(above, across, true, false));
		}

		/// <summary>
		/// Checks that a viking climbing toward a spot lately keeps on climbing while it's on a ladder's rungs, however
		/// near below the spot it is, as on a tower's stepladders that rise to within 2 meters of its top before they
		/// end, but walks once it's off them, and that being on the rungs without climbing there lately doesn't start a
		/// climb
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters</param>
		/// <param name="lately">Whether it has been climbing toward the spot lately</param>
		/// <param name="onRungs">Whether it stands on a ladder's rungs</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(1.5f, true, true, true)]
		[InlineData(0.5f, true, true, true)]
		[InlineData(1.5f, true, false, false)]
		[InlineData(1.5f, false, true, false)]
		[InlineData(2.5f, false, true, true)]
		public void KeepsClimbingOnALaddersRungs(float above, bool lately, bool onRungs, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsToward(above, 1.5f, lately, onRungs));
		}

		/// <summary>
		/// Checks that a viking standing under a spot within its walk's reach, more than a meter below it, climbs on
		/// toward it rather than taking itself as there - as on a tower's landing under its top - keeping on climbing out
		/// to 10 meters while it has been climbing there lately, but not when it's within a meter of the spot's height or
		/// out of reach without climbing lately
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters</param>
		/// <param name="across">How far it is seen from above, in meters</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="lately">Whether it has been climbing toward the spot lately</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(2f, 0.8f, 0.5f, false, true)]
		[InlineData(1.1f, 1f, 0.5f, false, true)]
		[InlineData(1.5f, 1.4f, 1.5f, false, true)]
		[InlineData(1f, 0.5f, 0.5f, false, false)]
		[InlineData(0.5f, 0.5f, 0.5f, true, false)]
		[InlineData(1.5f, 1.2f, 0.5f, false, false)]
		[InlineData(1.5f, 4f, 0.5f, true, true)]
		[InlineData(1.5f, 10.1f, 0.5f, true, false)]
		public void ClimbsOnFromUnderASpot(float above, float across, float reach, bool lately, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsFromUnder(above, across, reach, 1f, lately));
		}

		/// <summary>
		/// Checks that a viking standing over a spot within its walk's reach, like on the stairs over a chest's spot
		/// downstairs, follows its path on down rather than taking itself as there, keeping on along it out to 10 meters
		/// while it has been climbing there lately, but not when it's within a meter of the spot's height
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters - below it when less than 0</param>
		/// <param name="across">How far it is seen from above, in meters</param>
		/// <param name="lately">Whether it has been climbing toward the spot lately</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(-2.8f, 0.9f, false, true)]
		[InlineData(-4.1f, 1f, false, true)]
		[InlineData(-0.9f, 0.9f, false, false)]
		[InlineData(-2.8f, 1.2f, false, false)]
		[InlineData(-2.8f, 6f, true, true)]
		public void ClimbsOnDownFromOverASpot(float above, float across, bool lately, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsFromUnder(above, across, 1f, 1f, lately));
		}

		/// <summary>
		/// Checks that a walk asking for a wider height band, as a chest's spot does for the height a viking uses the
		/// chest from, takes a viking within that band of the spot as there, below or above it, and climbs on past it
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters - below it when less than 0</param>
		/// <param name="expected">Whether the viking climbs</param>
		[Theory]
		[InlineData(1.2f, false)]
		[InlineData(-1.2f, false)]
		[InlineData(1.6f, true)]
		[InlineData(-1.6f, true)]
		public void ClimbsOnlyPastTheWalksHeightBand(float above, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsFromUnder(above, 0.9f, 1f, 1.5f, false));
		}

		/// <summary>
		/// Checks that a viking climbing toward a spot climbs on past a meter of its height, up or down, until it's on the
		/// spot's floor, but walks once it's there, within its walk's reach, past 10 meters, out of corners to climb to or
		/// walking already
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters - below it when less than 0</param>
		/// <param name="across">How far it is seen from above, in meters</param>
		/// <param name="climbing">Whether the viking's last step was a climb toward the spot</param>
		/// <param name="cornerLeft">Whether its path has a corner to go</param>
		/// <param name="expected">Whether the viking climbs on</param>
		[Theory]
		[InlineData(0.99f, 8.7f, true, true, true)]
		[InlineData(0.4f, 8.7f, true, true, true)]
		[InlineData(-0.9f, 4f, true, true, true)]
		[InlineData(0.2f, 8.7f, true, true, false)]
		[InlineData(0f, 8.7f, true, true, false)]
		[InlineData(0.9f, 1.5f, true, true, false)]
		[InlineData(0.9f, 10.1f, true, true, false)]
		[InlineData(0.9f, 8.7f, true, false, false)]
		[InlineData(0.9f, 8.7f, false, true, false)]
		public void ClimbsOnToTheSpotsFloor(float above, float across, bool climbing, bool cornerLeft, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsOnToFloor(above, across, 1.5f, 1f, climbing, cornerLeft));
		}

		/// <summary>
		/// Checks that each way a Watch viking's walk up ends is counted under its own why, a walk given up on a
		/// ladder's rungs apart from one up on the walls, and one upstairs in the city inside them apart from both
		/// </summary>
		[Fact]
		public void NamesWhyTheWatchKeepsBelow()
		{
			Assert.Equal("no way up found", VillageLife.UpEndName(VillageLife.UpEnd.NoPath, false, true, false));
			Assert.Equal("climb got stuck", VillageLife.UpEndName(VillageLife.UpEnd.ClimbStuck, false, true, false));
			Assert.Equal("walk given up up on the walls", VillageLife.UpEndName(VillageLife.UpEnd.WalkGivenUp, true, true, false));
			Assert.Equal("walk given up upstairs", VillageLife.UpEndName(VillageLife.UpEnd.WalkGivenUp, true, false, false));
			Assert.Equal("walk given up on a ladder up", VillageLife.UpEndName(VillageLife.UpEnd.WalkGivenUp, false, true, true));
			Assert.Equal("walk given up on the way", VillageLife.UpEndName(VillageLife.UpEnd.WalkGivenUp, false, true, false));
		}

		/// <summary>
		/// Checks that a walk's progress is measured across the ground, and a climb's in 3D, so the height it gains
		/// toward a spot right above it counts
		/// </summary>
		[Fact]
		public void MeasuresAClimbIn3D()
		{
			Vector3 from = new Vector3(0f, 0f, 0f);
			Vector3 above = new Vector3(0f, 3f, 4f);
			Assert.Equal(4f, VillageLife.WalkDistance(from, above, false), 4);
			Assert.Equal(5f, VillageLife.WalkDistance(from, above, true), 4);
		}
	}
}
