using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules an archer weighs a shot by - how a tried arrow flies, which arrows it tries, its chance of
	/// hitting, and the spots it tries for a clear shot
	/// </summary>
	public class ShotRulesTests
	{
		/// <summary>
		/// Checks that an arrow with no gravity or drag flies straight at its speed
		/// </summary>
		[Fact]
		public void ArrowFliesStraightWithNoGravity()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = new Vector3(0f, 0f, 50f);
			ShotRules.Step(ref position, ref velocity, 0f, 0f, 0.1f);
			Assert.Equal(5f, position.z, 4);
			Assert.Equal(0f, position.y, 4);
			Assert.Equal(50f, velocity.z, 4);
		}

		/// <summary>
		/// Checks that gravity pulls an arrow down and drag slows it, the way the game moves one
		/// </summary>
		[Fact]
		public void GravityPullsDownAndDragSlows()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = new Vector3(0f, 0f, 50f);
			ShotRules.Step(ref position, ref velocity, 10f, 0f, 0.1f);
			Assert.Equal(-1f, velocity.y, 4);
			Assert.True(position.y < 0f);
			Vector3 dragged = new Vector3(0f, 0f, 50f);
			Vector3 at = Vector3.zero;
			ShotRules.Step(ref at, ref dragged, 0f, 0.001f, 0.1f);
			Assert.True(dragged.z < 50f);
		}

		/// <summary>
		/// Checks that turning a direction about the up axis keeps it level and of the same length
		/// </summary>
		[Fact]
		public void TurnKeepsLengthAndLevel()
		{
			Vector3 turned = ShotRules.Turn(Vector3.forward, Vector3.up, 90f);
			Assert.Equal(1f, turned.magnitude, 4);
			Assert.Equal(0f, turned.y, 4);
			Assert.Equal(1f, Mathf.Abs(turned.x), 4);
		}

		/// <summary>
		/// Checks that a launch angle tips a level shot up and leaves it alone at 0
		/// </summary>
		[Fact]
		public void LaunchAngleTipsTheShotUp()
		{
			Assert.Equal(Vector3.forward, ShotRules.Launch(Vector3.forward, 0f));
			Vector3 tipped = ShotRules.Launch(Vector3.forward, 10f);
			Assert.True(Mathf.Abs(tipped.y) > 0.1f);
			Assert.Equal(1f, tipped.magnitude, 4);
		}

		/// <summary>
		/// Checks that an archer tries the arrow straight where it aims first, and four more across a bow's spread, or
		/// only the one with none
		/// </summary>
		[Fact]
		public void TriesAcrossTheSpread()
		{
			List<Vector3> tries = ShotRules.Tries(Vector3.forward, 5f);
			Assert.Equal(5, tries.Count);
			Assert.Equal(Vector3.forward, tries[0]);
			float expected = 5f * ShotRules.SpreadShare;
			for (int i = 1; i < tries.Count; i++)
			{
				Assert.Equal(expected, Vector3.Angle(Vector3.forward, tries[i]), 1);
			}
			Assert.True(tries[3].y > 0f != tries[4].y > 0f);
			Assert.Single(ShotRules.Tries(Vector3.forward, 0f));
		}

		/// <summary>
		/// Checks the chance of a shot hitting and that it's worth shooting only from MinChance up
		/// </summary>
		[Fact]
		public void WorthShootingFromEnoughHits()
		{
			Assert.Equal(0f, ShotRules.Chance(0, 0));
			Assert.Equal(0.6f, ShotRules.Chance(3, 5), 4);
			Assert.True(ShotRules.WorthShooting(ShotRules.Chance(3, 5)));
			Assert.False(ShotRules.WorthShooting(ShotRules.Chance(2, 5)));
			Assert.False(ShotRules.WorthShooting(0f));
		}

		/// <summary>
		/// Checks that an arrow has flown past its target only once it's past it and a little more
		/// </summary>
		[Fact]
		public void FlownPastOnlyBeyondTheTarget()
		{
			Assert.False(ShotRules.FlownPast(10f, 10f, 0.5f));
			Assert.True(ShotRules.FlownPast(10f + 0.5f + ShotRules.PastTarget + 0.01f, 10f, 0.5f));
		}

		/// <summary>
		/// Checks that the spots tried for a clear shot are on rings around the archer, nearest first, each within the
		/// range it shoots from, and the first on each ring off to the side of the line to the target
		/// </summary>
		[Fact]
		public void SpotsAreNearestFirstAndInRange()
		{
			Vector3 from = Vector3.zero;
			Vector3 target = new Vector3(0f, 0f, 12f);
			List<Vector3> spots = ShotRules.Spots(from, target, 4f, 18f);
			Assert.NotEmpty(spots);
			float last = 0f;
			foreach (Vector3 spot in spots)
			{
				float fromArcher = spot.magnitude;
				Assert.True(fromArcher >= last - 0.001f);
				last = fromArcher;
				float toTarget = Vector3.Distance(spot, target);
				Assert.InRange(toTarget, 4f, 18f);
			}
			Assert.Equal(ShotRules.SpotRingStep, spots[0].magnitude, 3);
			Assert.Equal(0f, spots[0].z, 3);
		}

		/// <summary>
		/// Checks that spots too near the target are left out, so an archer never steps in close to shoot
		/// </summary>
		[Fact]
		public void SpotsLeaveOutTooNear()
		{
			Vector3 target = new Vector3(0f, 0f, 5f);
			foreach (Vector3 spot in ShotRules.Spots(Vector3.zero, target, 4f, 18f))
			{
				Assert.True(Vector3.Distance(spot, target) >= 4f);
			}
		}

		/// <summary>
		/// Checks that an archer beside livestock it slaughters has a spot one ring off to step back to, and that its arrow
		/// starts outside the animal from there - with the sizes of the game's deer and lox, whose radius the game counts
		/// as their collider's times the length of their scale, and its bows, whose arrows start 1m ahead
		/// </summary>
		/// <param name="collider">The radius of the animal's collider, in meters</param>
		/// <param name="standing">How far from the animal the archer stands, in meters</param>
		[Theory]
		[InlineData(0.8f, 1.3f)]
		[InlineData(1.5f, 2f)]
		[InlineData(1.5f, 2.4f)]
		public void StepsBackFromLivestock(float collider, float standing)
		{
			const float ahead = 1f;
			float nearest = ShotRules.NearestToLivestock(collider * Vector3.one.magnitude, ahead);
			Assert.True(standing - ahead < collider);
			Assert.True(nearest - ahead > collider);
			Vector3 target = new Vector3(0f, 0f, standing);
			List<Vector3> spots = ShotRules.Spots(Vector3.zero, target, nearest, 18f);
			Assert.NotEmpty(spots);
			Assert.Equal(ShotRules.SpotRingStep, spots[0].magnitude, 3);
			Assert.True(Vector3.Distance(spots[0], target) >= nearest);
		}

		/// <summary>
		/// Checks that an archer keeping clear of a monster only shoots from nearer it than it stands when the monster is
		/// shut away from the spot
		/// </summary>
		/// <param name="spotDistance">How far the spot is from the monster</param>
		/// <param name="standing">How far the archer stands from the monster</param>
		/// <param name="shutAway">Whether the monster has no way to the spot</param>
		/// <param name="expected">Whether the archer may shoot from the spot</param>
		[Theory]
		[InlineData(20f, 17f, false, true)]
		[InlineData(17f, 17f, false, true)]
		[InlineData(8f, 17f, false, false)]
		[InlineData(8f, 17f, true, true)]
		[InlineData(20f, 17f, true, true)]
		public void SpotsNearerOnlyWhenShutAway(float spotDistance, float standing, bool shutAway, bool expected)
		{
			Assert.Equal(expected, ShotRules.SpotKeepsClear(spotDistance, standing, shutAway));
		}
	}
}
