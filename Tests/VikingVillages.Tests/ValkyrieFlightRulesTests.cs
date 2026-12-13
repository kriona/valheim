using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules the Flight of the Valkyries event goes by - when the world rolls for it and when a flight is
	/// missed, how many fly, their places in the V, the height they keep along their line, and how each keeps her place
	/// </summary>
	public class ValkyrieFlightRulesTests
	{
		/// <summary>
		/// Checks that a flight comes up on a roll below 10% and not on one at or above it
		/// </summary>
		/// <param name="roll">The roll</param>
		/// <param name="expected">Whether it comes up</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(0.099f, true)]
		[InlineData(0.1f, false)]
		[InlineData(0.9f, false)]
		public void HappensOnTenPercent(float roll, bool expected)
		{
			Assert.Equal(expected, ValkyrieFlightRules.Happens(roll));
		}

		/// <summary>
		/// Checks that the world rolls once a day, and with a 5 day cooldown - one that came on day 10 lets the world roll
		/// again on day 15, not 14
		/// </summary>
		/// <param name="rolledDay">The day it last rolled</param>
		/// <param name="lastDay">The day a flight last came</param>
		/// <param name="today">Today</param>
		/// <param name="expected">Whether it rolls</param>
		[Theory]
		[InlineData(-1L, -1L, 0L, true)]
		[InlineData(5L, -1L, 5L, false)]
		[InlineData(5L, -1L, 6L, true)]
		[InlineData(10L, 10L, 11L, false)]
		[InlineData(13L, 10L, 14L, false)]
		[InlineData(14L, 10L, 15L, true)]
		public void RollsOnceADayOffCooldown(long rolledDay, long lastDay, long today, bool expected)
		{
			Assert.Equal(expected, ValkyrieFlightRules.Rolls(rolledDay, lastDay, today));
		}

		/// <summary>
		/// Checks that a flight waiting is missed once its day has gone or its window has closed
		/// </summary>
		/// <param name="pendingDay">The day it waits on</param>
		/// <param name="today">Today</param>
		/// <param name="now">The time of day</param>
		/// <param name="expected">Whether it's missed</param>
		[Theory]
		[InlineData(3L, 3L, 0.5f, false)]
		[InlineData(3L, 3L, 0.7f, false)]
		[InlineData(3L, 3L, 0.71f, true)]
		[InlineData(3L, 4L, 0.4f, true)]
		public void MissedOnceItsWindowCloses(long pendingDay, long today, float now, bool expected)
		{
			Assert.Equal(expected, ValkyrieFlightRules.Missed(pendingDay, today, now));
		}

		/// <summary>
		/// Checks that 3 to 5 fly, each as likely
		/// </summary>
		/// <param name="roll">The roll</param>
		/// <param name="expected">How many fly</param>
		[Theory]
		[InlineData(0f, 3)]
		[InlineData(0.33f, 3)]
		[InlineData(0.34f, 4)]
		[InlineData(0.67f, 5)]
		[InlineData(1f, 5)]
		public void ThreeToFiveFly(float roll, int expected)
		{
			Assert.Equal(expected, ValkyrieFlightRules.RiderCount(roll));
		}

		/// <summary>
		/// Checks that at least 1 rider is a Dvergr and at most a quarter of them, never the lead
		/// </summary>
		/// <param name="riders">How many fly</param>
		/// <param name="roll">The roll</param>
		/// <param name="expected">How many are Dvergr</param>
		[Theory]
		[InlineData(1, 0.5f, 0)]
		[InlineData(2, 1f, 1)]
		[InlineData(3, 0f, 1)]
		[InlineData(5, 1f, 1)]
		[InlineData(8, 0f, 1)]
		[InlineData(8, 0.49f, 1)]
		[InlineData(8, 0.5f, 2)]
		[InlineData(8, 1f, 2)]
		[InlineData(12, 0.99f, 3)]
		public void AQuarterAtMostAreDvergr(int riders, float roll, int expected)
		{
			Assert.Equal(expected, ValkyrieFlightRules.DvergrCount(riders, roll));
		}

		/// <summary>
		/// Checks that the Dvergr ride in distinct places, never the lead's, picked by their rolls
		/// </summary>
		[Fact]
		public void DvergrNeverLead()
		{
			Assert.Equal(new[] { false, true, false, false, false }, ValkyrieFlightRules.DvergrPlaces(5, 1, new[] { 0f }));
			Assert.Equal(new[] { false, false, false, false, true }, ValkyrieFlightRules.DvergrPlaces(5, 1, new[] { 1f }));
			Assert.Equal(new[] { false, true, true, false }, ValkyrieFlightRules.DvergrPlaces(4, 2, new[] { 0f, 0f }));
			Assert.Equal(new[] { false, true }, ValkyrieFlightRules.DvergrPlaces(2, 3, new[] { 0.5f, 0.5f, 0.5f }));
		}

		/// <summary>
		/// Checks that the lead flies at the point of the V and the rest take turns left and right, each farther out and
		/// back than the last on her side
		/// </summary>
		[Fact]
		public void TheyFlyInAV()
		{
			ValkyrieFlightRules.Slot(0, out float leadSide, out float leadBack);
			Assert.Equal(0f, leadSide);
			Assert.Equal(0f, leadBack);
			ValkyrieFlightRules.Slot(1, out float firstSide, out float firstBack);
			ValkyrieFlightRules.Slot(2, out float secondSide, out float secondBack);
			ValkyrieFlightRules.Slot(3, out float thirdSide, out float thirdBack);
			ValkyrieFlightRules.Slot(4, out float fourthSide, out float fourthBack);
			Assert.Equal(-ValkyrieFlightRules.SlotSide, firstSide);
			Assert.Equal(ValkyrieFlightRules.SlotSide, secondSide);
			Assert.Equal(firstBack, secondBack);
			Assert.Equal(ValkyrieFlightRules.SlotBack, firstBack);
			Assert.Equal(-2f * ValkyrieFlightRules.SlotSide, thirdSide);
			Assert.Equal(2f * ValkyrieFlightRules.SlotSide, fourthSide);
			Assert.Equal(2f * ValkyrieFlightRules.SlotBack, thirdBack);
			Assert.Equal(thirdBack, fourthBack);
			Assert.Equal(2f * ValkyrieFlightRules.SlotBack, ValkyrieFlightRules.Depth(5));
			Assert.Equal(ValkyrieFlightRules.SlotBack, ValkyrieFlightRules.Depth(3));
		}

		/// <summary>
		/// Checks that over flat ground the flight keeps Clearance above it, and over the sea Clearance above the water
		/// </summary>
		[Fact]
		public void OverFlatGroundTheyKeepTheirClearance()
		{
			float[] land = ValkyrieFlightRules.Profile(Vector3.zero, Vector3.forward, 200f, (float x, float z) => 50f, Nothing, 30f);
			foreach (float height in land)
			{
				Assert.Equal(50f + ValkyrieFlightRules.Clearance, height, 3);
			}
			float[] sea = ValkyrieFlightRules.Profile(Vector3.zero, Vector3.forward, 200f, (float x, float z) => 10f, Nothing, 30f);
			Assert.Equal(30f + ValkyrieFlightRules.Clearance, sea[5], 3);
		}

		/// <summary>
		/// Checks that the flight climbs ahead of a hill and comes down after it no more steeply than ClimbSlope, clearing
		/// it over its top
		/// </summary>
		[Fact]
		public void TheyClimbAheadOfAHill()
		{
			// A hill 40 meters high from 200 to 216 meters along the line
			float[] heights = ValkyrieFlightRules.Profile(Vector3.zero, Vector3.forward, 400f, (float x, float z) => ((z >= 200f && z <= 216f) ? 40f : 0f), Nothing, -100f);
			float top = 40f + ValkyrieFlightRules.Clearance;
			Assert.Equal(top, ValkyrieFlightRules.HeightAt(heights, 208f), 3);
			float before = ValkyrieFlightRules.HeightAt(heights, 200f - 40f);
			Assert.Equal(top - 40f * ValkyrieFlightRules.ClimbSlope, before, 3);
			Assert.Equal(ValkyrieFlightRules.Clearance, ValkyrieFlightRules.HeightAt(heights, 0f), 3);
			Assert.Equal(ValkyrieFlightRules.Clearance, ValkyrieFlightRules.HeightAt(heights, 400f), 3);
			for (int i = 1; i < heights.Length; i++)
			{
				Assert.True(Mathf.Abs(heights[i] - heights[i - 1]) <= ValkyrieFlightRules.ProfileStep * ValkyrieFlightRules.ClimbSlope + 0.001f);
			}
		}

		/// <summary>
		/// Checks that the ground is looked at out to each side of the line, so a hill beside it lifts the flight too
		/// </summary>
		[Fact]
		public void AHillBesideTheLineLiftsThem()
		{
			float[] heights = ValkyrieFlightRules.Profile(Vector3.zero, Vector3.forward, 100f, (float x, float z) => ((x >= ValkyrieFlightRules.ProfileHalfWidth - 1f) ? 20f : 0f), Nothing, -100f);
			Assert.Equal(20f + ValkyrieFlightRules.Clearance, heights[3], 3);
		}

		/// <summary>
		/// Checks that the flight keeps TopClearance over a huge standing stone that reaches higher than Clearance over the
		/// ground, climbing ahead of it as it does a hill, while something low, like a tree, leaves them at Clearance
		/// </summary>
		[Fact]
		public void TheyClimbAheadOfAStandingStone()
		{
			// A stone 44 meters high from 200 to 210 meters along the line, and a tree 15 meters high at 50
			float[] heights = ValkyrieFlightRules.Profile(Vector3.zero, Vector3.forward, 400f, (float x, float z) => 0f, (float x, float z) => ((z >= 200f && z <= 210f) ? 44f : ((z >= 48f && z <= 56f) ? 15f : float.MinValue)), -100f);
			float top = 44f + ValkyrieFlightRules.TopClearance;
			Assert.Equal(top, ValkyrieFlightRules.HeightAt(heights, 208f), 3);
			Assert.Equal(top - 40f * ValkyrieFlightRules.ClimbSlope, ValkyrieFlightRules.HeightAt(heights, 200f - 40f), 3);
			Assert.Equal(ValkyrieFlightRules.Clearance, ValkyrieFlightRules.HeightAt(heights, 48f), 3);
			Assert.Equal(ValkyrieFlightRules.Clearance, ValkyrieFlightRules.HeightAt(heights, 400f), 3);
		}

		/// <summary>
		/// Stands for nothing standing on the ground anywhere
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">Its z</param>
		/// <returns>float.MinValue</returns>
		private static float Nothing(float x, float z)
		{
			return(float.MinValue);
		}

		/// <summary>
		/// Checks that the height is read between the points it was worked out at, and held past either end
		/// </summary>
		[Fact]
		public void HeightIsReadBetweenItsPoints()
		{
			float[] heights = { 10f, 20f, 30f };
			Assert.Equal(15f, ValkyrieFlightRules.HeightAt(heights, ValkyrieFlightRules.ProfileStep / 2f), 3);
			Assert.Equal(10f, ValkyrieFlightRules.HeightAt(heights, -50f), 3);
			Assert.Equal(30f, ValkyrieFlightRules.HeightAt(heights, 500f), 3);
		}

		/// <summary>
		/// Checks that each valkyrie's place moves along the line with the lead, out to her side and back from her, at the
		/// height kept where she is along it
		/// </summary>
		[Fact]
		public void EachPlaceMovesAlongTheLine()
		{
			float[] heights = { 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f, 40f };
			float along = ValkyrieFlightRules.LeadAlong(12f, 5f, 10f);
			Assert.Equal(62f, along, 3);
			Vector3 lead = ValkyrieFlightRules.Place(Vector3.zero, Vector3.forward, heights, along, 0);
			Assert.Equal(new Vector3(0f, 40f, 62f), lead);
			// Heading north, the first behind the lead flies to her left, to the west
			Vector3 first = ValkyrieFlightRules.Place(Vector3.zero, Vector3.forward, heights, along, 1);
			Assert.Equal(-ValkyrieFlightRules.SlotSide, first.x, 3);
			Assert.Equal(62f - ValkyrieFlightRules.SlotBack, first.z, 3);
		}

		/// <summary>
		/// Checks that a valkyrie in her place flies at the flight's own velocity, one off it is drawn back to it, and none
		/// flies faster than she can
		/// </summary>
		[Fact]
		public void EachKeepsHerPlace()
		{
			Vector3 place = new Vector3(0f, 40f, 100f);
			Vector3 ahead = new Vector3(0f, 40f, 107f);
			Assert.Equal(new Vector3(0f, 0f, 7f), ValkyrieFlightRules.Velocity(place, place, ahead, 10f));
			Vector3 behind = ValkyrieFlightRules.Velocity(new Vector3(0f, 40f, 98f), place, ahead, 10f);
			Assert.True(behind.z > 7f);
			Vector3 farBehind = ValkyrieFlightRules.Velocity(new Vector3(0f, 40f, 0f), place, ahead, 10f);
			Assert.Equal(10f, farBehind.magnitude, 3);
		}

		/// <summary>
		/// Checks that a flight loaded again long after it would have flown its line is taken away, and one still on it isn't
		/// </summary>
		[Fact]
		public void AFlightLoadedAfterItsTimeHasExpired()
		{
			Assert.False(ValkyrieFlightRules.Expired(60f, 700f, 7f));
			Assert.True(ValkyrieFlightRules.Expired(200f, 700f, 7f));
		}
	}
}
