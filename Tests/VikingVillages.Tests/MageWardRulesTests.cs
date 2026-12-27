using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a mage gives up some of its health to shield those around it
	/// </summary>
	public class MageWardRulesTests
	{
		/// <summary>
		/// Checks which fights are worth it, by how tough the enemy is, how many there are and how far off it is
		/// </summary>
		/// <param name="tough">Whether the enemy is tough</param>
		/// <param name="enemies">How many enemies are around</param>
		/// <param name="distance">How far off the enemy is</param>
		/// <param name="expected">Whether it's worth it</param>
		[Theory]
		[InlineData(true, 1, 15f, true)]
		[InlineData(false, 1, 15f, false)]
		[InlineData(false, 2, 15f, false)]
		[InlineData(false, 3, 15f, true)]
		[InlineData(true, 5, 3f, false)]
		[InlineData(true, 5, 31f, false)]
		public void OnlyHardFightsAtADistanceAreWorthIt(bool tough, int enemies, float distance, bool expected)
		{
			Assert.Equal(expected, MageWardRules.WorthFighting(tough, enemies, distance));
		}

		/// <summary>
		/// Checks that a healthy mage casts for itself or for two of its fellows, and a hurt one never does
		/// </summary>
		/// <param name="health">The share of its health it has</param>
		/// <param name="shielded">Whether it's shielded</param>
		/// <param name="fellows">How many of its fellows aren't</param>
		/// <param name="expected">Whether it casts</param>
		[Theory]
		[InlineData(1f, false, 0, true)]
		[InlineData(0.8f, false, 0, true)]
		[InlineData(0.79f, false, 5, false)]
		[InlineData(1f, true, 0, false)]
		[InlineData(1f, true, 1, false)]
		[InlineData(1f, true, 2, true)]
		public void OnlyAHealthyMageCasts(float health, bool shielded, int fellows, bool expected)
		{
			Assert.Equal(expected, MageWardRules.Casts(health, shielded, fellows));
		}
	}
}
