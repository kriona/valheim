using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A trinket that fills with adrenaline - its prefab and the biome it's of, by VikingGear.Biomes' order
	/// </summary>
	internal class AdrenalineTrinket
	{
		public string Prefab;
		public int Biome;
	}

	/// <summary>
	/// What a trinket's full-adrenaline effect does, as the preferred-trinket rules weigh it (see AdrenalineTrinkets.EffectOf) -
	/// the adrenaline it fills at, how long its effect lasts in seconds, the health it heals at once, its health regen
	/// multiplier, the armor it adds, the share of blunt, slash and pierce damage it takes off, the share it adds to
	/// blunt, slash and pierce damage, the skills it raises and by how much, what it adds to a parry, and the share of a
	/// block's stamina it saves
	/// </summary>
	internal struct TrinketEffect
	{
		public float MaxAdrenaline;
		public float Duration;
		public float Heal;
		public float Regen;
		public float Armor;
		public float Resist;
		public float Blunt;
		public float Slash;
		public float Pierce;
		public Skills.SkillType Skill;
		public float SkillBonus;
		public Skills.SkillType Skill2;
		public float SkillBonus2;
		public float ParryBonus;
		public float BlockStaminaSaved;
	}

	/// <summary>
	/// A weapon a viking fights with, as the preferred-trinket rules weigh it - its skill, the viking's level in it,
	/// the share of its damage that's blunt, slash and pierce, and how much of the viking's fighting it does
	/// </summary>
	internal struct TrinketWeapon
	{
		public Skills.SkillType Skill;
		public float Level;
		public float Blunt;
		public float Slash;
		public float Pierce;
		public float Weight;
	}

	/// <summary>
	/// A viking as the preferred-trinket rules weigh it - its max health and armor, the weapons it fights with, and
	/// whether it has a shield and its Blocking skill
	/// </summary>
	internal class TrinketWearer
	{
		public float MaxHealth;
		public float Armor;
		public List<TrinketWeapon> Weapons = new List<TrinketWeapon>();
		public bool Shield;
		public float Blocking;
	}

	/// <summary>
	/// The trinkets PC and dvergr vikings wear, which fill with adrenaline as they fight and give their effect once full
	/// (see VikingAdrenaline) - the chance a viking of each biome starts with one, and which one a viking prefers
	/// </summary>
	internal static class AdrenalineTrinkets
	{
		/// <summary>
		/// The trinkets, by the biome they're of - a viking prefers one of its own biome's or an easier one's
		/// </summary>
		internal static readonly AdrenalineTrinket[] All = new AdrenalineTrinket[]
		{
			// Heart of the Forest
			new AdrenalineTrinket { Prefab = "TrinketBronzeHealth", Biome = VikingGear.IndexOf(Heightmap.Biome.BlackForest) },
			// Iron Brooch
			new AdrenalineTrinket { Prefab = "TrinketIronHealth", Biome = VikingGear.IndexOf(Heightmap.Biome.Swamp) },
			// Wolf Sight
			new AdrenalineTrinket { Prefab = "TrinketSilverDamage", Biome = VikingGear.IndexOf(Heightmap.Biome.Mountain) },
			// Crystal Heart
			new AdrenalineTrinket { Prefab = "TrinketSilverResist", Biome = VikingGear.IndexOf(Heightmap.Biome.Mountain) },
			// Bracelets of the Brave
			new AdrenalineTrinket { Prefab = "TrinketBlackDamageHealth", Biome = VikingGear.IndexOf(Heightmap.Biome.Plains) },
			// Evasion Mantle
			new AdrenalineTrinket { Prefab = "TrinketBlackStamina", Biome = VikingGear.IndexOf(Heightmap.Biome.Plains) },
			// Resounding Shackle
			new AdrenalineTrinket { Prefab = "TrinketScaleStaminaDamage", Biome = VikingGear.IndexOf(Heightmap.Biome.Mistlands) },
			// Brimstone
			new AdrenalineTrinket { Prefab = "TrinketFlametalStaminaHealth", Biome = VikingGear.IndexOf(Heightmap.Biome.AshLands) },
			// Witch Crown
			new AdrenalineTrinket { Prefab = "TrinketBloodGoldStamina", Biome = VikingGear.IndexOf(Heightmap.Biome.DeepNorth) },
			// Neckstabber
			new AdrenalineTrinket { Prefab = "TrinketBloodGoldHealth", Biome = VikingGear.IndexOf(Heightmap.Biome.DeepNorth) }
		};

		/// <summary>
		/// The chance a PC viking of a biome starts with its preferred trinket - a biome not listed, like the Meadows,
		/// never does, and from the Plains on every one does
		/// </summary>
		internal static readonly Dictionary<Heightmap.Biome, float> StartChances = new Dictionary<Heightmap.Biome, float>()
		{
			{ Heightmap.Biome.BlackForest, 0.1f },
			{ Heightmap.Biome.Swamp, 0.4f },
			{ Heightmap.Biome.Mountain, 0.7f }
		};

		/// <summary>
		/// How the preferred-trinket rules weigh an effect (see Value): a heal by the share of max health it heals, a
		/// health regen multiplier by RegenWeight for each whole extra, armor by ArmorWeight for the share of the
		/// viking's armor it would make up, resistance by ResistWeight for the share of damage it takes off, a parry
		/// bonus by ParryWeight for each whole extra times the viking's chance of a parry, Dodge by DodgeWeight for the
		/// share of attacks more it tries to roll out of the way of, and cheaper blocks by BlockStaminaWeight for the share
		/// of their stamina saved. A bow or crossbow beside a melee weapon counts RangedWeight as much as the melee weapon
		/// </summary>
		internal const float HealWeight = 1f;
		internal const float RegenWeight = 0.5f;
		internal const float ArmorWeight = 0.5f;
		internal const float ResistWeight = 0.8f;
		internal const float ParryWeight = 0.5f;
		internal const float DodgeWeight = 0.5f;
		internal const float BlockStaminaWeight = 0.1f;
		internal const float RangedWeight = 0.5f;

		/// <summary>
		/// The longest an effect counts for, in seconds - about as long as a fight, and lasting longer does no more
		/// </summary>
		internal const float BuffTimeCap = 30f;

		/// <summary>
		/// The adrenaline an effect's value is weighed at - a trinket that fills sooner gives its effect that much more
		/// often, so its value is multiplied by this over the adrenaline it fills at
		/// </summary>
		internal const float FillAdrenaline = 50f;

		/// <summary>
		/// What a trinket of a harder biome gains, for each biome after the Meadows - so of two that help about as much,
		/// a viking prefers the harder biome's
		/// </summary>
		internal const float HarderBonus = 0.1f;

		/// <summary>
		/// How much a random roll can add to a trinket's score, to break ties
		/// </summary>
		private const float TieBreak = 0.001f;

		/// <summary>
		/// Checks whether a PC viking of a biome starts with its preferred trinket, by StartChances
		/// </summary>
		/// <param name="index">The index of its biome</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True when it does</returns>
		internal static bool StartsWithOne(int index, float roll)
		{
			if (index >= VikingGear.IndexOf(Heightmap.Biome.Plains))
			{
				return(true);
			}
			return(StartChances.TryGetValue(VikingGear.Get(index).Biome, out float chance) && roll < chance);
		}

		/// <summary>
		/// Checks whether an item's prefab is one of the trinkets
		/// </summary>
		/// <param name="prefab">The prefab's name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsTrinket(string prefab)
		{
			return(Find(prefab) != null);
		}

		/// <summary>
		/// Finds a trinket by its prefab
		/// </summary>
		/// <param name="prefab">The prefab's name, or null</param>
		/// <returns>The trinket, or null when it isn't one</returns>
		internal static AdrenalineTrinket Find(string prefab)
		{
			foreach (AdrenalineTrinket trinket in All)
			{
				if (trinket.Prefab == prefab)
				{
					return(trinket);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the trinkets a viking of a biome can prefer - those of its biome and every easier one
		/// </summary>
		/// <param name="index">The index of its biome</param>
		/// <returns>The trinkets, in All's order</returns>
		internal static List<AdrenalineTrinket> Within(int index)
		{
			return(new List<AdrenalineTrinket>(System.Array.FindAll(All, (AdrenalineTrinket trinket) => trinket.Biome <= index)));
		}

		/// <summary>
		/// Picks the trinket a viking prefers of those it can, by Score - the one whose effect helps it most, with a
		/// harder biome's ahead when two help about as much
		/// </summary>
		/// <param name="candidates">The trinkets it can prefer, each with its effect</param>
		/// <param name="wearer">The viking</param>
		/// <param name="roll">A random number from 0 to 1, breaking ties</param>
		/// <returns>The trinket, or null when there are none</returns>
		internal static AdrenalineTrinket Preferred(List<KeyValuePair<AdrenalineTrinket, TrinketEffect>> candidates, TrinketWearer wearer, float roll)
		{
			AdrenalineTrinket best = null;
			float bestScore = float.MinValue;
			for (int i = 0; i < candidates.Count; i++)
			{
				// Each candidate gets its own share of the roll, so the tie isn't always broken the same way
				float tie = Mathf.Repeat(roll * (i + 1) * 7.31f, 1f) * TieBreak;
				float score = Score(candidates[i].Key, candidates[i].Value, wearer) + tie;
				if (score > bestScore)
				{
					bestScore = score;
					best = candidates[i].Key;
				}
			}
			return(best);
		}

		/// <summary>
		/// Scores a trinket for a viking - its effect's value (see Value), with HarderBonus for each biome it's harder
		/// than the Meadows
		/// </summary>
		/// <param name="trinket">The trinket</param>
		/// <param name="effect">Its effect</param>
		/// <param name="wearer">The viking</param>
		/// <returns>The score</returns>
		internal static float Score(AdrenalineTrinket trinket, TrinketEffect effect, TrinketWearer wearer)
		{
			return(Value(effect, wearer) * (1f + HarderBonus * trinket.Biome));
		}

		/// <summary>
		/// Works out how much a trinket's effect helps a viking: the share of its max health a heal gives back, plus
		/// what its other parts add for as long as they last up to BuffTimeCap - its damage and skill bonuses for each
		/// weapon the viking fights with, by how much of its fighting it does, its health regen, armor, resistance, Dodge and,
		/// with a shield, parry bonus and cheaper blocks - and all of it as often as the trinket fills (see FillAdrenaline)
		/// </summary>
		/// <param name="effect">The effect</param>
		/// <param name="wearer">The viking</param>
		/// <returns>The value - 0.1 is about a tenth more of what the viking does in a fight</returns>
		internal static float Value(TrinketEffect effect, TrinketWearer wearer)
		{
			float value = effect.Heal / Mathf.Max(1f, wearer.MaxHealth) * HealWeight;
			float buffs = 0f;
			foreach (TrinketWeapon weapon in wearer.Weapons)
			{
				float damage = effect.Blunt * weapon.Blunt + effect.Slash * weapon.Slash + effect.Pierce * weapon.Pierce;
				buffs += weapon.Weight * (damage + SkillGain(effect.Skill, effect.SkillBonus, weapon) + SkillGain(effect.Skill2, effect.SkillBonus2, weapon));
			}
			buffs += Mathf.Max(0f, effect.Regen - 1f) * RegenWeight;
			if (effect.Armor > 0f)
			{
				buffs += effect.Armor / (Mathf.Max(0f, wearer.Armor) + effect.Armor) * ArmorWeight;
			}
			buffs += effect.Resist * ResistWeight;
			buffs += (DodgeGain(effect.Skill, effect.SkillBonus) + DodgeGain(effect.Skill2, effect.SkillBonus2)) * DodgeWeight;
			if (wearer.Shield)
			{
				buffs += effect.BlockStaminaSaved * BlockStaminaWeight;
				buffs += effect.ParryBonus * VikingCore.ParryChance(wearer.Blocking) * ParryWeight;
			}
			value += buffs * Mathf.Clamp(effect.Duration, 0f, BuffTimeCap) / BuffTimeCap;
			return(value * FillAdrenaline / Mathf.Max(1f, effect.MaxAdrenaline));
		}

		/// <summary>
		/// Works out the share of attacks more a viking tries to roll out of the way of with its Dodge raised, which goes
		/// up by as much whatever its level (see DodgeRules.TryChance)
		/// </summary>
		/// <param name="skill">The skill the effect raises, or None</param>
		/// <param name="bonus">How much it raises it</param>
		/// <returns>The share, 0 when it raises another skill</returns>
		internal static float DodgeGain(Skills.SkillType skill, float bonus)
		{
			return((bonus > 0f && (skill == Skills.SkillType.Dodge || skill == Skills.SkillType.All)) ? DodgeRules.TryChance(bonus) - DodgeRules.TryChance(0f) : 0f);
		}

		/// <summary>
		/// Works out how much more damage a weapon deals with a skill raised, the way a viking's damage rises with its
		/// skill (see VikingSkillFactors.DamageRange)
		/// </summary>
		/// <param name="skill">The skill the effect raises, or None</param>
		/// <param name="bonus">How much it raises it</param>
		/// <param name="weapon">The weapon</param>
		/// <returns>The share of damage it adds, 0 when it raises another skill</returns>
		internal static float SkillGain(Skills.SkillType skill, float bonus, TrinketWeapon weapon)
		{
			if (skill == Skills.SkillType.None || bonus <= 0f || (skill != weapon.Skill && skill != Skills.SkillType.All))
			{
				return(0f);
			}
			float before = Mathf.Lerp(VikingCore.SkillDamageBase, 1f, Mathf.Clamp01(weapon.Level / 100f));
			float after = Mathf.Lerp(VikingCore.SkillDamageBase, 1f, Mathf.Clamp01((weapon.Level + bonus) / 100f));
			return(after / before - 1f);
		}

		/// <summary>
		/// Works out the share of a kind of damage a damage modifier takes off
		/// </summary>
		/// <param name="modifier">The modifier</param>
		/// <returns>The share - 0.25 for slightly resistant, 0 for none or for a weakness</returns>
		internal static float Resistance(HitData.DamageModifier modifier)
		{
			switch (modifier)
			{
				case HitData.DamageModifier.SlightlyResistant:
					return(0.25f);
				case HitData.DamageModifier.Resistant:
					return(0.5f);
				case HitData.DamageModifier.VeryResistant:
					return(0.75f);
				case HitData.DamageModifier.Immune:
				case HitData.DamageModifier.Ignore:
					return(1f);
				default:
					return(0f);
			}
		}

		/// <summary>
		/// Works out the share of a weapon's damage that's blunt, slash and pierce
		/// </summary>
		/// <param name="damages">The weapon's damage</param>
		/// <param name="blunt">Set to the blunt share</param>
		/// <param name="slash">Set to the slash share</param>
		/// <param name="pierce">Set to the pierce share</param>
		internal static void Shares(HitData.DamageTypes damages, out float blunt, out float slash, out float pierce)
		{
			float total = damages.m_damage + damages.m_blunt + damages.m_slash + damages.m_pierce + damages.m_fire + damages.m_frost + damages.m_lightning + damages.m_poison + damages.m_spirit;
			if (total <= 0f)
			{
				blunt = 0f;
				slash = 0f;
				pierce = 0f;
				return;
			}
			blunt = damages.m_blunt / total;
			slash = damages.m_slash / total;
			pierce = damages.m_pierce / total;
		}

		/// <summary>
		/// Reads what a trinket's full-adrenaline effect does from its item and status effect
		/// </summary>
		/// <param name="prefab">The trinket's prefab</param>
		/// <param name="effect">Set to its effect</param>
		/// <returns>False when the game has no such item</returns>
		internal static bool EffectOf(string prefab, out TrinketEffect effect)
		{
			effect = new TrinketEffect { Regen = 1f };
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(false);
			}
			ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
			effect.MaxAdrenaline = shared.m_maxAdrenaline;
			SE_Stats stats = shared.m_fullAdrenalineSE as SE_Stats;
			if (stats == null)
			{
				return(true);
			}
			effect.Duration = stats.m_ttl;
			effect.Heal = stats.m_healthUpFront;
			effect.Regen = stats.m_healthRegenMultiplier;
			effect.Armor = stats.m_addArmor;
			effect.Blunt = stats.m_percentigeDamageModifiers.m_blunt;
			effect.Slash = stats.m_percentigeDamageModifiers.m_slash;
			effect.Pierce = stats.m_percentigeDamageModifiers.m_pierce;
			effect.Skill = stats.m_skillLevel;
			effect.SkillBonus = stats.m_skillLevelModifier;
			effect.Skill2 = stats.m_skillLevel2;
			effect.SkillBonus2 = stats.m_skillLevelModifier2;
			effect.ParryBonus = stats.m_timedBlockBonus;
			effect.BlockStaminaSaved = Mathf.Clamp01(-stats.m_blockStaminaUseModifier);
			float resist = 0f;
			foreach (HitData.DamageModPair pair in stats.m_mods)
			{
				if (pair.m_type == HitData.DamageType.Blunt || pair.m_type == HitData.DamageType.Slash || pair.m_type == HitData.DamageType.Pierce)
				{
					resist += Resistance(pair.m_modifier) / 3f;
				}
			}
			effect.Resist = resist;
			return(true);
		}

		/// <summary>
		/// Works out a viking as the preferred-trinket rules weigh it, from its gear and skills - the weapon it wields
		/// as a rule, and a bow, crossbow or mage's staff beside it counting RangedWeight as much, the armor it wears, and
		/// its shield, leaving out what it carries for the village
		/// </summary>
		/// <param name="inventory">Its inventory</param>
		/// <param name="mainWeapon">The weapon it wields as a rule, or null</param>
		/// <param name="level">Gets its level in a skill</param>
		/// <param name="maxHealth">Its max health</param>
		/// <returns>The viking</returns>
		internal static TrinketWearer WearerOf(Inventory inventory, ItemDrop.ItemData mainWeapon, System.Func<Skills.SkillType, float> level, float maxHealth)
		{
			TrinketWearer wearer = new TrinketWearer { MaxHealth = maxHealth };
			ItemDrop.ItemData ranged = null;
			float blockPower = 0f;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				// What it carries for the village, or holds for show, isn't its own
				if (VikingItems.IsCarried(item) || VikingItems.IsProp(item))
				{
					continue;
				}
				ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
				if (item.m_equipped && (type == ItemDrop.ItemData.ItemType.Chest || type == ItemDrop.ItemData.ItemType.Legs || type == ItemDrop.ItemData.ItemType.Helmet || type == ItemDrop.ItemData.ItemType.Shoulder))
				{
					wearer.Armor += item.GetArmor();
				}
				else if (type == ItemDrop.ItemData.ItemType.Shield && item.GetBlockPower(0f) > blockPower)
				{
					blockPower = item.GetBlockPower(0f);
					wearer.Shield = (item.m_shared.m_timedBlockBonus > 1f);
				}
				else if (item != mainWeapon && (type == ItemDrop.ItemData.ItemType.Bow || item.m_shared.m_skillType == Skills.SkillType.Crossbows || VikingItems.IsAttackStaff(item)) && ranged == null)
				{
					ranged = item;
				}
			}
			wearer.Blocking = level(Skills.SkillType.Blocking);
			if (mainWeapon != null)
			{
				wearer.Weapons.Add(WeaponOf(mainWeapon, level, 1f));
			}
			if (ranged != null)
			{
				wearer.Weapons.Add(WeaponOf(ranged, level, ((mainWeapon != null) ? RangedWeight : 1f)));
			}
			return(wearer);
		}

		/// <summary>
		/// How much adrenaline a viking gains a second in a fight worked out by numbers (see QuestFight) - about a hit
		/// landed or blocked each second
		/// </summary>
		internal const float FightAdrenalinePerSecond = 1f;

		/// <summary>
		/// Works out the share of a fight a trinket's effect runs for - its effect's time, against that and the time it
		/// takes to fill again at FightAdrenalinePerSecond
		/// </summary>
		/// <param name="effect">The trinket's effect</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float RunningShare(TrinketEffect effect)
		{
			float fill = Mathf.Max(0f, effect.MaxAdrenaline) / FightAdrenalinePerSecond;
			float running = Mathf.Max(0f, effect.Duration);
			return((running + fill > 0f) ? running / (running + fill) : 0f);
		}

		/// <summary>
		/// Works out what a trinket does for a viking in a fight worked out by numbers, for the share of it its effect
		/// runs (see RunningShare) - how much harder it swings with its weapon, the armor it adds, how much less damage
		/// it takes, and the health it heals once, the first time it fills
		/// </summary>
		/// <param name="effect">The trinket's effect</param>
		/// <param name="weapon">The weapon the viking fights with</param>
		/// <param name="swing">Set to what its swings are multiplied by</param>
		/// <param name="armor">Set to the armor it adds</param>
		/// <param name="harm">Set to what the damage it takes is multiplied by</param>
		/// <param name="health">Set to the health it adds</param>
		internal static void FightBonus(TrinketEffect effect, TrinketWeapon weapon, out float swing, out float armor, out float harm, out float health)
		{
			float share = RunningShare(effect);
			float damage = effect.Blunt * weapon.Blunt + effect.Slash * weapon.Slash + effect.Pierce * weapon.Pierce;
			swing = 1f + share * (damage + SkillGain(effect.Skill, effect.SkillBonus, weapon) + SkillGain(effect.Skill2, effect.SkillBonus2, weapon));
			armor = share * Mathf.Max(0f, effect.Armor);
			harm = 1f - share * Mathf.Clamp01(effect.Resist);
			health = Mathf.Max(0f, effect.Heal);
		}

		/// <summary>
		/// Works out a weapon as the preferred-trinket rules weigh it
		/// </summary>
		/// <param name="item">The weapon</param>
		/// <param name="level">Gets the viking's level in a skill</param>
		/// <param name="weight">How much of the viking's fighting it does</param>
		/// <returns>The weapon</returns>
		internal static TrinketWeapon WeaponOf(ItemDrop.ItemData item, System.Func<Skills.SkillType, float> level, float weight)
		{
			Shares(item.GetDamage(), out float blunt, out float slash, out float pierce);
			return(new TrinketWeapon { Skill = item.m_shared.m_skillType, Level = level(item.m_shared.m_skillType), Blunt = blunt, Slash = slash, Pierce = pierce, Weight = weight });
		}

		/// <summary>
		/// Picks the trinket a viking of a biome prefers, from its gear and skills (see WearerOf and Preferred)
		/// </summary>
		/// <param name="index">The index of its biome</param>
		/// <param name="wearer">The viking</param>
		/// <param name="roll">A random number from 0 to 1, breaking ties</param>
		/// <returns>The trinket's prefab, or null when it can prefer none or the game has none of them</returns>
		internal static string PreferredFor(int index, TrinketWearer wearer, float roll)
		{
			List<KeyValuePair<AdrenalineTrinket, TrinketEffect>> candidates = new List<KeyValuePair<AdrenalineTrinket, TrinketEffect>>();
			foreach (AdrenalineTrinket trinket in Within(index))
			{
				if (EffectOf(trinket.Prefab, out TrinketEffect effect))
				{
					candidates.Add(new KeyValuePair<AdrenalineTrinket, TrinketEffect>(trinket, effect));
				}
			}
			AdrenalineTrinket preferred = Preferred(candidates, wearer, roll);
			return((preferred != null) ? preferred.Prefab : null);
		}

		/// <summary>
		/// Gives a PC or dvergr viking being rolled its preferred trinket, worn, by the chance of its biome (see
		/// StartsWithOne) - once its skills and gear are rolled, since it prefers by them
		/// </summary>
		/// <param name="gear">Its inventory, with its gear</param>
		/// <param name="data">Its data, with its skills and weapon slot</param>
		/// <param name="index">The index of its biome</param>
		public static void Give(Inventory gear, VikingData data, int index)
		{
			if (!StartsWithOne(index, Random.value))
			{
				return;
			}
			ItemDrop.ItemData main = gear.GetItemAt(data.WeaponSlot.x, data.WeaponSlot.y);
			TrinketWearer wearer = WearerOf(gear, main, (Skills.SkillType skill) => (data.Skills.TryGetValue((int)skill, out float level) ? level : data.Skill), data.MaxHealth);
			string prefab = PreferredFor(index, wearer, Random.value);
			if (prefab == null)
			{
				return;
			}
			ItemDrop.ItemData trinket = gear.AddItem(prefab, 1, 1, 0, 0L, "", false);
			if (trinket != null)
			{
				trinket.m_equipped = true;
			}
		}
	}
}
