using System.Collections.Generic;

namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests how hard a monster's attacks hit and how far they reach
	/// </summary>
	public class MonsterThreatTests
	{
		/// <summary>
		/// Checks that each star past the first makes a monster hit half as hard again, and a level below 1 counts as one
		/// star
		/// </summary>
		/// <param name="level">The monster's level</param>
		/// <param name="expected">The factor its hit is multiplied by</param>
		[Theory]
		[InlineData(0, 1f)]
		[InlineData(1, 1f)]
		[InlineData(2, 1.5f)]
		[InlineData(3, 2f)]
		[InlineData(5, 3f)]
		public void StarsMakeItHitHarder(int level, float expected)
		{
			Assert.Equal(expected, MonsterThreat.LevelFactor(level), 3);
		}

		/// <summary>
		/// Checks that an attack's hit counts every kind of damage that harms a creature, times the attack's multiplier,
		/// and leaves out chop and pickaxe damage
		/// </summary>
		[Fact]
		public void CountsDamageThatHarmsCreatures()
		{
			HitData.DamageTypes damage = new HitData.DamageTypes
			{
				m_damage = 1f,
				m_blunt = 2f,
				m_slash = 3f,
				m_pierce = 4f,
				m_fire = 5f,
				m_frost = 6f,
				m_lightning = 7f,
				m_poison = 8f,
				m_spirit = 9f,
				m_chop = 100f,
				m_pickaxe = 1000f
			};
			Assert.Equal(90f, MonsterThreat.SwingHit(damage, 2f), 3);
		}

		/// <summary>
		/// Checks that a shot hits with the weapon's damage and the ammo that adds the most to it, times the attack's
		/// multiplier
		/// </summary>
		[Fact]
		public void ShootsWithTheBestAmmo()
		{
			HitData.DamageTypes bow = new HitData.DamageTypes { m_pierce = 50f, m_poison = 10f };
			List<HitData.DamageTypes> ammo = new List<HitData.DamageTypes>
			{
				new HitData.DamageTypes { m_pierce = 42f },
				new HitData.DamageTypes { m_pierce = 52f }
			};
			Assert.Equal(112f, MonsterThreat.ShotHit(bow, ammo, 1f), 3);
			Assert.Equal(224f, MonsterThreat.ShotHit(bow, ammo, 2f), 3);
		}

		/// <summary>
		/// Checks that a weapon with no ammo for it hits with its own damage alone
		/// </summary>
		[Fact]
		public void ShootsWithTheWeaponAloneWithNoAmmo()
		{
			HitData.DamageTypes spear = new HitData.DamageTypes { m_pierce = 75f };
			Assert.Equal(75f, MonsterThreat.ShotHit(spear, new List<HitData.DamageTypes>(), 1f), 3);
		}

		/// <summary>
		/// Checks that a viking's hit hand to hand is scaled by its MeleeScale and its skill, the way it deals it - a
		/// Mountains zombie's Fang Spear at skill 44 hits about 15% harder than the spear alone
		/// </summary>
		[Fact]
		public void ScalesAVikingsMeleeHitBySkillAndMeleeScale()
		{
			// 0.4 + 0.6 * 0.44 = 0.664 of the damage, times 1.75
			Assert.Equal(75f * 0.664f * 1.75f, MonsterThreat.VikingHit(75f, false, 1.75f, 0.44f), 3);
			Assert.Equal(75f * 1.75f, MonsterThreat.VikingHit(75f, false, 1.75f, 1f), 3);
		}

		/// <summary>
		/// Checks that a zombie viking's punch hits for its biome's punch scaled by its Unarmed skill and the attack - a
		/// Mountains zombie's 95 at skill 44 is about 63, and a Meadows zombie's 25 at full skill is 25
		/// </summary>
		[Fact]
		public void PunchesForTheBiomesPunch()
		{
			Assert.Equal(95f * 0.664f, MonsterThreat.PunchHit(95f, 1f, 0.44f), 3);
			Assert.Equal(25f, MonsterThreat.PunchHit(25f, 1f, 1f), 3);
			Assert.Equal(50f * VikingCore.SkillDamageBase, MonsterThreat.PunchHit(25f, 2f, 0f), 3);
		}

		/// <summary>
		/// Checks that a Mountains zombie viking fighting with its fists - 300 health, about 63 a punch, in half-strength
		/// Fenris armor - is tough for a PC viking in Fenris q1 with 175 health, whose best swing against it is a
		/// frost arrow's 37 at the bow's pace, and takes 2 of them
		/// </summary>
		[Fact]
		public void FindsAMountainFistZombieTough()
		{
			float punch = MonsterThreat.PunchHit(95f, 1f, 0.44f);
			// 37 through 15.5 armor is 21.5, 14 swings, against 5.4 of its 63 through 31 armor
			Assert.True(VikingCore.Outlasts(300f, punch, 15.5f, 175f, 31f, 37f));
			Assert.Equal(2, VikingCore.FightersNeeded(300f, punch, 15.5f, 175f, 31f, 37f));
		}

		/// <summary>
		/// Checks that a viking's shot is scaled by its skill but not by its MeleeScale, and that a skill out of range
		/// counts as none or full
		/// </summary>
		[Fact]
		public void ScalesAVikingsShotBySkillAlone()
		{
			Assert.Equal(112f * 0.664f, MonsterThreat.VikingHit(112f, true, 1.75f, 0.44f), 3);
			Assert.Equal(112f * VikingCore.SkillDamageBase, MonsterThreat.VikingHit(112f, true, 1.75f, -1f), 3);
			Assert.Equal(112f, MonsterThreat.VikingHit(112f, true, 1.75f, 2f), 3);
		}

		/// <summary>
		/// Checks that a monster with no attacks hits for nothing and reaches DefaultReach
		/// </summary>
		[Fact]
		public void WeighsNoAttacks()
		{
			KeyValuePair<float, float> weighed = MonsterThreat.Weigh(new List<MonsterThreat.Swing>());
			Assert.Equal(0f, weighed.Key, 3);
			Assert.Equal(MonsterThreat.DefaultReach, weighed.Value, 3);
		}

		/// <summary>
		/// Checks that the hardest hit is taken from every attack, a thrown one too, while the reach comes only from those
		/// that don't shoot or throw
		/// </summary>
		[Fact]
		public void TakesTheHardestHitAndTheFarthestReachHandToHand()
		{
			List<MonsterThreat.Swing> swings = new List<MonsterThreat.Swing>
			{
				new MonsterThreat.Swing { Hit = 40f, Range = 2.5f },
				new MonsterThreat.Swing { Hit = 60f, Range = 30f, Projectile = true },
				new MonsterThreat.Swing { Hit = 25f, Range = 3.5f }
			};
			KeyValuePair<float, float> weighed = MonsterThreat.Weigh(swings);
			Assert.Equal(60f, weighed.Key, 3);
			Assert.Equal(3.5f, weighed.Value, 3);
		}

		/// <summary>
		/// Checks that a monster that only shoots or throws reaches DefaultReach hand to hand
		/// </summary>
		[Fact]
		public void FallsBackToTheDefaultReachWhenItOnlyShoots()
		{
			List<MonsterThreat.Swing> swings = new List<MonsterThreat.Swing>
			{
				new MonsterThreat.Swing { Hit = 30f, Range = 20f, Projectile = true }
			};
			KeyValuePair<float, float> weighed = MonsterThreat.Weigh(swings);
			Assert.Equal(30f, weighed.Key, 3);
			Assert.Equal(MonsterThreat.DefaultReach, weighed.Value, 3);
		}

		/// <summary>
		/// Checks that only attacks that let a projectile loose count as shooting or throwing
		/// </summary>
		/// <param name="type">The kind of attack</param>
		/// <param name="expected">Whether it shoots</param>
		[Theory]
		[InlineData(Attack.AttackType.Projectile, true)]
		[InlineData(Attack.AttackType.TriggerProjectile, true)]
		[InlineData(Attack.AttackType.Horizontal, false)]
		[InlineData(Attack.AttackType.Vertical, false)]
		[InlineData(Attack.AttackType.Area, false)]
		public void OnlyProjectilesShoot(Attack.AttackType type, bool expected)
		{
			Assert.Equal(expected, MonsterThreat.IsShot(type));
		}

		/// <summary>
		/// Checks that every kind of attack but a taunt's can harm someone, so a Fuling Berserker's 20m taunt doesn't
		/// count as its reach
		/// </summary>
		/// <param name="type">The kind of attack</param>
		/// <param name="expected">Whether it can harm anyone</param>
		[Theory]
		[InlineData(Attack.AttackType.None, false)]
		[InlineData(Attack.AttackType.Horizontal, true)]
		[InlineData(Attack.AttackType.Vertical, true)]
		[InlineData(Attack.AttackType.Area, true)]
		[InlineData(Attack.AttackType.Projectile, true)]
		[InlineData(Attack.AttackType.TriggerProjectile, true)]
		public void TauntsStrikeNoOne(Attack.AttackType type, bool expected)
		{
			Assert.Equal(expected, MonsterThreat.Strikes(type));
		}

		/// <summary>
		/// Checks that a viking is weighed only by the weapons it fights with - never a torch, a worn-out weapon, or loot
		/// or a prop it carries, so a zombie viking carrying only a torch is weighed by its punch - while a monster of
		/// the game fights with any weapon it carries, a torch too, and nothing fights with what only hurts tamed creatures
		/// </summary>
		/// <param name="type">The weapon's type</param>
		/// <param name="tamedOnly">Whether it only hurts tamed creatures</param>
		/// <param name="broken">Whether it's worn out</param>
		/// <param name="carried">Whether it's loot or a prop</param>
		/// <param name="viking">Whether the monster is a viking</param>
		/// <param name="expected">Whether it fights with it</param>
		[Theory]
		[InlineData(ItemDrop.ItemData.ItemType.TwoHandedWeapon, false, false, false, true, true)]
		[InlineData(ItemDrop.ItemData.ItemType.Bow, false, false, false, true, true)]
		[InlineData(ItemDrop.ItemData.ItemType.Torch, false, false, false, true, false)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, false, true, false, true, false)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, false, false, true, true, false)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, true, false, false, true, false)]
		[InlineData(ItemDrop.ItemData.ItemType.Torch, false, false, false, false, true)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, false, true, true, false, true)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, true, false, false, false, false)]
		public void WeighsOnlyWhatItFightsWith(ItemDrop.ItemData.ItemType type, bool tamedOnly, bool broken, bool carried, bool viking, bool expected)
		{
			Assert.Equal(expected, MonsterThreat.FightsWith(type, tamedOnly, broken, carried, viking));
		}

		/// <summary>
		/// Checks that a Mountains zombie viking's punch weighs far harder than the torch it might carry - a torch's 19
		/// at its biome's MeleeScale and skill 38 is about 21, the hit Harek's zombie was wrongly weighed at, while its
		/// punch is about 60
		/// </summary>
		[Fact]
		public void APunchOutweighsATorch()
		{
			float torch = MonsterThreat.VikingHit(MonsterThreat.SwingHit(new HitData.DamageTypes { m_blunt = 4f, m_fire = 15f }, 1f), false, 1.75f, 0.38f);
			Assert.InRange(torch, 20.5f, 21.5f);
			Assert.True(MonsterThreat.PunchHit(95f, 1f, 0.38f) > torch * 2.5f);
		}

		/// <summary>
		/// Checks that a push throws a creature the way the game's pushback does - a stone golem's 113.7 throws a viking
		/// with a body mass of 10 at 28.4 meters a second, gear that slows it takes some off, and gear that slows it
		/// entirely or a body with no mass stops it
		/// </summary>
		[Fact]
		public void PushesLikeTheGamesPushback()
		{
			Assert.Equal(28.425f, MonsterThreat.PushSpeed(113.7f, 0f, 10f), 3);
			Assert.Equal(28.425f, MonsterThreat.PushSpeed(113.7f, 0.1f, 10f), 3);
			Assert.Equal(22.5f, MonsterThreat.PushSpeed(100f, -0.1f, 10f), 3);
			Assert.Equal(0f, MonsterThreat.PushSpeed(100f, -1.5f, 10f), 3);
			Assert.Equal(0f, MonsterThreat.PushSpeed(100f, 0f, 0f), 3);
		}
	}
}
