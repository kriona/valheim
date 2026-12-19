using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests of how a viking in a fight walks around the open leaf of a wall gate between it and its enemy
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
	}
}
