using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a viking's dodges
	/// </summary>
	public class DodgeRulesTests
	{
		[Fact]
		public void RollsToTheSideOrOffFromTheEnemy()
		{
			Vector3[] close = DodgeRules.Ways(new Vector3(0f, 3f, 5f), false, false);
			Assert.Equal(1f, close[0].x, 3);
			Assert.Equal(0f, close[0].z, 3);
			Assert.Equal(-1f, close[1].x, 3);
			Assert.Equal(-1f, DodgeRules.Ways(Vector3.forward, false, true)[0].x, 3);
			Vector3[] away = DodgeRules.Ways(Vector3.forward, true, false);
			Assert.Equal(-1f, away[0].z, 3);
			foreach (Vector3 way in away)
			{
				Assert.True(way.z < 0f);
				Assert.Equal(1f, way.magnitude, 3);
				Assert.Equal(0f, way.y, 3);
			}
			Assert.Empty(DodgeRules.Ways(Vector3.up, true, false));
		}

		[Theory]
		[InlineData(0f, 2f, true)]
		[InlineData(0.8f, 2f, true)]
		[InlineData(1.2f, 2f, false)]
		[InlineData(0f, 4.4f, true)]
		[InlineData(0f, 4.6f, false)]
		[InlineData(0f, -0.5f, false)]
		public void SomeoneInTheWayStopsIt(float x, float z, bool expected)
		{
			Assert.Equal(expected, DodgeRules.InWay(Vector3.zero, Vector3.forward, 3.5f, new Vector3(x, 9f, z), 1f));
		}

		/// <summary>
		/// Checks how often a viking tries, how far off its timing is and what it gets clear of, at the middle of the
		/// Meadows', Black Forest's, Swamp's, Mountains' and Plains' skills, and at the least and most a skill can be
		/// </summary>
		/// <param name="level">Its Dodge skill's level</param>
		/// <param name="tries">The chance it tries</param>
		/// <param name="off">The most it's off by, in seconds</param>
		/// <param name="clear">The share of the attacks it gets clear of</param>
		[Theory]
		[InlineData(0f, 0.3f, 0.6f, 0.095f)]
		[InlineData(6.5f, 0.339f, 0.574f, 0.112f)]
		[InlineData(19f, 0.414f, 0.524f, 0.150f)]
		[InlineData(31f, 0.486f, 0.476f, 0.194f)]
		[InlineData(44f, 0.564f, 0.424f, 0.253f)]
		[InlineData(56f, 0.636f, 0.376f, 0.321f)]
		[InlineData(100f, 0.9f, 0.2f, 0.855f)]
		public void ABetterDodgerTriesMoreAndTimesItBetter(float level, float tries, float off, float clear)
		{
			Assert.Equal(tries, DodgeRules.TryChance(level), 3);
			Assert.Equal(off, DodgeRules.Misjudges(level), 3);
			Assert.Equal(clear, DodgeRules.ClearShare(level), 3);
		}

		/// <summary>
		/// Checks which attacks are worth a roll, against a Plains viking with 130 health in padded armor
		/// </summary>
		/// <param name="hit">The attack's damage</param>
		/// <param name="blockPower">The block power of its shield, or 0 when it isn't blocking</param>
		/// <param name="health">Its health now</param>
		/// <param name="badlyHurt">Whether it's badly hurt</param>
		/// <param name="expected">Whether it's worth it</param>
		[Theory]
		[InlineData(85f, 0f, 130f, false, false)]
		[InlineData(128f, 0f, 130f, false, true)]
		[InlineData(128f, 100f, 130f, false, false)]
		[InlineData(85f, 0f, 30f, true, true)]
		[InlineData(85f, 0f, 20f, false, true)]
		[InlineData(0f, 0f, 130f, true, false)]
		public void OnlyAttacksThatHurtBadlyAreWorthARoll(float hit, float blockPower, float health, bool badlyHurt, bool expected)
		{
			Assert.Equal(expected, DodgeRules.Worth(DodgeRules.Taken(hit, blockPower, 79f), health, 130f, badlyHurt));
		}

		/// <summary>
		/// Checks that a viking training without a shield tries to dodge every blow, and with one leaves most to block
		/// </summary>
		[Fact]
		public void TrainingWithAShieldLeavesMostBlowsToBlock()
		{
			Assert.Equal(1f, DodgeRules.SparChance(false));
			Assert.Equal(0.333f, DodgeRules.SparChance(true), 3);
		}

		/// <summary>
		/// Checks that an attack of several blows, like the GoblinBrute's rage attack, gives the next one at any moment of
		/// it, and the last once all have landed
		/// </summary>
		/// <param name="at">How far along the attack is, in seconds</param>
		/// <param name="expected">When the blow lands, in seconds from the attack's start</param>
		[Theory]
		[InlineData(0f, 2.5f)]
		[InlineData(2.5f, 3.73f)]
		[InlineData(3f, 3.73f)]
		[InlineData(4f, 5.41f)]
		[InlineData(5.6f, 5.41f)]
		public void FindsAnAttacksNextBlow(float at, float expected)
		{
			Assert.Equal(expected, DodgeRules.NextBlow(new[] { 2.5f, 3.73f, 5.41f }, at));
		}

		/// <summary>
		/// Checks that the totals group Dodge levels by tens, with the top level among the last
		/// </summary>
		/// <param name="level">The level</param>
		/// <param name="expected">The levels it's counted among</param>
		[Theory]
		[InlineData(0f, "Dodge 0-9")]
		[InlineData(9.9f, "Dodge 0-9")]
		[InlineData(10f, "Dodge 10-19")]
		[InlineData(89f, "Dodge 80-89")]
		[InlineData(90f, "Dodge 90-100")]
		[InlineData(100f, "Dodge 90-100")]
		public void GroupsDodgeLevelsByTens(float level, string expected)
		{
			Assert.Equal(expected, DodgeRules.LevelBand("Dodge", level));
		}

		/// <summary>
		/// Checks that a viking swings on while its roll is a way off, and at a staggering enemy
		/// </summary>
		[Fact]
		public void HoldsItsSwingOnlyJustBeforeARoll()
		{
			Assert.True(DodgeRules.HoldsSwing(0.5f, false));
			Assert.False(DodgeRules.HoldsSwing(0.5f, true));
			Assert.False(DodgeRules.HoldsSwing(1.5f, false));
		}

		[Fact]
		public void NeverRollsOnStairs()
		{
			Assert.False(DodgeRules.TooSteep(1f, false));
			Assert.True(DodgeRules.TooSteep(-1f, true));
			Assert.True(DodgeRules.TooSteep(-2f, false));
			Assert.False(DodgeRules.TooSteep(0.2f, true));
		}

		[Fact]
		public void TheCommandTurnsTheWayThePlayerSeesIt()
		{
			Assert.Equal(2, DodgeCommand.Ways(Vector3.forward, "").Length);
			Assert.Equal(-1f, DodgeCommand.Ways(Vector3.forward, "left")[0].x, 3);
			Assert.Equal(1f, DodgeCommand.Ways(Vector3.forward, "away")[0].z, 3);
			Assert.Equal(-1f, DodgeCommand.Ways(new Vector3(0f, 2f, 1f), "toward")[0].z, 3);
			Assert.Null(DodgeCommand.Ways(Vector3.forward, "up"));
		}
	}
}
