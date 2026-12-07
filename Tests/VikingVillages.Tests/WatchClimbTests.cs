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
			Assert.Equal(expected, VillageLife.ClimbPathKept(10f, Spot, 30f, Spot + Vector3.right * spotMove, onLadder, found));
		}

		/// <summary>
		/// Checks that a fresh path is kept on or off a ladder, found or not
		/// </summary>
		[Fact]
		public void KeepsAFreshPath()
		{
			Assert.True(VillageLife.ClimbPathKept(10f, Spot, 10.5f, Spot, false, false));
			Assert.True(VillageLife.ClimbPathKept(10f, Spot, 10.5f, Spot, true, true));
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
