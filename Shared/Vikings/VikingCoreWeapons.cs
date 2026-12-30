using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// A viking's weapons - which it wields for each fight, how hard each hits the enemy in front of it through its
	/// resistances, the ammo it shoots, and its AI's reach and pace with them
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Checks whether a PC viking has a ranged weapon, from its ZDO - one whose gear holds a bow or crossbow of its
		/// own, or one marked to be rolled with one
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it has</returns>
		public static bool HasRanged(ZDO zdo)
		{
			if (zdo.GetBool(NeedsRangedKey))
			{
				return(true);
			}
			Inventory inventory = SavedInventory(zdo);
			return(inventory != null && inventory.GetAllItems().Exists((ItemDrop.ItemData item) => IsBow(item) && !VikingItems.IsCarried(item)));
		}

		/// <summary>
		/// Reads what a viking carries from its ZDO
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>Its inventory as last saved, or null before its gear is rolled</returns>
		private static Inventory SavedInventory(ZDO zdo)
		{
			VikingData saved = VikingData.FromBytes(zdo.GetByteArray(DataKey));
			byte[] bytes = zdo.GetByteArray(InventoryKey);
			if (saved == null || bytes == null)
			{
				return(null);
			}
			Inventory inventory = new Inventory(ZombiePrefabName, null, saved.Width, saved.Height);
			inventory.Load(new ZPackage(bytes));
			return(inventory);
		}

		/// <summary>
		/// Checks whether an item is a bow, one that shoots arrows
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsBow(ItemDrop.ItemData item)
		{
			return(item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow && !string.IsNullOrEmpty(item.m_shared.m_ammoType));
		}

		/// <summary>
		/// Switches weapons before an attack when the one in hand has broken or run out of ammo
		/// </summary>
		public void CheckWeapon()
		{
			ItemDrop.ItemData current = CurrentWeapon();
			if (current != null && !CanUse(current))
			{
				EquipWeapon();
			}
		}

		/// <summary>
		/// Wears down the weapon the viking just attacked with, the same as a player's - never a PC or NPC Dvergr's
		/// </summary>
		public void WearWeapon()
		{
			ItemDrop.ItemData weapon = CurrentWeapon();
			if (weapon != null && !IsVillageDvergr(humanoid) && weapon.m_shared.m_useDurability)
			{
				weapon.m_durability = Mathf.Max(0f, weapon.m_durability - weapon.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
			}
		}

		/// <summary>
		/// Notes an attack the viking just started, for a mod that follows its attacks (see AttackStarted)
		/// </summary>
		public void NoteAttack()
		{
			AttackStarted();
		}

		/// <summary>
		/// Notes an attack the viking just started, in a mod that follows its attacks
		/// </summary>
		partial void AttackStarted();

		/// <summary>
		/// Finds the weapon in the viking's hands
		/// </summary>
		/// <returns>The weapon, or null when it's fighting with its fists</returns>
		private ItemDrop.ItemData CurrentWeapon()
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			return((weapon != null && humanoid.GetInventory().ContainsItem(weapon)) ? weapon : null);
		}

		/// <summary>
		/// How close an enemy comes before a PC viking with a bow draws its melee weapon instead, and how far off it
		/// gets before the viking goes back to picking by the fight, in meters - apart, so it doesn't switch back and forth
		/// </summary>
		private const float MeleeDrawRange = 3f;
		private const float MeleeKeepRange = 6f;

		/// <summary>
		/// How much of its damage a bow or crossbow is counted for against a melee weapon, since it shoots more slowly
		/// than a melee weapon swings
		/// </summary>
		private const float RangedPace = 0.6f;

		/// <summary>
		/// The same for a mage's staff, which casts more slowly than a bow shoots, and how many seconds the mage waits from
		/// one cast to the next
		/// </summary>
		private const float StaffPace = 0.3f;
		public const float StaffInterval = 5f;

		/// <summary>
		/// How hard a mage's staff has to hurt an enemy against its melee weapon for it to stand back and cast, since it
		/// wears a mage's light armor
		/// </summary>
		private const float StaffLeast = 0.5f;

		/// <summary>
		/// How many times a cast of each staff hits an enemy, for a staff whose cast hits more than once - the shards it
		/// looses (see StaffBursts), or the half of a clusterbomb's bomblets that land near enough to it
		/// </summary>
		private static readonly Dictionary<string, int> StaffHits = new Dictionary<string, int>
		{
			{ "StaffIceShards", StaffBursts },
			{ "StaffClusterbomb", 6 }
		};

		/// <summary>
		/// How many shards a mage looses in one cast of a staff that a player keeps casting for as long as the button's held
		/// </summary>
		public const int StaffBursts = 8;

		/// <summary>
		/// Gets how many times a cast of a staff hits an enemy
		/// </summary>
		/// <param name="prefab">The staff's prefab name</param>
		/// <returns>How many, 1 for most</returns>
		internal static int HitsOf(string prefab)
		{
			return((prefab != null && StaffHits.TryGetValue(prefab, out int hits)) ? hits : 1);
		}

		/// <summary>
		/// Checks whether the viking is a mage - a PC viking with a mage's staff of its own, broken or not
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsMage()
		{
			return(IsPCViking(humanoid) && !IsVillageDvergr(humanoid) && HasMageStaff(humanoid.GetInventory()));
		}

		/// <summary>
		/// Checks whether an inventory holds a mage's staff of the viking's own, broken or not (see IsMage)
		/// </summary>
		/// <param name="inventory">The viking's inventory</param>
		/// <returns>True when it does</returns>
		internal static bool HasMageStaff(Inventory inventory)
		{
			return(inventory.GetAllItems().Exists((ItemDrop.ItemData item) => (VikingItems.IsAttackStaff(item) || VikingItems.IsWardStaff(item)) && !VikingItems.IsCarried(item)));
		}

		/// <summary>
		/// Finds the staff a mage attacks an enemy with, whether or not it's in its hands
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>The staff, or null when it's no mage or has none it can use</returns>
		internal ItemDrop.ItemData AttackStaff(Character target)
		{
			ItemDrop.ItemData staff = (IsMage() ? BestRanged(Resistances(target)) : null);
			return(VikingItems.IsAttackStaff(staff) ? staff : null);
		}

		/// <summary>
		/// Checks whether the viking is a mage with a melee weapon in its hands rather than a staff
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool IsMageInMelee()
		{
			ItemDrop.ItemData current = CurrentWeapon();
			return(current != null && !IsRanged(current) && !VikingItems.IsWardStaff(current) && IsMage());
		}

		/// <summary>
		/// Finds the staff a mage shields its fellows with, while it isn't broken
		/// </summary>
		/// <returns>The staff, or null when it has none it can use</returns>
		public ItemDrop.ItemData WardStaff()
		{
			if (!IsPCViking(humanoid))
			{
				return(null);
			}
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => VikingItems.IsWardStaff(item) && !VikingItems.IsCarried(item) && (!item.m_shared.m_useDurability || item.m_durability > 0f)));
		}

		/// <summary>
		/// Picks the weapon the viking should wield. A PC or NPC viking slaughtering livestock wields the village's
		/// butcher knife when it has it (see SlaughterWeapon). A PC Dvergr mage holds its staff (see MageStaff), and a PC
		/// viking who's a mage the staff it's shielding its fellows with (see CastingStaff). A zombie viking wields the
		/// one the player was wielding while it still works, or else the one that deals the most damage, and an NPC viking its knife. A PC viking
		/// with both a melee weapon and a bow or crossbow with ammo picks between them for the fight in front of it (see ChooseForFight), and the bow or
		/// crossbow while it aims at a bird or at prey from afar (see VillageLife.AimingBow). Against a deathsquito diving
		/// at it, it picks a one-handed weapon to go beside its shield, or a two-handed one (see DiveWeapon), sparring
		/// with a training dummy, the melee weapon it would fight it with (see SparringWeapon), and holding a tough
		/// monster off behind its shield, a one-handed weapon to go beside it (see VillageLife.HoldsOff)
		/// </summary>
		/// <returns>The weapon, or null for fists</returns>
		private ItemDrop.ItemData ChooseWeapon()
		{
			ItemDrop.ItemData butcher = null;
			SlaughterWeapon(ref butcher);
			if (butcher != null)
			{
				return(butcher);
			}
			ItemDrop.ItemData staff = null;
			MageStaff(ref staff);
			if (staff != null)
			{
				return(staff);
			}
			CastingStaff(ref staff);
			if (staff != null)
			{
				return(staff);
			}
			if (!IsPCViking(humanoid))
			{
				if (data.WeaponSlot.x >= 0)
				{
					ItemDrop.ItemData held = humanoid.GetInventory().GetItemAt(data.WeaponSlot.x, data.WeaponSlot.y);
					if (held != null && CanUse(held))
					{
						return(held);
					}
				}
				return(BestWeapon(false));
			}
			// A deathsquito diving at it is met with a shield and a one-handed weapon, or a two-handed one (see
			// UpdateDiveDefense)
			if (diver != null && !diver.IsDead())
			{
				ItemDrop.ItemData diveWeapon = DiveWeapon();
				if (diveWeapon != null)
				{
					return(diveWeapon);
				}
			}
			ItemDrop.ItemData sparring = null;
			SparringWeapon(ref sparring);
			if (sparring != null)
			{
				return(sparring);
			}
			// Each weapon is weighed against the enemy in front of it, through its resistances
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			// Holding a tough monster off behind its shield, it fights with a one-handed weapon beside it
			if (target != null && life != null && life.HoldsOff(target) && ShieldWorks())
			{
				ItemDrop.ItemData oneHanded = BestMelee(ItemDrop.ItemData.ItemType.OneHandedWeapon, target);
				if (oneHanded != null)
				{
					return(oneHanded);
				}
			}
			HitData.DamageModifiers? resistances = Resistances(target);
			ItemDrop.ItemData melee = BestWeapon(true, resistances);
			ItemDrop.ItemData ranged = BestRanged(resistances);
			if (melee == null || ranged == null)
			{
				return(melee ?? ranged);
			}
			// Aiming at a bird or at prey from afar, it shoots
			if (life != null && life.AimingBow())
			{
				return(ranged);
			}
			return(ChooseForFight(melee, ranged, target));
		}

		/// <summary>
		/// Sets the weapon a PC or NPC viking slaughters livestock with, when it has one for the animal its AI is after
		/// </summary>
		/// <param name="weapon">The weapon, set here, or left null</param>
		partial void SlaughterWeapon(ref ItemDrop.ItemData weapon);

		/// <summary>
		/// Sets the staff a PC Dvergr mage holds in place of a weapon, whose eitr it doesn't need since it casts its own
		/// spells
		/// </summary>
		/// <param name="staff">The staff, set here, or left null for anyone else</param>
		partial void MageStaff(ref ItemDrop.ItemData staff);

		/// <summary>
		/// Sets the staff a PC viking who's a mage holds while it shields its fellows with it
		/// </summary>
		/// <param name="staff">The staff, set here, or left null while it isn't</param>
		partial void CastingStaff(ref ItemDrop.ItemData staff);

		/// <summary>
		/// How near a mage's AI walks up to its enemy, past the enemy's own radius, in meters - in reach of most of its
		/// spells
		/// </summary>
		private const float MageRange = 12f;

		/// <summary>
		/// Sets the AI range a PC or NPC viking swings at the livestock it's slaughtering from, so its swing lands
		/// </summary>
		/// <param name="attack">The attack of the melee weapon in its hands</param>
		/// <param name="range">The range, set to the reach of its swing (see MeleeReach) and changed here</param>
		partial void SlaughterRange(Attack attack, ref float range);

		/// <summary>
		/// Sets the weapon a PC viking trains with while it spars with a training dummy, when it has one
		/// </summary>
		/// <param name="weapon">The weapon, set here, or left null</param>
		partial void SparringWeapon(ref ItemDrop.ItemData weapon);

		/// <summary>
		/// Picks between a PC viking's melee weapon and its bow for the fight in front of it - the bow against a
		/// root, its melee weapon with its enemy up close (see CloseQuarters), the bow against an enemy it can't reach
		/// or get to through the crowd around it, or one it's keeping away from (see VillageLife.WantsBow), and the bow
		/// while it's below HurtRangedShare of its health, even one that hurts less - and otherwise the one that hurts
		/// most, by its damage through the enemy's resistances and the viking's skill with it. A mage keeps to its staff
		/// up close too, and takes its knife while it holds its casts back (see VillageLife.HoldsCast) or when the staff
		/// barely hurts the enemy (see PrefersStaff)
		/// </summary>
		/// <param name="melee">Its best melee weapon against the enemy</param>
		/// <param name="ranged">Its best bow or crossbow it has ammo for, or mage's staff, against the enemy</param>
		/// <param name="target">The enemy, or null</param>
		/// <returns>The weapon</returns>
		private ItemDrop.ItemData ChooseForFight(ItemDrop.ItemData melee, ItemDrop.ItemData ranged, Character target)
		{
			if (target != null)
			{
				if (MonsterThreat.IsRoot(target))
				{
					return(ranged);
				}
				if (VikingItems.IsAttackStaff(ranged) ? (life != null && life.HoldsCast(target)) : CloseQuarters(target))
				{
					return(melee);
				}
				if (life != null && life.WantsBow(target))
				{
					return(ranged);
				}
				// Hurt, it would rather keep its distance than trade blows
				if (humanoid.GetHealthPercentage() < HurtRangedShare)
				{
					return(ranged);
				}
			}
			HitData.DamageModifiers? resistances = Resistances(target);
			float shot = Hurt(ranged, resistances);
			float swing = Hurt(melee, resistances);
			return((VikingItems.IsAttackStaff(ranged) ? PrefersStaff(shot, swing) : PrefersRanged(shot, swing)) ? ranged : melee);
		}

		/// <summary>
		/// Checks whether a mage casts at an enemy rather than going in with its melee weapon - unless its staff hurts the
		/// enemy less than StaffLeast as much
		/// </summary>
		/// <param name="staff">How hard a cast hurts the enemy (see Hurt)</param>
		/// <param name="melee">How hard its melee weapon does</param>
		/// <returns>True for the staff</returns>
		internal static bool PrefersStaff(float staff, float melee)
		{
			return(staff > 0f && staff >= melee * StaffLeast);
		}

		/// <summary>
		/// The share of its health a PC viking has to be below to shoot its enemy rather than fight it hand to hand
		/// </summary>
		private const float HurtRangedShare = 0.5f;

		/// <summary>
		/// Checks whether a bow or crossbow hurts more than a melee weapon, counting it for RangedPace of its damage since
		/// it shoots more slowly - the melee weapon when they come out even
		/// </summary>
		/// <param name="ranged">How hard the viking hits with the bow (see Hurt)</param>
		/// <param name="melee">How hard it hits with the melee weapon</param>
		/// <returns>True for the bow</returns>
		internal static bool PrefersRanged(float ranged, float melee)
		{
			return(ranged * RangedPace > melee);
		}

		/// <summary>
		/// Measures how hard the viking hits a creature with a weapon - its damage, counting its ammo, through the
		/// creature's resistances, scaled by the viking's skill with it the way a player's damage is, and a zombie
		/// viking's melee weapon by its biome's MeleeScale (see DamageScale)
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="resistances">The creature's resistances, or null for its damage as it is</param>
		/// <returns>The damage</returns>
		private float Hurt(ItemDrop.ItemData weapon, HitData.DamageModifiers? resistances)
		{
			float scale = (MeleeScaled(IsRanged(weapon)) ? VikingGear.Get(BiomeIndex()).MeleeScale : 1f);
			return(ScaledBy(Damage(weapon, resistances) * scale * ShotShare(weapon), weapon.m_shared.m_skillType));
		}

		/// <summary>
		/// Measures the least a normal blow with the weapon in the viking's hands takes off a creature as it lands,
		/// following the game's Attack.DoMeleeAttack and Character.RPC_Damage - at the bottom of what its skill rolls,
		/// doubled while the creature staggers, through its resistances and armor and scaled by the world's modifiers. A
		/// combo's last blow and a sneak attack, which hit harder, aren't counted
		/// </summary>
		/// <param name="target">The creature</param>
		/// <param name="caught">How many creatures the blow catches, which share out its damage</param>
		/// <returns>The damage, or 0 against a creature that's blocking</returns>
		public float LeastBlow(Character target, int caught)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (weapon == null || Game.instance == null || target.IsBlocking())
			{
				return(0f);
			}
			Attack attack = weapon.m_shared.m_attack;
			Skills.SkillType skill = weapon.m_shared.m_skillType;
			HitData hit = new HitData();
			hit.m_damage = weapon.GetDamage();
			hit.m_damage.Modify(attack.m_damageMultiplier * LeastRoll(skill) * DamageScale());
			if (attack.m_multiHit && attack.m_lowerDamagePerHit)
			{
				hit.m_damage.Modify(CaughtShare(caught));
			}
			humanoid.GetSEMan().ModifyAttack(skill, ref hit);
			// The game scales what any attacker but a player deals by the enemies' damage rate, then what any creature but
			// a player takes by the players'
			Vector3 position = target.transform.position;
			hit.m_damage.Modify(Game.instance.GetDifficultyDamageScalePlayer(position) * Game.m_enemyDamageRate);
			if (target.IsStaggering() && !IsLivingViking(target))
			{
				hit.m_damage.Modify(2f);
			}
			float worldArmor = Game.m_worldLevel * Game.instance.m_worldLevelEnemyBaseAC;
			float landed = Landed(hit.m_damage, target.GetDamageModifiers(), worldArmor, target.GetBodyArmor());
			return(landed * Game.instance.GetDifficultyDamageScaleEnemy(position) * Game.m_playerDamageRate);
		}

		/// <summary>
		/// Finds the least of a weapon's damage the viking rolls with a skill (see VikingBody.GetRandomSkillFactor)
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <returns>The share of the damage</returns>
		private float LeastRoll(Skills.SkillType skill)
		{
			float level = SkillLevel(skill);
			if (level < 0f)
			{
				// The bottom of Character.GetRandomSkillFactor's roll
				return(Mathf.Sqrt(0.75f) * nview.GetZDO().GetFloat(ZDOVars.s_randomSkillFactor, 1f));
			}
			VikingSkillFactors.DamageRange(skill, level, out float min, out float _);
			return(min);
		}

		/// <summary>
		/// Works out the share of a blow's damage each creature it catches takes, the way the game shares it out - all of
		/// it for one alone
		/// </summary>
		/// <param name="caught">How many creatures it catches</param>
		/// <returns>The share</returns>
		internal static float CaughtShare(int caught)
		{
			return((caught > 1) ? 1f / (caught * 0.75f) : 1f);
		}

		/// <summary>
		/// Works out how much of a blow comes off a creature's health as it lands, through its resistances and armor -
		/// leaving out poison, fire and spirit, which the game deals over time
		/// </summary>
		/// <param name="damage">The blow's damage</param>
		/// <param name="resistances">The creature's resistances</param>
		/// <param name="worldArmor">The armor the world's level gives it, or 0</param>
		/// <param name="bodyArmor">The armor it wears, or 0</param>
		/// <returns>The damage</returns>
		internal static float Landed(HitData.DamageTypes damage, HitData.DamageModifiers resistances, float worldArmor, float bodyArmor)
		{
			HitData.DamageTypes landed = Resisted(damage, resistances);
			landed.ApplyArmor(worldArmor);
			landed.m_poison = 0f;
			landed.m_fire = 0f;
			landed.m_spirit = 0f;
			landed.ApplyArmor(bodyArmor);
			return(CombatDamage(landed));
		}

		/// <summary>
		/// The share of a weapon's damage a viking with no skill in it deals - the rest comes with skill, the same as a
		/// player's
		/// </summary>
		public const float SkillDamageBase = 0.4f;

		/// <summary>
		/// Works out the damage a viking deals with a skill, the way a player's is scaled by theirs - SkillDamageBase of
		/// it with no skill, rising to all of it at 100
		/// </summary>
		/// <param name="damage">The full damage</param>
		/// <param name="level">The viking's level in the skill, where below 0 counts as 0 and above 100 as 100</param>
		/// <returns>The damage it deals</returns>
		internal static float SkillScaled(float damage, float level)
		{
			float skill = Mathf.Clamp01(level / 100f);
			return(damage * (SkillDamageBase + (1f - SkillDamageBase) * skill));
		}

		/// <summary>
		/// Works out how much a skill raises what it boosts, the way a player's Run and Jump skills do - nothing with no
		/// skill, rising to the whole bonus at 100
		/// </summary>
		/// <param name="level">The viking's level in the skill, where below 0 counts as 0 and above 100 as 100</param>
		/// <param name="bonus">How much more it adds at full skill, like 0.4 for 40% more</param>
		/// <returns>The factor to multiply by, from 1 to 1 + bonus</returns>
		internal static float SkillBoost(float level, float bonus)
		{
			return(1f + Mathf.Clamp01(level / 100f) * bonus);
		}

		/// <summary>
		/// Finds the viking's best bow or crossbow it has ammo for, by the damage it deals with that ammo
		/// </summary>
		/// <param name="resistances">The resistances of the creature it's for, which the damage goes through, or null</param>
		/// <returns>The weapon, or null when it has none it can shoot</returns>
		private ItemDrop.ItemData BestRanged(HitData.DamageModifiers? resistances = null)
		{
			ItemDrop.ItemData best = null;
			float bestDamage = 0f;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!IsRanged(item) || !CanUse(item))
				{
					continue;
				}
				float damage = Damage(item, resistances);
				if (best == null || damage > bestDamage)
				{
					best = item;
					bestDamage = damage;
				}
			}
			return(best);
		}

		/// <summary>
		/// Measures the hardest the viking hits a creature with any weapon it can fight with, by its damage through the
		/// creature's resistances and its skill, or with its fists when it has none
		/// </summary>
		/// <param name="target">The creature, or null for the damage as it is</param>
		/// <returns>The damage</returns>
		public float StrikeDamage(Character target = null)
		{
			return(Strike(Resistances(target), 1f));
		}

		/// <summary>
		/// Measures how much the viking deals a creature in the time a melee swing takes - its hardest hit (see
		/// StrikeDamage), counting a bow or crossbow at RangedPace of its damage and a mage's staff at StaffPace, since
		/// they shoot more slowly
		/// </summary>
		/// <param name="resistances">The creature's resistances</param>
		/// <returns>The damage</returns>
		public float SwingDamage(HitData.DamageModifiers resistances)
		{
			return(Strike(resistances, PaceOf(BestRanged(resistances))));
		}

		/// <summary>
		/// Measures how much the viking deals a creature out of a melee weapon's reach in the time a melee swing takes, with
		/// its best bow, crossbow or mage's staff alone (see SwingDamage)
		/// </summary>
		/// <param name="resistances">The creature's resistances</param>
		/// <returns>The damage, or 0 with none it can shoot or cast with</returns>
		public float ShotDamage(HitData.DamageModifiers resistances)
		{
			ItemDrop.ItemData ranged = BestRanged(resistances);
			return((ranged != null) ? Hurt(ranged, resistances) * PaceOf(ranged) : 0f);
		}

		/// <summary>
		/// Gets the share of its damage a ranged weapon is counted for against a melee weapon, by how slowly it shoots
		/// </summary>
		/// <param name="ranged">The bow, crossbow or mage's staff, or null</param>
		/// <returns>The share</returns>
		private static float PaceOf(ItemDrop.ItemData ranged)
		{
			return(VikingItems.IsAttackStaff(ranged) ? StaffPace : RangedPace);
		}

		/// <summary>
		/// Measures the hardest the viking hits a creature with its best melee weapon or its best bow or crossbow, or
		/// with its fists when it has neither it can use, through the creature's resistances and its skill (see
		/// BestStrike)
		/// </summary>
		/// <param name="resistances">The creature's resistances, or null for the damage as it is</param>
		/// <param name="rangedShare">The share of a bow's or crossbow's damage it's counted for</param>
		/// <returns>The damage</returns>
		private float Strike(HitData.DamageModifiers? resistances, float rangedShare)
		{
			ItemDrop.ItemData melee = BestWeapon(true, resistances);
			ItemDrop.ItemData ranged = BestRanged(resistances);
			HitData.DamageTypes fists = new HitData.DamageTypes();
			fists.m_blunt = Punch();
			float unarmed = ScaledBy(CombatDamage(Resisted(fists, resistances)), Skills.SkillType.Unarmed);
			float? meleeDamage = ((melee != null) ? Hurt(melee, resistances) : (float?)null);
			float? rangedDamage = ((ranged != null) ? Hurt(ranged, resistances) : (float?)null);
			return(BestStrike(unarmed, meleeDamage, rangedDamage, rangedShare));
		}

		/// <summary>
		/// Picks the hardest a viking hits with what it would fight with - the more of its melee weapon's damage and its
		/// bow's or crossbow's at its share, and its fists' only when it has neither, since a viking with a weapon it can
		/// use never fights unarmed (see ChooseWeapon)
		/// </summary>
		/// <param name="fists">What its fists deal</param>
		/// <param name="melee">What its best melee weapon deals, or null with none it can use</param>
		/// <param name="ranged">What its best bow or crossbow deals, or null with none it can shoot</param>
		/// <param name="rangedShare">The share of the bow's or crossbow's damage it's counted for</param>
		/// <returns>The damage</returns>
		internal static float BestStrike(float fists, float? melee, float? ranged, float rangedShare)
		{
			if (melee == null && ranged == null)
			{
				return(fists);
			}
			float best = 0f;
			if (melee != null)
			{
				best = Mathf.Max(best, melee.Value);
			}
			if (ranged != null)
			{
				best = Mathf.Max(best, ranged.Value * rangedShare);
			}
			return(best);
		}

		/// <summary>
		/// Measures how much a working shield of the viking's holds back of a blocked hit - its block power at the
		/// viking's blocking skill, the way the game works it out as it blocks (see Humanoid.BlockAttack)
		/// </summary>
		/// <returns>The block power, or 0 with no shield that works</returns>
		public float BlockPower()
		{
			return(ShieldWorks() ? shield.GetBlockPower(Mathf.Clamp01(SkillLevel(Skills.SkillType.Blocking) / 100f)) : 0f);
		}

		/// <summary>
		/// Gets a creature's resistances, as the game puts a hit on it through them
		/// </summary>
		/// <param name="target">The creature, or null</param>
		/// <returns>Its resistances, or null with no creature</returns>
		private static HitData.DamageModifiers? Resistances(Character target)
		{
			return((target != null) ? target.GetDamageModifiers() : (HitData.DamageModifiers?)null);
		}

		/// <summary>
		/// Measures the viking's best melee weapon by the damage it deals
		/// </summary>
		/// <returns>The damage, or 0 when it fights with its fists</returns>
		public float MeleeDamage()
		{
			ItemDrop.ItemData weapon = BestWeapon(true);
			return((weapon != null) ? Damage(weapon) : 0f);
		}

		/// <summary>
		/// Finds the weapon the viking can fight with that deals the most damage
		/// </summary>
		/// <param name="melee">True to leave out bows and crossbows</param>
		/// <param name="resistances">The resistances of the creature it's for, which the damage goes through - so a
		/// weapon of what it's weak to over one of what it resists - or null</param>
		/// <param name="fit">Checks whether a weapon will do, or null when any it can fight with does</param>
		/// <returns>The weapon, or null when it has none</returns>
		private ItemDrop.ItemData BestWeapon(bool melee, HitData.DamageModifiers? resistances = null, System.Predicate<ItemDrop.ItemData> fit = null)
		{
			ItemDrop.ItemData best = null;
			float bestDamage = 0f;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!CanUse(item) || (melee && IsRanged(item)) || (fit != null && !fit(item)))
				{
					continue;
				}
				float damage = Damage(item, resistances);
				if (best == null || damage > bestDamage)
				{
					best = item;
					bestDamage = damage;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the viking's target is close enough to fight hand to hand - within MeleeDrawRange, or
		/// MeleeKeepRange while it already has a melee weapon in its hands
		/// </summary>
		/// <param name="target">The target</param>
		/// <returns>True when it is</returns>
		internal bool CloseQuarters(Character target)
		{
			ItemDrop.ItemData current = CurrentWeapon();
			float range = ((current != null && !IsRanged(current)) ? MeleeKeepRange : MeleeDrawRange);
			return(Utils.DistanceXZ(target.transform.position, transform.position) <= range);
		}

		/// <summary>
		/// Checks whether the viking can fight with an item - a weapon of its own, not loot it carries or a tool it holds
		/// for show, other than a torch that isn't broken, has ammo when it takes ammo, doesn't need eitr unless it's a
		/// mage's staff, and deals damage to more than tamed creatures. A PC viking keeps a pickaxe for mining and never
		/// fights with one, no viking fights with a scythe, an NPC viking only ever fights with a knife, or its fists
		/// (see IsKnife), and a mage with no melee weapon but a knife (see IsMage)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it can</returns>
		private bool CanUse(ItemDrop.ItemData item)
		{
			return(CanUse(item, true));
		}

		/// <summary>
		/// Checks whether an item is a knife - a weapon of the Knives skill, the only kind an NPC viking takes up, and the
		/// only melee weapon a mage does
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsKnife(ItemDrop.ItemData item)
		{
			return(item != null && item.IsWeapon() && item.m_shared.m_skillType == Skills.SkillType.Knives);
		}

		/// <summary>
		/// Checks whether a weapon is a melee weapon a mage never fights with - any but a knife, leaving out bows and
		/// crossbows, staffs, which take eitr, and pickaxes, which are for mining
		/// </summary>
		/// <param name="item">The weapon</param>
		/// <returns>True when it is</returns>
		internal static bool IsMeleeButKnife(ItemDrop.ItemData item)
		{
			Attack attack = item.m_shared.m_attack;
			return(item.IsWeapon() && !IsKnife(item) && !IsRanged(item) && !IsPickaxe(item) && (attack == null || attack.m_attackEitr <= 0f));
		}

		/// <summary>
		/// Checks whether an item is the knife a mage fights up close with - its best one that isn't broken
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is, false for anyone but a mage</returns>
		public bool IsMageKnife(ItemDrop.ItemData item)
		{
			return(IsKnife(item) && IsMage() && item == BestOfKind(false, null));
		}

		/// <summary>
		/// Checks whether an item is a pickaxe - one that mines with the Pickaxes skill
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsPickaxe(ItemDrop.ItemData item)
		{
			return(item != null && item.m_shared.m_skillType == Skills.SkillType.Pickaxes && item.m_shared.m_damages.m_pickaxe > 0f);
		}

		/// <summary>
		/// Checks whether the viking can fight with an item, or could once it has ammo for it
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="needAmmo">False to leave out whether it has ammo for a weapon that takes ammo</param>
		/// <returns>True when it can</returns>
		private bool CanUse(ItemDrop.ItemData item, bool needAmmo)
		{
			return(CanUse(item, needAmmo, false));
		}

		/// <summary>
		/// Checks whether the viking can fight with an item, or could once it has ammo for it or once it's repaired
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="needAmmo">False to leave out whether it has ammo for a weapon that takes ammo</param>
		/// <param name="evenBroken">True to leave out whether it's broken</param>
		/// <returns>True when it can</returns>
		private bool CanUse(ItemDrop.ItemData item, bool needAmmo, bool evenBroken)
		{
			ItemDrop.ItemData staff = null;
			MageStaff(ref staff);
			if (staff != null && item == staff)
			{
				return(true);
			}
			if (!item.IsWeapon() || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch || VikingGear.IsTankard(item) || VikingGear.IsHook(item) || VikingItems.IsCarried(item) || VikingItems.IsProp(item) || (IsNPCViking(humanoid) && !IsKnife(item)))
			{
				return(false);
			}
			// A weapon that only hurts tamed creatures, like the butcher knife, can't hurt the viking's enemies (see
			// Attack.DoMeleeAttack and DoAreaAttack)
			if (item.m_shared.m_tamedOnly)
			{
				return(false);
			}
			if (IsPickaxe(item) && IsPCViking(humanoid))
			{
				return(false);
			}
			if (IsMeleeButKnife(item) && IsMage())
			{
				return(false);
			}
			ItemDrop.ItemData.SharedData shared = item.m_shared;
			if (!evenBroken && shared.m_useDurability && item.m_durability <= 0f)
			{
				return(false);
			}
			Attack attack = shared.m_attack;
			bool casts = (VikingItems.IsAttackStaff(item) && IsPCViking(humanoid) && !IsVillageDvergr(humanoid));
			if (attack == null || string.IsNullOrEmpty(attack.m_attackAnimation) || (attack.m_attackEitr > 0f && !casts))
			{
				return(false);
			}
			// A scythe, whose swing harvests, is kept for the fields
			if (attack.m_harvest)
			{
				return(false);
			}
			if (!string.IsNullOrEmpty(shared.m_ammoType) && FindAmmo(item) == null)
			{
				return(!needAmmo);
			}
			return(Damage(item) > 0f);
		}

		/// <summary>
		/// Checks whether a weapon fights from afar - a bow or crossbow, which shoots ammo, or the staff a mage attacks with
		/// </summary>
		/// <param name="item">The weapon, or null</param>
		/// <returns>True when it does</returns>
		public static bool IsRanged(ItemDrop.ItemData item)
		{
			return(item != null && (!string.IsNullOrEmpty(item.m_shared.m_ammoType) || VikingItems.IsAttackStaff(item)) && item.m_shared.m_attack != null && item.m_shared.m_attack.m_attackType == Attack.AttackType.Projectile);
		}

		/// <summary>
		/// Finds the weapon the viking fights with as a rule - the one it's set to wield while it isn't broken, even
		/// while it's out of ammo, or else the one it would wield now
		/// </summary>
		/// <returns>The weapon, or null for its fists</returns>
		private ItemDrop.ItemData MainWeapon()
		{
			if (GetData() == null)
			{
				return(null);
			}
			if (data.WeaponSlot.x >= 0)
			{
				ItemDrop.ItemData held = humanoid.GetInventory().GetItemAt(data.WeaponSlot.x, data.WeaponSlot.y);
				if (held != null && CanUse(held, false))
				{
					return(held);
				}
			}
			return(ChooseWeapon());
		}

		/// <summary>
		/// Checks whether the viking can shoot - a PC viking with a bow or crossbow it has ammo for, which it picks
		/// up as the fight calls for it, or a zombie viking that fights with one as a rule
		/// </summary>
		/// <returns>True when it can</returns>
		public bool IsArcher()
		{
			return(IsPCViking(humanoid) ? (BestRanged() != null) : IsRanged(MainWeapon()));
		}

		/// <summary>
		/// Finds the bow or crossbow the viking shoots with - the one in its hands, or else its best one it has ammo for
		/// </summary>
		/// <returns>The weapon, or null when it has none</returns>
		public ItemDrop.ItemData Bow()
		{
			ItemDrop.ItemData current = CurrentWeapon();
			return((current != null && IsRanged(current)) ? current : BestRanged());
		}

		/// <summary>
		/// Rates a piece of gear against others of its kind, by the same measures it's taken up by (see WouldTakeUp) - a
		/// shield by how well it blocks, a weapon by the damage it deals with the ammo it would shoot, and armor by how
		/// much armor it gives
		/// </summary>
		/// <param name="item">The piece</param>
		/// <returns>Its rating</returns>
		public float GearValue(ItemDrop.ItemData item)
		{
			if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
			{
				return(item.GetBlockPower(0f));
			}
			return(item.IsWeapon() ? Damage(item) : item.GetArmor());
		}

		/// <summary>
		/// Adds up the damage a weapon deals to creatures, with the ammo it would shoot
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <returns>Its damage, leaving out chopping and mining</returns>
		private float Damage(ItemDrop.ItemData weapon)
		{
			return(Damage(weapon, null));
		}

		/// <summary>
		/// What a shot from the crossbow of the game's Dvergr deals, in the Mistlands, the Ashlands and the Deep North
		/// </summary>
		internal const float DvergrShot = 110f;
		internal const float AshlandsDvergrShot = 210f;
		internal const float DeepNorthDvergrShot = 250f;

		/// <summary>
		/// Gets the share of a weapon's damage a PC or NPC Dvergr deals with it - a bow or crossbow no more than the
		/// crossbow the game's Dvergr shoot - and all of it for any other viking
		/// </summary>
		/// <param name="weapon">The weapon, or null</param>
		/// <returns>The share, from 0 to 1</returns>
		public float ShotShare(ItemDrop.ItemData weapon)
		{
			if (!IsVillageDvergr(humanoid) || !IsRanged(weapon))
			{
				return(1f);
			}
			return(ShotShare(Damage(weapon), BiomeIndex()));
		}

		/// <summary>
		/// Works out the share of a shot's damage that brings it down to the game's Dvergr's crossbow
		/// </summary>
		/// <param name="damage">What the shot deals, with its ammo</param>
		/// <param name="biome">The index of the biome the Dvergr is from</param>
		/// <returns>The share, from 0 to 1 - all of it for a weaker shot</returns>
		internal static float ShotShare(float damage, int biome)
		{
			float most = DvergrShot;
			if (biome == VikingGear.IndexOf(Heightmap.Biome.DeepNorth))
			{
				most = DeepNorthDvergrShot;
			}
			else if (biome == VikingGear.IndexOf(Heightmap.Biome.AshLands))
			{
				most = AshlandsDvergrShot;
			}
			return((damage > most) ? most / damage : 1f);
		}

		/// <summary>
		/// Adds up the damage a weapon deals to a creature, with the ammo it would shoot at it (see BestAmmo) or for a mage's
		/// staff with every hit of a cast (see HitsOf), through
		/// the creature's resistances the way the game applies them - more of what it's weak to, less of what it resists
		/// and none of what it's immune to, its armor and status effects included - or as it is with no creature
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="resistances">The creature's resistances, or null</param>
		/// <returns>Its damage, leaving out chopping and mining</returns>
		private float Damage(ItemDrop.ItemData weapon, HitData.DamageModifiers? resistances)
		{
			HitData.DamageTypes damage = weapon.GetDamage();
			ItemDrop.ItemData ammo = (BestAmmo(weapon, resistances) ?? FindAmmo(weapon));
			if (ammo != null)
			{
				damage.Add(ammo.GetDamage());
			}
			int hits = ((VikingItems.IsAttackStaff(weapon) && weapon.m_dropPrefab != null) ? HitsOf(weapon.m_dropPrefab.name) : 1);
			return(CombatDamage(Resisted(damage, resistances)) * hits);
		}

		/// <summary>
		/// Finds the ammo the viking has that a bow or crossbow hurts a creature most with, along with the weapon's own
		/// damage, through the creature's resistances - or with no creature, the ammo that hurts the living most, which
		/// are immune to spirit damage, so silver arrows are kept for the dead. Of ammo that hurts as much, the one with
		/// the least spirit damage
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="resistances">The creature's resistances, or null with no creature</param>
		/// <returns>The ammo, or null when the weapon takes none or the viking has none it can ready</returns>
		private ItemDrop.ItemData BestAmmo(ItemDrop.ItemData weapon, HitData.DamageModifiers? resistances)
		{
			string ammoType = weapon.m_shared.m_ammoType;
			if (string.IsNullOrEmpty(ammoType))
			{
				return(null);
			}
			HitData.DamageTypes own = weapon.GetDamage();
			ItemDrop.ItemData best = null;
			float bestDamage = 0f;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Ammo || item.m_shared.m_ammoType != ammoType || VikingItems.IsCarried(item) || VikingItems.IsProp(item))
				{
					continue;
				}
				HitData.DamageTypes damage = own;
				damage.Add(item.GetDamage());
				if (resistances == null)
				{
					damage.m_spirit = 0f;
				}
				float hurt = CombatDamage(Resisted(damage, resistances));
				if (best == null || hurt > bestDamage || (hurt == bestDamage && item.GetDamage().m_spirit < best.GetDamage().m_spirit))
				{
					best = item;
					bestDamage = hurt;
				}
			}
			return(best);
		}

		/// <summary>
		/// Puts damage through a creature's resistances, the way the game does as it's hit
		/// </summary>
		/// <param name="damage">The damage</param>
		/// <param name="resistances">The creature's resistances, or null to leave the damage as it is</param>
		/// <returns>The damage it would take</returns>
		private static HitData.DamageTypes Resisted(HitData.DamageTypes damage, HitData.DamageModifiers? resistances)
		{
			if (resistances == null)
			{
				return(damage);
			}
			HitData hit = new HitData();
			hit.m_damage = damage;
			hit.ApplyResistance(resistances.Value, out HitData.DamageModifier _);
			return(hit.m_damage);
		}

		/// <summary>
		/// Adds up the damage a blow deals through a creature's resistances, or those of one of its weak spots
		/// </summary>
		/// <param name="damage">The blow's damage</param>
		/// <param name="resistances">The resistances</param>
		/// <returns>The damage, leaving out chopping and mining</returns>
		internal static float DamageThrough(HitData.DamageTypes damage, HitData.DamageModifiers resistances)
		{
			return(CombatDamage(Resisted(damage, resistances)));
		}

		/// <summary>
		/// Adds up the damage an item deals to creatures
		/// </summary>
		/// <param name="item">The weapon or ammo</param>
		/// <returns>Its damage, leaving out chopping and mining</returns>
		private static float CombatDamage(ItemDrop.ItemData item)
		{
			return(CombatDamage(item.GetDamage()));
		}

		/// <summary>
		/// Adds up damage that hurts creatures
		/// </summary>
		/// <param name="damage">The damage</param>
		/// <returns>Its total, leaving out chopping and mining</returns>
		private static float CombatDamage(HitData.DamageTypes damage)
		{
			return(damage.m_damage + damage.GetTotalPhysicalDamage() + damage.GetTotalElementalDamage() + damage.m_poison + damage.m_spirit);
		}

		/// <summary>
		/// Finds the ammo a weapon would shoot, the way an attack picks it
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <returns>The ammo, or null when the weapon takes none or there's none left</returns>
		private ItemDrop.ItemData FindAmmo(ItemDrop.ItemData weapon)
		{
			string ammoType = weapon.m_shared.m_ammoType;
			return(string.IsNullOrEmpty(ammoType) ? null : humanoid.GetInventory().GetAmmoItem(ammoType));
		}

		/// <summary>
		/// Gives the weapon in the viking's hands an AI that knows its reach for the length of its AI's update - a ranged
		/// weapon an archer's range and pace, a mage's staff the range it casts from (see MageRange), and a melee weapon,
		/// fists included, the reach of its swing (see MeleeReach), so a knife strikes from up close and a polearm from farther off, and for a living viking, a player's pace,
		/// with no wait between swings
		/// </summary>
		/// <remarks>
		/// A player's weapons share their settings with every copy of the item and only the AI reads these ones, so
		/// they're changed just while this viking's AI runs and put back by RestoreWeaponAI. The AI strikes once its
		/// enemy is within the weapon's AI range, which a player's weapons don't set to the reach of their swing
		/// </remarks>
		public void TuneWeaponAI()
		{
			RestoreWeaponAI();
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			Attack attack = ((weapon != null) ? weapon.m_shared.m_attack : null);
			if (attack == null)
			{
				return;
			}
			Attack.AttackType type = attack.m_attackType;
			ItemDrop.ItemData staff = null;
			MageStaff(ref staff);
			bool mage = (staff != null && weapon == staff);
			bool ranged = (mage || (type == Attack.AttackType.Projectile && CurrentWeapon() != null));
			bool melee = (!mage && (type == Attack.AttackType.Horizontal || type == Attack.AttackType.Vertical || type == Attack.AttackType.Area));
			if (!ranged && !melee)
			{
				return;
			}
			ItemDrop.ItemData.SharedData shared = weapon.m_shared;
			tunedShared = shared;
			tunedRange = shared.m_aiAttackRange;
			tunedRangeMin = shared.m_aiAttackRangeMin;
			tunedAngle = shared.m_aiAttackMaxAngle;
			tunedInterval = shared.m_aiAttackInterval;
			if (melee)
			{
				float range = MeleeReach(attack);
				SlaughterRange(attack, ref range);
				shared.m_aiAttackRange = range;
				// A living viking swings as fast as a player does - again as soon as its last swing ends, which
				// carries on the weapon's combo - rather than waiting out the AI's interval between attacks
				if (IsLivingViking(humanoid))
				{
					shared.m_aiAttackInterval = 0f;
				}
				return;
			}
			shared.m_aiAttackRange = (mage ? MageRange : RangedAttackRange);
			shared.m_aiAttackRangeMin = 0f;
			shared.m_aiAttackMaxAngle = RangedAttackAngle;
			shared.m_aiAttackInterval = ShotInterval(weapon);
		}

		/// <summary>
		/// Gets how long a viking's AI waits from one shot to the next
		/// </summary>
		/// <param name="weapon">The bow, crossbow, mage's staff or other weapon that shoots</param>
		/// <returns>The wait, in seconds</returns>
		internal static float ShotInterval(ItemDrop.ItemData weapon)
		{
			if (VikingItems.IsAttackStaff(weapon))
			{
				return(StaffInterval);
			}
			return(weapon.m_shared.m_attack.m_requiresReload ? ReloadAttackInterval : RangedAttackInterval);
		}

		/// <summary>
		/// Works out how near an enemy has to be, past its own radius, for a melee swing to reach it - the attack's range,
		/// how far a swing reaches, or for one that strikes all around a point ahead, like a sledge's, how far ahead that
		/// point is, so the blow lands on the enemy - less a margin (see MeleeReachShare), since the AI measures from the
		/// viking's middle and the swing from its hand
		/// </summary>
		/// <param name="attack">The weapon's attack</param>
		/// <returns>The reach, in meters</returns>
		private static float MeleeReach(Attack attack)
		{
			return(Mathf.Max(MeleeReachMin, attack.m_attackRange * MeleeReachShare));
		}

		/// <summary>
		/// Works out how near an enemy has to be, past its own radius, for the viking's swing with what it holds to reach
		/// it (see MeleeReach) - MeleeReachMin with its fists or a weapon that shoots
		/// </summary>
		/// <returns>The reach, in meters</returns>
		public float SwingReach()
		{
			ItemDrop.ItemData weapon = CurrentWeapon();
			Attack attack = ((weapon != null && !IsRanged(weapon)) ? weapon.m_shared.m_attack : null);
			return((attack != null) ? MeleeReach(attack) : MeleeReachMin);
		}

		/// <summary>
		/// Puts back the settings TuneWeaponAI changed
		/// </summary>
		public void RestoreWeaponAI()
		{
			if (tunedShared == null)
			{
				return;
			}
			tunedShared.m_aiAttackRange = tunedRange;
			tunedShared.m_aiAttackRangeMin = tunedRangeMin;
			tunedShared.m_aiAttackMaxAngle = tunedAngle;
			tunedShared.m_aiAttackInterval = tunedInterval;
			tunedShared = null;
		}
	}
}
