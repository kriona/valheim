using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the barrier over a city's moat (see CityMoat) - where the moat is, which bank a creature over it is put
	/// back on, and the strips it's built into the navmesh as
	/// </summary>
	public class CityMoatTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with a gate in the middle of its north side, and the
		/// moat from 4 to 8.5 meters out from it
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f) };
		private const float From = 4f;
		private const float To = 8.5f;
		private static readonly CityLayout.Box Near = Line.Grow(From);
		private static readonly CityLayout.Box Far = Line.Grow(To);

		/// <summary>
		/// Checks that the moat runs between its banks all around, corners too, apart from the gate's drawbridge
		/// </summary>
		[Theory]
		[InlineData(10f, 46f, true)]
		[InlineData(10f, 43f, false)]
		[InlineData(10f, 49f, false)]
		[InlineData(1f, 46f, false)]
		[InlineData(3f, 46f, true)]
		[InlineData(0f, -46f, true)]
		[InlineData(55f, 46f, true)]
		[InlineData(0f, 0f, false)]
		public void FindsTheMoat(float x, float z, bool inMoat)
		{
			Assert.Equal(inMoat, CityMoat.InMoat(Line, Gates, Near, Far, new Vector2(x, z)));
		}

		/// <summary>
		/// Checks that under the gate's drawbridge the barrier reaches only up to the city's ground - so one on the
		/// lowered deck passes and one stepping off a bank beneath a raised one is put back - while elsewhere it reaches
		/// over the moat at every height
		/// </summary>
		[Fact]
		public void BarsUnderTheBridgeOnlyBelowTheGround()
		{
			Vector2 underBridge = new Vector2(1f, 46f);
			Assert.True(CityMoat.InMoat(Line, Gates, Near, Far, underBridge, -0.1f));
			Assert.True(CityMoat.InMoat(Line, Gates, Near, Far, underBridge, -3f));
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, underBridge, 0f));
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, underBridge, 0.3f));
			Vector2 beside = new Vector2(10f, 46f);
			Assert.True(CityMoat.InMoat(Line, Gates, Near, Far, beside, 0.3f));
			Assert.True(CityMoat.InMoat(Line, Gates, Near, Far, beside, -3f));
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, new Vector2(1f, 43f), -0.5f));
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, new Vector2(1f, 49f), -0.5f));
		}

		/// <summary>
		/// Checks that what lies down in the moat, under the drawbridge too, counts as down in it, while what lies on a
		/// bank, past the far bank, on the lowered deck at the city's height or on a bank's lip doesn't
		/// </summary>
		[Theory]
		[InlineData(10f, 46f, -3f, true)]
		[InlineData(10f, 46f, -8f, true)]
		[InlineData(1f, 46f, -7.5f, true)]
		[InlineData(-55f, 0f, -8f, true)]
		[InlineData(10f, 43f, -8f, false)]
		[InlineData(10f, 49f, -8f, false)]
		[InlineData(1f, 46f, 0f, false)]
		[InlineData(1f, 46f, 0.3f, false)]
		[InlineData(10f, 46f, -0.5f, false)]
		[InlineData(0f, 0f, -8f, false)]
		public void FindsWhatLiesDownInTheMoat(float x, float z, float rise, bool down)
		{
			Assert.Equal(down, CityMoat.DownIn(Near, Line, To, new Vector2(x, z), rise));
		}

		/// <summary>
		/// Checks that loot on the heightmap's last cell past the plan's far bank, open ground level with the moat's floor
		/// where the world lies low, isn't down in the moat
		/// </summary>
		[Fact]
		public void LeavesLootOnTheFarCellOutOfTheMoat()
		{
			Vector2 origin = new Vector2(3357.35f, -425.8f);
			CityLayout.Box far = CityMoat.GroundFar(Far, origin);
			// North of the city, 0.2m past the plan's far bank at -377.3 in the world, inside the heightmap's at -377
			Vector2 past = new Vector2(0f, -377.1f - origin.y);
			Assert.True(far.Contains(past));
			Assert.False(CityMoat.DownIn(Near, Line, To, past, -8f));
			Assert.True(CityMoat.DownIn(Near, Line, To, new Vector2(0f, -377.5f - origin.y), -8f));
		}

		/// <summary>
		/// Checks that a creature over the moat goes back to the nearer bank, a little onto it
		/// </summary>
		[Fact]
		public void PutsBackOnTheNearerBank()
		{
			Vector2 near = CityMoat.BankOf(Near, Far, new Vector2(10f, 45f), 0.05f);
			Assert.Equal(10f, near.x, 3);
			Assert.Equal(43.95f, near.y, 3);
			Vector2 far = CityMoat.BankOf(Near, Far, new Vector2(10f, 48f), 0.05f);
			Assert.Equal(10f, far.x, 3);
			Assert.Equal(48.55f, far.y, 3);
			Vector2 west = CityMoat.BankOf(Near, Far, new Vector2(-55f, 0f), 0.05f);
			Assert.Equal(-53.95f, west.x, 3);
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, west));
		}

		/// <summary>
		/// Checks that a dying viking's things are dropped on the nearer bank, 2 meters in from its edge, when it died over
		/// the moat or within 2 meters of either bank's edge, at the corners too, and where it died when it's clear of
		/// the moat
		/// </summary>
		[Theory]
		[InlineData(10f, 30f, 10f, 30f)]
		[InlineData(10f, 60f, 10f, 60f)]
		[InlineData(10f, 42f, 10f, 42f)]
		[InlineData(10f, 50.5f, 10f, 50.5f)]
		[InlineData(10f, 43f, 10f, 42f)]
		[InlineData(10f, 49.5f, 10f, 50.5f)]
		[InlineData(10f, 45f, 10f, 42f)]
		[InlineData(10f, 47.5f, 10f, 50.5f)]
		[InlineData(-55f, 0f, -52f, 0f)]
		[InlineData(54f, 44f, 52f, 42f)]
		[InlineData(58f, 47f, 60.5f, 47f)]
		public void DropsOffTheLip(float x, float z, float droppedX, float droppedZ)
		{
			Vector2 dropped = CityMoat.OffLip(Near, Far, new Vector2(x, z), CityMoat.LipClear);
			Assert.Equal(droppedX, dropped.x, 3);
			Assert.Equal(droppedZ, dropped.y, 3);
			Assert.True(CityMoat.LipClear - CityPlan.MoatFenceOut >= 0.5f);
		}

		/// <summary>
		/// Checks that a creature down at the moat's floor is put out past its far side - straight out across the side
		/// nearest it, wherever it is in the moat, under the drawbridge too, and FloorLanding past it, clear of a farm's
		/// fence along it
		/// </summary>
		[Theory]
		[InlineData(10f, 43f, 0)]
		[InlineData(10f, 48f, 0)]
		[InlineData(0f, 46f, 0)]
		[InlineData(-55f, 0f, 3)]
		[InlineData(53f, -20f, 1)]
		[InlineData(30f, -45f, 2)]
		public void LiftsOutPastTheFarSide(float x, float z, int side)
		{
			CityLayout.Box landing = Line.Grow(To + CityMoat.FloorLanding);
			Vector2 point = new Vector2(x, z);
			Vector2 outside = CityMoat.OutAcross(landing, point, 0f);
			Vector2 outward = CityLayout.Sides[side];
			Vector2 axis = CityWalls.AxisOf(side);
			Assert.Equal(CityLayout.Reach(Line, side) + To + CityMoat.FloorLanding, Vector2.Dot(outside, outward), 3);
			Assert.Equal(Vector2.Dot(point, axis), Vector2.Dot(outside, axis), 3);
			Assert.True(CityMoat.FloorLanding - CityPlan.MoatFenceOut >= 0.75f);
			Assert.True(CityMoat.FloorLanding < CityFarms.StartPastMoat);
		}

		/// <summary>
		/// Checks that with the city's coordinates starting between heightmap points, the banks move to where the
		/// heightmap's ground starts to drop - the near bank in to its outermost whole meter on the flat ground, the far
		/// bank out to its last whole meter before the moat
		/// </summary>
		[Fact]
		public void MovesTheBanksToTheHeightmap()
		{
			Vector2 origin = new Vector2(3357.35f, -425.8f);
			CityLayout.Box near = CityMoat.GroundNear(Near, origin);
			CityLayout.Box far = CityMoat.GroundFar(Far, origin);
			// The plan's near bank on the west is at 3303.35 in the world and its far bank at 3298.85
			Assert.Equal(3304f, near.Min.x + origin.x, 3);
			Assert.Equal(3298f, far.Min.x + origin.x, 3);
			// East: near bank at 3411.35 and far bank at 3415.85
			Assert.Equal(3411f, near.Max.x + origin.x, 3);
			Assert.Equal(3416f, far.Max.x + origin.x, 3);
			// North: near bank at -381.8 and far bank at -377.3
			Assert.Equal(-382f, near.Max.y + origin.y, 3);
			Assert.Equal(-377f, far.Max.y + origin.y, 3);
			// South: near bank at -469.8 and far bank at -474.3
			Assert.Equal(-469f, near.Min.y + origin.y, 3);
			Assert.Equal(-475f, far.Min.y + origin.y, 3);
		}

		/// <summary>
		/// Checks that a bank whose edge falls right on a heightmap point, which rounding could put on either side of
		/// it, leaves the barrier the wider cell - the far bank's ground drops a meter before the point, the moat's own,
		/// and the near bank keeps the barrier a meter in from it
		/// </summary>
		[Fact]
		public void TakesAnEdgeOnAPointAsTheMoats()
		{
			CityLayout.Box near = CityMoat.GroundNear(Near, Vector2.zero);
			CityLayout.Box far = CityMoat.GroundFar(Far, new Vector2(0.5f, 0f));
			Assert.Equal(-53f, near.Min.x, 3);
			Assert.Equal(53f, near.Max.x, 3);
			Assert.Equal(-59.5f, far.Min.x, 3);
			Assert.Equal(59.5f, far.Max.x, 3);
		}

		/// <summary>
		/// Checks that the slope of the moat's side, between the plan's bank and the heightmap's, is in the moat for the
		/// barrier, and that one put back from it lands on the bank's flat top
		/// </summary>
		[Fact]
		public void BarsTheSlopeOfASide()
		{
			Vector2 origin = new Vector2(3357.35f, -425.8f);
			CityLayout.Box near = CityMoat.GroundNear(Near, origin);
			CityLayout.Box far = CityMoat.GroundFar(Far, origin);
			// On the far bank's slope west of the city, 0.5m out from its last whole meter in the world
			Vector2 slope = new Vector2(3298.5f - origin.x, 0f);
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, slope));
			Assert.True(CityMoat.InMoat(Line, Gates, near, far, slope));
			Vector2 back = CityMoat.BankOf(near, far, slope, 0.05f);
			Assert.Equal(3297.95f, back.x + origin.x, 3);
			Assert.False(CityMoat.InMoat(Line, Gates, near, far, back));
			// On the near bank's slope, between its last whole meter and the plan's bank
			Vector2 inner = new Vector2(3303.6f - origin.x, 0f);
			Assert.False(CityMoat.InMoat(Line, Gates, Near, Far, inner));
			Assert.True(CityMoat.InMoat(Line, Gates, near, far, inner));
			Assert.Equal(3304.05f, CityMoat.BankOf(near, far, inner, 0.05f).x + origin.x, 3);
		}

		/// <summary>
		/// Checks that only the moat between the plan's banks counts as its floor, under the drawbridge too - not the
		/// ground past its far bank that the heightmap's far bank takes in, where paths around a corner of the moat run
		/// on ground level with its floor
		/// </summary>
		[Theory]
		[InlineData(10f, 46f, true)]
		[InlineData(0f, 46f, true)]
		[InlineData(-58.4f, 0f, true)]
		[InlineData(55f, 48.4f, true)]
		[InlineData(55f, 48.9f, false)]
		[InlineData(58.9f, 30f, false)]
		[InlineData(10f, 43.9f, false)]
		[InlineData(0f, 0f, false)]
		public void FindsTheFloorBetweenThePlansBanks(float x, float z, bool onFloor)
		{
			Assert.Equal(onFloor, CityMoat.OnFloor(Line, From, To, new Vector2(x, z)));
		}

		/// <summary>
		/// Checks that a point on the heightmap's last cell past the plan's far bank, which the barrier takes in, isn't
		/// on the moat's floor
		/// </summary>
		[Fact]
		public void LeavesTheFarCellOffTheFloor()
		{
			Vector2 origin = new Vector2(3357.35f, -425.8f);
			CityLayout.Box far = CityMoat.GroundFar(Far, origin);
			// North of the city, 0.2m past the plan's far bank at -377.3 in the world, inside the heightmap's at -377
			Vector2 past = new Vector2(0f, -377.1f - origin.y);
			Assert.True(far.Contains(past));
			Assert.False(CityMoat.OnFloor(Line, From, To, past));
		}

		/// <summary>
		/// Checks that the gate stands on the north side and a point off the line on none
		/// </summary>
		[Fact]
		public void FindsAGatesSide()
		{
			Assert.Equal(0, CityMoat.SideOf(Line, Gates[0]));
			Assert.Equal(2, CityMoat.SideOf(Line, new Vector2(10f, -40f)));
			Assert.Equal(-1, CityMoat.SideOf(Line, new Vector2(0f, 0f)));
		}

		/// <summary>
		/// Checks that the navmesh strips cover just the moat - a strip on each side, the north one broken at the
		/// drawbridge
		/// </summary>
		[Fact]
		public void StripsCoverTheMoat()
		{
			List<CityLayout.Box> strips = CityMoat.Strips(Line, Gates, From, To);
			Assert.Equal(5, strips.Count);
			for (float x = -60.13f; x < 60f; x += 0.7f)
			{
				for (float z = -50.13f; z < 50f; z += 0.7f)
				{
					Vector2 point = new Vector2(x, z);
					bool covered = strips.Exists((CityLayout.Box strip) => strip.Contains(point));
					Assert.Equal(CityMoat.InMoat(Line, Gates, Near, Far, point), covered);
				}
			}
		}
	}
}
