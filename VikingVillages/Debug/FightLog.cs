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
		/// toward, or null for any other attack, where the enemy was as it started and as it struck, why it misses if it
		/// hits no one, whether its animation has been seen, and the replaced swings it follows, or null when there are
		/// none. A Dvergr mage's spell also has the numbers of that spell alone, null for any other attack
		/// </summary>
		private class Swing
		{
			public Humanoid Attacker;
			public Attack Attack;
			public FightTally.Side Side;
			public FightTally.Side Spell;
			public float Started;
			public float Struck = -1f;
			public Character Victim;
			public FightTally.Ending Ending = FightTally.Ending.Missed;
			public Character Target;
			public FightTally.Blows Blows;
			public FightTally.Aim StartAim;
			public FightTally.Aim StrikeAim;
			public FightTally.Miss Miss;
			public bool Animated;
			public Replacements Replaced;
		}

		/// <summary>
		/// A Viking's swings that each gave way to the next before striking - when the first started, in Time.time
		/// seconds, how many there were, and how the first gave way (see DescribeReplaced)
		/// </summary>
		private class Replacements
		{
			public float Since;
			public int Count;
			public string First;
		}

		/// <summary>
		/// The longest a Viking's replaced swings are gathered into one line, in seconds
		/// </summary>
		private const float ReplacedMost = 2f;

		/// <summary>
		/// The player's animator states a Viking may be in as it swings, looked up by their hashes to name them in the
		/// log
		/// </summary>
		private static readonly string[] stateNames =
		{
			"Movement", "One handed Blocking", "Unarmed Blocking", "Shield blocking", "Two handed blocking", "Atgeir Blocking", "Battleaxe Blocking", "Dual Wield Blocking", "Stagger", "knockeddown", "Dodge", "Jump", "Jump Loop", "Jump End", "In Water", "Encumbered", "Crouch", "Slipping", "gpower",
			"swing_axe 0", "swing_axe 1", "swing_axe 2", "swing_sword 0", "swing_sword 1", "swing_sword 2", "knife slash 1", "knife slash 2", "knife slash 3", "Unarmed punch 1", "Unarmed punch 2", "Unarmed kick", "knife secondary", "mace_secondary", "sword_secondary", "axe_secondary"
		};

		/// <summary>
		/// How often the fighters are looked over, in seconds, and the longest a look counts for, so a hitch or a pause
		/// doesn't count as fighting
		/// </summary>
		private const float LookInterval = 0.25f;
		private const float LookMost = 1f;

		/// <summary>
		/// How near its target a fighter counts as fighting, in meters, and how long after its last attack began it does
		/// wherever its target is, in seconds - longer for a mage, who waits longer from one cast to the next
		/// </summary>
		private const float FightReach = 10f;
		private const float FightLinger = 5f;
		private const float MageLinger = 10f;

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
		/// Whose Staff of Protection's shield soaked up a hit, until the hit is done
		/// </summary>
		private static Character absorber;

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
			absorber = null;
			FightDamage.Clear();
			MageShieldLog.Clear();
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
				if (!swings[i].Animated && (swings[i].Attack.m_wasInAttack || swings[i].Struck >= 0f))
				{
					swings[i].Animated = true;
					WriteReplaced(swings[i], "then swung");
				}
				if (Over(swings[i], out FightTally.Ending ending))
				{
					WriteReplaced(swings[i], "then didn't swing");
					swings[i].Side.Ended[(int)ending]++;
					if (swings[i].Spell != null)
					{
						swings[i].Spell.Ended[(int)ending]++;
					}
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
			FightDamage.ForgetGone();
			MageShieldLog.Update();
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
			bool mage = IsMage(fighter);
			bool swung = (lastSwings.TryGetValue(fighter, out float at) && Time.time - at < (mage ? MageLinger : FightLinger));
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
			if (mage)
			{
				TestLog.Count(VikingCore.IsVillageDvergr(fighter) ? "Seconds Dvergr mages fought, by what they were doing" : "Seconds Viking mages fought, by what they were doing", MageDoing(fighter), seconds);
			}
			if (!VikingCore.IsLivingViking(fighter))
			{
				side.Expected += seconds * QuestFightGame.AttackRate(Utils.GetPrefabName(fighter.gameObject));
			}
		}

		/// <summary>
		/// Checks whether a fighter is a mage - a PC viking with a mage's staff, or a PC Dvergr mage
		/// </summary>
		/// <param name="fighter">The fighter</param>
		/// <returns>True when it is</returns>
		private static bool IsMage(Character fighter)
		{
			return(PCDvergrMage.Is(fighter) || (VikingCore.IsPCViking(fighter) && fighter.TryGetComponent(out VikingCore core) && core.IsMage()));
		}

		/// <summary>
		/// Describes what a mage is doing in a fight, by what's in their hands and whether they're using it
		/// </summary>
		/// <param name="mage">The mage</param>
		/// <returns>The text, like "casting their attack staff"</returns>
		private static string MageDoing(Humanoid mage)
		{
			bool busy = mage.InAttack();
			if (PCDvergrMage.Is(mage))
			{
				return(busy ? "casting" : "between spells");
			}
			ItemDrop.ItemData weapon = mage.GetCurrentWeapon();
			if (VikingItems.IsWardStaff(weapon))
			{
				return("casting a shield");
			}
			if (VikingItems.IsAttackStaff(weapon))
			{
				return(busy ? "casting their attack staff" : "attack staff in hand, between casts");
			}
			return(busy ? "swinging their melee weapon" : "melee weapon in hand, between swings");
		}

		/// <summary>
		/// Gets the numbers of something that hurts enemies apart from a weapon in hand (see FightTally.SpellOf)
		/// </summary>
		/// <param name="name">Its name</param>
		/// <returns>Its numbers</returns>
		internal static FightTally.Side SpellNumbers(string name)
		{
			return(tally.SpellOf(name));
		}

		/// <summary>
		/// Finds the numbers a creature's fight with another counts toward
		/// </summary>
		/// <param name="attacker">The creature</param>
		/// <param name="target">The one it's after</param>
		/// <returns>The numbers, or null when it isn't a fight between a PC or NPC Viking and an enemy that fights
		/// back</returns>
		internal static FightTally.Side SideOf(Humanoid attacker, Character target)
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
		/// <returns>Its prefab name, or "their fists", or "their spells" for a Dvergr mage, whose staff is only for show</returns>
		private static string WeaponOf(Humanoid viking)
		{
			if (PCDvergrMage.Is(viking))
			{
				return("their spells");
			}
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
		internal static bool IsFoe(Character viking, Character creature)
		{
			if (creature.IsPlayer() || VikingCore.IsLivingViking(creature) || VillageTraining.IsDummy(creature) || FarmSpawns.IsLivestock(creature))
			{
				return(false);
			}
			return(BaseAI.IsEnemy(viking, creature) && VillageLife.FightsBack(creature));
		}

		/// <summary>
		/// Names a Viking's or village Dvergr's kind - a PC one's with the biome of their gear and whether they're a mage
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <returns>The name, like "Plains PC Vikings" or "Mistlands PC Viking mages"</returns>
		internal static string KindOf(Character viking)
		{
			bool dvergr = VikingCore.IsVillageDvergr(viking);
			if (!VikingCore.IsPCViking(viking))
			{
				return(dvergr ? "NPC Dvergr" : "NPC Vikings");
			}
			VikingCore core = viking.GetComponent<VikingCore>();
			int biome = ((core != null) ? core.BiomeIndex() : -1);
			string kind = (IsMage(viking) ? (dvergr ? "PC Dvergr mages" : "PC Viking mages") : (dvergr ? "PC Dvergr" : "PC Vikings"));
			return(((biome >= 0 && biome < TraderMaps.BiomeNames.Length) ? TraderMaps.BiomeNames[biome] + " " : "") + kind);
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
			if (PCDvergrMage.Is(attacker) && attack.m_weapon.m_dropPrefab != null)
			{
				swing.Spell = tally.SpellOf(attack.m_weapon.m_dropPrefab.name + " cast by " + KindOf(attacker));
				swing.Spell.Begun++;
			}
			else if (VikingCore.IsPlayerLikeViking(attacker) && !MonsterThreat.IsShot(attack.m_attackType))
			{
				swing.Target = target;
				swing.StartAim = AimAt(attacker, target);
				swing.Blows = tally.BlowsOf(WeaponOf(attacker), attacker.m_currentAttackIsSecondary, Utils.GetPrefabName(target.gameObject));
				swing.Blows.Begun++;
				NoteReplaced(swing);
			}
			swings.Add(swing);
		}

		/// <summary>
		/// Notes the swing a Viking's new one replaces, when there's one that hasn't struck, and counts it for the totals
		/// by how soon it was replaced. Swings replaced one after another are written as one line, once one of them swings
		/// or ends, or after ReplacedMost seconds
		/// </summary>
		/// <param name="next">The new swing, not yet followed</param>
		private static void NoteReplaced(Swing next)
		{
			Swing old = null;
			foreach (Swing swing in swings)
			{
				if (swing.Attacker == next.Attacker && swing.Blows != null && swing.Struck < 0f && swing.Attack == next.Attacker.m_previousAttack)
				{
					old = swing;
				}
			}
			if (old == null)
			{
				return;
			}
			float after = next.Started - old.Started;
			TestLog.Count("Swings replaced by another before they struck, by how soon", FightTally.ReplacedAfter(after));
			Replacements replaced = (old.Replaced ?? new Replacements { Since = old.Started, First = DescribeReplaced(old, next, after) });
			old.Replaced = null;
			replaced.Count++;
			next.Replaced = replaced;
			if (next.Started - replaced.Since >= ReplacedMost)
			{
				WriteReplaced(next, "still not swinging");
			}
		}

		/// <summary>
		/// Describes how a Viking's swing gave way to another - how soon, whether its animation was seen, and what the
		/// Viking's body was doing in its place
		/// </summary>
		/// <param name="old">The swing replaced</param>
		/// <param name="next">The one that replaced it</param>
		/// <param name="after">How long after the first the other started, in seconds</param>
		/// <returns>The text</returns>
		private static string DescribeReplaced(Swing old, Swing next, float after)
		{
			Humanoid attacker = next.Attacker;
			string text = TestLog.Name(attacker) + " with " + WeaponOf(attacker) + " at " + Utils.GetPrefabName(next.Target.gameObject) + " - " + AnimationOf(old.Attack) + " gave way to " + AnimationOf(next.Attack) + " after " + after.ToString("F2") + "s, its animation " + (old.Animated ? "begun" : "not seen") + ", while in " + StateOf(attacker.m_animator);
			if (attacker.TryGetComponent(out VikingCore core) && core.RaisesShield())
			{
				text += ", shield up or about to be";
			}
			return(text + (next.Target.IsStaggering() ? ", enemy staggering" : ""));
		}

		/// <summary>
		/// Names the animation an attack plays, the way Attack.Start picks it
		/// </summary>
		/// <param name="attack">The attack</param>
		/// <returns>The name, like "swing_axe1"</returns>
		private static string AnimationOf(Attack attack)
		{
			return(attack.m_attackAnimation + ((attack.m_attackChainLevels > 1) ? attack.m_currentAttackCainLevel.ToString() : ""));
		}

		/// <summary>
		/// Describes the state a Viking's animator is in, and the one it's going into, with its pace when that isn't the
		/// usual
		/// </summary>
		/// <param name="animator">The animator, or null</param>
		/// <returns>The text, like "Shield blocking, 40% of the way to Movement"</returns>
		private static string StateOf(Animator animator)
		{
			if (animator == null)
			{
				return("no animator");
			}
			string text = StateName(animator.GetCurrentAnimatorStateInfo(0).shortNameHash);
			if (animator.IsInTransition(0))
			{
				text += ", " + (animator.GetAnimatorTransitionInfo(0).normalizedTime * 100f).ToString("F0") + "% of the way to " + StateName(animator.GetNextAnimatorStateInfo(0).shortNameHash);
			}
			return(text + ((Mathf.Abs(animator.speed - 1f) > 0.01f) ? ", at " + animator.speed.ToString("F2") + " of its pace" : ""));
		}

		/// <summary>
		/// Names an animator state
		/// </summary>
		/// <param name="hash">The hash of its name</param>
		/// <returns>Its name, or its hash when it isn't one of stateNames</returns>
		private static string StateName(int hash)
		{
			foreach (string name in stateNames)
			{
				if (Animator.StringToHash(name) == hash)
				{
					return(name);
				}
			}
			return("state " + hash);
		}

		/// <summary>
		/// Writes the line for the replaced swings a swing follows, when there are any, and forgets them
		/// </summary>
		/// <param name="swing">The swing</param>
		/// <param name="outcome">What came of them, like "then swung"</param>
		private static void WriteReplaced(Swing swing, string outcome)
		{
			Replacements replaced = swing.Replaced;
			if (replaced == null)
			{
				return;
			}
			swing.Replaced = null;
			TestLog.WriteInfo("Swing replaced: " + replaced.First + " - " + replaced.Count + " replaced in a row, " + outcome + " " + (Time.time - replaced.Since).ToString("F2") + "s after the first began");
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
					if (VikingCore.IsPlayerLikeViking(swing.Attacker))
					{
						FightDamage.Struck(swing.Attacker, attack, swing.Side, swing.Spell);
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
			absorber = null;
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
		/// Notes that a Staff of Protection's shield soaks up a hit, before any block of it
		/// </summary>
		/// <param name="victim">Whom the shield is on</param>
		public static void Absorb(Character victim)
		{
			absorber = victim;
		}

		/// <summary>
		/// Notes a hit that counts (see HitComes), once the game has worked out any block of it, for the attack it came
		/// from
		/// </summary>
		/// <param name="victim">The creature</param>
		/// <param name="hit">The hit</param>
		public static void Land(Character victim, HitData hit)
		{
			FightTally.Ending ending = ((blocker == victim) ? blocked : ((absorber == victim) ? FightTally.Ending.Absorbed : FightTally.Ending.Hit));
			blocker = null;
			absorber = null;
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
				if (swing.Spell != null)
				{
					swing.Spell.Others++;
				}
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
				// A spell that bursts around its caster needn't be a shot for its hits to count as one
				if (swing.Attacker != attacker || swing.Struck < 0f || (swing.Spell == null && (swing.Attack.m_attackType == Attack.AttackType.Projectile) != ranged))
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
