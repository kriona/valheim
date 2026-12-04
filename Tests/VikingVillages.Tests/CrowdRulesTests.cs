using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the people of a village squeeze past each other - when they're crowded or stuck, how they're kept out
	/// of each other's cores and eased apart, and when two of them fit through a doorway
	/// </summary>
	public class CrowdRulesTests
	{
		/// <summary>
		/// A body's radius, about a viking's or a player's, in meters
		/// </summary>
		private const float Radius = 0.45f;

		/// <summary>
		/// Checks that someone is crowded from CrowdCount others near them
		/// </summary>
		[Fact]
		public void CrowdedFromEnoughOthers()
		{
			Assert.False(CrowdRules.Crowded(CrowdRules.CrowdCount - 1));
			Assert.True(CrowdRules.Crowded(CrowdRules.CrowdCount));
		}

		/// <summary>
		/// Checks that only someone trying to walk who barely moved is stuck
		/// </summary>
		[Fact]
		public void StuckOnlyWhenWalkingAndNotMoving()
		{
			Assert.True(CrowdRules.Stuck(0.05f, true));
			Assert.False(CrowdRules.Stuck(0.5f, true));
			Assert.False(CrowdRules.Stuck(0f, false));
		}

		/// <summary>
		/// Checks that another body is in the way only when it touches and is ahead
		/// </summary>
		[Fact]
		public void InTheWayWhenTouchingAhead()
		{
			float bodySum = Radius * 2f;
			Assert.True(CrowdRules.InTheWay(new Vector3(0f, 0f, bodySum), Vector3.forward, bodySum));
			Assert.False(CrowdRules.InTheWay(new Vector3(0f, 0f, -bodySum), Vector3.forward, bodySum));
			Assert.False(CrowdRules.InTheWay(new Vector3(0f, 0f, bodySum + 1f), Vector3.forward, bodySum));
			Assert.False(CrowdRules.InTheWay(new Vector3(0f, 0f, bodySum), Vector3.zero, bodySum));
		}

		/// <summary>
		/// Checks that someone inside another's core is moved out of it, away from them, by their share of the way, and
		/// not at all once they're out of it
		/// </summary>
		[Fact]
		public void CorePushesOutAway()
		{
			float coreSum = CrowdRules.Core(Radius) * 2f;
			float dt = 0.02f;
			Vector3 inside = new Vector3(coreSum * 0.9f, 0f, 0f);
			Vector3 whole = CrowdRules.CorePush(inside, coreSum, 1f, dt);
			Vector3 half = CrowdRules.CorePush(inside, coreSum, 0.5f, dt);
			Assert.True(whole.x > 0f);
			Assert.Equal(whole.x / 2f, half.x, 4);
			Assert.Equal(Vector3.zero, CrowdRules.CorePush(new Vector3(coreSum, 0f, 0f), coreSum, 1f, dt));
			Assert.True(CrowdRules.CorePush(new Vector3(0.0001f, 0f, 0f) * 0.1f, coreSum, 1f, dt).magnitude <= CrowdRules.MaxPush + 0.0001f);
			Assert.True(CrowdRules.CorePush(Vector3.zero, coreSum, 1f, dt).magnitude > 0f);
		}

		/// <summary>
		/// Checks that two who passed into each other are eased apart faster the deeper in they are, and not once they're
		/// apart
		/// </summary>
		[Fact]
		public void EasedApartFasterTheDeeperIn()
		{
			float bodySum = Radius * 2f;
			float coreSum = CrowdRules.Core(Radius) * 2f;
			Vector3 shallow = CrowdRules.Ease(new Vector3(bodySum - 0.05f, 0f, 0f), bodySum, coreSum, 1f);
			Vector3 deep = CrowdRules.Ease(new Vector3(coreSum, 0f, 0f), bodySum, coreSum, 1f);
			Assert.True(shallow.x > 0f);
			Assert.True(deep.x > shallow.x);
			Assert.Equal(CrowdRules.EaseSpeed, deep.x, 4);
			Assert.Equal(Vector3.zero, CrowdRules.Ease(new Vector3(bodySum, 0f, 0f), bodySum, coreSum, 1f));
		}

		/// <summary>
		/// Checks that two bodies bump into each other again only once they're about apart
		/// </summary>
		[Fact]
		public void BumpAgainOnlyOnceApart()
		{
			float bodySum = Radius * 2f;
			Assert.False(CrowdRules.ApartEnough(bodySum * 0.7f, bodySum));
			Assert.True(CrowdRules.ApartEnough(bodySum, bodySum));
		}

		/// <summary>
		/// Checks that two vikings keeping right through a doorway wide enough to keep right through, opposite ways, are
		/// far enough apart for their cores to pass, so both fit through at once
		/// </summary>
		[Fact]
		public void TwoFitThroughADoorway()
		{
			float apart = Mathf.Abs(DoorGeometry.KeepRightLane(1, VikingDoors.ClearReach, Radius) - DoorGeometry.KeepRightLane(-1, VikingDoors.ClearReach, Radius));
			Assert.True(apart >= CrowdRules.Core(Radius) * 2f);
			Assert.True(apart + Radius * 2f <= VikingDoors.DoorwayHalfWidth * 2f);
		}

		/// <summary>
		/// Checks that a pair's key is the same whichever comes first, and differs between pairs
		/// </summary>
		[Fact]
		public void PairKeyIsTheSameEitherWay()
		{
			Assert.Equal(CrowdPassing.PairKey(5, -9), CrowdPassing.PairKey(-9, 5));
			Assert.NotEqual(CrowdPassing.PairKey(5, 9), CrowdPassing.PairKey(5, 10));
		}
	}
}
