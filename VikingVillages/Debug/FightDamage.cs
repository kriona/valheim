using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, counts the health that Vikings' and their enemies' attacks take from each other toward the attack
	/// it came from (see FightLog) - burning, spirit and poison damage after a hit too, which the game deals from no one
	/// </summary>
	/// <remarks>
	/// A Viking's hit counts toward their last blow, or their last shot or spell when it was in flight, since a hit doesn't
	/// say which attack it's from. It sees only hits on creatures this client runs
	/// </remarks>
	internal static class FightDamage
	{
		/// <summary>
		/// Where damage comes from - whose it is, the numbers it counts toward, those of the spell when a Dvergr mage cast
		/// it, or null, and the skill of the weapon
		/// </summary>
		internal class Source
		{
			public Character Attacker;
			public FightTally.Side Side;
			public FightTally.Side Spell;
			public Skills.SkillType Skill;
		}

		/// <summary>
		/// Each Viking's last blow to strike, and their last shot, throw or spell
		/// </summary>
		private static readonly Dictionary<Character, Source> blows = new Dictionary<Character, Source>();
		private static readonly Dictionary<Character, Source> shots = new Dictionary<Character, Source>();

		/// <summary>
		/// Whose burning, spirit and poison damage is on each creature
		/// </summary>
		private static readonly Dictionary<Character, Dictionary<HitData.DamageType, LingeringDamage<Source>>> lingering = new Dictionary<Character, Dictionary<HitData.DamageType, LingeringDamage<Source>>>();

		/// <summary>
		/// Stands for damage from outside the fights followed, like a player's or a campfire's
		/// </summary>
		private static readonly Source Elsewhere = new Source();

		/// <summary>
		/// The hit being worked out, whom it reaches, and where it comes from, or null when it isn't part of a fight
		/// </summary>
		private static HitData current;
		private static Character reached;
		private static Source source;

		/// <summary>
		/// Forgets everything, as a run begins
		/// </summary>
		public static void Clear()
		{
			blows.Clear();
			shots.Clear();
			lingering.Clear();
			HitEnds();
		}

		/// <summary>
		/// Forgets creatures that are gone
		/// </summary>
		public static void ForgetGone()
		{
			RemoveGone(blows);
			RemoveGone(shots);
			RemoveGone(lingering);
		}

		/// <summary>
		/// Takes creatures that are gone out of a list
		/// </summary>
		/// <typeparam name="T">What the list keeps for each</typeparam>
		/// <param name="kept">The list</param>
		private static void RemoveGone<T>(Dictionary<Character, T> kept)
		{
			List<Character> gone = null;
			foreach (Character character in kept.Keys)
			{
				if (character == null)
				{
					gone = (gone ?? new List<Character>());
					gone.Add(character);
				}
			}
			if (gone != null)
			{
				foreach (Character character in gone)
				{
					kept.Remove(character);
				}
			}
		}

		/// <summary>
		/// Notes that a Viking's attack strikes, so what it hits from now on counts toward it
		/// </summary>
		/// <param name="attacker">The Viking</param>
		/// <param name="attack">The attack</param>
		/// <param name="side">The numbers it counts toward</param>
		/// <param name="spell">Those of the spell when it's a Dvergr mage's, or null</param>
		public static void Struck(Humanoid attacker, Attack attack, FightTally.Side side, FightTally.Side spell)
		{
			Dictionary<Character, Source> last = ((spell != null || attack.m_attackType == Attack.AttackType.Projectile) ? shots : blows);
			if (!last.TryGetValue(attacker, out Source before) || before.Side != side || before.Spell != spell)
			{
				last[attacker] = new Source { Attacker = attacker, Side = side, Spell = spell, Skill = ((attack.m_weapon != null) ? attack.m_weapon.m_shared.m_skillType : Skills.SkillType.None) };
			}
		}

		/// <summary>
		/// Notes the hit the game starts working out, and where it comes from
		/// </summary>
		/// <param name="victim">Whom it reaches</param>
		/// <param name="hit">The hit</param>
		public static void HitStarts(Character victim, HitData hit)
		{
			current = hit;
			reached = victim;
			source = null;
			if (victim.IsOwner() && !victim.IsDead() && hit.GetTotalDamage() > 0f)
			{
				source = SourceOf(victim, hit);
			}
		}

		/// <summary>
		/// Forgets the hit, once the game has worked it out
		/// </summary>
		public static void HitEnds()
		{
			current = null;
			reached = null;
			source = null;
		}

		/// <summary>
		/// Finds where a hit comes from
		/// </summary>
		/// <param name="victim">Whom it reaches</param>
		/// <param name="hit">The hit</param>
		/// <returns>Where, or null when it isn't part of a fight between Vikings and their enemies</returns>
		private static Source SourceOf(Character victim, HitData hit)
		{
			if (!(hit.GetAttacker() is Humanoid attacker))
			{
				return(null);
			}
			if (!VikingCore.IsPlayerLikeViking(attacker))
			{
				FightTally.Side side = FightLog.SideOf(attacker, victim);
				return((side != null) ? new Source { Attacker = attacker, Side = side } : null);
			}
			if (!FightLog.IsFoe(attacker, victim))
			{
				return(null);
			}
			if (hit.m_skill == Skills.SkillType.None && MageShieldLog.HasOrbs(attacker))
			{
				return(new Source { Attacker = attacker, Spell = FightLog.SpellNumbers("Northern Vengeance's orbs around " + FightLog.KindOf(attacker)) });
			}
			(hit.m_ranged ? shots : blows).TryGetValue(attacker, out Source last);
			// Elsa's spells need no staff, so they aren't her last weapon's
			if (last == null || (last.Spell == null && hit.m_skill == Skills.SkillType.ElementalMagic && last.Skill != Skills.SkillType.ElementalMagic))
			{
				return(new Source { Attacker = attacker, Spell = FightLog.SpellNumbers("Hits from no weapon followed, by " + FightLog.KindOf(attacker)) });
			}
			return(last);
		}

		/// <summary>
		/// Counts health a creature lost - to the hit being worked out, or to a tick of the damage left on it
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="hit">What took it</param>
		/// <param name="before">Its health before</param>
		public static void Lost(Character victim, HitData hit, float before)
		{
			float after = Mathf.Max(0f, victim.GetHealth());
			float lost = before - after;
			if (lost <= 0f)
			{
				return;
			}
			if (hit == current)
			{
				if (source != null)
				{
					Credit(source, lost, false);
					CreditKill(source, after);
				}
				return;
			}
			LingeringDamage<Source> left = LeftBy(victim, hit);
			if (left == null)
			{
				return;
			}
			foreach (KeyValuePair<Source, double> part in left.Split(lost))
			{
				Credit(part.Key, part.Value, true);
			}
			CreditKill(left.Most(), after);
		}

		/// <summary>
		/// Counts health toward the numbers of the attack that took it
		/// </summary>
		/// <param name="from">Where it comes from</param>
		/// <param name="lost">How much</param>
		/// <param name="after">Whether it was taken after the hit, by burning, spirit or poison damage</param>
		private static void Credit(Source from, double lost, bool after)
		{
			from.Side?.Hurt(lost, after);
			from.Spell?.Hurt(lost, after);
		}

		/// <summary>
		/// Counts a kill toward the numbers of the attack that made it, when the creature has no health left
		/// </summary>
		/// <param name="from">Where the damage comes from, or null</param>
		/// <param name="health">The creature's health now</param>
		private static void CreditKill(Source from, float health)
		{
			if (from == null || health > 0f)
			{
				return;
			}
			if (from.Side != null)
			{
				from.Side.Kills++;
			}
			if (from.Spell != null)
			{
				from.Spell.Kills++;
			}
		}

		/// <summary>
		/// Finds whose damage a tick deals
		/// </summary>
		/// <param name="victim">The creature it hurts</param>
		/// <param name="hit">The tick</param>
		/// <returns>Whose, or null when it isn't one or no one's is known</returns>
		private static LingeringDamage<Source> LeftBy(Character victim, HitData hit)
		{
			if (hit.m_hitType != HitData.HitType.Burning && hit.m_hitType != HitData.HitType.Poisoned)
			{
				return(null);
			}
			HitData.DamageType type = ((hit.m_hitType == HitData.HitType.Poisoned) ? HitData.DamageType.Poison : ((hit.m_damage.m_fire > 0f) ? HitData.DamageType.Fire : HitData.DamageType.Spirit));
			return((lingering.TryGetValue(victim, out Dictionary<HitData.DamageType, LingeringDamage<Source>> all) && all.TryGetValue(type, out LingeringDamage<Source> left)) ? left : null);
		}

		/// <summary>
		/// Notes who adds burning, spirit or poison damage to a creature, before the game adds it. Burning and spirit damage
		/// add up while some is left, and poison takes the place of what's left when there's more of it
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="type">The kind of damage</param>
		/// <param name="amount">How much</param>
		public static void Linger(Character victim, HitData.DamageType type, float amount)
		{
			Source from = ((reached == victim) ? source : null);
			if (amount <= 0f || (from == null && !lingering.ContainsKey(victim)))
			{
				return;
			}
			if (!lingering.TryGetValue(victim, out Dictionary<HitData.DamageType, LingeringDamage<Source>> all))
			{
				all = new Dictionary<HitData.DamageType, LingeringDamage<Source>>();
				lingering[victim] = all;
			}
			if (!all.TryGetValue(type, out LingeringDamage<Source> left))
			{
				left = new LingeringDamage<Source>();
				all[type] = left;
			}
			int effect = ((type == HitData.DamageType.Fire) ? SEMan.s_statusEffectBurning : ((type == HitData.DamageType.Spirit) ? SEMan.s_statusEffectSpirit : SEMan.s_statusEffectPoison));
			StatusEffect there = victim.GetSEMan().GetStatusEffect(effect);
			if (there is SE_Poison poison && amount < poison.m_damageLeft)
			{
				return;
			}
			if (there == null || type == HitData.DamageType.Poison)
			{
				left.Clear();
			}
			left.Add(from ?? Elsewhere, amount);
		}

		/// <summary>
		/// Finds whose burning, spirit or poison damage killed a creature
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="hit">What it lost its last health to, or null</param>
		/// <returns>Who added the most of it, or null when it wasn't that or no one's known</returns>
		public static Character KillerOf(Character victim, HitData hit)
		{
			return((hit != null) ? LeftBy(victim, hit)?.Most()?.Attacker : null);
		}
	}
}
