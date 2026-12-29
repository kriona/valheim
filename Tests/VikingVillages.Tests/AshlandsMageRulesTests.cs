using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the Ashlands mage's spells are wasted on an enemy, and where its clusterbomb's bombs can land (see
	/// AshlandsMageRules)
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

		/// <summary>
		/// Checks the farthest a clusterbomb's bombs land against throwing one at every angle, with the speed, gravity and
		/// height of the game's
		/// </summary>
		/// <param name="drop">How far below the mage its enemy is, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(10f)]
		public void ThrowRangeIsTheFarthestOfEveryAngle(float drop)
		{
			const float Speed = 11f;
			const float Gravity = 5f;
			float height = 2.5f + drop;
			float farthest = 0f;
			for (float angle = 0f; angle < 90f; angle += 0.1f)
			{
				float up = Speed * Mathf.Sin(angle * Mathf.Deg2Rad);
				float time = (up + Mathf.Sqrt(up * up + 2f * Gravity * height)) / Gravity;
				farthest = Mathf.Max(farthest, Speed * Mathf.Cos(angle * Mathf.Deg2Rad) * time);
			}
			Assert.Equal(farthest, AshlandsMageRules.ThrowRange(Speed, Gravity, height), 0.01f);
		}

		/// <summary>
		/// Checks how far spots are from where the bombs can land, 20 meters off to 45 degrees either side of an aim along
		/// z - 0 among them, and otherwise the way past the farthest, beside the outermost or behind the mage
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">The spot's z</param>
		/// <param name="expected">How far it is, in meters</param>
		[Theory]
		[InlineData(0f, 0f, 0f)]
		[InlineData(0f, 19f, 0f)]
		[InlineData(-9f, 10f, 0f)]
		[InlineData(0f, 25f, 5f)]
		[InlineData(10f, 0f, 7.071f)]
		[InlineData(-10f, 0f, 7.071f)]
		[InlineData(0f, -10f, 10f)]
		public void FindsHowFarSpotsAreFromTheBombs(float x, float z, float expected)
		{
			Assert.Equal(expected, AshlandsMageRules.FromBombs(new Vector2(x, z), new Vector2(0f, 3f), 20f, 45f), 0.01f);
		}
	}
}
