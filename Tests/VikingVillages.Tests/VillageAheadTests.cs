using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which village a player is coming near is set up before they get there
	/// </summary>
	public class VillageAheadTests
	{
		/// <summary>
		/// The nearest farm is picked, whichever order they're in and however high they stand
		/// </summary>
		[Fact]
		public void PicksTheNearestFarm()
		{
			Vector3 near = new Vector3(200f, 300f, 0f);
			List<Vector3> farms = new List<Vector3> { new Vector3(0f, 30f, 350f), near, new Vector3(-390f, 30f, 0f) };
			Assert.True(VillageAhead.Nearest(Vector3.zero, VillageAhead.StartReach, farms, out Vector3 nearest));
			Assert.Equal(near, nearest);
		}

		/// <summary>
		/// A farm past the reach is left until the player comes nearer
		/// </summary>
		[Fact]
		public void LeavesFarmsPastTheReach()
		{
			List<Vector3> farms = new List<Vector3> { new Vector3(VillageAhead.StartReach + 1f, 30f, 0f) };
			Assert.False(VillageAhead.Nearest(Vector3.zero, VillageAhead.StartReach, farms, out Vector3 _));
			Assert.False(VillageAhead.Nearest(Vector3.zero, VillageAhead.StartReach, new List<Vector3>(), out Vector3 _));
		}

		/// <summary>
		/// A village just started on isn't dropped as the player moves about at the edge of the reach
		/// </summary>
		[Fact]
		public void KeepsAVillageFartherThanItStartsOne()
		{
			Assert.True(VillageAhead.KeepReach > VillageAhead.StartReach);
		}
	}
}
