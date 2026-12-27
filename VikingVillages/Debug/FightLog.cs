using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, follows every attack in the fights between Vikings and their enemies, from its start to how it
	/// ends, and how long both sides fight (see FightTally) - written with the totals, so the shares QuestFight works
	/// quests' fights out by can be set by fights in the world
	/// </summary>
	/// <remarks>
	/// Only creatures that fight back count as enemies, so training on T.W.I.G., slaughtering livestock and hunting prey
	/// that runs are left out. It sees only attacks by and on creatures this client runs
	/// </remarks>
	internal static class FightLog
	{
		/// <summary>
		/// An attack that hasn't ended yet - whose it is, the numbers it counts toward, when it started and when it
		/// struck, in Time.time seconds, or below 0 before it has, whom it landed on first, and how it ended for them.
		/// A Viking's melee swing also has the enemy it's aimed at, the numbers its weapon's swings at that enemy count
		/// toward, or null for any other attack, where the enemy was as it started and as it struck, and why it misses
		/// if it hits no one
		/// </summary>
		private class Swing
		{
			public Humanoid Attacker;
			public Attack Attack;
			public FightTally.Side Side;
			public float Started;
			public float Struck = -1f;
			public Character Victim;
			public FightTally.Ending Ending = FightTally.Ending.Missed;
			public Character Target;
			public FightTally.Blows Blows;
			public FightTally.Aim StartAim;
			public FightTally.Aim StrikeAim;
			public FightTally.Miss Miss;
		}

		/// <summary>
		/// How often the fighters are looked over, in seconds, and the longest a look counts for, so a hitch or a pause
		/// doesn't count as fighting
		/// </summary>
		private const float LookInterval = 0.25f;
		private const float LookMost = 1f;

		/// <summary>
		/// How near its target a fighter counts as fighting, in meters, and how long after its last attack began it does
		/// wherever its target is, in seconds
		/// </summary>
		private const float FightReach = 10f;
		private const float FightLinger = 5f;

		/// <summary>
		/// How long after it strikes an attack may still land, in seconds - a blow, and an arrow or anything else in
		/// flight. The game's arrows can fly for 20 seconds (see Projectile.m_ttl), but one shot from within bow range
		/// lands well before ShotSettles is up
		/// </summary>
		private const float BlowSettles = 0.5f;
		private const float ShotSettles = 5f;

		/// <summary>
		/// How long an attack that never strikes is waited for, in seconds
		/// </summary>
		private const float SwingMost = 15f;

		private static FightTally tally = new FightTally();
		private static readonly List<Swing> swings = new List<Swing>();

		/// <summary>
		/// When each fighter's last attack began, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<Character, float> lastSwings = new Dictionary<Character, float>();

		/// <summary>
		/// When the fighters were last looked over, in Time.time seconds
		/// </summary>
		private static float lookedAt;

		/// <summary>
		/// Who last blocked a hit, and how the block went, until the hit is done
		/// </summary>
		private static Character blocker;
		private static FightTally.Ending blocked;

		/// <summary>
		/// Whether the hit being worked out reaches a Viking holding a shield, and why the shield doesn't block it, or
		/// null when it's up to
		/// </summary>
		private static bool shielded;
		private static string unblocked;

		/// <summary>
		/// Forgets the fighting so far, as a run begins
		/// </summary>
		public static void Clear()
		{
			tally = new FightTally();
			swings.Clear();
			lastSwings.Clear();
			lookedAt = Time.time;
			blocker = null;
		}

		/// <summary>
		/// Writes the fighting so far to the run's file, a line for each kind of fighter
		/// </summary>
		public static void Write()
		{
			foreach (string line in tally.Lines())
			{
				TestLog.WriteInfo("Fights - " + line);
			}
		}

		/// <summary>
		/// Ends the attacks that are over, and every LookInterval adds to the time each fighter has fought
		/// </summary>
		public static void Update()
		{
			for (int i = swings.Count - 1; i >= 0; i--)
			{
				if (Over(swings[i], out FightTally.Ending ending))
				{
					swings[i].Side.Ended[(int)ending]++;
					if (swings[i].Blows != null)
					{
						EndBlow(swings[i], ending);
					}
					swings.RemoveAt(i);
				}
			}
			float passed = Time.time - lookedAt;
			if (passed < LookInterval)
			{
				return;
			}
			lookedAt = Time.time;
			passed = Mathf.Min(passed, LookMost);
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character is Humanoid fighter && !fighter.IsDead() && fighter.m_nview != null && fighter.m_nview.IsValid() && fighter.m_nview.IsOwner())
				{
					AddTime(fighter, passed);
				}
			}
		}

		/// <summary>
		/// Adds to the time a creature has fought, when it's fighting now
		/// </summary>
		/// <param name="fighter">The creature</param>
		/// <param name="seconds">How long since the last look, in seconds</param>
		private static void AddTime(Humanoid fighter, float seconds)
		{
			BaseAI ai = fighter.GetBaseAI();
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			if (target == null || target.IsDead())
			{
				return;
			}
			bool swung = (lastSwings.TryGetValue(fighter, out float at) && Time.time - at < FightLinger);
			if (!swung && Vector3.Distance(fighter.transform.position, target.transform.position) > FightReach)
			{
				return;
			}
			FightTally.Side side = SideOf(fighter, target);
			if (side == null)
			{
				return;
			}
			side.Seconds += seconds;
			if (!VikingCore.IsLivingViking(fighter))
			{
				side.Expected += seconds * QuestFightGame.AttackRate(Utils.GetPrefabName(fighter.gameObject));
			}
		}

		/// <summary>
		/// Finds the numbers a creature's fight with another counts toward
		/// </summary>
		/// <param name="attacker">The creature</param>
		/// <param name="target">The one it's after</param>
		/// <returns>The numbers, or null when it isn't a fight between a PC or NPC Viking and an enemy that fights
		/// back</returns>
		private static FightTally.Side SideOf(Humanoid attacker, Character target)
		{
			if (VikingCore.IsPlayerLikeViking(attacker))
			{
				if (!IsFoe(attacker, target))
				{
					return(null);
				}
				return(tally.Vikings(KindOf(attacker) + " with " + WeaponOf(attacker)));
			}
			if (!VikingCore.IsPlayerLikeViking(target) || !IsFoe(target, attacker))
			{
				return(null);
			}
			return(tally.Enemy(Utils.GetPrefabName(attacker.gameObject), KindOf(target) + (HoldsShield(target) ? " with a shield" : " with no shield")));
		}

		/// <summary>
		/// Names the weapon a Viking fights with
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <returns>Its prefab name, or "their fists"</returns>
		private static string WeaponOf(Humanoid viking)
		{
			ItemDrop.ItemData weapon = viking.GetCurrentWeapon();
			return((weapon != null && weapon.m_dropPrefab != null) ? weapon.m_dropPrefab.name : "their fists");
		}

		/// <summary>
		/// Checks whether a creature is an enemy that gives a Viking a fight - not a player, a living Viking, a training
		/// dummy, the villages' livestock or prey that only runs
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <param name="creature">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsFoe(Character viking, Character creature)
		{
			if (creature.IsPlayer() || VikingCore.IsLivingViking(creature) || VillageTraining.IsDummy(creature) || FarmSpawns.IsLivestock(creature))
			{
				return(false);
			}
			return(BaseAI.IsEnemy(viking, creature) && VillageLife.FightsBack(creature));
		}

		/// <summary>
		/// Names a Viking's kind - a PC Viking's with the biome of their gear
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <returns>The name, like "Plains PC Vikings"</returns>
		private static string KindOf(Character viking)
		{
			if (!VikingCore.IsPCViking(viking))
			{
				return("NPC Vikings");
			}
			VikingCore core = viking.GetComponent<VikingCore>();
			int biome = ((core != null) ? core.BiomeIndex() : -1);
			return(((biome >= 0 && biome < TraderMaps.BiomeNames.Length) ? TraderMaps.BiomeNames[biome] + " " : "") + "PC Vikings");
		}

		/// <summary>
		/// Follows an attack that has started, when it's part of a fight
		/// </summary>
		/// <param name="attacker">Whose attack it is</param>
		/// <param name="target">Whom it's aimed at, or null to go by whom their AI is after</param>
		public static void Begin(Humanoid attacker, Character target)
		{
			Attack attack = attacker.m_currentAttack;
			if (attacker.IsPlayer() || attack == null || attack.m_attackType == Attack.AttackType.None || !Harms(attack))
			{
				return;
			}
			if (target == null)
			{
				BaseAI ai = attacker.GetBaseAI();
				target = ((ai != null) ? ai.GetTargetCreature() : null);
			}
			FightTally.Side side = ((target != null) ? SideOf(attacker, target) : null);
			if (side == null)
			{
				return;
			}
			side.Begun++;
			lastSwings[attacker] = Time.time;
			Swing swing = new Swing { Attacker = attacker, Attack = attack, Side = side, Started = Time.time };
			if (VikingCore.IsPlayerLikeViking(attacker) && !MonsterThreat.IsShot(attack.m_attackType))
			{
				swing.Target = target;
				swing.StartAim = AimAt(attacker, target);
				swing.Blows = tally.BlowsOf(WeaponOf(attacker), attacker.m_currentAttackIsSecondary, Utils.GetPrefabName(target.gameObject));
				swing.Blows.Begun++;
			}
			swings.Add(swing);
		}

		/// <summary>
		/// Works out where an enemy is from a Viking swinging at it
		/// </summary>
		/// <param name="attacker">The Viking</param>
		/// <param name="target">The enemy</param>
		/// <returns>How far off it is, and how far to the side</returns>
		private static FightTally.Aim AimAt(Humanoid attacker, Character target)
		{
			Vector3 toward = target.transform.position - attacker.transform.position;
			Vector3 forward = attacker.transform.forward;
			toward.y = 0f;
			forward.y = 0f;
			float radius = target.GetRadius();
			return(new FightTally.Aim { Distance = Mathf.Max(0f, toward.magnitude - radius), Angle = Vector3.Angle(forward, toward), Radius = radius });
		}

		/// <summary>
		/// Notes where a Viking's enemy is as its swing strikes, before the swing hits anyone, and why the swing misses if
		/// it hits no one
		/// </summary>
		/// <param name="swing">The swing</param>
		private static void NoteStrike(Swing swing)
		{
			bool dead = (swing.Target == null || swing.Target.IsDead() || swing.Target.GetHealth() <= 0f);
			if (!dead)
			{
				swing.StrikeAim = AimAt(swing.Attacker, swing.Target);
			}
			Attack attack = swing.Attack;
			float width = attack.m_attackRayWidth + attack.m_attackRayWidthCharExtra;
			bool area = (attack.m_attackType == Attack.AttackType.Area);
			// A blow that strikes all around a point ahead reaches its width past the point, and a chop has no sweep
			float reach = attack.m_attackRange + (area ? width : 0f);
			float sweep = (area ? 360f : ((attack.m_attackType == Attack.AttackType.Vertical) ? 0f : attack.m_attackAngle));
			swing.Miss = FightTally.WhyMissed(dead, swing.StrikeAim, reach, sweep, width);
		}

		/// <summary>
		/// Counts how a Viking's melee swing ended toward its weapon's swings at that enemy, with why when it missed or
		/// was cut short
		/// </summary>
		/// <param name="swing">The swing</param>
		/// <param name="ending">How it ended</param>
		private static void EndBlow(Swing swing, FightTally.Ending ending)
		{
			swing.Blows.Ended[(int)ending]++;
			if (ending == FightTally.Ending.Missed)
			{
				swing.Blows.AddMiss(swing.Miss, swing.StartAim, swing.StrikeAim);
			}
			else if (ending == FightTally.Ending.CutShort)
			{
				swing.Blows.Cuts[(int)WhyCut(swing)]++;
			}
		}

		/// <summary>
		/// Finds why a Viking's swing never got to strike
		/// </summary>
		/// <param name="swing">The swing, just over</param>
		/// <returns>Why</returns>
		private static FightTally.Cut WhyCut(Swing swing)
		{
			Humanoid attacker = swing.Attacker;
			if (attacker == null || attacker.IsDead())
			{
				return(FightTally.Cut.Died);
			}
			if (attacker.IsStaggering())
			{
				return(FightTally.Cut.Staggered);
			}
			if (attacker.InDodge())
			{
				return(FightTally.Cut.Rolled);
			}
			bool replaced = (attacker.m_currentAttack != null && attacker.m_currentAttack != swing.Attack);
			return(replaced ? FightTally.Cut.Replaced : FightTally.Cut.Stopped);
		}

		/// <summary>
		/// Checks whether an attack is one meant to harm, the way QuestFight reads a creature's attacks (see
		/// QuestFightGame.AddAttacks) - not a taunt or something aimed at friends
		/// </summary>
		/// <param name="attack">The attack</param>
		/// <returns>True when it is</returns>
		private static bool Harms(Attack attack)
		{
			ItemDrop.ItemData weapon = attack.m_weapon;
			return(weapon != null && weapon.m_shared.m_aiTargetType == ItemDrop.ItemData.AiTarget.Enemy && MonsterThreat.SwingHit(weapon.GetDamage(), attack.m_damageMultiplier) > 0f);
		}

		/// <summary>
		/// Notes that an attack strikes, so whatever it hits from now on is its
		/// </summary>
		/// <param name="attack">The attack</param>
		public static void Strike(Attack attack)
		{
			if (attack.m_character == null || attack.m_character.IsStaggering())
			{
				return;
			}
			foreach (Swing swing in swings)
			{
				if (swing.Attack == attack && swing.Struck < 0f)
				{
					swing.Struck = Time.time;
					if (swing.Blows != null)
					{
						NoteStrike(swing);
					}
				}
			}
		}

		/// <summary>
		/// Tells a Viking's dodging that a hit from an enemy or a training dummy is about to land on them, blocked or not,
		/// on the client running them (see VikingDodge.NoteHit) - one they roll clear of doesn't
		/// </summary>
		/// <param name="victim">The creature hit</param>
		/// <param name="hit">The hit</param>
		public static void NoteRollHit(Character victim, HitData hit)
		{
			if (!(victim is LivingVikingBody body) || body.m_nview == null || !body.m_nview.IsValid() || !body.m_nview.IsOwner() || body.IsDead())
			{
				return;
			}
			if (hit.GetTotalDamage() <= 0f || (hit.m_dodgeable && body.IsDodgeInvincible()))
			{
				return;
			}
			Character attacker = hit.GetAttacker();
			if (attacker != null && !VikingCore.IsLivingViking(attacker))
			{
				body.Dodge.NoteHit();
			}
		}

		/// <summary>
		/// Checks whether a hit about to reach a creature counts - on the client running it, while it's alive and not
		/// dodging, between a Viking and an enemy - and forgets the last block when it does, noting what a Viking's shield
		/// is up to instead. It's checked before the hit, since a creature it kills can't be asked about after and one it
		/// staggers lowers its shield
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="hit">The hit</param>
		/// <returns>True when it does</returns>
		public static bool HitComes(Character victim, HitData hit)
		{
			if (swings.Count == 0 || !hit.HaveAttacker() || hit.GetTotalDamage() <= 0f || victim.m_nview == null || !victim.m_nview.IsValid() || !victim.m_nview.IsOwner())
			{
				return(false);
			}
			if (victim.IsDead() || victim.GetHealth() <= 0f || (hit.m_dodgeable && victim.IsDodgeInvincible()) || !(hit.GetAttacker() is Humanoid attacker))
			{
				return(false);
			}
			if (VikingCore.IsPlayerLikeViking(attacker) ? !IsFoe(attacker, victim) : !VikingCore.IsPlayerLikeViking(victim))
			{
				return(false);
			}
			blocker = null;
			shielded = false;
			unblocked = null;
			if (VikingCore.IsPlayerLikeViking(victim) && HoldsShield(victim) && victim.TryGetComponent(out VikingCore core))
			{
				shielded = true;
				unblocked = core.WhyUnblocked(hit, attacker);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a creature has a shield in hand
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it does</returns>
		private static bool HoldsShield(Character creature)
		{
			ItemDrop.ItemData left = ((creature is Humanoid body) ? body.m_leftItem : null);
			return(left != null && left.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield);
		}

		/// <summary>
		/// Counts how a hit on a Viking holding a shield went, for the totals, and writes a line for one it didn't block
		/// saying why (see VikingCore.WhyUnblocked)
		/// </summary>
		/// <param name="victim">The Viking</param>
		/// <param name="attacker">Whose hit it was</param>
		/// <param name="ending">How the hit went</param>
		private static void NoteShield(Character victim, Character attacker, FightTally.Ending ending)
		{
			string how = FightTally.EndingName(ending);
			if (ending == FightTally.Ending.Hit)
			{
				how = (unblocked ?? "shield up in front, yet no block");
				TestLog.WriteInfo("Unblocked: " + TestLog.Name(victim) + ", holding a shield, was hit by " + TestLog.Name(attacker) + " - " + how);
			}
			TestLog.Count("Hits on Vikings holding a shield, by how they went", how);
		}

		/// <summary>
		/// Notes how a creature's block of a hit went, once the game has worked it out (see Humanoid.BlockAttack) - a
		/// block that filled its stagger bar broke, and one inside the game's window is a parry with anything that can
		/// parry
		/// </summary>
		/// <param name="body">The creature</param>
		public static void Block(Humanoid body)
		{
			blocker = body;
			ItemDrop.ItemData with = body.GetCurrentBlocker();
			bool parry = (with != null && with.m_shared.m_timedBlockBonus > 1f && body.m_blockTimer >= 0f && body.m_blockTimer < VikingCore.ParryWindow);
			bool broke = (body.m_staggerDamageFactor > 0f && body.m_staggerDamage >= body.GetStaggerTreshold());
			blocked = (broke ? FightTally.Ending.Broke : (parry ? FightTally.Ending.Parried : FightTally.Ending.Blocked));
		}

		/// <summary>
		/// Notes a hit that counts (see HitComes), once the game has worked out any block of it, for the attack it came
		/// from
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="hit">The hit</param>
		public static void Land(Character victim, HitData hit)
		{
			FightTally.Ending ending = ((blocker == victim) ? blocked : FightTally.Ending.Hit);
			blocker = null;
			Humanoid attacker = hit.GetAttacker() as Humanoid;
			if (shielded)
			{
				shielded = false;
				NoteShield(victim, attacker, ending);
			}
			Swing swing = ((attacker != null) ? SwingFor(attacker, hit.m_ranged) : null);
			if (swing == null)
			{
				return;
			}
			if (swing.Victim == null)
			{
				swing.Victim = victim;
				swing.Ending = ending;
			}
			else if (swing.Victim != victim)
			{
				swing.Side.Others++;
			}
		}

		/// <summary>
		/// Notes that a Viking's roll carried them clear of an attack that would have hit them
		/// </summary>
		/// <param name="victim">The Viking</param>
		/// <param name="attacker">Whose attack it was, or null when they're gone</param>
		/// <param name="ranged">Whether it was shot or thrown</param>
		public static void Dodge(Character victim, Humanoid attacker, bool ranged)
		{
			Swing swing = ((attacker != null) ? SwingFor(attacker, ranged) : null);
			if (swing != null && swing.Victim == null)
			{
				swing.Victim = victim;
				swing.Ending = FightTally.Ending.Dodged;
			}
		}

		/// <summary>
		/// Finds the attack a hit came from - for a blow, its attacker's last to strike, and for a shot, the first still
		/// in flight
		/// </summary>
		/// <param name="attacker">Whose hit it is</param>
		/// <param name="ranged">Whether it was shot or thrown</param>
		/// <returns>The attack, or null when it isn't followed</returns>
		private static Swing SwingFor(Humanoid attacker, bool ranged)
		{
			Swing found = null;
			foreach (Swing swing in swings)
			{
				if (swing.Attacker != attacker || swing.Struck < 0f || (swing.Attack.m_attackType == Attack.AttackType.Projectile) != ranged)
				{
					continue;
				}
				if (ranged && swing.Victim == null)
				{
					return(swing);
				}
				found = swing;
			}
			return(found);
		}

		/// <summary>
		/// Checks whether an attack is over - one that struck once nothing more of it can land, and one that hasn't once
		/// its attacker is gone or it has stopped
		/// </summary>
		/// <param name="swing">The attack</param>
		/// <param name="ending">Set to how it ended</param>
		/// <returns>True when it is</returns>
		private static bool Over(Swing swing, out FightTally.Ending ending)
		{
			ending = swing.Ending;
			if (swing.Struck >= 0f)
			{
				float settles = ((swing.Attack.m_attackType == Attack.AttackType.Projectile && swing.Victim == null) ? ShotSettles : BlowSettles);
				return(Time.time - swing.Struck >= settles);
			}
			ending = FightTally.Ending.CutShort;
			return(swing.Attacker == null || swing.Attacker.IsDead() || swing.Attack.IsDone() || swing.Attacker.m_currentAttack != swing.Attack || Time.time - swing.Started >= SwingMost);
		}
	}
}
