using System.Collections.Generic;
using UnityEngine;
using Xunit;
using Phase = VikingVillages.HarborFlightRules.Phase;
using State = VikingVillages.HarborFlightRules.State;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a harbor's valkyrie does next as she carries a rider out and back, which way she flies out, and where
	/// the riders wait
	/// </summary>
	public class HarborFlightRulesTests
	{
		[Fact]
		public void SheGoesThroughAWholeFlight()
		{
			Phase phase = Phase.Called;
			phase = Step(phase, new State { LandingFree = true }, Phase.Fetching);
			phase = Step(phase, new State { Landed = true }, Phase.Boarding);
			phase = Step(phase, new State { Landed = true, Aboard = true }, Phase.Leaving);
			phase = Step(phase, new State { Aboard = true, FarOut = true }, Phase.Returning);
			phase = Step(phase, new State { Aboard = true, NearHome = true, LandingFree = true }, Phase.Alighting);
			phase = Step(phase, new State { Aboard = true, Landed = true }, Phase.Alighting);
			Step(phase, new State { Landed = true }, Phase.None);
		}

		[Fact]
		public void SheWaitsForTheLandingSpot()
		{
			Assert.Equal(Phase.Called, HarborFlightRules.Next(Phase.Called, new State()));
			Assert.Equal(Phase.Returning, HarborFlightRules.Next(Phase.Returning, new State { Aboard = true, NearHome = true }));
			Assert.Equal(Phase.Returning, HarborFlightRules.Next(Phase.Returning, new State { Aboard = true, LandingFree = true }));
		}

		[Fact]
		public void SheGivesUpOnARiderWhoNeverGetsOn()
		{
			Assert.Equal(Phase.Boarding, HarborFlightRules.Next(Phase.Boarding, new State { Landed = true, Seconds = HarborFlightRules.BoardWait }));
			Assert.Equal(Phase.None, HarborFlightRules.Next(Phase.Boarding, new State { Landed = true, Seconds = HarborFlightRules.BoardWait + 1f }));
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		[InlineData(6)]
		public void WithHerRiderGoneSheGoesHomeByHerself(int phase)
		{
			Assert.Equal(Phase.None, HarborFlightRules.Next((Phase)phase, new State { RiderGone = true, LandingFree = true }));
		}

		[Fact]
		public void OnlyOneOnTheDeckHasTheLandingSpot()
		{
			Assert.True(HarborFlightRules.TakesLanding(Phase.Fetching));
			Assert.True(HarborFlightRules.TakesLanding(Phase.Boarding));
			Assert.True(HarborFlightRules.TakesLanding(Phase.Alighting));
			Assert.False(HarborFlightRules.TakesLanding(Phase.None));
			Assert.False(HarborFlightRules.TakesLanding(Phase.Called));
			Assert.False(HarborFlightRules.TakesLanding(Phase.Leaving));
			Assert.False(HarborFlightRules.TakesLanding(Phase.Returning));
		}

		[Fact]
		public void SheFliesOutPastHerPerch()
		{
			Vector3 way = HarborFlightRules.WayOut(new Vector3(10f, 4f, 10f), new Vector3(19f, 7f, 1f));
			Assert.True(Vector3.Distance(way, new Vector3(0.7071f, 0f, -0.7071f)) < 0.001f);
			Assert.Equal(1f, HarborFlightRules.WayOut(Vector3.zero, Vector3.up).magnitude, 3);
		}

		[Fact]
		public void FourRidersWaitClearOfEachOther()
		{
			Vector3 landing = new Vector3(5f, 4f, -3f);
			List<Vector3> spots = new List<Vector3>();
			for (int i = 0; i < 4; i++)
			{
				Vector3 spot = HarborFlightRules.WaitSpot(landing, Vector3.forward, i, 6f);
				Assert.Equal(6f, Vector3.Distance(spot, landing), 3);
				Assert.All(spots, (Vector3 other) => Assert.True(Vector3.Distance(other, spot) > 8f));
				spots.Add(spot);
			}
		}

		/// <summary>
		/// Checks what a valkyrie does next
		/// </summary>
		/// <param name="phase">What she's doing</param>
		/// <param name="state">How it's going</param>
		/// <param name="expected">What she should do</param>
		/// <returns>What she does</returns>
		private static Phase Step(Phase phase, State state, Phase expected)
		{
			Phase next = HarborFlightRules.Next(phase, state);
			Assert.Equal(expected, next);
			return(next);
		}
	}
}
