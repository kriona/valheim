using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which parts of a village's rings show - those outside its other zones
	/// </summary>
	public class OutlineArcsTests
	{
		/// <summary>
		/// Makes a zone
		/// </summary>
		/// <param name="x">Its middle's x</param>
		/// <param name="z">Its middle's z</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <returns>The zone</returns>
		private static Village.Zone Zone(float x, float z, float radius)
		{
			return(new Village.Zone { Center = new Vector3(x, 30f, z), Radius = radius });
		}

		/// <summary>
		/// Adds up how far around a circle its arcs go
		/// </summary>
		/// <param name="arcs">The arcs</param>
		/// <returns>The angle, in radians</returns>
		private static float Total(List<OutlineArcs.Arc> arcs)
		{
			float total = 0f;
			foreach (OutlineArcs.Arc arc in arcs)
			{
				total += arc.Length;
			}
			return(total);
		}

		/// <summary>
		/// Checks that a zone's whole circle shows when no other zone reaches it - alone, apart from another, just
		/// touching one, or around a smaller one
		/// </summary>
		/// <param name="x">The other zone's x</param>
		/// <param name="radius">The other zone's radius, in meters</param>
		[Theory]
		[InlineData(100f, 8f)]
		[InlineData(18f, 8f)]
		[InlineData(0f, 5f)]
		[InlineData(3f, 5f)]
		[InlineData(3f, 0.1f)]
		public void WholeCircleShowsWhenNothingReachesIt(float x, float radius)
		{
			Assert.Equal(OutlineArcs.Turn, Total(OutlineArcs.Outside(new List<Village.Zone> { Zone(0f, 0f, 10f) }, 0, 0f)), 4);
			List<Village.Zone> zones = new List<Village.Zone> { Zone(0f, 0f, 10f), Zone(x, 0f, radius) };
			OutlineArcs.Arc arc = Assert.Single(OutlineArcs.Outside(zones, 0, 0.25f));
			Assert.Equal(OutlineArcs.Turn, arc.Length, 4);
		}

		/// <summary>
		/// Checks that two equal circles a radius apart each lose the third of their circle that faces the other
		/// </summary>
		[Fact]
		public void OverlappingCirclesLoseWhatFacesTheOther()
		{
			List<Village.Zone> zones = new List<Village.Zone> { Zone(0f, 0f, 10f), Zone(10f, 0f, 10f) };
			List<OutlineArcs.Arc> arcs = OutlineArcs.Outside(zones, 0, 0f);
			Assert.Equal(OutlineArcs.Turn * 2f / 3f, Total(arcs), 3);
			// The other circle is toward x, a quarter turn around, and covers a sixth of a turn either side of that
			Assert.False(OutlineArcs.Contains(arcs, OutlineArcs.Turn / 4f, 0f));
			Assert.False(OutlineArcs.Contains(arcs, OutlineArcs.Turn * (1f / 4f + 0.16f), 0f));
			Assert.True(OutlineArcs.Contains(arcs, OutlineArcs.Turn * (1f / 4f + 0.17f), 0f));
			Assert.True(OutlineArcs.Contains(arcs, OutlineArcs.Turn * 3f / 4f, 0f));
		}

		/// <summary>
		/// Checks that nothing shows of a zone wholly inside one larger zone, or covered only by several together
		/// </summary>
		[Fact]
		public void NothingShowsOfACoveredZone()
		{
			Assert.Empty(OutlineArcs.Outside(new List<Village.Zone> { Zone(0f, 0f, 20f), Zone(5f, 5f, 4f) }, 1, 0.25f));
			List<Village.Zone> zones = new List<Village.Zone> { Zone(0f, 0f, 5f), Zone(6f, 0f, 9f), Zone(-6f, 0f, 9f) };
			Assert.Empty(OutlineArcs.Outside(zones, 0, 0.25f));
			zones.RemoveAt(2);
			Assert.NotEmpty(OutlineArcs.Outside(zones, 0, 0.25f));
		}

		/// <summary>
		/// Checks that both circles of the same zone twice show whole, each within the margin of the other
		/// </summary>
		[Fact]
		public void SameCircleTwiceShows()
		{
			List<Village.Zone> zones = new List<Village.Zone> { Zone(3f, 4f, 8f), Zone(3f, 4f, 8f) };
			Assert.Equal(OutlineArcs.Turn, Total(OutlineArcs.Outside(zones, 0, 0.25f)), 4);
			Assert.Equal(OutlineArcs.Turn, Total(OutlineArcs.Outside(zones, 1, 0.25f)), 4);
		}

		/// <summary>
		/// Checks the arcs either side of the whole turn - one covered across it, and one showing across it
		/// </summary>
		[Fact]
		public void ArcsWrapPastTheWholeTurn()
		{
			// Toward z, at angle 0
			List<OutlineArcs.Arc> covered = OutlineArcs.Outside(new List<Village.Zone> { Zone(0f, 0f, 10f), Zone(0f, 10f, 10f) }, 0, 0f);
			Assert.Equal(OutlineArcs.Turn * 2f / 3f, Assert.Single(covered).Length, 3);
			foreach (float angle in new[] { 0f, 0.5f, -0.5f, OutlineArcs.Turn, OutlineArcs.Turn * 5f - 0.5f })
			{
				Assert.False(OutlineArcs.Contains(covered, angle, 0f));
			}
			// Away from z, half a turn around
			List<OutlineArcs.Arc> shown = OutlineArcs.Outside(new List<Village.Zone> { Zone(0f, 0f, 10f), Zone(0f, -10f, 10f) }, 0, 0f);
			Assert.Equal(OutlineArcs.Turn * 2f / 3f, Total(shown), 3);
			foreach (float angle in new[] { 0f, 0.5f, -0.5f, OutlineArcs.Turn, OutlineArcs.Turn * 5f - 0.5f })
			{
				Assert.True(OutlineArcs.Contains(shown, angle, 0f));
			}
			Assert.False(OutlineArcs.Contains(shown, OutlineArcs.Turn / 2f, 0f));
		}

		/// <summary>
		/// Checks that points around many overlapping zones show just where they're no more than the margin inside any
		/// other zone
		/// </summary>
		[Fact]
		public void ArcsMatchThePointsOutsideEveryOtherZone()
		{
			const float margin = 0.25f;
			System.Random random = new System.Random(7);
			List<Village.Zone> zones = new List<Village.Zone>();
			for (int i = 0; i < 40; i++)
			{
				zones.Add(Zone((float)random.NextDouble() * 80f - 40f, (float)random.NextDouble() * 80f - 40f, 4f + (float)random.NextDouble() * 12f));
			}
			int shown = 0;
			int hidden = 0;
			for (int own = 0; own < zones.Count; own++)
			{
				List<OutlineArcs.Arc> arcs = OutlineArcs.Outside(zones, own, margin);
				for (float angle = 0f; angle < OutlineArcs.Turn; angle += 0.05f)
				{
					Vector3 point = zones[own].Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * zones[own].Radius;
					float outside = float.MaxValue;
					for (int i = 0; i < zones.Count; i++)
					{
						if (i != own)
						{
							outside = Mathf.Min(outside, Village.FlatDistance(point, zones[i].Center) - (zones[i].Radius - margin));
						}
					}
					// Right at a crossing, rounding can put a point on either side
					if (Mathf.Abs(outside) < 0.001f)
					{
						continue;
					}
					Assert.Equal(outside > 0f, OutlineArcs.Contains(arcs, angle, 0f));
					shown += ((outside > 0f) ? 1 : 0);
					hidden += ((outside > 0f) ? 0 : 1);
				}
			}
			Assert.True(shown > 100 && hidden > 100);
		}

		/// <summary>
		/// Checks that slack widens an arc at both its ends, across the whole turn too
		/// </summary>
		[Fact]
		public void SlackWidensBothEnds()
		{
			List<OutlineArcs.Arc> arcs = new List<OutlineArcs.Arc> { new OutlineArcs.Arc { Start = 0.1f, Length = 1f } };
			Assert.False(OutlineArcs.Contains(arcs, 0f, 0f));
			Assert.True(OutlineArcs.Contains(arcs, 0f, 0.2f));
			Assert.True(OutlineArcs.Contains(arcs, -0.05f, 0.2f));
			Assert.False(OutlineArcs.Contains(arcs, -0.15f, 0.2f));
			Assert.False(OutlineArcs.Contains(arcs, 1.2f, 0f));
			Assert.True(OutlineArcs.Contains(arcs, 1.2f, 0.2f));
			Assert.False(OutlineArcs.Contains(arcs, 1.4f, 0.2f));
		}

		/// <summary>
		/// Checks that lists of zones are the same only with exactly the same zones
		/// </summary>
		[Fact]
		public void SameZonesNeedsEveryZoneAlike()
		{
			List<Village.Zone> zones = new List<Village.Zone> { Zone(0f, 0f, 10f), Zone(5f, 0f, 4f) };
			Assert.True(OutlineArcs.SameZones(zones, new List<Village.Zone>(zones)));
			Assert.False(OutlineArcs.SameZones(zones, new List<Village.Zone> { zones[0] }));
			Assert.False(OutlineArcs.SameZones(zones, new List<Village.Zone> { zones[0], Zone(5f, 0f, 4.1f) }));
			Assert.False(OutlineArcs.SameZones(zones, new List<Village.Zone> { zones[0], Zone(5f, 0.1f, 4f) }));
		}
	}
}
