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
			Assert.Equal(expected, StaminaRules.SwimAhead(way, 2f, 6f, (Vector3 spot) => spot.x > from + 0.01f && spot.x <= to + 0.01f), 2);
		}

		[Fact]
		public void MeasuresOnlyTheFirstSwim()
		{
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(40f, 0f, 0f) };
			Assert.Equal(8f, StaminaRules.SwimAhead(way, 2f, 6f, (Vector3 spot) => spot.x < 8.01f || spot.x > 20f), 2);
			Assert.Equal(0f, StaminaRules.SwimAhead(new List<Vector3> { Vector3.zero }, 2f, 6f, (Vector3 spot) => true), 2);
		}
	}
}
