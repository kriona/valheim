using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for how a living viking moves around an enemy to get at its weak spot
	/// </summary>
	public class WeakSpotRulesTests
	{
		/// <summary>
		/// Checks that a viking in front of an enemy that stands still circles around behind it in a few steps, never
		/// nearer the enemy than it circles
		/// </summary>
		/// <param name="x">How far to the enemy's right the viking starts, in meters</param>
		/// <param name="z">How far ahead of the enemy it starts, in meters</param>
		[Theory]
		[InlineData(0.1f, 6f)]
		[InlineData(-0.1f, 6f)]
		[InlineData(5f, 0f)]
		[InlineData(-5f, 2f)]
		public void CirclesToTheWeakSpot(float x, float z)
		{
			Vector3 middle = new Vector3(100f, 30f, -50f);
			Vector3 at = middle + new Vector3(x, 0f, z);
			int steps = 0;
			while (Mathf.Abs(WeakSpotRules.Around(Vector3.back, at - middle)) > WeakSpotRules.SideAngle)
			{
				at = WeakSpotRules.CircleSpot(middle, Vector3.back, at, 4f);
				Assert.Equal(4f, Vector3.Distance(middle, at), 2);
				// It keeps to the side it started on
				Assert.True((at.x - middle.x) * x >= -0.001f);
				steps++;
				Assert.True(steps <= 4);
			}
			Assert.True(steps > 0);
		}

		/// <summary>
		/// Checks that a viking already on the weak spot's side is sent no farther around than the weak spot
		/// </summary>
		[Fact]
		public void DoesNotCirclePastTheWeakSpot()
		{
			Vector3 spot = WeakSpotRules.CircleSpot(Vector3.zero, Vector3.back, new Vector3(1f, 0f, -5f), 4f);
			Assert.True(Vector3.Distance(new Vector3(0f, 0f, -4f), spot) < 0.001f);
		}

		/// <summary>
		/// Checks which weak spots a swing goes high enough for
		/// </summary>
		/// <param name="rise">How far the bottom of the weak spot is above the highest the swing starts</param>
		/// <param name="tiltMost">How far up the weapon swings, in degrees</param>
		/// <param name="arcUp">How far up its arc goes past that, in degrees</param>
		/// <param name="expected">Whether it reaches</param>
		[Theory]
		[InlineData(-1.3f, 0f, 0f, true)]
		[InlineData(0.4f, 0f, 0f, true)]
		[InlineData(1f, 0f, 0f, false)]
		[InlineData(1f, 30f, 0f, true)]
		[InlineData(2f, 0f, 45f, true)]
		[InlineData(4f, 90f, 90f, false)]
		public void ReachesOnlyAsHighAsTheSwingGoes(float rise, float tiltMost, float arcUp, bool expected)
		{
			Assert.Equal(expected, WeakSpotRules.ReachesUp(rise, 2.4f, 0.5f, tiltMost, arcUp));
		}

		/// <summary>
		/// Checks that an archer walks only while there's time left to turn back for its next shot, and never with one ready
		/// </summary>
		/// <param name="since">How long ago its last shot was, in seconds</param>
		/// <param name="expected">Whether it walks</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(1.5f, true)]
		[InlineData(2f, false)]
		[InlineData(2.5f, false)]
		[InlineData(100f, false)]
		public void WalksOnlyBetweenShots(float since, bool expected)
		{
			Assert.Equal(expected, WeakSpotRules.TimeToWalk(since, 2.5f));
		}

		/// <summary>
		/// Checks that an archer tries spots as far from the enemy as it stands, the nearest first, and none a long walk away
		/// </summary>
		/// <param name="distance">How far it stands from the enemy, in meters</param>
		/// <param name="expected">How many spots it tries</param>
		[Theory]
		[InlineData(18f, 8)]
		[InlineData(6f, 8)]
		[InlineData(2f, 4)]
		[InlineData(0f, 0)]
		public void TriesOnlySpotsNearIt(float distance, int expected)
		{
			Vector3 target = new Vector3(10f, 5f, 10f);
			Vector3 from = target + new Vector3(0f, 1f, distance);
			List<Vector3> spots = WeakSpotRules.ShotSpots(from, target);
			Assert.Equal(expected, spots.Count);
			float last = 0f;
			foreach (Vector3 spot in spots)
			{
				float walk = Vector3.Distance(from, spot);
				Assert.True(walk >= last - 0.001f && walk <= WeakSpotRules.ShotSpotFarthest);
				Assert.Equal(distance, Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(target.x, target.z)), 2);
				Assert.Equal(from.y, spot.y);
				last = walk;
			}
		}
	}
}
