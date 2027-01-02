using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Who a viking fights - the enemies and threats near it, the grudges it holds, the alarms and calls for help it
	/// answers, and those it leaves alone
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether no game runs a character - it stands frozen out of every player's simulated area, where it can't
		/// move, attack or be hurt, as a hit on it reaches no game to take it
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>True when none does</returns>
		internal static bool RunByNobody(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && !character.m_nview.GetZDO().HasOwner());
		}

		/// <summary>
		/// Finds the nearest enemy within EnemyRange the viking can hurt - not a zombie still getting up, or one no game
		/// runs (see RunByNobody)
		/// </summary>
		/// <param name="fightingBack">True to leave out prey that runs from people, like a deer (see FightsBack)</param>
		/// <returns>The enemy, or null when there's none</returns>
		private Character NearestHurtableEnemy(bool fightingBack = false)
		{
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, EnemyRange, enemiesNear);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in enemiesNear)
			{
				if (other == null || other == humanoid || other.IsDead() || !BaseAI.IsEnemy(humanoid, other) || ZombieState.IsRising(other) || (fightingBack && !FightsBack(other)) || RunByNobody(other))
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
		/// Which way a viking standing ready by a zombie getting up moves (see RiseStep)
		/// </summary>
		internal enum RiseMove
		{
			Hold,
			Close,
			Back
		}

		/// <summary>
		/// The zombie getting up the viking last wrote standing ready by, so it's written once (see LogRiseReady)
		/// </summary>
		private Character riseLoggedFor;

		/// <summary>
		/// Has the viking stand ready by a zombie still getting up, facing it with its weapon drawn, out of reach of its
		/// first blow (see RiseStandOff) - a melee fighter walking up to there, an archer where it stands, and either
		/// backing away when it's nearer - so it strikes as soon as the zombie can be hurt, or keeps clear of a tough one
		/// as it would once it's up (see Kites)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zombie">The zombie</param>
		private void WaitForRise(float dt, Character zombie)
		{
			bool kites = Kites(zombie);
			bool killer = KilledCreatureOf(zombie);
			float reach = MonsterThreat.Reach(zombie);
			float standOff = RiseStandOff(reach, kites, killer);
			float distance = Utils.DistanceXZ(zombie.transform.position, transform.position);
			LogRiseReady(zombie, distance, reach, standOff, kites, killer);
			RiseMove move = RiseStep(distance, standOff, (viking != null && viking.IsArcher()));
			if (move == RiseMove.Back)
			{
				mover = "backing away from a zombie getting up";
				BackAway(dt, zombie);
				return;
			}
			mover = "waiting for a zombie to get up";
			if (move == RiseMove.Close)
			{
				Go(dt, zombie.transform.position, standOff, true);
				moveFailed = false;
				return;
			}
			ai.StopMoving();
			ai.LookAt(zombie.GetCenterPoint());
		}

		/// <summary>
		/// Works out how far from the middle of a zombie still getting up, or a corpse about to rise, a viking stands
		/// ready - SupportKeep past its reach when the viking keeps clear of it, LureFar past it for its killer, which it
		/// goes after first, and RiseReadyPast past it for anyone else - so none stands within its first blow
		/// </summary>
		/// <param name="reach">How far the zombie reaches hand to hand from its middle (see MonsterThreat.Reach)</param>
		/// <param name="keepsClear">Whether the viking keeps clear of it (see Kites)</param>
		/// <param name="killer">Whether the viking dealt its creature's killing blow</param>
		/// <returns>The distance, in meters</returns>
		internal static float RiseStandOff(float reach, bool keepsClear, bool killer)
		{
			if (keepsClear)
			{
				return(reach + SupportKeep);
			}
			return(reach + (killer ? LureFar : RiseReadyPast));
		}

		/// <summary>
		/// Works out which way a viking standing ready by a zombie getting up moves - back while it's nearer than its
		/// stand-off, up to it while a melee fighter is more than RiseReadySlack past it, and otherwise nowhere
		/// </summary>
		/// <param name="distance">How far the viking is from the zombie's middle, in meters</param>
		/// <param name="standOff">How far from it the viking stands ready (see RiseStandOff), in meters</param>
		/// <param name="archer">Whether the viking is an archer, which shoots from where it stands</param>
		/// <returns>The way it moves</returns>
		internal static RiseMove RiseStep(float distance, float standOff, bool archer)
		{
			if (distance < standOff)
			{
				return(RiseMove.Back);
			}
			if (!archer && distance > standOff + RiseReadySlack)
			{
				return(RiseMove.Close);
			}
			return(RiseMove.Hold);
		}

		/// <summary>
		/// Checks whether the viking dealt the killing blow to a zombie's creature, which the zombie goes after first
		/// </summary>
		/// <param name="zombie">The zombie</param>
		/// <returns>True when it did</returns>
		private bool KilledCreatureOf(Character zombie)
		{
			ZNetView view = zombie.m_nview;
			return(view != null && view.IsValid() && view.GetZDO().GetZDOID(ZombieState.KillerIdKey) == humanoid.GetZDOID());
		}

		/// <summary>
		/// Writes the viking starting to stand ready by a zombie getting up, once for each zombie
		/// </summary>
		/// <param name="zombie">The zombie</param>
		/// <param name="distance">How far the viking is from its middle, in meters</param>
		/// <param name="reach">How far it reaches hand to hand, in meters</param>
		/// <param name="standOff">How far from it the viking stands ready, in meters</param>
		/// <param name="kites">Whether the viking keeps clear of it</param>
		/// <param name="killer">Whether the viking dealt its creature's killing blow</param>
		private void LogRiseReady(Character zombie, float distance, float reach, float standOff, bool kites, bool killer)
		{
			if (zombie == riseLoggedFor || !(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			riseLoggedFor = zombie;
			string why = (kites ? "keeping clear of it" : (killer ? "as its killer, which it goes after first" : "to strike once it's up"));
			Plugin.Log.LogInfo("Rise: " + LogName() + " stands ready " + distance.ToString("F1") + "m from " + TestLog.Name(zombie) + " at " + Coords.Of(zombie.transform.position) + ", getting up as a zombie - its reach " + reach.ToString("F1") + "m, so it keeps " + standOff.ToString("F1") + "m off, " + why);
			TestLog.Count("Stood ready for the dead", "by a zombie getting up, " + why);
		}

		/// <summary>
		/// Checks whether an enemy of the viking's is within a range of a point, leaving out those a check passes
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The range, in meters</param>
		/// <param name="ignored">True for an enemy that doesn't count</param>
		/// <returns>True when one is</returns>
		private bool EnemyNear(Vector3 point, float range, System.Predicate<Character> ignored)
		{
			List<Character> near = ignoringSearch;
			near.Clear();
			Character.GetCharactersInRange(point, range, near);
			foreach (Character other in near)
			{
				if (other != humanoid && !other.IsDead() && BaseAI.IsEnemy(humanoid, other) && !ignored(other))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// The characters EnemyNear and DangerNear look through, kept between their calls as the finders call them for
		/// every spot they weigh - the one that leaves some out has its own, as its check could look around too
		/// </summary>
		private static readonly List<Character> ignoringSearch = new List<Character>();
		private static readonly List<Character> enemySearch = new List<Character>();
		private static readonly List<Character> dangerSearch = new List<Character>();

		/// <summary>
		/// Checks whether an enemy of the viking's that fights back (see FightsBack) is within a range of a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The range, in meters</param>
		/// <returns>True when one is</returns>
		private bool EnemyNear(Vector3 point, float range)
		{
			return(EnemyNear(point, range, out Character _));
		}

		/// <summary>
		/// Checks whether an enemy of the viking's that fights back is within a range of a point (see EnemyNear), and
		/// finds one
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The range, in meters</param>
		/// <param name="enemy">Set to the first one found, or null when there's none</param>
		/// <returns>True when one is</returns>
		private bool EnemyNear(Vector3 point, float range, out Character enemy)
		{
			enemy = null;
			List<Character> near = enemySearch;
			near.Clear();
			Character.GetCharactersInRange(point, range, near);
			foreach (Character other in near)
			{
				if (other != humanoid && !other.IsDead() && BaseAI.IsEnemy(humanoid, other) && FightsBack(other))
				{
					enemy = other;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether there's danger within ForageSafety of a point for a viking out of the village - any enemy of
		/// its that fights back (see FightsBack), so never a deer, or a boar that isn't alerted, except a single greyling
		/// with no other such enemy near, which it can take on alone
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when there is</returns>
		private bool DangerNear(Vector3 point)
		{
			return(DangerNear(point, ForageSafety, out Character _));
		}

		/// <summary>
		/// Checks whether there's danger within a range of a point for a viking out of the village (see DangerNear)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The range, in meters</param>
		/// <param name="nearest">Given the enemy that fights back nearest the point, or null when there's none</param>
		/// <returns>True when there is</returns>
		private bool DangerNear(Vector3 point, float range, out Character nearest)
		{
			nearest = null;
			float nearestDistance = float.MaxValue;
			List<Character> near = dangerSearch;
			near.Clear();
			Character.GetCharactersInRange(point, range, near);
			int enemies = 0;
			bool greyling = false;
			foreach (Character other in near)
			{
				if (other == humanoid || other.IsDead() || !BaseAI.IsEnemy(humanoid, other) || !FightsBack(other))
				{
					continue;
				}
				enemies++;
				greyling = IsHuntedMonster(other);
				float distance = Vector3.Distance(other.transform.position, point);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(enemies > 1 || (enemies == 1 && !greyling));
		}

		/// <summary>
		/// Checks whether an enemy is a single greyling with no other danger near the viking (see DangerNear), which it
		/// stays and fights rather than running home from
		/// </summary>
		/// <param name="enemy">The enemy, or null</param>
		/// <returns>True when it is</returns>
		private bool LoneGreyling(Character enemy)
		{
			return(IsHuntedMonster(enemy) && !DangerNear(transform.position));
		}

		/// <summary>
		/// Why a viking lets go of an enemy (see LetGoReasonFor) - it keeps it, no game runs it, it's the village's
		/// livestock, it's outside the walls of a city whose NPC viking carries on inside them, it's outside a city's
		/// walls at night, or it's past the viking's leash or out of its reach
		/// </summary>
		private enum LetGoReason
		{
			Kept,
			RunByNobody,
			Livestock,
			CarriesOn,
			OutsideAtNight,
			OutOfReach
		}

		/// <summary>
		/// Forgets an enemy the viking has picked that it lets go of (see LetGoReasonFor)
		/// </summary>
		public void LeashTarget()
		{
			Character target = ai.m_targetCreature;
			if (target == null || village == null)
			{
				return;
			}
			LetGoReason reason = LetGoReasonFor(target);
			if (reason == LetGoReason.Kept)
			{
				return;
			}
			if (reason == LetGoReason.RunByNobody)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Let go: " + LogName() + " lets " + TestLog.Name(target) + " go, " + Utils.DistanceXZ(target.transform.position, transform.position).ToString("F0") + "m off and " + village.DistanceOutside(target.transform.position).ToString("F0") + "m past the village's edge - no game runs it, frozen out of every player's simulated area");
					TestLog.Count("Enemies left alone as no game runs them", "held as a target");
				}
				if (grudge == target)
				{
					grudge = null;
				}
			}
			else if (reason == LetGoReason.CarriesOn)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Let go: " + LogName() + " carries on with " + TestLog.Name(target) + " about, " + Utils.DistanceXZ(target.transform.position, transform.position).ToString("F0") + "m off outside the city's walls - it's an NPC viking inside them");
					TestLog.Count("NPC vikings", "carried on inside the walls with an enemy outside them");
				}
				if (grudge == target)
				{
					grudge = null;
				}
			}
			else if (reason == LetGoReason.OutsideAtNight)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Let go: " + LogName() + " lets " + TestLog.Name(target) + " go, " + Utils.DistanceXZ(target.transform.position, transform.position).ToString("F0") + "m off outside the city's walls at night - it's inside them, " + OutsideLetGoWhy());
					TestLog.Count("Enemies left outside a city's walls at night", "held as a target, " + OutsideLetGoWhy());
				}
				if (grudge == target)
				{
					grudge = null;
				}
				EndHoldOff();
				EndCover();
			}
			ai.m_targetCreature = null;
		}

		/// <summary>
		/// Works out whether the viking lets go of an enemy, and why - one no game runs (see RunByNobody), which it
		/// could neither hurt nor reach without standing frozen beside it, the village's livestock unless it's the
		/// animal the viking is slaughtering, for a city's NPC viking inside the walls one outside them (see
		/// CarriesOnDespite), at night one outside the walls of a city the viking is inside that it leaves alone there (see
		/// LeftOutsideAtNight and DropsOutsideTarget), and one too far past the village's edge to go after - beyond its leash,
		/// beyond GrudgeRange for one that hurt it or someone it's defending, past the edge at all for one that throws
		/// vikings far (see Flings), or for a hunter's prey, beyond where it hunts and chases - or out in water too deep
		/// to fight it in (see OutOfReach)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>Why it lets go of it, or Kept when it doesn't</returns>
		private LetGoReason LetGoReasonFor(Character target)
		{
			if (RunByNobody(target))
			{
				return(LetGoReason.RunByNobody);
			}
			if (FarmSpawns.IsLivestock(target) && !Hunts(humanoid, target))
			{
				return(LetGoReason.Livestock);
			}
			if (CarriesOnDespite(target))
			{
				return(LetGoReason.CarriesOn);
			}
			float distance = Utils.DistanceXZ(target.transform.position, transform.position);
			if (DropsOutsideTarget(LeftOutsideAtNight(target.transform.position, target == ai.m_targetCreature), distance, ai.m_timeSinceHurt))
			{
				return(LetGoReason.OutsideAtNight);
			}
			if (!FollowsPastEdge(target, HoldsGrudge(target)) || OutOfReach(target))
			{
				return(LetGoReason.OutOfReach);
			}
			return(LetGoReason.Kept);
		}

		/// <summary>
		/// Checks whether the viking would let go of an enemy as soon as it took it up (see LetGoReasonFor)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it would</returns>
		internal bool LetsGoOfTarget(Character target)
		{
			return(village != null && LetGoReasonFor(target) != LetGoReason.Kept);
		}

		/// <summary>
		/// Checks whether an enemy is no farther past the village's edge than the viking follows it (see Leash)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="grudged">Whether the viking holds a grudge against it, or will once it goes after it</param>
		/// <returns>True when it is</returns>
		private bool FollowsPastEdge(Character target, bool grudged)
		{
			bool hunted = (job is HuntJob hunt && hunt.Allows(target));
			return(PastHomeGround(target.transform.position) <= Leash(grudged, Flings(target), hunted));
		}

		/// <summary>
		/// Works out how far past the village's edge a viking follows an enemy - LeashRange, or GrudgeRange for one that
		/// hurt it or someone it's defending, not past the edge at all for one that throws vikings far, whatever it did,
		/// rather than out over ground a hit could throw them off, and a hunter's prey as far as it hunts and chases
		/// </summary>
		/// <param name="grudged">Whether the viking holds a grudge against the enemy</param>
		/// <param name="flings">Whether the enemy throws vikings far (see Flings)</param>
		/// <param name="hunted">Whether the enemy is prey the viking's hunt allows</param>
		/// <returns>How far, in meters</returns>
		internal static float Leash(bool grudged, bool flings, bool hunted)
		{
			float leash = (grudged ? GrudgeRange : LeashRange);
			if (flings)
			{
				leash = 0f;
			}
			if (hunted)
			{
				leash = Mathf.Max(leash, HuntReach + HuntChase);
			}
			return(leash);
		}

		/// <summary>
		/// How long a viking that had to swim ashore from a fight leaves the enemy it was after alone, in seconds, and how
		/// near that enemy has to come for it to fight back hand to hand all the same, in meters (see UpdateSwimAshore)
		/// </summary>
		private const float WaterHoldTime = 30f;
		private const float WaterHeldReach = 4f;

		/// <summary>
		/// The enemy the viking swam ashore from, and until when in Time.time seconds it leaves it alone
		/// </summary>
		private Character waterHeld;
		private float waterHeldUntil;

		/// <summary>
		/// Whether the viking is swimming ashore from a fight, and the dry ground it's making for
		/// </summary>
		private bool swimmingAshore;
		private Vector3 swimAshoreTo;

		/// <summary>
		/// Checks whether an enemy is out of the viking's reach, so it stays on dry land rather than swim after it - out
		/// in water too deep to fight it in hand to hand (see WaterOutOfReach), or the enemy the viking swam ashore from,
		/// until it comes within WaterHeldReach, or bowshot for an archer - or one no game runs (see RunByNobody), which
		/// stands frozen where a viking going after it would freeze too
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		public bool OutOfReach(Character enemy)
		{
			if (enemy == null)
			{
				return(false);
			}
			if (RunByNobody(enemy))
			{
				return(true);
			}
			bool archer = HasBow(humanoid);
			float distance = Vector3.Distance(transform.position, enemy.transform.position);
			// One in the water that can't use its gear there swims ashore from the fight instead (see UpdateSwimAshore),
			// which needs the enemy kept to hold it off
			bool swimming = (humanoid.IsSwimming() && WaterTools.MayUseGear(humanoid));
			if (WaterOutOfReach(InDeepWater(enemy), archer, swimming, distance))
			{
				return(true);
			}
			return(enemy == waterHeld && Time.time < waterHeldUntil && distance > (archer ? VikingCore.RangedAttackRange : WaterHeldReach));
		}

		/// <summary>
		/// Checks whether an enemy out in deep water is out of a viking's reach - always for one without a bow, which
		/// would have to swim after it, and for an archer once it's swimming itself or the enemy is past bowshot, since
		/// an archer only shoots it from the shore
		/// </summary>
		/// <param name="enemyInDeepWater">Whether the enemy is out in deep water (see InDeepWater)</param>
		/// <param name="archer">Whether the viking has a bow</param>
		/// <param name="swimming">Whether the viking is swimming</param>
		/// <param name="distance">How far the enemy is from the viking, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool WaterOutOfReach(bool enemyInDeepWater, bool archer, bool swimming, float distance)
		{
			return(enemyInDeepWater && (!archer || swimming || distance > VikingCore.RangedAttackRange));
		}

		/// <summary>
		/// Gets the viking out of the water when it finds itself swimming in a fight, where it can't attack (see
		/// WaterTools) - leaving its enemy alone for WaterHoldTime seconds (see OutOfReach) and swimming for dry ground (see
		/// FindDryGround), from where an archer shoots it once it's within bowshot. Away from dry ground, it only leaves the
		/// enemy alone, and gets out of the water the way it would anyway (see UpdateOutOfWater)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy it's after, or the one its leash let go of this update while it swims (see
		/// BeforeAI), or null</param>
		/// <returns>True while it swims ashore, so the AI's own update is skipped</returns>
		private bool UpdateSwimAshore(float dt, Character target)
		{
			if (WaterTools.MayUseGear(humanoid))
			{
				swimmingAshore = false;
				return(false);
			}
			if (target != null)
			{
				waterHeld = target;
				waterHeldUntil = Time.time + WaterHoldTime;
				ai.m_targetCreature = null;
			}
			if (!swimmingAshore)
			{
				if (target == null || !FindDryGround(out swimAshoreTo))
				{
					return(false);
				}
				Plugin.Log.LogInfo("Water: " + LogName() + " can't fight " + TestLog.Name(target) + " while swimming, so it swims ashore to " + Coords.Of(swimAshoreTo));
				Interrupt("swimming in a fight");
				swimmingAshore = true;
				ResetStuck();
			}
			mover = "swimming ashore from a fight";
			if (Go(dt, swimAshoreTo, 0.5f, false))
			{
				swimmingAshore = false;
				moveFailed = false;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether an enemy is out in water too deep to fight it in hand to hand - swimming, or below the water
		/// level where the ground is more than WadeDepth under it
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		private static bool InDeepWater(Character enemy)
		{
			if (enemy == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			if (enemy.IsSwimming())
			{
				return(true);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			Vector3 position = enemy.transform.position;
			return(position.y < water && ZoneSystem.instance.GetGroundHeight(position) < water - WadeDepth);
		}

		/// <summary>
		/// Notes an enemy that hurt the viking, so it stops what it's doing - all but hunting it, when it's the viking's
		/// own prey (see UpdateFlee for when it gives that up) - and chases them past its leash, no longer leaving it alone
		/// when it's a tough monster it let go (see LetGo), and turns on it when it's nearer than the enemy the viking is
		/// after (see TurnOnAttacker)
		/// </summary>
		/// <param name="attacker">Who hurt it, or null</param>
		public void OnHurt(Character attacker)
		{
			if (!active)
			{
				return;
			}
			if (!(job is HuntJob hunt && hunt.IsPreyOf(attacker)))
			{
				Interrupt("being hurt");
			}
			if (attacker != null && attacker == letGo)
			{
				letGo = null;
			}
			if (attacker != null && !attacker.IsDead() && BaseAI.IsEnemy(humanoid, attacker))
			{
				grudge = attacker;
				grudgeUntil = Time.time + GrudgeTime;
				TurnOnAttacker(attacker, "hurting it");
			}
		}

		/// <summary>
		/// Rushes the viking to help when someone near it is attacked - through a raid, anywhere in its village (see
		/// Hears). One already fighting the attacker only holds a grudge against it, keeping its job, since a viking
		/// hears its own shouts for help too, and one whose fellows already after the attacker are enough leaves it to
		/// them (see LeavesToOthers). A call about an attacker no game runs (see RunByNobody), or at night about one
		/// outside its city's walls that it leaves alone there (see LeftOutsideAtNight), goes unanswered. A
		/// call against a monster hitting a piece of the village also reaches those who look after its pieces from
		/// farther off (see DefendsPiece)
		/// </summary>
		/// <param name="where">Where they were attacked, or where the piece stands</param>
		/// <param name="attacker">Who attacked them</param>
		/// <param name="piece">Whether it's for a piece of a village being hit, rather than someone hurt</param>
		public void OnDistress(Vector3 where, Character attacker, bool piece)
		{
			if (!active || nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead())
			{
				return;
			}
			if (RunByNobody(attacker))
			{
				TestLog.Count("Enemies left alone as no game runs them", "a call for help");
				return;
			}
			// An NPC viking never comes to help in a fight, and a city's sleeping vikings sleep through it until they're
			// called up (see CityAlarm)
			if (attacker == humanoid || Peaceful() || !BaseAI.IsEnemy(humanoid, attacker))
			{
				return;
			}
			bool heard = Hears(where);
			bool forPiece = (!heard && piece && DefendsPiece(where, attacker));
			if (!heard && !forPiece)
			{
				return;
			}
			if (village != null && village.IsCity() && (inBed || dulled))
			{
				return;
			}
			if (LeftOutsideAtNight(attacker.transform.position))
			{
				TestLog.Count("Enemies left outside a city's walls at night", "a call for help");
				return;
			}
			Character current = ai.m_targetCreature;
			if (current != null && current != attacker && Vector3.Distance(current.transform.position, transform.position) < Vector3.Distance(attacker.transform.position, transform.position))
			{
				return;
			}
			if (LeavesToOthers(attacker))
			{
				TestLog.Count("Fights left to others, by how it would have joined", "a call for help");
				return;
			}
			grudge = attacker;
			grudgeUntil = Time.time + GrudgeTime;
			// Already after the attacker, it has nothing to switch to, and its fight decides whether its job goes on - a
			// hunter keeps its hunt through the fight with its prey
			if (current == attacker)
			{
				return;
			}
			Interrupt(forPiece ? "defending the village's pieces" : "helping one attacked");
			Engage(attacker);
			if (forPiece)
			{
				LogPieceDefense(where, attacker);
			}
		}

		/// <summary>
		/// How many vikings beyond those it takes to fight an enemy go after it together, and the fewest that do, so a
		/// viking is never left alone against even the weakest
		/// </summary>
		private const int HelpSpare = 1;
		private const int HelpLeast = 2;

		/// <summary>
		/// Checks whether the viking leaves an enemy to the fellows this client runs that are already after it, those
		/// taking cover from it aside - once there are as many as HelpWanted gives for the most that the viking or any of
		/// them counts on to fight it (see VikingCore.FightersNeeded and NeededAgainst), so a lone fuling doesn't draw the
		/// whole village - a fellow's prey (see LeftToHunter), in a city, one outside the walls enough of its gate guards
		/// can take on (see LeavesToGateGuards), and a tough monster it let go while that's after no one (see LetsGoOf).
		/// Never an enemy that's after the viking itself or one it's already after
		/// </summary>
		/// <remarks>
		/// Only the vikings this client runs are known to be after an enemy, by the enemy their AI is after - those near
		/// it mostly are, since the clients near a place run what's there
		/// </remarks>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it leaves it to them</returns>
		internal bool LeavesToOthers(Character enemy)
		{
			if (enemy == null || viking == null || ai == null || ai.m_targetCreature == enemy)
			{
				return(false);
			}
			BaseAI theirs = enemy.GetBaseAI();
			if (theirs != null && theirs.GetTargetCreature() == humanoid)
			{
				return(false);
			}
			if (LetsGoOf(enemy) || LeftToHunter(enemy) || LeavesToGateGuards(enemy))
			{
				return(true);
			}
			int after = 0;
			int most = 0;
			foreach (VillageLife other in All)
			{
				if (other == this || other == null || !other.active || other.ai == null || other.ai.m_targetCreature != enemy || other.Peaceful() || other.humanoid == null || other.humanoid.IsDead() || other.nview == null || !other.nview.IsOwner())
				{
					continue;
				}
				most = Mathf.Max(most, other.NeededAgainst(enemy));
				// One taking cover from it isn't fighting it
				if (!other.CoversFrom(enemy))
				{
					after++;
				}
			}
			// Weighing the enemy up is the costly part, and too few to leave it to need no weighing
			if (after < HelpLeast)
			{
				return(false);
			}
			return(after >= HelpWanted(Mathf.Max(most, viking.FightersNeeded(enemy))));
		}

		/// <summary>
		/// How near an enemy outside a city's walls its gate guards on watch have to be to take it on ahead of the city's
		/// other vikings, in meters
		/// </summary>
		private const float GateGuardReach = 40f;

		/// <summary>
		/// Checks whether a city viking leaves an enemy outside the walls to the gate guards on watch, outside a raid -
		/// every viking but them, the tower guards among them, while enough gate guards to fight it (see HelpWanted),
		/// each free or already after it, are within GateGuardReach of it - at night leaving out those who leave it alone
		/// themselves (see LeftOutsideAtNight), like the guards on the ground. So the gate guards are the first to take on
		/// what comes at the city, and the others only join once there are too few of them
		/// </summary>
		/// <remarks>
		/// Like LeavesToOthers, it only knows what the gate guards this client runs are after
		/// </remarks>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it leaves it to them</returns>
		private bool LeavesToGateGuards(Character enemy)
		{
			if (village == null || !village.IsCity() || VillageRaids.On(village) || IsGateGuard())
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector3 at = enemy.transform.position;
			if (plan.Walls.Line.Contains(new Vector2(at.x - anchor.x, at.z - anchor.z)))
			{
				return(false);
			}
			int guards = 0;
			foreach (VillageLife other in All)
			{
				if (other == this || other == null || !other.active || other.ai == null || other.humanoid == null || other.humanoid.IsDead() || other.nview == null || !other.nview.IsOwner() || other.inBed || other.village == null || other.village.Zdo != village.Zdo)
				{
					continue;
				}
				Character target = other.ai.m_targetCreature;
				if ((target != null && target != enemy) || Vector3.Distance(other.transform.position, at) > GateGuardReach || !other.IsGateGuard() || other.LeftOutsideAtNight(at, target == enemy))
				{
					continue;
				}
				guards++;
			}
			// Weighing the enemy up is the costly part, and too few guards to leave it to need no weighing
			return(guards >= HelpLeast && guards >= HelpWanted(viking.FightersNeeded(enemy)));
		}

		/// <summary>
		/// Checks whether the viking is one of its city's gate guards on watch
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsGateGuard()
		{
			return(village != null && village.IsCity() && CityActivity() == CitySchedule.Activity.Work && CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role) && role.Kind == CityWatch.Kind.Gate);
		}

		/// <summary>
		/// Works out how many vikings go after one enemy together - as many as it takes to fight it, HelpSpare over, and
		/// at least HelpLeast
		/// </summary>
		/// <param name="needed">How many it takes to fight it (see VikingCore.FightersNeeded)</param>
		/// <returns>How many vikings</returns>
		internal static int HelpWanted(int needed)
		{
			return(Mathf.Max(HelpLeast, needed + HelpSpare));
		}

		/// <summary>
		/// Checks whether a fight or a call for help at a place reaches the viking - within DefendRange of it, or through
		/// a raid it's ready for, anywhere in its village or within RaidCallReach past its edge, so the whole village
		/// fights a raid together rather than leaving one of its own to it at the edge
		/// </summary>
		/// <param name="where">Where the fight or call is</param>
		/// <returns>True when it reaches the viking</returns>
		private bool Hears(Vector3 where)
		{
			if (Vector3.Distance(where, transform.position) <= DefendRange)
			{
				return(true);
			}
			return(RaidReady() && village.DistanceOutside(where) <= RaidCallReach);
		}

		/// <summary>
		/// Wakes the viking when its village's watch raises the alarm, and sends it after the enemy nearest the village it
		/// would fight (see NearestEnemy). One woken in a city shouts to wake the others (see UpdateWokenShout)
		/// </summary>
		/// <param name="farm">The village's farm</param>
		public void OnAlarm(Vector3 farm)
		{
			if (!active || village == null || Utils.DistanceXZ(village.Farm, farm) > 1f || nview == null || !nview.IsOwner())
			{
				return;
			}
			if ((inBed || dulled) && village.IsCity())
			{
				wokenShoutAt = Time.time + Random.Range(0f, CityAlarm.WokenShoutSpread);
			}
			// An NPC viking gets up and stays up inside until the danger has passed (see StaysUp), sheltering from what it's
			// about (see UpdateShelter) rather than going after it
			if (Peaceful())
			{
				WakeForDanger("an alarm");
				return;
			}
			Interrupt("an alarm");
			SetDulled(false);
			Character enemy = NearestEnemy(AlarmRange);
			if (enemy != null)
			{
				Engage(enemy);
			}
			else
			{
				ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// Sends the viking after an enemy
		/// </summary>
		/// <param name="enemy">The enemy</param>
		private void Engage(Character enemy)
		{
			EnemyTarget.Set(ai, enemy, enemy.transform.position);
		}

		/// <summary>
		/// Has the night watch stop and roar at an enemy it has spotted near the village, calling out to wake the others
		/// </summary>
		/// <param name="enemy">The enemy</param>
		private void RaiseAlarm(Character enemy)
		{
			lastAlarm = Time.time;
			alarmUntil = Time.time + AlarmPose;
			ai.StopMoving();
			ai.LookAt(enemy.GetCenterPoint());
			VikingPoses.Roar(humanoid);
			if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Alarm, VikingSpeech.AlarmTime, VikingSpeech.AlarmCull, enemy.GetHoverName()))
			{
				VikingSpeech.SayFirst(humanoid, VikingSpeech.Alarm(enemy, VillageNames.Get(village)), VikingSpeech.AlarmTime, VikingSpeech.AlarmCull);
			}
			calledOut[enemy.GetZDOID()] = Time.time;
			VillageSignals.SendAlarm(village);
		}

		/// <summary>
		/// Checks whether the viking is still after an enemy that hurt it or someone it's defending
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it is</returns>
		private bool HoldsGrudge(Character target)
		{
			return(target != null && target == grudge && Time.time <= grudgeUntil);
		}

		/// <summary>
		/// Finds the nearest enemy of the viking within a distance of its village's edge that it would fight - not an
		/// animal that runs from people, like a deer, or a boar that isn't alerted (see FightsBack), a leech that hasn't
		/// hurt anyone (see QuietMonsters), one no game runs (see RunByNobody), one enough of its fellows are already
		/// after (see LeavesToOthers), or at night one outside its city's walls that it leaves alone there (see
		/// LeftOutsideAtNight)
		/// </summary>
		/// <param name="reach">How far past the edge to look, in meters</param>
		/// <param name="threatsOnly">Whether to leave out an enemy that isn't a threat the viking goes after (see IsThreat)</param>
		/// <param name="wallsOnly">Whether only an enemy inside a city's walls counts as in it, for a threat (see
		/// IsThreat)</param>
		/// <returns>The enemy, or null</returns>
		private Character NearestEnemy(float reach, bool threatsOnly = false, bool wallsOnly = false)
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character character in Character.GetAllCharacters())
			{
				// Where it is is looked at first, as most of those loaded are far from the village - an alarm has every
				// viking look at once
				if (character == null || character == humanoid || !village.Within(character.transform.position, reach) || !WouldFight(character, threatsOnly, wallsOnly))
				{
					continue;
				}
				float distance = Vector3.Distance(character.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = character;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether the viking would fight a character near its village (see NearestEnemy) - a living enemy of it
		/// that isn't a player, fights back (see FightsBack), isn't a leech that hasn't hurt anyone (see QuietMonsters),
		/// is run by a game (see RunByNobody), isn't left to its fellows already after it (see LeavesToOthers) or outside
		/// its city's walls at night (see LeftOutsideAtNight), and, when asked, is a threat (see IsThreat)
		/// </summary>
		/// <param name="character">The character</param>
		/// <param name="threatsOnly">Whether to leave out an enemy that isn't a threat the viking goes after</param>
		/// <param name="wallsOnly">Whether only an enemy inside a city's walls counts as in it, for a threat (see
		/// IsThreat)</param>
		/// <returns>True when it would</returns>
		private bool WouldFight(Character character, bool threatsOnly, bool wallsOnly = false)
		{
			if (character.IsDead() || !BaseAI.IsEnemy(humanoid, character) || character.IsPlayer() || !FightsBack(character) || QuietMonsters.LeftAlone(character) || RunByNobody(character))
			{
				return(false);
			}
			return(!((threatsOnly && !IsThreat(character, wallsOnly)) || LeftOutsideAtNight(character.transform.position) || LeavesToOthers(character)));
		}

		/// <summary>
		/// Checks whether an enemy near a village holds back its quests and the vikings due to come to it (see
		/// Village.FindHoldingEnemies) - one the PC vikings would fight, so not an animal that runs from people or a boar
		/// that isn't alerted (see FightsBack) or a leech that hasn't hurt anyone (see QuietMonsters), and one they can
		/// get at, not out in water too deep to fight it in (see InDeepWater)
		/// </summary>
		/// <param name="enemy">The enemy, hostile to the village</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsVillageBack(Character enemy)
		{
			return(HoldsVillageBack(FightsBack(enemy), QuietMonsters.LeftAlone(enemy), InDeepWater(enemy)));
		}

		/// <summary>
		/// Works out whether an enemy near a village holds back its quests and the vikings due to come to it - one that
		/// fights back, isn't left alone and isn't out in deep water
		/// </summary>
		/// <param name="fightsBack">Whether it fights back (see FightsBack)</param>
		/// <param name="leftAlone">Whether the PC vikings leave it alone (see QuietMonsters.LeftAlone)</param>
		/// <param name="deepWater">Whether it's out in water too deep to fight it in (see InDeepWater)</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsVillageBack(bool fightsBack, bool leftAlone, bool deepWater)
		{
			return(fightsBack && !leftAlone && !deepWater);
		}

		/// <summary>
		/// Finds the viking this client owns nearest where one keeping watch for its village fell that saw it - awake,
		/// within WitnessRange with nothing in the way, not keeping watch and not having kept it tonight - to take its
		/// place
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="where">Where the viking keeping watch fell</param>
		/// <param name="dead">The dead viking's ZDO</param>
		/// <returns>The viking, or null when none saw it</returns>
		public static Character WatchWitness(Village village, Vector3 where, ZDOID dead)
		{
			if (witnessMask == 0)
			{
				witnessMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (VillageLife life in All)
			{
				// An NPC viking or a traveler never keeps watch, so it never takes the place of one who fell
				if (!life.active || life.Peaceful() || life.village != village || life.humanoid == null || life.humanoid.IsDead() || !life.nview.IsOwner() || life.IsTraveler())
				{
					continue;
				}
				ZDOID id = life.nview.GetZDO().m_uid;
				if (id == dead || VillageWatch.IsWatch(village, id) || VillageWatch.HasWatched(village, id))
				{
					continue;
				}
				// One asleep, or resting with its senses dulled, sees nothing
				if (life.inBed || life.dulled || (life.job != null && life.job.Resting()))
				{
					continue;
				}
				Vector3 eye = life.humanoid.m_eye.position;
				float distance = Vector3.Distance(eye, where);
				if (distance > WitnessRange || distance >= nearestDistance || Physics.Linecast(eye, where, witnessMask, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				nearest = life.humanoid;
				nearestDistance = distance;
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether this viking is its village's night watch tonight
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsWatch()
		{
			return(village != null && (IsNight() || IsDusk()) && VillageWatch.IsWatch(village, nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Checks whether the viking only picks fights with monsters that are a threat - any PC or NPC viking
		/// </summary>
		/// <returns>True when it does</returns>
		public bool PicksFightsWithThreats()
		{
			return(humanoid != null && VikingCore.IsPlayerLikeViking(humanoid));
		}

		/// <summary>
		/// Checks whether a monster is a threat a PC viking goes after (see CountsAsThreat). A living animal that only
		/// ever runs, like a deer or a hare, is never one, even alerted as it runs from a hunter's arrows - only the prey
		/// the viking is hunting itself, or a zombie one, which comes after people instead. Nor is one that runs from
		/// people until it's alerted, like a boar or a hen, while it isn't (see FightsBack), a leech that hasn't hurt
		/// anyone (see QuietMonsters), at night one outside its city's walls that it leaves alone there (see
		/// LeftOutsideAtNight), or for a city's NPC viking inside the walls one outside them (see CarriesOnDespite)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="wallsOnly">Whether only a monster inside a city's walls counts as in it, rather than anywhere on
		/// its ground, which reaches out over its farms (see CountsAsInVillage)</param>
		/// <returns>True when it is</returns>
		public bool IsThreat(Character monster, bool wallsOnly = false)
		{
			// Prey an archer shoots from afar is left to its hunt until the AI takes the fight over, and livestock to
			// slaughter until the viking has closed in on it
			if (job is HuntJob hunt && hunt.Allows(monster))
			{
				return(!hunt.Snipes(monster) && !hunt.ClosesInOn(monster));
			}
			if (!FightsBack(monster) || QuietMonsters.LeftAlone(monster))
			{
				return(false);
			}
			Vector3 position = monster.transform.position;
			if (LeftOutsideAtNight(position) || CarriesOnDespite(monster))
			{
				return(false);
			}
			BaseAI other = monster.GetBaseAI();
			MonsterAI hunter = other as MonsterAI;
			Character target = ((other != null) ? other.GetTargetCreature() : null);
			StaticTarget piece = ((hunter != null) ? hunter.m_targetStatic : null);
			bool walls = (wallsOnly && village != null && village.IsCity());
			bool inVillage = (village != null && (AtOutpost() ? OnHomeGround(position) : CountsAsInVillage(walls, walls && CityBounds.Inside(village, position), !walls && village.Contains(position))));
			bool near = (Utils.DistanceXZ(position, transform.position) <= ThreatRange);
			bool alerted = (other != null && other.IsAlerted());
			bool after = (target != null || piece != null);
			bool afterVillage = (target == humanoid || (village != null && ((target != null && OnHomeGround(target.transform.position)) || (piece != null && OnHomeGround(piece.transform.position)))));
			return(CountsAsThreat(IsNight(), inVillage, near, alerted, after, afterVillage));
		}

		/// <summary>
		/// Works out whether a monster counts as in a viking's village for a threat (see CountsAsThreat), or loot for
		/// gathering it with a monster near (see FindLoot) - inside a city's walls when only those count, so a monster
		/// idling out on its farms is left to those clearing the way (see UpdateClearWay), and otherwise anywhere on the
		/// village's ground
		/// </summary>
		/// <param name="wallsOnly">Whether only a city's walls count - asked for in a city</param>
		/// <param name="insideWalls">Whether it's inside the city's walls, looked at only when they count</param>
		/// <param name="onGround">Whether it's on the village's ground, looked at only when the walls don't count</param>
		/// <returns>True when it counts as in it</returns>
		internal static bool CountsAsInVillage(bool wallsOnly, bool insideWalls, bool onGround)
		{
			return(wallsOnly ? insideWalls : onGround);
		}

		/// <summary>
		/// Works out whether a monster is a threat a viking goes after - by day, one in its village, within ThreatRange
		/// of it, alerted, or after someone or something, and at night only one in its village or after the viking or
		/// someone or something in its village, so the vikings don't go out in the dark picking fights with the night's
		/// monsters that leave the village alone
		/// </summary>
		/// <param name="night">Whether it's night</param>
		/// <param name="inVillage">Whether the monster is in the viking's village</param>
		/// <param name="near">Whether it's within ThreatRange of the viking</param>
		/// <param name="alerted">Whether it's alerted</param>
		/// <param name="after">Whether it's after anyone or anything</param>
		/// <param name="afterVillage">Whether it's after the viking, or someone or something in its village</param>
		/// <returns>True when it's a threat</returns>
		internal static bool CountsAsThreat(bool night, bool inVillage, bool near, bool alerted, bool after, bool afterVillage)
		{
			if (inVillage || afterVillage)
			{
				return(true);
			}
			return(!night && (near || alerted || after));
		}

		/// <summary>
		/// Checks whether a creature fights back (see Fights)
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it does</returns>
		internal static bool FightsBack(Character creature)
		{
			BaseAI ai = creature.GetBaseAI();
			MonsterAI monster = ai as MonsterAI;
			return(Fights(ai is AnimalAI, monster != null && monster.m_fleeIfNotAlerted, ai != null && ai.IsAlerted(), ZombieState.IsZombie(creature)));
		}

		/// <summary>
		/// Works out whether a creature fights back - anything but a living animal that only ever runs, like a deer, a
		/// hare or a bird, whose AI never attacks, or one that runs from people until it's alerted, like a boar or a hen,
		/// while it isn't. A zombie one does, since it comes after people instead
		/// </summary>
		/// <param name="onlyRuns">Whether its AI only ever runs</param>
		/// <param name="runsUnlessAlerted">Whether its AI runs from people until it's alerted</param>
		/// <param name="alerted">Whether it's alerted</param>
		/// <param name="zombie">Whether it's a zombie</param>
		/// <returns>True when it does</returns>
		internal static bool Fights(bool onlyRuns, bool runsUnlessAlerted, bool alerted, bool zombie)
		{
			if (zombie)
			{
				return(true);
			}
			return(!onlyRuns && (!runsUnlessAlerted || alerted));
		}

		/// <summary>
		/// Checks whether the viking is an archer, which slightly prefers enemy archers when picking which threat to go
		/// after (see NearestThreat)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool PrefersArchers()
		{
			return(HasBow(humanoid));
		}

		/// <summary>
		/// Finds the nearest enemy the viking's AI can sense that's a threat, the way the AI finds its nearest enemy - for
		/// an archer, with enemy archers counted a little nearer than they are (see TargetDistance) - leaving out one
		/// enough of its fellows are already after (see LeavesToOthers) and one it would let go of at once (see
		/// LetsGoOfTarget). For one hurt in the last AttackedTime seconds with no enemy and no threat it would keep, it's
		/// the nearest it would let go of, so it can strike back at one in reach before its leash next runs
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		public Character NearestThreat()
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			Character unkept = null;
			float unkeptDistance = float.MaxValue;
			bool archer = PrefersArchers();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || other.m_aiSkipTarget || !BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				if ((otherAI != null && otherAI.IsSleeping()) || !ai.CanSenseTarget(other) || !IsThreat(other) || OutOfReach(other) || LeavesToOthers(other))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				distance = TargetDistance(distance, archer && IsEnemyArcher(other));
				if (distance >= nearestDistance)
				{
					continue;
				}
				if (!LetsGoOfTarget(other))
				{
					nearest = other;
					nearestDistance = distance;
				}
				else if (distance < unkeptDistance)
				{
					unkept = other;
					unkeptDistance = distance;
				}
			}
			bool strikesBack = (nearest == null && ai.m_targetCreature == null && ai.m_timeSinceHurt < AttackedTime);
			return(strikesBack ? unkept : nearest);
		}

		/// <summary>
		/// Works out how near a viking counts an enemy as when picking which to go after - an archer counts an enemy
		/// archer as ArcherTargetWeight of its distance, and every other enemy as its distance
		/// </summary>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="preferred">Whether it's an enemy archer and the viking an archer</param>
		/// <returns>The distance it counts as, in meters</returns>
		internal static float TargetDistance(float distance, bool preferred)
		{
			return(preferred ? (distance * ArcherTargetWeight) : distance);
		}

		/// <summary>
		/// Checks whether an enemy is an archer - one holding a bow or crossbow that shoots, like a draugr or skeleton
		/// archer, or a zombie viking with a bow
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		private static bool IsEnemyArcher(Character enemy)
		{
			ItemDrop.ItemData weapon = ((enemy is Humanoid armed) ? armed.GetCurrentWeapon() : null);
			if (weapon == null || weapon.m_shared.m_attack == null || weapon.m_shared.m_attack.m_attackType != Attack.AttackType.Projectile)
			{
				return(false);
			}
			Skills.SkillType skill = weapon.m_shared.m_skillType;
			return(weapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow || skill == Skills.SkillType.Bows || skill == Skills.SkillType.Crossbows);
		}
	}
}
