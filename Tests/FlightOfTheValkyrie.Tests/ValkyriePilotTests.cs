using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests how a valkyrie flies when code flies her toward a destination, and how she climbs over what's in her way
	/// however she's flown
	/// </summary>
	public class ValkyriePilotTests
	{
		[Fact]
		public void SheKeepsToHerCruisingHeight()
		{
			Assert.Equal(1f, ValkyrieMotion.CruiseVertical(2f));
			Assert.Equal(-1f, ValkyrieMotion.CruiseVertical(40f));
			Assert.Equal(0f, ValkyrieMotion.CruiseVertical(ValkyrieMotion.CruiseHeight));
			Assert.InRange(ValkyrieMotion.CruiseVertical(ValkyrieMotion.CruiseHeight - 1f), 0.01f, 0.99f);
		}

		[Fact]
		public void SheFliesStraightAtHerDestination()
		{
			Vector3 dir = ValkyrieMotion.PilotDirection(new Vector2(0f, 100f), ValkyrieMotion.CruiseHeight, true);
			Assert.Equal(1f, dir.z, 3);
			Assert.Equal(0f, dir.y, 3);
			Assert.True(dir.magnitude <= 1.0001f);
		}

		[Fact]
		public void OverHerDestinationSheComesDownOrHovers()
		{
			Vector3 landing = ValkyrieMotion.PilotDirection(new Vector2(1f, 0f), 10f, true);
			Assert.True(landing.y < -0.9f);
			Assert.True(landing.magnitude <= 1.0001f);
			Vector3 hovering = ValkyrieMotion.PilotDirection(new Vector2(1f, 0f), ValkyrieMotion.CruiseHeight, false);
			Assert.Equal(0f, hovering.y, 3);
		}

		[Fact]
		public void SheClimbsOverWhatsInHerWay()
		{
			Vector3 climb = ValkyrieMotion.Avoid(new Vector3(1f, 0f, 0f), 6f);
			Assert.True(climb.y > 0.9f);
			Assert.InRange(climb.x, 0.1f, 0.35f);
			Assert.True(climb.magnitude <= 1.0001f);
		}

		[Fact]
		public void RightInFrontOfHerSheOnlyClimbs()
		{
			Vector3 climb = ValkyrieMotion.Avoid(new Vector3(0f, 0.2f, 1f), 1f);
			Assert.True(climb.y > 0.99f);
			Assert.True(climb.z < 0.01f && climb.z > 0f);
		}

		[Fact]
		public void SheIsLetBeWithNothingInHerWayOrComingDown()
		{
			Vector3 flying = new Vector3(1f, 0.1f, 0f);
			Assert.Equal(flying, ValkyrieMotion.Avoid(flying, -1f));
			Vector3 descending = new Vector3(1f, -1f, 0f);
			Assert.Equal(descending, ValkyrieMotion.Avoid(descending, 2f));
			Vector3 hovering = new Vector3(0.001f, 0f, 0f);
			Assert.Equal(hovering, ValkyrieMotion.Avoid(hovering, 2f));
		}

		/// <summary>
		/// Checks that flown by code toward a huge standing stone 30 meters higher than her feet, she climbs just steeply
		/// enough to have her feet RiseMargin over its top RiseEarly before it, keeping her way across
		/// </summary>
		[Fact]
		public void FlownByCodeSheRisesOverAStoneInTime()
		{
			List<Vector2> ahead = new List<Vector2> { new Vector2(12f, 0f), new Vector2(40f, 50f), new Vector2(46f, 50f) };
			Vector3 dir = ValkyrieMotion.RiseOver(new Vector3(0f, 0f, 1f), 20f, ahead);
			float slope = (50f + ValkyrieMotion.RiseMargin - 20f) / (40f - ValkyrieMotion.RiseEarly);
			Assert.Equal(slope, dir.y / dir.z, 3);
			Assert.True(dir.magnitude <= 1.0001f);
			Assert.Equal(0f, dir.x, 3);
		}

		/// <summary>
		/// Checks that with nothing higher ahead than she flies over, she flies as she's told - level, climbing or coming
		/// down gently - and with nowhere to go across, or nothing found, she's let be
		/// </summary>
		[Fact]
		public void FlownByCodeOverLowGroundSheFliesAsShesTold()
		{
			List<Vector2> ahead = new List<Vector2> { new Vector2(6f, 0f), new Vector2(30f, 2f), new Vector2(48f, 0f) };
			Vector3 level = new Vector3(1f, 0f, 0f);
			Assert.Equal(level, ValkyrieMotion.RiseOver(level, 15f, ahead));
			Vector3 gentle = new Vector3(0.9f, -0.1f, 0f);
			Assert.Equal(gentle, ValkyrieMotion.RiseOver(gentle, 15f, ahead));
			Vector3 hovering = new Vector3(0.01f, -1f, 0f);
			Assert.Equal(hovering, ValkyrieMotion.RiseOver(hovering, 15f, ahead));
			Assert.Equal(level, ValkyrieMotion.RiseOver(level, 15f, new List<Vector2>()));
		}

		/// <summary>
		/// Checks that coming down toward a stone ahead, she comes down no more steeply than leaves her over it in time,
		/// and what's behind her counts for nothing
		/// </summary>
		[Fact]
		public void FlownByCodeSheComesDownNoLowerThanAStoneAhead()
		{
			List<Vector2> ahead = new List<Vector2> { new Vector2(-10f, 100f), new Vector2(24f, 40f) };
			Vector3 dir = ValkyrieMotion.RiseOver(new Vector3(1f, -1f, 0f), 50f, ahead);
			float slope = (40f + ValkyrieMotion.RiseMargin - 50f) / (24f - ValkyrieMotion.RiseEarly);
			Assert.Equal(slope, dir.y / dir.x, 3);
		}

		[Fact]
		public void SheLooksFartherAheadTheFasterSheFlies()
		{
			Assert.Equal(ValkyrieMotion.LookMin, ValkyrieMotion.LookAhead(0f));
			Assert.True(ValkyrieMotion.LookAhead(10f) > ValkyrieMotion.LookAhead(5f));
			Assert.Equal(ValkyrieMotion.LookMax, ValkyrieMotion.LookAhead(100f));
		}

		[Fact]
		public void HighOverWaterSheFliesAsShesTold()
		{
			Assert.Equal(-1f, ValkyrieMotion.AboveWater(-1f, 10f));
			Assert.Equal(0.5f, ValkyrieMotion.AboveWater(0.5f, ValkyrieMotion.WaterClearance));
		}

		[Fact]
		public void NearTheWaterSheComesNoLower()
		{
			Assert.Equal(0f, ValkyrieMotion.AboveWater(-1f, ValkyrieMotion.WaterClearance - 0.0001f), 3);
			Assert.InRange(ValkyrieMotion.AboveWater(-1f, ValkyrieMotion.WaterClearance / 2f), 0.4f, 0.6f);
			Assert.Equal(1f, ValkyrieMotion.AboveWater(0.2f, 0f));
		}

		[Fact]
		public void InTheWaterSheRisesAtFullSpeed()
		{
			Assert.Equal(1f, ValkyrieMotion.AboveWater(-1f, -2f));
		}

		/// <summary>
		/// Checks that flown at a velocity, she's told the share of her fast speed it is, and no more than her fast speed
		/// when it's faster
		/// </summary>
		[Fact]
		public void FlownAtAVelocitySheFliesItsShareOfHerFastSpeed()
		{
			Vector3 half = ValkyrieMotion.SteadyDirection(new Vector3(0f, 0f, 5f), 10f);
			Assert.Equal(0.5f, half.z, 3);
			Vector3 climbing = ValkyrieMotion.SteadyDirection(new Vector3(3f, 4f, 0f), 10f);
			Assert.Equal(0.3f, climbing.x, 3);
			Assert.Equal(0.4f, climbing.y, 3);
			Vector3 tooFast = ValkyrieMotion.SteadyDirection(new Vector3(30f, 0f, 40f), 10f);
			Assert.Equal(1f, tooFast.magnitude, 3);
			Assert.Equal(0.6f, tooFast.x, 3);
		}
	}
}
