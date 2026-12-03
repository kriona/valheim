using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking named Elsa casts the ice mage's spells and how hard they hit in each biome
	/// </summary>
	public class IceSpellRulesTests
	{
		/// <summary>
		/// Checks that a spell does all of the ice mage's damage in the Mistlands, less in an easier biome and more in a
		/// harder one, by the biomes' punches
		/// </summary>
		[Fact]
		public void ScaleGoesByTheBiomesPunch()
		{
			Assert.Equal(1f, IceSpellRules.Scale(125f, 125f));
			Assert.Equal(0.2f, IceSpellRules.Scale(25f, 125f), 4);
			Assert.Equal(1.32f, IceSpellRules.Scale(165f, 125f), 4);
			Assert.Equal(1f, IceSpellRules.Scale(50f, 0f));
		}

		/// <summary>
		/// Checks that only creatures immune to frost, ignoring it or very resistant to it aren't cast at
		/// </summary>
		[Fact]
		public void FrostHurtsAllButTheHardiest()
		{
			Assert.True(IceSpellRules.Hurts(HitData.DamageModifier.Normal));
			Assert.True(IceSpellRules.Hurts(HitData.DamageModifier.Resistant));
			Assert.True(IceSpellRules.Hurts(HitData.DamageModifier.Weak));
			Assert.False(IceSpellRules.Hurts(HitData.DamageModifier.VeryResistant));
			Assert.False(IceSpellRules.Hurts(HitData.DamageModifier.Immune));
			Assert.False(IceSpellRules.Hurts(HitData.DamageModifier.Ignore));
		}

		/// <summary>
		/// Checks that a PC viking casts Icebolt only beyond her weapon's reach, an NPC viking at any distance, and
		/// neither past the bolt's range
		/// </summary>
		[Fact]
		public void BoltDistanceKeepsPCVikingsOutOfMeleeRange()
		{
			Assert.False(IceSpellRules.BoltDistance(2f, false));
			Assert.True(IceSpellRules.BoltDistance(2f, true));
			Assert.True(IceSpellRules.BoltDistance(IceSpellRules.BoltMinRange, false));
			Assert.True(IceSpellRules.BoltDistance(IceSpellRules.BoltRange, false));
			Assert.False(IceSpellRules.BoltDistance(IceSpellRules.BoltRange + 0.1f, true));
		}

		/// <summary>
		/// Checks that an NPC viking runs once an enemy is within the close range, and that Nova wants a crowd
		/// </summary>
		[Fact]
		public void TooCloseAndCrowds()
		{
			Assert.True(IceSpellRules.TooClose(IceSpellRules.CloseRange - 0.1f));
			Assert.False(IceSpellRules.TooClose(IceSpellRules.CloseRange));
			Assert.False(IceSpellRules.TooClose(float.MaxValue));
			Assert.False(IceSpellRules.WantsNova(1));
			Assert.True(IceSpellRules.WantsNova(2));
		}

		/// <summary>
		/// Checks that her weapon's next attack comes no sooner than the rest after the cast, and that a later last
		/// attack is kept
		/// </summary>
		[Fact]
		public void WeaponRestsAfterTheCast()
		{
			Assert.Equal(10f + IceSpellRules.WeaponRest - 2f, IceSpellRules.RestedAttackTime(5f, 10f, 2f), 4);
			Assert.Equal(20f, IceSpellRules.RestedAttackTime(20f, 10f, 2f), 4);
		}

		/// <summary>
		/// Checks that a falling bolt is aimed above its target by how far it falls on the way, and not at all when it
		/// doesn't fall
		/// </summary>
		[Fact]
		public void LeadMakesUpForTheFall()
		{
			Assert.Equal(2.5f, IceSpellRules.Lead(15f, 15f, 5f), 4);
			Assert.Equal(0f, IceSpellRules.Lead(15f, 15f, 0f));
			Assert.Equal(0f, IceSpellRules.Lead(15f, 0f, 5f));
		}
	}
}
