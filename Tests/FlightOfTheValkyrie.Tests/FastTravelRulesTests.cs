using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests the parts of a fast trip on a valkyrie - its timing and fades, how fast she flies and where she comes in
	/// </summary>
	public class FastTravelRulesTests
	{
		/// <summary>
		/// Checks that a trip takes the 8 seconds a portal does at least, half of it flying off
		/// </summary>
		[Fact]
		public void TakesAsLongAsAPortal()
		{
			Assert.Equal(8f, FastTravelRules.DepartTime + FastTravelRules.DarkTime + FastTravelRules.ArriveTime, 3);
			Assert.Equal(4f, FastTravelRules.DepartTime, 3);
		}

		/// <summary>
		/// Checks that the screen is clear as she flies off, goes dark by the end of it, stays dark while the world loads
		/// and clears as she flies in
		/// </summary>
		/// <param name="stage">The part of the trip</param>
		/// <param name="elapsed">How long it has gone on, in seconds</param>
		/// <param name="expected">How dark it should be</param>
		[Theory]
		[InlineData((int)FastTravelStage.None, 0f, 0f)]
		[InlineData((int)FastTravelStage.Depart, 0f, 0f)]
		[InlineData((int)FastTravelStage.Depart, 3f, 0f)]
		[InlineData((int)FastTravelStage.Depart, 3.5f, 0.5f)]
		[InlineData((int)FastTravelStage.Depart, 4f, 1f)]
		[InlineData((int)FastTravelStage.Dark, 0f, 1f)]
		[InlineData((int)FastTravelStage.Dark, 30f, 1f)]
		[InlineData((int)FastTravelStage.Arrive, 0f, 1f)]
		[InlineData((int)FastTravelStage.Arrive, 0.5f, 0.5f)]
		[InlineData((int)FastTravelStage.Arrive, 3f, 0f)]
		public void FadesBetweenTheTwoFlights(int stage, float elapsed, float expected)
		{
			Assert.Equal(expected, FastTravelRules.Darkness((FastTravelStage)stage, elapsed), 3);
		}

		/// <summary>
		/// Checks that she flies as fast as she can on a long trip, and never past half the way on a short one
		/// </summary>
		[Fact]
		public void FliesNoFartherThanHalfway()
		{
			Assert.Equal(20f, FastTravelRules.Speed(5000f, 20f, 4f), 3);
			Assert.Equal(20f, FastTravelRules.Speed(40f, 20f, 4f) * 4f, 3);
			Assert.Equal(0f, FastTravelRules.Speed(0f, 20f, 4f), 3);
		}

		/// <summary>
		/// Checks that a destination past the world's edge is brought back within it the same way out, and one within it is
		/// left alone
		/// </summary>
		[Fact]
		public void StaysInTheWorld()
		{
			Vector3 near = new Vector3(3000f, 40f, -4000f);
			Assert.Equal(near, FastTravelRules.InWorld(near));
			Vector3 far = FastTravelRules.InWorld(new Vector3(12000f, 40f, -16000f));
			Assert.Equal(FastTravelRules.WorldReach, new Vector2(far.x, far.z).magnitude, 1);
			Assert.Equal(40f, far.y, 3);
			Assert.Equal(-0.75f, far.x / far.z, 3);
		}

		/// <summary>
		/// Checks that she comes in from a little above where she arrives, and higher over something tall on the way
		/// </summary>
		[Fact]
		public void ComesInOverWhatsOnTheWay()
		{
			Assert.Equal(60f + FastTravelRules.GlideHeight, FastTravelRules.StartHeight(60f, 30f), 3);
			Assert.Equal(100f + FastTravelRules.Clearance, FastTravelRules.StartHeight(60f, 100f), 3);
		}

		/// <summary>
		/// Checks that she flies in at the speed that gets her there as the trip ends, and slows rather than rushing the
		/// last of it
		/// </summary>
		[Fact]
		public void ArrivesAsTheTripEnds()
		{
			Assert.Equal(new Vector3(20f, -2f, 0f), FastTravelRules.ArriveVelocity(new Vector3(60f, -6f, 0f), 3f));
			Assert.True(FastTravelRules.ArriveVelocity(new Vector3(3f, 0f, 0f), 0f).magnitude <= 4.01f);
		}
	}
}
