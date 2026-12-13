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

		/// <summary>
		/// Checks that a viking pressed head-on into a chair back's corner, as Plains-17's Ormhild the Red was, slides
		/// across it to the side its way on lies, its body's width and SlideClear out from the corner
		/// </summary>
		[Fact]
		public void SlidesAcrossACornerHeadOn()
		{
			Vector3 contact = new Vector3(10.63f, 1f, 12.62f);
			Vector3 from = new Vector3(10.63f, 1f, 13.11f);
			Vector3 wayOn = new Vector3(9.5f, 1f, 11f);
			Assert.True(Sidesteps.SlideAround(from, contact, wayOn, 0.49f, out Vector3 spot));
			Assert.Equal(10.63f - Sidesteps.SlideStep, spot.x, 3);
			Assert.Equal(12.62f + 0.49f + Sidesteps.SlideClear, spot.z, 3);
			Assert.Equal(from.y, spot.y, 3);
		}

		/// <summary>
		/// Checks that the mirrored corner, as Snorri's was, slides the other way
		/// </summary>
		[Fact]
		public void SlidesTheOtherWayForTheMirroredCorner()
		{
			Vector3 contact = new Vector3(13.5f, 1f, 12.57f);
			Vector3 from = new Vector3(13.5f, 1f, 13.06f);
			Vector3 wayOn = new Vector3(14.5f, 1f, 11f);
			Assert.True(Sidesteps.SlideAround(from, contact, wayOn, 0.49f, out Vector3 spot));
			Assert.Equal(13.5f + Sidesteps.SlideStep, spot.x, 3);
		}

		/// <summary>
		/// Checks that a viking standing nearer what it's pressed against than its body is wide slides to a spot a body's
		/// width and SlideClear out from it, and none nearer
		/// </summary>
		[Fact]
		public void KeepsClearOfWhatItsPressedAgainst()
		{
			Vector3 contact = new Vector3(0f, 0f, 0f);
			Vector3 from = new Vector3(0.3f, 0f, 0f);
			Vector3 wayOn = new Vector3(2f, 0f, 3f);
			Assert.True(Sidesteps.SlideAround(from, contact, wayOn, 0.49f, out Vector3 spot));
			Assert.Equal(0.49f + Sidesteps.SlideClear, spot.x, 3);
			Assert.Equal(Sidesteps.SlideStep, spot.z, 3);
			Assert.True(new Vector2(spot.x - contact.x, spot.z - contact.z).magnitude > 0.49f);
		}

		/// <summary>
		/// Checks that a viking pressed against a wall's flat side slides along it, keeping the same way out from it
		/// </summary>
		[Fact]
		public void SlidesAlongAFlatSide()
		{
			Vector3 contact = new Vector3(0f, 2f, 5f);
			Vector3 from = new Vector3(0.5f, 2f, 5f);
			Vector3 wayOn = new Vector3(0.5f, 2f, 1f);
			Assert.True(Sidesteps.SlideAround(from, contact, wayOn, 0.49f, out Vector3 spot));
			Assert.Equal(0.49f + Sidesteps.SlideClear, spot.x, 3);
			Assert.Equal(5f - Sidesteps.SlideStep, spot.z, 3);
		}

		/// <summary>
		/// Checks that a viking standing right at the contact, seen from above, gets no spot, which is left where it stands
		/// </summary>
		[Fact]
		public void NoSlideStandingAtTheContact()
		{
			Vector3 from = new Vector3(4f, 1f, 4f);
			Assert.False(Sidesteps.SlideAround(from, new Vector3(4f, 1.4f, 4f), new Vector3(6f, 1f, 4f), 0.49f, out Vector3 spot));
			Assert.Equal(from, spot);
		}

		/// <summary>
		/// Checks that the way on is the first point past the next corner at least SlideLook from the contact, passing
		/// over the corner itself even when it's that far
		/// </summary>
		[Fact]
		public void WayOnIsTheFirstPointFarEnough()
		{
			Vector3 contact = new Vector3(0f, 0f, 0f);
			List<Vector3> path = new List<Vector3> { new Vector3(3f, 0f, 0f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-1f, 0f, -1.5f), new Vector3(-1f, 0f, -6f) };
			Vector3 wayOn = Sidesteps.WayOn(path, contact, new Vector3(0f, 0f, -9f));
			Assert.Equal(path[2], wayOn);
		}

		/// <summary>
		/// Checks that the way on falls back to the path's last point when none is far enough, and to where the viking is
		/// going when its path ends at the corner
		/// </summary>
		[Fact]
		public void WayOnFallsBackToThePathsEndOrTheTarget()
		{
			Vector3 contact = new Vector3(0f, 0f, 0f);
			Vector3 target = new Vector3(0f, 0f, -9f);
			List<Vector3> path = new List<Vector3> { new Vector3(0.2f, 0f, 0.4f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, -0.8f) };
			Assert.Equal(path[2], Sidesteps.WayOn(path, contact, target));
			Assert.Equal(target, Sidesteps.WayOn(new List<Vector3> { path[0] }, contact, target));
		}
	}
}
