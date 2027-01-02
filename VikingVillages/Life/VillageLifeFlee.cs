using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking weighing up a fight - running from one it can't win, hanging back from enemies that shoot, flanking
	/// an enemy a fellow is fighting and shouting for help
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Weighs up a fight and keeps the viking out of one it shouldn't take on where it is - away from the village's
		/// core it runs back to the village's middle for help, and at home, badly hurt, it hangs back and lets the others
		/// fight
		/// </summary>
		/// <remarks>
		/// Away from home it runs back when it's foraging or getting wood or loot and an enemy comes for it, when it's
		/// alone and attacked, when FightOutnumbered or more enemies are on it, when it's badly hurt (see BadlyHurtLine),
		/// when a viking with it is, or out past where its fellows would come to its calls (see BeyondCall), when a
		/// monster too tough for it is on it that it isn't charging with enough of them - though a single greyling with
		/// no other enemy near it stays and fights. A viking that ran back for being alone turns to fight as soon as another viking is with it, and every
		/// other once it's home with another viking of its village within RegroupRange - home with no one beside it, it
		/// runs on to the nearest of them, and only turns to fight alone when none of them is left. At home, a badly hurt viking hangs back while its fellows can take the fight -
		/// unless there are more enemies than healthy vikings near, or none of them are healthy - until it's back
		/// RecoveredMargin above its badly hurt line. Hanging back, an archer shoots from out of the enemies' reach (see
		/// ShootHangingBack), and any other runs from an enemy coming after it, and otherwise circles behind an enemy busy
		/// with someone else to strike it there. A viking running home, hanging back badly hurt or fighting a monster too
		/// tough for it shouts for help, and one with no enemy of its own joins a fight it sees its fellows in (see
		/// TryJoinFight). Outside its city's walls at night, outside a raid, it runs in through the gates from any fight
		/// there rather than taking it on, until it's a few steps inside, clear of the gateway (see VillageLifeNightWalls) -
		/// backing off from an enemy keeping it out and trying again (see RunForGates), and fighting back only while it's
		/// caught (see Caught)
		/// </remarks>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy its AI is after, or null</param>
		/// <returns>True while it runs or hangs back, so the AI's own update is skipped</returns>
		private bool UpdateFlee(float dt, Character target)
		{
			bool home = AtHome(transform.position);
			Character shotBefore = hurtShot;
			hurtShot = null;
			if (fleeing && fleeReason == FleeReason.None)
			{
				fleeReason = FleeReason.Forage;
			}
			// A single greyling with nothing else near is no danger, so it stays and fights that
			bool loneGreyling = LoneGreyling(target);
			if (!fleeing && job is ForageJob && !home && (target != null || ai.m_timeSinceHurt < 1f) && !loneGreyling)
			{
				fleeing = true;
				fleeReason = FleeReason.Forage;
			}
			// Out of the village getting wood or loot, it heads home rather than take on a fight out there alone
			if (!fleeing && !home && target != null && job != null && !(job is HuntJob) && job.Outing() && !loneGreyling)
			{
				Flee(FleeReason.Forage);
			}
			// A hunter runs from any enemy but its prey and greylings, and gives up the hunt below HuntRetreatShare
			if (job is HuntJob hunt)
			{
				bool foe = (target != null && !hunt.Allows(target));
				if (humanoid.GetHealthPercentage() < HuntRetreatShare || (foe && !home))
				{
					if (target != null && hunt.Allows(target))
					{
						ai.m_targetCreature = null;
					}
					Interrupt("giving up a hunt");
					if (!home)
					{
						Flee(FleeReason.Wounded);
					}
				}
			}
			// Outside its city's walls at night it runs in rather than fight there, and stops once it's clear of the gateway -
			// all but a Farm Guard working late guarding a Farmer still outside
			bool shutOut = ShutOutAtNight();
			// Caught as it runs in, it fights back until it can get away again
			if (shutOut && target != null && (runningIn || Time.time < corneredUntil) && Caught(target))
			{
				StopFleeing();
				hangingBack = false;
				mover = "fighting back";
				return(false);
			}
			if (fleeing && fleeReason == FleeReason.Night && !shutOut && RanInFarEnough())
			{
				RanInAtNight();
			}
			else if (!fleeing && RunsInAtNight(shutOut, target != null, ai.m_timeSinceHurt, (shutOut && GuardedFarmers().Count > 0)))
			{
				Flee(FleeReason.Night);
			}
			bool fighting = (target != null || ai.m_timeSinceHurt < AttackedTime || fleeing);
			// Each part is timed for the test log, so a slow update says which part it was
			long part = PerfLog.Start();
			if (!fighting)
			{
				hangingBack = false;
				hangBackLogged = null;
				badlyHurtLine = BadlyHurtShare;
				// The next fight's enemies set the line it has to recover to (see WeighFight), so between fights it only
				// counts as recovered once it's above the highest that can be
				badlyHurt = (badlyHurt && IsBadlyHurt(humanoid.GetHealthPercentage(), BadlyHurtCap, true, RecoveredMargin));
				TryJoinFight();
				PerfLog.End(PerfLog.BeforeGroup, "fleeing: joining a fight", part);
				return(false);
			}
			if (Time.time >= nextTactics)
			{
				nextTactics = Time.time + TacticsInterval;
				WeighFight(home);
			}
			part = PerfLog.Next(PerfLog.BeforeGroup, "fleeing: weighing the fight", part);
			// A monster too tough for it to bring down alone has it calling the others in, or out past where they'd come,
			// running home to them - unless it's charging the monster with enough of them
			if (!fleeing && target != null && Tough(target))
			{
				if (chargingAt != target && BeyondCall())
				{
					Flee(FleeReason.Tough);
				}
				else
				{
					ShoutForHelp(target);
				}
			}
			part = PerfLog.Next(PerfLog.BeforeGroup, "fleeing: tough monsters", part);
			if (fleeing)
			{
				if (job != null)
				{
					Interrupt("fleeing");
				}
				SetDulled(false);
				mover = "running home";
				// Running from a fight it won't take on alone, it shouts for the others, whatever it's running for
				ShoutForHelp(target);
				// Outside its city's walls at night, it runs to a gate, waving for the guards to open it as it comes, and calls
				// at one still closed when it gets there, or keeps off an enemy on its way there
				if (shutOut)
				{
					RunForGates(dt, target);
					PerfLog.End(PerfLog.BeforeGroup, "fleeing: running home", part);
					return(true);
				}
				moveFailed = false;
				if (fleeTo != null && !fleeTo.IsDead())
				{
					Go(dt, fleeTo.transform.position, RegroupRange / 2f, true);
				}
				else
				{
					Go(dt, OpenGround(), 2f, true);
				}
				if (moveFailed)
				{
					// With no way home it stands and fights
					moveFailed = false;
					StopFleeing();
				}
				PerfLog.End(PerfLog.BeforeGroup, "fleeing: running home", part);
				return(fleeing);
			}
			if (!hangingBack)
			{
				flanked = null;
				hurtBacking = false;
				return(false);
			}
			// Badly hurt, an archer shoots from out of the enemies' reach. Any other runs from an enemy coming after it, and
			// otherwise works its way behind one busy with someone else to strike it there
			Character pursuer = Pursuer();
			ShoutForHelp(pursuer ?? target);
			bool archer = HasBow(humanoid);
			if (archer)
			{
				if (ShootHangingBack(target, shotBefore))
				{
					flanked = null;
					PerfLog.End(PerfLog.BeforeGroup, "fleeing: hanging back", part);
					return(false);
				}
			}
			else if (pursuer != null)
			{
				runUntil = Time.time + RunTime;
			}
			if (!archer && Time.time >= runUntil)
			{
				Character mark = FindFlankMark();
				if (mark != null)
				{
					return(Flank(dt, mark));
				}
			}
			flanked = null;
			mover = "hanging back";
			HangBack(dt, archer);
			PerfLog.End(PerfLog.BeforeGroup, "fleeing: hanging back", part);
			return(true);
		}

		/// <summary>
		/// Has a badly hurt archer hanging back shoot an enemy from where it stands, while none is too near it (see
		/// Crowding) - setting the enemy as its target and readying its bow, for its AI to shoot with once the shot has been
		/// weighed (see UpdateShotLine). One up on its city's walls keeps shooting from there however near the enemies
		/// below come
		/// </summary>
		/// <param name="target">The enemy its AI is after, or null</param>
		/// <param name="before">The enemy it was shooting at the last update, or null</param>
		/// <returns>True when it shoots, with the enemy in hurtShot, and false when it has to back away or there's nothing
		/// to shoot</returns>
		private bool ShootHangingBack(Character target, Character before)
		{
			Character mark = target;
			if (!ShootsFromWalls(target))
			{
				hurtBacking = (Crowding(true, out Character _) != null);
				mark = (hurtBacking ? null : HurtShotMark(before));
			}
			if (mark == null)
			{
				return(false);
			}
			hurtShot = mark;
			// The enemy it's already after, or was shooting before its AI let go of it, stays where the AI last knew it to
			// be, so one out of its sight doesn't give away where it went
			if (mark == target || (target == null && mark == before))
			{
				ai.m_targetCreature = mark;
				ai.SetAlerted(true);
			}
			else
			{
				Engage(mark);
			}
			mover = "hanging back, shooting " + mark.GetHoverName();
			if (mark != before)
			{
				if (!VikingCore.IsRanged(humanoid.GetCurrentWeapon()) && !humanoid.InAttack())
				{
					viking.EquipWeapon();
				}
				TestLog.Count("Enemies shot at while hanging back badly hurt", Utils.GetPrefabName(mark.gameObject));
			}
			return(true);
		}

		/// <summary>
		/// Finds the enemy a badly hurt archer hanging back shoots - the nearest in bowshot that fights back and it can
		/// hurt, not one left to a fellow hunting it (see LeftToHunter) - keeping to the one it's already shooting, unless
		/// it has nowhere to shoot that one from (see ShotBlockedAt), when it tries another every ShotSpotSearchInterval
		/// seconds
		/// </summary>
		/// <param name="before">The enemy it was shooting, or null</param>
		/// <returns>The enemy, or null when there's none</returns>
		private Character HurtShotMark(Character before)
		{
			bool keeps = (before != null && HurtShootable(before));
			if (keeps && (Time.time < nextHurtShotSwitch || !ShotBlockedAt(before)))
			{
				return(before);
			}
			nextHurtShotSwitch = Time.time + ShotSpotSearchInterval;
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, VikingCore.RangedAttackRange, enemiesNear);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in enemiesNear)
			{
				if (other == null || other == humanoid || other == before || !HurtShootable(other))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return((nearest == null && keeps) ? before : nearest);
		}

		/// <summary>
		/// Checks whether a badly hurt archer hanging back can shoot an enemy - it's alive, fights back, is in bowshot, can
		/// be hurt and isn't left to a fellow hunting it (see LeftToHunter)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it can</returns>
		private bool HurtShootable(Character enemy)
		{
			if (enemy.IsDead() || !BaseAI.IsEnemy(humanoid, enemy) || !FightsBack(enemy) || ZombieState.IsRising(enemy))
			{
				return(false);
			}
			return(Vector3.Distance(enemy.transform.position, transform.position) <= VikingCore.RangedAttackRange && !OutOfReach(enemy) && !LeftToHunter(enemy));
		}

		/// <summary>
		/// Finds the nearest enemy within RangedHangBackDistance coming after the viking - not a boar that isn't alerted,
		/// whose AI is after the viking only to run from it (see FightsBack)
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		private Character Pursuer()
		{
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, RangedHangBackDistance, enemiesNear);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in enemiesNear)
			{
				if (other == null || other == humanoid || other.IsDead() || !BaseAI.IsEnemy(humanoid, other) || !FightsBack(other))
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				if (otherAI == null || otherAI.GetTargetCreature() != humanoid)
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds an enemy in the village's core for a badly hurt viking to strike from behind - one within EnemyRange busy with
		/// someone else, that it can hurt and reach - keeping to the one it's already working its way behind
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		private Character FindFlankMark()
		{
			if (flanked != null && Flankable(flanked) && Vector3.Distance(flanked.transform.position, transform.position) <= EnemyRange)
			{
				return(flanked);
			}
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, EnemyRange, enemiesNear);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in enemiesNear)
			{
				if (other == null || other == humanoid || !Flankable(other))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether a badly hurt viking can strike an enemy from behind - it's alive, an enemy, in the village's core,
		/// can be hurt and reached, is after someone other than the viking, and isn't left to a fellow hunting it (see
		/// LeftToHunter)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it can</returns>
		private bool Flankable(Character enemy)
		{
			if (enemy.IsDead() || !BaseAI.IsEnemy(humanoid, enemy) || ZombieState.IsRising(enemy) || OutOfReach(enemy) || !AtHome(enemy.transform.position) || LeftToHunter(enemy))
			{
				return(false);
			}
			BaseAI enemyAI = enemy.GetBaseAI();
			Character busyWith = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			return(busyWith != null && busyWith != humanoid);
		}

		/// <summary>
		/// Works a badly hurt viking around behind an enemy busy with someone else - circling it FlankRadius out, on the
		/// side it's already on, so it never crosses in front of it - then walks in and strikes once it's behind it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="mark">The enemy</param>
		/// <returns>True while it's working its way around, so the AI's own update is skipped, and false once it's
		/// behind the enemy and near enough for the AI to strike</returns>
		private bool Flank(float dt, Character mark)
		{
			flanked = mark;
			// The AI's own update, which notes where its target is, is skipped while it circles, so this notes it each time
			Engage(mark);
			Vector3 from = mark.transform.position;
			Vector3 back = -mark.transform.forward;
			back.y = 0f;
			back = ((back.sqrMagnitude < 0.01f) ? Vector3.back : back.normalized);
			Vector3 to = transform.position - from;
			to.y = 0f;
			float distance = to.magnitude;
			float bearing = ((distance < 0.01f) ? 0f : Vector3.SignedAngle(back, to, Vector3.up));
			if (Mathf.Abs(bearing) <= BehindAngle)
			{
				if (distance <= FlankStrike)
				{
					mover = "striking " + mark.GetHoverName() + " from behind";
					return(false);
				}
				mover = "closing in behind " + mark.GetHoverName();
				Go(dt, from + back * FlankClose, 0.5f, true);
				moveFailed = false;
				return(true);
			}
			// Each step takes it up to FlankStep further around the enemy toward its back
			float step = Mathf.Sign(bearing) * Mathf.Min(Mathf.Abs(bearing), FlankStep);
			Vector3 spot = from + Quaternion.Euler(0f, bearing - step, 0f) * back * FlankRadius;
			mover = "circling behind " + mark.GetHoverName();
			Go(dt, spot, 1f, true);
			moveFailed = false;
			return(true);
		}

		/// <summary>
		/// Has a viking shout for help every ShoutInterval seconds while there's an enemy near that fights back (see
		/// FightsBack) - badly hurt and hanging back, running home from a fight, or fighting a monster too tough for it
		/// (see Tough) - words over its head on every client, and a call that brings the vikings within DefendRange of
		/// it to help against the enemy. Prey that runs from people, like a deer, or a boar that isn't alerted, is no
		/// reason to shout, and out past where its fellows would come (see BeyondCall) it keeps quiet, looking again
		/// every BeyondCallRecheck seconds, so it doesn't draw them out of the village after it
		/// </summary>
		/// <param name="enemy">The enemy it's shouting about, or null for the nearest one it can hurt that fights back</param>
		private void ShoutForHelp(Character enemy)
		{
			if (Time.time < nextShout)
			{
				return;
			}
			if (BeyondCall())
			{
				nextShout = Time.time + BeyondCallRecheck;
				return;
			}
			if (enemy == null || enemy.IsDead() || !FightsBack(enemy))
			{
				enemy = NearestHurtableEnemy(true);
			}
			if (enemy == null)
			{
				return;
			}
			nextShout = Time.time + ShoutInterval;
			VillageSignals.SendShout(humanoid, enemy);
		}

		/// <summary>
		/// How often a viking out past where its fellows would come looks again whether it can shout for help, in seconds
		/// </summary>
		private const float BeyondCallRecheck = 1f;

		/// <summary>
		/// Checks whether the viking is out past where its fellows come to its calls for help (see WithinCall), so it
		/// runs home to them for help rather than calling them out to it - neither being hurt nor its shouts call anyone.
		/// One at its city's farm in the Meadows never is, with a fellow there and home too far to run to
		/// </summary>
		/// <returns>True when it is</returns>
		public bool BeyondCall()
		{
			return(village != null && !AtOutpost() && !WithinCall(transform.position));
		}

		/// <summary>
		/// Checks whether a call for help from a point brings the vikings near it - from inside a loaded village, from
		/// one of a city's farms or its path out from the gate (see CityRange.FarmAt), or through a raid on the viking's
		/// village it's ready for, from within RaidCallReach past its edge too (see Hears). From outside the walls of the
		/// viking's own city at night it brings none of them (see OutsideWallsAtNight)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		private bool WithinCall(Vector3 point)
		{
			if (RaidReady() && village.DistanceOutside(point) <= RaidCallReach)
			{
				return(true);
			}
			// Its own city's vikings keep inside the walls at night, so a call from outside them brings none out
			bool shutOut = OutsideWallsAtNight(point);
			foreach (Village other in Village.Loaded())
			{
				if (other == village && shutOut)
				{
					continue;
				}
				if (other.Contains(point) || CityRange.FarmAt(other, point, CityRange.FarmReach) >= 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking counts as badly hurt (see BadlyHurtLine)
		/// </summary>
		/// <returns>True when it does</returns>
		internal bool BadlyHurt()
		{
			return(badlyHurt);
		}

		/// <summary>
		/// Works out how low the viking's health has to be for it to be badly hurt (see BadlyHurtLine), and whether it is
		/// </summary>
		/// <param name="hardest">The hardest hit of the enemies fighting near it, before armor, or 0 with none</param>
		private void WeighHurt(float hardest)
		{
			float armor = ((viking != null) ? viking.BodyArmor() : 0f);
			float taken = ((hardest > 0f) ? HitData.DamageTypes.ApplyArmor(hardest, armor) : 0f);
			badlyHurtLine = BadlyHurtLine(humanoid.GetMaxHealth(), taken, BadlyHurtShare, NextHitMargin, BadlyHurtCap);
			badlyHurt = IsBadlyHurt(humanoid.GetHealthPercentage(), badlyHurtLine, badlyHurt, RecoveredMargin);
		}

		/// <summary>
		/// Gets the hardest hit before armor of an enemy that's fighting - after someone, or alerted
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>The damage, or 0 when it isn't fighting</returns>
		private static float FightingHit(Character enemy)
		{
			BaseAI enemyAI = enemy.GetBaseAI();
			return((enemyAI != null && (enemyAI.GetTargetCreature() != null || enemyAI.IsAlerted())) ? CachedHit(enemy) : 0f);
		}

		/// <summary>
		/// Weighs up whether the viking is badly hurt in a fight away from any village, every TacticsInterval seconds, from
		/// the hardest hit of the enemies near it that are fighting - in its village, WeighFight does
		/// </summary>
		private void WeighHurtAway()
		{
			if (Time.time < nextTactics)
			{
				return;
			}
			nextTactics = Time.time + TacticsInterval;
			float hardest = 0f;
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, EnemyRange, enemiesNear);
			foreach (Character other in enemiesNear)
			{
				if (other != null && other != humanoid && !other.IsDead() && BaseAI.IsEnemy(humanoid, other) && FightsBack(other))
				{
					hardest = Mathf.Max(hardest, FightingHit(other));
				}
			}
			WeighHurt(hardest);
		}

		/// <summary>
		/// Has the viking drink the mead it needs in a fight - a healing mead when it's badly hurt, a stamina mead when it's
		/// too tired to roll, or every PoisonMeadInterval seconds, a poison resistance mead against an enemy that poisons
		/// (see VikingMeads)
		/// </summary>
		private void DrinkFighting()
		{
			if (!VikingMeads.DrinkIfHurt(humanoid, "in a fight") && !VikingMeads.DrinkToRoll(body, BadlyHurt()) && Time.time >= nextPoisonMeadCheck)
			{
				nextPoisonMeadCheck = Time.time + PoisonMeadInterval;
				VikingMeads.DrinkAgainstPoison(humanoid, body.Powers);
			}
		}

		/// <summary>
		/// Has a viking running from a fight, or hanging back badly hurt, drink a healing mead when it's badly hurt, or a
		/// stamina mead when it's too tired to roll (see VikingMeads)
		/// </summary>
		private void DrinkRunning()
		{
			if (!VikingMeads.DrinkIfHurt(humanoid, "running from a fight"))
			{
				VikingMeads.DrinkToRoll(body, BadlyHurt());
			}
		}

		/// <summary>
		/// Has the viking drink the mead it needs in a fight away from any village, or running from one, weighing up first
		/// whether it's badly hurt - only a healing mead for an NPC viking
		/// </summary>
		/// <param name="running">Whether it's running from the fight</param>
		private void DrinkAway(bool running)
		{
			if (Peaceful())
			{
				VikingMeads.DrinkIfHurt(humanoid, "by an NPC viking");
				return;
			}
			WeighHurtAway();
			if (running)
			{
				DrinkRunning();
			}
			else
			{
				DrinkFighting();
			}
		}

		/// <summary>
		/// Decides whether the viking runs home, stops running, or hangs back, from who's around it, counting only the
		/// enemies that fight back (see FightsBack) - and works out how low its health has to be for it to be badly hurt
		/// (see BadlyHurtLine), from the hardest hit of the enemies near it that are fighting
		/// </summary>
		/// <param name="home">Whether it's in its village's core</param>
		private void WeighFight(bool home)
		{
			int allies = 0;
			int healthyAllies = 0;
			bool woundedAlly = false;
			int enemies = 0;
			float hardest = 0f;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == humanoid || character.IsDead())
				{
					continue;
				}
				float distance = Vector3.Distance(character.transform.position, transform.position);
				if (VikingCore.IsPCViking(character) && distance <= AllyRange)
				{
					allies++;
					float share = character.GetHealthPercentage();
					if (share >= HealthyShare)
					{
						healthyAllies++;
					}
					if (share < BadlyHurtLineOf(character) && !AtHome(character.transform.position))
					{
						woundedAlly = true;
					}
				}
				else if (distance <= EnemyRange && BaseAI.IsEnemy(humanoid, character) && FightsBack(character))
				{
					enemies++;
					hardest = Mathf.Max(hardest, FightingHit(character));
				}
			}
			float health = humanoid.GetHealthPercentage();
			bool recovering = badlyHurt;
			WeighHurt(hardest);
			fleeTo = null;
			// Running in from outside its city's walls at night, it keeps running until it's inside them (see UpdateFlee)
			if (fleeing && fleeReason == FleeReason.Night)
			{
				hangingBack = false;
				return;
			}
			if (home)
			{
				// Home with no one beside it, it keeps running to the nearest of its village's vikings rather than
				// turning to fight alone at the edge of the village
				if (fleeing)
				{
					Character fellow = NearestFellow(out float fellowDistance);
					if (fellow != null && fellowDistance > RegroupRange)
					{
						fleeTo = fellow;
						hangingBack = false;
						return;
					}
				}
				StopFleeing();
				hangingBack = HangsBack(health, badlyHurtLine, recovering, enemies, healthyAllies);
				LogHangBack(badlyHurt, enemies, healthyAllies);
				return;
			}
			hangingBack = false;
			if (fleeing)
			{
				if (StopsFleeing(fleeReason, allies))
				{
					StopFleeing();
				}
				return;
			}
			bool hunting = (job is HuntJob);
			bool attackedAlone = (allies == 0 && ai.m_timeSinceHurt < AttackedTime && !hunting && !LoneGreyling(ai.m_targetCreature));
			FleeReason reason = FleeFor(health, badlyHurtLine, hunting, woundedAlly, enemies, attackedAlone);
			if (reason != FleeReason.None)
			{
				Flee(reason);
			}
		}

		/// <summary>
		/// The least time between a viking's lines about hanging back, in seconds, so one going back and forth doesn't
		/// flood the log
		/// </summary>
		private const float HangBackLogInterval = 5f;

		/// <summary>
		/// Writes what a viking does about being badly hurt in a fight at home when it changes - hanging back to shoot or
		/// to strike from behind, fighting on as it's needed, or no longer badly hurt - with its health and the enemies and
		/// healthy vikings it counted, at most every HangBackLogInterval seconds, and counts it
		/// </summary>
		/// <param name="low">Whether it's badly hurt (see IsBadlyHurt)</param>
		/// <param name="enemies">How many enemies are near it</param>
		/// <param name="healthyAllies">How many healthy vikings are beside it</param>
		private void LogHangBack(bool low, int enemies, int healthyAllies)
		{
			if (!(TestLog.On || Player.m_debugMode) || (!low && hangBackLogged == null) || Time.time < nextHangBackLog)
			{
				return;
			}
			string action = null;
			if (hangingBack)
			{
				action = (HasBow(humanoid) ? "hangs back to shoot" : "hangs back to strike from behind");
			}
			else if (low)
			{
				action = "fights on, needed in the fight";
			}
			if (action == hangBackLogged)
			{
				return;
			}
			hangBackLogged = action;
			nextHangBackLog = Time.time + HangBackLogInterval;
			string does = (action ?? "is no longer badly hurt");
			Plugin.Log.LogInfo("Hang back: " + LogName() + " " + does + " - health " + humanoid.GetHealth().ToString("F0") + "/" + humanoid.GetMaxHealth().ToString("F0") + ", badly hurt below " + (badlyHurtLine * humanoid.GetMaxHealth()).ToString("F0") + ", " + enemies + " enemies and " + healthyAllies + " healthy vikings near - " + LogDoing());
			TestLog.Count("Badly hurt vikings in a fight at home", does);
		}

		/// <summary>
		/// Checks whether a viking at home hangs back from a fight - when it's badly hurt, or was and hasn't
		/// recovered yet (see IsBadlyHurt), and its fellows can take the fight without it, with at least one healthy
		/// ally and no more enemies than healthy allies
		/// </summary>
		/// <param name="health">Its share of its health</param>
		/// <param name="line">The share of its health below which it's badly hurt (see BadlyHurtLine)</param>
		/// <param name="recovering">Whether it already counts as badly hurt</param>
		/// <param name="enemies">How many enemies are near it</param>
		/// <param name="healthyAllies">How many of the vikings beside it have at least HealthyShare of their
		/// health</param>
		/// <returns>True when it hangs back</returns>
		internal static bool HangsBack(float health, float line, bool recovering, int enemies, int healthyAllies)
		{
			bool low = IsBadlyHurt(health, line, recovering, RecoveredMargin);
			bool needed = (enemies > healthyAllies || healthyAllies == 0);
			return(low && !needed);
		}

		/// <summary>
		/// Works out the share of a viking's health below which it's badly hurt - where the next hit could bring it down:
		/// margin times the hardest hit, through its armor, of an enemy fighting near it, but never below floor of its
		/// health, and never above cap, so a monster that kills in one hit anyway is left to the tough-monster weigh-up
		/// rather than having vikings hang back from near full health
		/// </summary>
		/// <param name="maxHealth">Its max health</param>
		/// <param name="hardestTaken">The hardest hit of an enemy fighting near it, through its armor, or 0 with none</param>
		/// <param name="floor">The least share the line is at, like BadlyHurtShare</param>
		/// <param name="margin">How many of that hit it wants to have left, like NextHitMargin</param>
		/// <param name="cap">The most share the line is at, like BadlyHurtCap</param>
		/// <returns>The share of its health</returns>
		internal static float BadlyHurtLine(float maxHealth, float hardestTaken, float floor, float margin, float cap)
		{
			if (maxHealth <= 0f)
			{
				return(floor);
			}
			float share = hardestTaken * margin / maxHealth;
			return(Mathf.Max(floor, Mathf.Min(share, cap)));
		}

		/// <summary>
		/// Checks whether a viking is badly hurt - below its line, or once it counts as badly hurt, until it's back
		/// recoveredMargin above it, so it doesn't flicker in and out
		/// </summary>
		/// <param name="health">Its share of its health</param>
		/// <param name="line">The share of its health below which it's badly hurt (see BadlyHurtLine)</param>
		/// <param name="recovering">Whether it already counts as badly hurt</param>
		/// <param name="recoveredMargin">How far above the line it has to climb to count as recovered, like
		/// RecoveredMargin</param>
		/// <returns>True when it is</returns>
		internal static bool IsBadlyHurt(float health, float line, bool recovering, float recoveredMargin)
		{
			return(health < (recovering ? line + recoveredMargin : line));
		}

		/// <summary>
		/// Gets the share of a PC viking's health below which it's badly hurt, as it last weighed up its fight - or
		/// BadlyHurtShare for one whose life doesn't run here
		/// </summary>
		/// <param name="fellow">The viking</param>
		/// <returns>The share of its health</returns>
		private static float BadlyHurtLineOf(Character fellow)
		{
			VillageLife life = fellow.GetComponent<VillageLife>();
			return((life != null && life.active) ? life.badlyHurtLine : BadlyHurtShare);
		}

		/// <summary>
		/// Gets an enemy's hardest hit before armor (see MonsterThreat.Hit), weighed again every HitCacheTime seconds
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>The damage, or 0 when its hit is unknown</returns>
		private static float CachedHit(Character enemy)
		{
			ZDOID id = enemy.GetZDOID();
			if (hitCache.TryGetValue(id, out KeyValuePair<float, float> known) && Time.time < known.Value)
			{
				return(known.Key);
			}
			if (hitCache.Count > RangedCacheMax)
			{
				hitCache.Clear();
			}
			float hit = MonsterThreat.Hit(enemy);
			hitCache[id] = new KeyValuePair<float, float>(hit, Time.time + HitCacheTime);
			return(hit);
		}

		/// <summary>
		/// Checks whether a viking running home away from it stops running - only one that ran for being alone, once
		/// another viking is beside it
		/// </summary>
		/// <param name="reason">Why it's running</param>
		/// <param name="allies">How many vikings are beside it</param>
		/// <returns>True when it stops</returns>
		internal static bool StopsFleeing(FleeReason reason, int allies)
		{
			return(reason == FleeReason.Alone && allies > 0);
		}

		/// <summary>
		/// Works out why a viking away from home runs home, if it does - first for being badly hurt, below its line (see
		/// BadlyHurtLine), or for a hunter, who is out on its own to fight its prey and gives up sooner, below
		/// HuntRetreatShare when that's higher, then to escort a badly hurt viking, then for FightOutnumbered or more
		/// enemies, then for being attacked alone
		/// </summary>
		/// <param name="health">Its share of its health</param>
		/// <param name="line">The share of its health below which it's badly hurt (see BadlyHurtLine)</param>
		/// <param name="hunting">Whether it's hunting</param>
		/// <param name="woundedAlly">Whether a viking beside it, away from home, is badly hurt</param>
		/// <param name="enemies">How many enemies are near it</param>
		/// <param name="attackedAlone">Whether it was just attacked with no viking beside it, while not hunting and not
		/// fighting a lone greyling</param>
		/// <returns>Why it runs, or None when it stays</returns>
		internal static FleeReason FleeFor(float health, float line, bool hunting, bool woundedAlly, int enemies, bool attackedAlone)
		{
			if (health < (hunting ? Mathf.Max(HuntRetreatShare, line) : line))
			{
				return(FleeReason.Wounded);
			}
			else if (woundedAlly)
			{
				return(FleeReason.Escort);
			}
			else if (enemies >= FightOutnumbered)
			{
				return(FleeReason.Outnumbered);
			}
			else if (attackedAlone)
			{
				return(FleeReason.Alone);
			}
			return(FleeReason.None);
		}

		/// <summary>
		/// Finds the nearest other PC viking of the viking's village that's loaded
		/// </summary>
		/// <param name="distance">How far it is, in meters</param>
		/// <returns>The viking, or null when there's none</returns>
		private Character NearestFellow(out float distance)
		{
			Character nearest = null;
			distance = float.MaxValue;
			foreach (Character other in village.Vikings())
			{
				if (other == null || other == humanoid || other.IsDead())
				{
					continue;
				}
				float away = Vector3.Distance(other.transform.position, transform.position);
				if (away < distance)
				{
					nearest = other;
					distance = away;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Starts the viking running home for help
		/// </summary>
		/// <param name="reason">Why</param>
		private void Flee(FleeReason reason)
		{
			fleeing = true;
			fleeReason = reason;
			ResetStuck();
		}

		/// <summary>
		/// Stops the viking running home, so it turns and fights
		/// </summary>
		private void StopFleeing()
		{
			fleeing = false;
			fleeReason = FleeReason.None;
			fleeTo = null;
			if (runningIn)
			{
				runningIn = false;
				moveFailed = false;
			}
		}

		/// <summary>
		/// Works out how far a badly hurt viking hanging back keeps from an enemy. One with a bow keeps HurtShotNear from
		/// it, or HurtShotFar once it's backing away, and the full RangedHangBackDistance only from one that shoots or throws
		/// and is after it, since it shoots back at the rest. One without keeps HangBackDistance, or RangedHangBackDistance
		/// from any that shoots or throws
		/// </summary>
		/// <param name="archer">Whether the viking has a bow it can shoot</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="backing">Whether the viking is backing away already</param>
		/// <returns>The distance, in meters</returns>
		internal static float HangBackKeep(bool archer, bool shoots, bool afterIt, bool backing)
		{
			if (shoots && (afterIt || !archer))
			{
				return(RangedHangBackDistance);
			}
			if (archer)
			{
				return(backing ? HurtShotFar : HurtShotNear);
			}
			return(HangBackDistance);
		}

		/// <summary>
		/// Finds the enemy a viking hanging back has to back away from - the one that fights back (see FightsBack) it's
		/// furthest inside the distance it keeps from (see HangBackKeep)
		/// </summary>
		/// <param name="archer">Whether the viking has a bow it can shoot</param>
		/// <param name="nearest">Set to the nearest enemy that fights back, or null when there's none</param>
		/// <returns>The enemy, or null when none is too near</returns>
		private Character Crowding(bool archer, out Character nearest)
		{
			Character enemy = null;
			float worst = 0f;
			nearest = null;
			float nearestDistance = float.MaxValue;
			avoidNear.Clear();
			Character.GetCharactersInRange(transform.position, RangedHangBackDistance + HangBackStep, avoidNear);
			foreach (Character other in avoidNear)
			{
				if (other == null || other == humanoid || other.IsDead() || !BaseAI.IsEnemy(humanoid, other) || !FightsBack(other))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
				BaseAI otherAI = other.GetBaseAI();
				bool afterIt = (otherAI != null && otherAI.GetTargetCreature() == humanoid);
				float inside = HangBackKeep(archer, HasRangedAttack(other), afterIt, hurtBacking) - distance;
				if (inside > worst)
				{
					worst = inside;
					enemy = other;
				}
			}
			return(enemy);
		}

		/// <summary>
		/// Keeps a badly hurt viking, or a mage with its knife out (see UpdateWaryMage), out of the fight - backing away
		/// from an enemy too near it (see Crowding), staying in the village's core when it's there, and otherwise standing
		/// facing the fight
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="archer">Whether the viking has a bow it can shoot</param>
		private void HangBack(float dt, bool archer)
		{
			Character enemy = Crowding(archer, out Character nearest);
			if (enemy == null)
			{
				ai.StopMoving();
				if (nearest != null)
				{
					ai.LookAt(nearest.GetCenterPoint());
				}
				return;
			}
			Vector3 away = transform.position - enemy.transform.position;
			away.y = 0f;
			Vector3 spot = transform.position + ((away.sqrMagnitude < 0.01f) ? -transform.forward : away.normalized) * HangBackStep;
			if (!AtHome(spot) && (hangingBack || AtHome(transform.position)))
			{
				// Cornered at the edge of the core, it backs off across the core instead
				Vector3 across = village.CoreMiddle - enemy.transform.position;
				across.y = 0f;
				spot = village.CoreMiddle + ((across.sqrMagnitude < 0.01f) ? Vector3.forward : across.normalized) * village.CoreRadius * 0.5f;
			}
			Go(dt, spot, 1f, true);
			moveFailed = false;
		}

		/// <summary>
		/// Checks whether an enemy can hit from afar (see MonsterThreat.Shoots) - remembering the answer for each enemy
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it can</returns>
		private static bool HasRangedAttack(Character enemy)
		{
			ZDOID id = enemy.GetZDOID();
			if (rangedCache.TryGetValue(id, out bool known))
			{
				return(known);
			}
			if (rangedCache.Count > RangedCacheMax)
			{
				rangedCache.Clear();
			}
			bool ranged = MonsterThreat.Shoots(enemy);
			rangedCache[id] = ranged;
			return(ranged);
		}
	}
}
