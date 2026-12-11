using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a held-up viking counts as wedged, the spots around it it looks at stepping to and the one it picks
	/// </summary>
	public class SidestepsTests
	{
		/// <summary>
		/// Checks that a way leaving the navmesh right away, or within WedgeLeave, counts as wedged
		/// </summary>
		[Fact]
		public void WedgedWhenTheWayLeavesRightAway()
		{
			Assert.True(Sidesteps.Wedged(true, 0f));
			Assert.True(Sidesteps.Wedged(true, 0.1f));
			Assert.True(Sidesteps.Wedged(true, Sidesteps.WedgeLeave));
		}

		/// <summary>
		/// Checks that a way leaving the navmesh further on, or staying on it, doesn't count as wedged
		/// </summary>
		[Fact]
		public void NotWedgedFurtherOnOrOnTheNavmesh()
		{
			Assert.False(Sidesteps.Wedged(true, Sidesteps.WedgeLeave + 0.1f));
			Assert.False(Sidesteps.Wedged(true, 6.2f));
			Assert.False(Sidesteps.Wedged(false, 0f));
		}

		/// <summary>
		/// Checks that the ring holds Sides spots at each reach, nearest first, at the viking's height, starting toward +x
		/// </summary>
		[Fact]
		public void RingAtEachReach()
		{
			Vector3 from = new Vector3(-3778.4f, 39.2f, -2736f);
			List<Vector3> spots = Sidesteps.Ring(from);
			Assert.Equal(Sidesteps.Reaches.Length * Sidesteps.Sides, spots.Count);
			for (int i = 0; i < spots.Count; i++)
			{
				float reach = Sidesteps.Reaches[i / Sidesteps.Sides];
				Assert.Equal(reach, new Vector2(spots[i].x - from.x, spots[i].z - from.z).magnitude, 3);
				Assert.Equal(from.y, spots[i].y, 3);
			}
			Assert.Equal(from.x + Sidesteps.Reaches[0], spots[0].x, 3);
			Assert.Equal(from.z, spots[0].z, 3);
		}

		/// <summary>
		/// Checks that the spots at a reach are evenly spaced around the viking
		/// </summary>
		[Fact]
		public void RingEvenlySpaced()
		{
			List<Vector3> spots = Sidesteps.Ring(Vector3.zero);
			float reach = Sidesteps.Reaches[0];
			float gap = 2f * reach * Mathf.Sin(Mathf.PI / Sidesteps.Sides);
			for (int i = 0; i < Sidesteps.Sides; i++)
			{
				Vector3 next = spots[(i + 1) % Sidesteps.Sides];
				Assert.Equal(gap, Vector3.Distance(spots[i], next), 3);
			}
		}

		/// <summary>
		/// Checks that the clear spot nearest the path's next corner is picked
		/// </summary>
		[Fact]
		public void PicksTheSpotNearestTheCorner()
		{
			Vector3 from = new Vector3(14f, 1f, 11.6f);
			Vector3 corner = new Vector3(14.5f, 1f, 19.5f);
			List<Vector3> clear = new List<Vector3> { new Vector3(14f, 1f, 11.1f), new Vector3(14.5f, 1f, 12.2f), new Vector3(14.6f, 1f, 11.6f) };
			Assert.True(Sidesteps.Pick(from, corner, clear, out Vector3 step));
			Assert.Equal(14.5f, step.x, 3);
			Assert.Equal(12.2f, step.z, 3);
		}

		/// <summary>
		/// Checks that a spot within MinStep of the viking is passed over, even when it's nearest the corner
		/// </summary>
		[Fact]
		public void PassesOverSpotsTooNear()
		{
			Vector3 from = new Vector3(14f, 1f, 11.6f);
			Vector3 corner = new Vector3(14f, 1f, 19.5f);
			List<Vector3> clear = new List<Vector3> { new Vector3(14f, 1f, 11.7f), new Vector3(14.6f, 1f, 11.6f) };
			Assert.True(Sidesteps.Pick(from, corner, clear, out Vector3 step));
			Assert.Equal(14.6f, step.x, 3);
		}

		/// <summary>
		/// Checks that nothing is picked from no clear spots, or only ones too near, leaving the step where the viking
		/// stands
		/// </summary>
		[Fact]
		public void NothingToPick()
		{
			Vector3 from = new Vector3(14f, 1f, 11.6f);
			Vector3 corner = new Vector3(14f, 1f, 19.5f);
			Assert.False(Sidesteps.Pick(from, corner, new List<Vector3>(), out Vector3 step));
			Assert.Equal(from, step);
			Assert.False(Sidesteps.Pick(from, corner, new List<Vector3> { new Vector3(14.1f, 1f, 11.6f) }, out step));
			Assert.Equal(from, step);
		}
	}
}
