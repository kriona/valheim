using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of what a viking's stamina goes on, what a fight leaves for a roll, and when it rests before a swim
	/// </summary>
	public class StaminaRulesTests
	{
		[Fact]
		public void RunningAndRollingTakeHalfAtFullSkill()
		{
			Assert.Equal(8f, StaminaRules.Skilled(StaminaRules.RunDrain, 0f), 3);
			Assert.Equal(4f, StaminaRules.Skilled(StaminaRules.RunDrain, 1f), 3);
			Assert.Equal(7.5f, StaminaRules.Skilled(StaminaRules.RollCost, 2f), 3);
		}

		[Fact]
		public void DrawTakesLessWithSkill()
		{
			// A Draugr Fang's 10 a second over 2.5 seconds, and at full skill a third less over a fifth of the time
			Assert.Equal(25f, StaminaRules.DrawCost(10f, 2.5f, 0f), 3);
			Assert.Equal(3.35f, StaminaRules.DrawCost(10f, 2.5f, 1f), 3);
			Assert.Equal(3.5f, StaminaRules.ReloadCost(1f, 3.5f, 0f), 3);
			Assert.Equal(1.75f, StaminaRules.ReloadCost(1f, 3.5f, 1f), 3);
		}

		[Theory]
		[InlineData(100f, 14f, 0f, 14f)]
		[InlineData(10f, 14f, 0f, 10f)]
		[InlineData(20f, 14f, 13f, 7f)]
		[InlineData(13f, 14f, 13f, 0f)]
		[InlineData(5f, 14f, 13f, 0f)]
		[InlineData(50f, -3f, 0f, 0f)]
		public void SpendsOnlyWhatIsAboveARoll(float stamina, float cost, float kept, float expected)
		{
			Assert.Equal(expected, StaminaRules.Spent(stamina, cost, kept), 3);
		}

		[Fact]
		public void RestsUntilItHasEnoughForTheSwim()
		{
			// 20 meters at 2 meters a second and 6 stamina a second
			float cost = StaminaRules.SwimCost(20f, 6f, 2f);
			Assert.Equal(60f, cost, 3);
			Assert.True(StaminaRules.RestsBeforeSwim(60f, 138f, cost));
			Assert.False(StaminaRules.RestsBeforeSwim(75f, 138f, cost));
			// One that can't have enough goes once it's full
			Assert.True(StaminaRules.RestsBeforeSwim(49f, 50f, cost));
			Assert.False(StaminaRules.RestsBeforeSwim(50f, 50f, cost));
		}

		[Theory]
		[InlineData(4f, 24f, 20f)]
		[InlineData(-1f, 10f, 10f)]
		[InlineData(30f, 50f, 0f)]
		public void MeasuresTheSwimAhead(float from, float to, float expected)
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(16f, 0f, 0f), new Vector3(60f, 0f, 0f) };
			Assert.Equal(expected, StaminaRules.SwimAhead(way, 2f, 6f, (Vector3 spot) => spot.x > from + 0.01f && spot.x <= to + 0.01f, out bool endsInWater), 2);
			Assert.False(endsInWater);
		}

		[Fact]
		public void MeasuresOnlyTheFirstSwim()
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(40f, 0f, 0f) };
			Assert.Equal(8f, StaminaRules.SwimAhead(way, 2f, 6f, (Vector3 spot) => spot.x < 8.01f || spot.x > 20f, out bool endsInWater), 2);
			Assert.False(endsInWater);
			Assert.Equal(0f, StaminaRules.SwimAhead(new List<Vector3> { Vector3.zero }, 2f, 6f, (Vector3 spot) => true, out endsInWater), 2);
			Assert.False(endsInWater);
		}

		[Fact]
		public void TellsASwimThatEndsInTheWater()
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(40f, 0f, 0f) };
			Assert.Equal(36f, StaminaRules.SwimAhead(way, 2f, 6f, (Vector3 spot) => spot.x > 4.01f, out bool endsInWater), 2);
			Assert.True(endsInWater);
			Assert.Equal(72f, StaminaRules.SwimToCover(36f, true), 3);
			Assert.Equal(36f, StaminaRules.SwimToCover(36f, false), 3);
		}

		/// <summary>
		/// Checks that a way comes ashore when the ground a step ahead can be stood on and stays so for 6 meters, or to
		/// the way's end when that's nearer
		/// </summary>
		/// <param name="length">How long the way is, in meters</param>
		/// <param name="dryFrom">How far along it the ground can be stood on, in meters</param>
		/// <param name="dryTo">How far along it the ground gets too deep again, in meters</param>
		/// <param name="expected">Whether it comes ashore</param>
		[Theory]
		[InlineData(40f, 1f, 50f, true)]
		[InlineData(1.5f, 1f, 50f, true)]
		// Out in the water, all the way or for longer than a step
		[InlineData(40f, 50f, 50f, false)]
		[InlineData(1f, 50f, 50f, false)]
		[InlineData(40f, 3f, 50f, false)]
		// A sandbar narrower than 6 meters, and a wider one it can rest on
		[InlineData(40f, 1f, 5f, false)]
		[InlineData(40f, 1f, 7f, true)]
		// A way that leads nowhere
		[InlineData(0f, 0f, 50f, false)]
		public void TellsAWayThatComesAshore(float length, float dryFrom, float dryTo, bool expected)
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(length, 0f, 0f) };
			Assert.Equal(expected, StaminaRules.ComesAshore(way, 2f, 6f, (Vector3 spot) => spot.x < dryFrom || spot.x > dryTo));
		}

		/// <summary>
		/// Checks that a viking with no path isn't about to come ashore, even on ground it can stand on
		/// </summary>
		[Fact]
		public void NoPathNeverComesAshore()
		{
			Assert.False(StaminaRules.ComesAshore(new List<Vector3> { Vector3.zero }, 2f, 6f, (Vector3 spot) => false));
		}

		[Fact]
		public void LongestSwimCountsTheWayBackOnlyWhenItEndsInTheWater()
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(20f, 0f, 0f), new Vector3(60f, 0f, 0f) };
			// Swims of 10 and 16 meters with ground after each
			Assert.Equal(16f, StaminaRules.LongestSwim(way, 2f, (Vector3 spot) => (spot.x > 4.01f && spot.x < 14.01f) || (spot.x > 30.01f && spot.x < 46.01f)), 2);
			// The last 10 meters end in the water, so they're swum out and back
			Assert.Equal(20f, StaminaRules.LongestSwim(way, 2f, (Vector3 spot) => (spot.x > 30.01f && spot.x < 46.01f) || spot.x > 50.01f), 2);
			Assert.Equal(0f, StaminaRules.LongestSwim(way, 2f, (Vector3 spot) => false), 2);
		}

		[Theory]
		[InlineData(123f, 59f, true)]
		[InlineData(94f, 55f, true)]
		[InlineData(65f, 100f, false)]
		[InlineData(80f, 100f, false)]
		[InlineData(81f, 100f, true)]
		[InlineData(0f, 50f, false)]
		public void TurnsDownASwimPastItsFullStamina(float cost, float maxStamina, bool expected)
		{
			Assert.Equal(expected, StaminaRules.SwimTooFar(cost, maxStamina));
		}

		/// <summary>
		/// Checks that the spot with the shortest swim is picked, measuring no more swims than it takes
		/// </summary>
		/// <param name="straight">How far each spot is in a straight line, in meters, nearest first</param>
		/// <param name="swims">How long the swim to each is, in meters, or below 0 when there's no way to it</param>
		/// <param name="expected">The index of the spot picked, or -1 for none</param>
		/// <param name="expectedMeters">How long the swim to it is, in meters</param>
		/// <param name="expectedMeasured">How many swims are measured</param>
		[Theory]
		// Ground 10 meters off around a dock loses to a bank 18 meters off with a clear way
		[InlineData(new float[] { 10f, 18f }, new float[] { 30f, 18f }, 1, 18f, 2)]
		// No spot as far off as the shortest swim found is measured
		[InlineData(new float[] { 8f, 12f, 14f }, new float[] { 12f, 5f, 5f }, 0, 12f, 1)]
		// Spots with no way to them are passed over
		[InlineData(new float[] { 4f, 6f }, new float[] { -1f, 9f }, 1, 9f, 2)]
		[InlineData(new float[] { 4f, 6f }, new float[] { -1f, -1f }, -1, 0f, 2)]
		[InlineData(new float[0], new float[0], -1, 0f, 0)]
		public void PicksTheShortestSwim(float[] straight, float[] swims, int expected, float expectedMeters, int expectedMeasured)
		{
			int measured = 0;
			int picked = StaminaRules.ShortestSwim(new List<float>(straight), (int i) =>
			{
				measured++;
				return(swims[i]);
			}, out float meters);
			Assert.Equal(expected, picked);
			Assert.Equal(expectedMeters, meters, 3);
			Assert.Equal(expectedMeasured, measured);
		}

		/// <summary>
		/// Checks that a tired viking rests only once it stands clear of the waves, is attacked or has tried for long
		/// enough, and leaves ground it's still swimming at, a deck over its head at once
		/// </summary>
		/// <param name="standing">Whether it stands</param>
		/// <param name="clearOfWaves">Whether the waves can't lift it</param>
		/// <param name="attacked">Whether it's attacked</param>
		/// <param name="arrived">Whether it's at the ground it made for</param>
		/// <param name="deck">Whether that's a deck over deep water</param>
		/// <param name="timeUp">Whether it has tried to stand up for long enough</param>
		/// <param name="expected">The name of what it does</param>
		[Theory]
		// On its way, swimming and wading
		[InlineData(false, false, false, false, false, false, "GoOn")]
		[InlineData(true, false, false, false, false, false, "GoOn")]
		[InlineData(true, true, false, false, false, false, "Rest")]
		[InlineData(true, false, true, false, false, false, "Rest")]
		// At the ground, still swimming
		[InlineData(false, false, false, true, false, false, "GoOn")]
		[InlineData(false, false, false, true, false, true, "CantStand")]
		[InlineData(false, false, false, true, true, false, "CantStand")]
		// At the ground, standing where the waves reach
		[InlineData(true, false, false, true, false, false, "GoOn")]
		[InlineData(true, false, false, true, false, true, "Rest")]
		// Drifted off the ground after its time is up, it swims back first
		[InlineData(false, false, false, false, false, true, "GoOn")]
		public void EndsATiredSwimStanding(bool standing, bool clearOfWaves, bool attacked, bool arrived, bool deck, bool timeUp, string expected)
		{
			Assert.Equal(expected, StaminaRules.NextTiredStep(standing, clearOfWaves, attacked, arrived, deck, timeUp).ToString());
		}

		/// <summary>
		/// Checks that ground the waves reach is only picked with no way to shallower ground, or too little stamina for it
		/// and a shorter swim
		/// </summary>
		/// <param name="shallow">How long the swim to the shallower ground is, or below 0 with no way there</param>
		/// <param name="deep">How long the swim to the deeper ground is, or below 0 with no way there</param>
		/// <param name="covered">Whether its stamina covers the swim to the shallower</param>
		/// <param name="expected">Whether it makes for the deeper</param>
		[Theory]
		[InlineData(20f, 4f, true, false)]
		[InlineData(20f, 4f, false, true)]
		[InlineData(6f, 5f, false, false)]
		[InlineData(-1f, 30f, false, true)]
		[InlineData(20f, -1f, false, false)]
		[InlineData(-1f, -1f, false, false)]
		public void SettlesForDeeperGroundOnlyWhenItMust(float shallow, float deep, bool covered, bool expected)
		{
			Assert.Equal(expected, StaminaRules.SettlesForDeeper(shallow, deep, covered, 2f));
		}

		/// <summary>
		/// Checks that a spot with no swim on the way is picked, or else the shortest swim, measuring those with no water
		/// straight between first and never more than 4
		/// </summary>
		/// <param name="straight">For each spot, d with no water straight between, w with water and - for no spot</param>
		/// <param name="swims">How long the swim to each is, in meters, or below 0 when it can't get there</param>
		/// <param name="expected">The index of the spot picked, or -1 for none</param>
		/// <param name="expectedMeters">How long the swim to it is, in meters</param>
		/// <param name="expectedMeasured">The indexes of the spots measured, in order</param>
		[Theory]
		// The first dry way ends the look
		[InlineData("ddd", new float[] { 0f, 0f, 0f }, 0, 0f, "0")]
		// A spot with water straight between waits until the others are measured
		[InlineData("w-d", new float[] { 0f, 0f, 0f }, 2, 0f, "2")]
		[InlineData("wd", new float[] { 0f, 8f }, 0, 0f, "10")]
		// With a swim to each, the shortest is picked
		[InlineData("wdw", new float[] { 9f, 12f, 5f }, 2, 5f, "102")]
		// A spot it can't get to is passed over
		[InlineData("dw", new float[] { -1f, 7f }, 1, 7f, "01")]
		[InlineData("dw", new float[] { -1f, -1f }, -1, 0f, "01")]
		// The fifth is never measured
		[InlineData("wwwww", new float[] { 9f, 8f, 7f, 6f, 0f }, 3, 6f, "0123")]
		[InlineData("--", new float[] { 0f, 0f }, -1, 0f, "")]
		public void PicksTheDriestSpot(string straight, float[] swims, int expected, float expectedMeters, string expectedMeasured)
		{
			string measured = "";
			int picked = StaminaRules.DriestSpot(straight.Length, (int i) => ((straight[i] == '-') ? (bool?)null : straight[i] == 'd'), (int i) =>
			{
				measured += i;
				return(swims[i]);
			}, 4, out float meters);
			Assert.Equal(expected, picked);
			Assert.Equal(expectedMeters, meters, 3);
			Assert.Equal(expectedMeasured, measured);
		}
	}
}
