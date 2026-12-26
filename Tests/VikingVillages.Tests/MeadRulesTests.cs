using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking drinks a healing or stamina mead and which one
	/// </summary>
	public class MeadRulesTests
	{
		/// <summary>
		/// Checks that a viking drinks only once it's below half its max health
		/// </summary>
		[Fact]
		public void VikingsDrinkOnceBelowHalfTheirHealth()
		{
			Assert.True(MeadRules.Hurt(49f, 100f));
			Assert.False(MeadRules.Hurt(50f, 100f));
			Assert.False(MeadRules.Hurt(90f, 100f));
			Assert.False(MeadRules.Hurt(0f, 0f));
		}

		/// <summary>
		/// Checks that a viking drinks the weakest mead that heals all it's missing, or the strongest when none does,
		/// and none when it has nothing that heals
		/// </summary>
		[Fact]
		public void VikingsDrinkTheWeakestMeadThatHealsThemFully()
		{
			List<float> heals = new List<float> { 125f, 50f, 0f, 75f };
			Assert.Equal(1, MeadRules.Pick(heals, 10f));
			Assert.Equal(1, MeadRules.Pick(heals, 50f));
			Assert.Equal(3, MeadRules.Pick(heals, 60f));
			Assert.Equal(0, MeadRules.Pick(heals, 100f));
			Assert.Equal(0, MeadRules.Pick(heals, 500f));
			Assert.Equal(-1, MeadRules.Pick(new List<float> { 0f, 0f }, 50f));
			Assert.Equal(-1, MeadRules.Pick(new List<float>(), 50f));
		}

		/// <summary>
		/// Checks that a poison resistance mead guards a viking through a whole fight no longer than its effect, a share
		/// of a longer one, and only the share the Queen's power doesn't
		/// </summary>
		/// <param name="seconds">How long the fight takes, in seconds</param>
		/// <param name="powered">The share of it the Queen's power is on the viking</param>
		/// <param name="expected">The share the mead guards it for</param>
		[Theory]
		[InlineData(120f, 0f, 1f)]
		[InlineData(600f, 0f, 1f)]
		[InlineData(1200f, 0f, 0.5f)]
		[InlineData(120f, 0.25f, 0.75f)]
		[InlineData(120f, 1f, 0f)]
		[InlineData(0f, 0f, 1f)]
		public void PoisonMeadGuardsAsLongAsItLasts(float seconds, float powered, float expected)
		{
			Assert.Equal(expected, MeadRules.GuardedShare(seconds, 600f, powered), 3);
		}

		/// <summary>
		/// Checks that a viking in a fight drinks a stamina mead only when it's badly hurt, hasn't the stamina for a roll
		/// and just needed one
		/// </summary>
		[Fact]
		public void BadlyHurtVikingsDrinkStaminaToRoll()
		{
			Assert.True(MeadRules.TooTiredToRoll(true, 10f, 15f, 0f));
			Assert.False(MeadRules.TooTiredToRoll(false, 10f, 15f, 0f));
			Assert.False(MeadRules.TooTiredToRoll(true, 15f, 15f, 0f));
			Assert.False(MeadRules.TooTiredToRoll(true, 10f, 15f, 2.5f));
			Assert.False(MeadRules.TooTiredToRoll(true, 10f, 15f, float.PositiveInfinity));
		}

		/// <summary>
		/// Checks that a swimming viking drinks a stamina mead once its stamina lasts two seconds or less at the rate it
		/// uses it, or it has none left while it treads water
		/// </summary>
		[Fact]
		public void SwimmersDrinkStaminaJustBeforeTheyDrown()
		{
			Assert.False(MeadRules.AboutToDrown(30f, 5f));
			Assert.False(MeadRules.AboutToDrown(10.5f, 5f));
			Assert.True(MeadRules.AboutToDrown(10f, 5f));
			Assert.True(MeadRules.AboutToDrown(3f, 2f));
			Assert.True(MeadRules.AboutToDrown(0f, 5f));
			Assert.True(MeadRules.AboutToDrown(0f, 0f));
			Assert.False(MeadRules.AboutToDrown(1f, 0f));
		}
	}
}
