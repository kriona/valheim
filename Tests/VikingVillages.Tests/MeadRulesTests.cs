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
