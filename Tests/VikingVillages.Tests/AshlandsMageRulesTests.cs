using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the Ashlands mage's spells are wasted on an enemy (see AshlandsMageRules)
	/// </summary>
	public class AshlandsMageRulesTests
	{
		/// <summary>
		/// What the Charred resist - very resistant to fire, immune to poison and weak to spirit
		/// </summary>
		private static readonly HitData.DamageModifiers Charred = new HitData.DamageModifiers
		{
			m_pierce = HitData.DamageModifier.Resistant,
			m_fire = HitData.DamageModifier.VeryResistant,
			m_poison = HitData.DamageModifier.Immune,
			m_spirit = HitData.DamageModifier.Weak
		};

		/// <summary>
		/// Checks that fire is wasted on the Charred, and frost and lightning aren't
		/// </summary>
		[Fact]
		public void FireIsWastedOnTheCharred()
		{
			Assert.True(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_fire = 247f }, Charred));
			Assert.False(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_frost = 380f }, Charred));
			Assert.False(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_lightning = 20f }, Charred));
		}

		/// <summary>
		/// Checks that a spell with one kind of damage the enemy takes isn't wasted, whatever it does with the rest
		/// </summary>
		[Fact]
		public void OneKindThatHurtsIsEnough()
		{
			Assert.False(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_blunt = 20f, m_poison = 20f }, Charred));
			Assert.True(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_fire = 20f, m_poison = 20f }, Charred));
		}

		/// <summary>
		/// Checks that a plain resistance doesn't hold a spell back
		/// </summary>
		[Fact]
		public void PlainResistanceIsNotEnough()
		{
			Assert.False(AshlandsMageRules.Wasted(new HitData.DamageTypes { m_pierce = 100f }, Charred));
		}

		/// <summary>
		/// Checks that a spell with no damage, like a heal or a Mistile, is never wasted
		/// </summary>
		[Fact]
		public void NoDamageIsNeverWasted()
		{
			Assert.False(AshlandsMageRules.Wasted(new HitData.DamageTypes(), Charred));
		}
	}
}
