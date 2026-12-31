using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How an archer weighs a shot before it looses it - flying a few arrows through the world first, the way the game
	/// flies them (see ShotRules), and when too few would hit, holding its fire and moving to a spot with a clear shot
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How a viking's shots with the bow in its hands fly - read from the bow, its ammo and the arrow it shoots
		/// </summary>
		private struct ShotSetup
		{
			/// <summary>
			/// How fast the arrow leaves the bow, in meters a second, its gravity, in meters a second squared, its drag,
			/// how wide it is, in meters, and how long it flies before it's gone, in seconds
			/// </summary>
			public float Speed;
			public float Gravity;
			public float Drag;
			public float Radius;
			public float Life;

			/// <summary>
			/// How far the arrows stray either way from where the viking aims, in degrees, and how far up the game tips
			/// each shot, in degrees
			/// </summary>
			public float Spread;
			public float LaunchAngle;

			/// <summary>
			/// Where the arrow is loosed from - how far above the viking's feet, ahead of it and to its right, in meters
			/// </summary>
			public float Lift;
			public float Ahead;
			public float Side;

			/// <summary>
			/// The damage the bow and its arrow deal, or a mage's cast, for weighing an enemy's weak spots
			/// </summary>
			public HitData.DamageTypes Damage;

			/// <summary>
			/// How far a cast bursts from where it hits, in meters, or 0 for an arrow or a cast that only hurts what it hits
			/// </summary>
			public float Burst;

			/// <summary>
			/// Whether a mage loosing it weighs what it would do to the village's pieces, and how far from where it hits it
			/// reaches them, in meters, or 0 when it only hurts what it hits (see NoteStruck)
			/// </summary>
			public bool Spares;
			public float Reach;
		}

		/// <summary>
		/// How often an archer weighs its shot again while it fights, and how often it looks for a spot with a clear shot
		/// while it has none, in seconds
		/// </summary>
		private const float ShotCheckInterval = 0.5f;
		private const float ShotSpotSearchInterval = 2f;

		/// <summary>
		/// How far a spot can be moved onto the ground the viking walks on for a clear shot, how near it gets to the
		/// spot, and how deep the water at a spot can be before it's left alone, since a viking can't shoot swimming, in
		/// meters
		/// </summary>
		private const float ShotSpotSnap = 1.5f;
		private const float ShotSpotReach = 0.75f;
		private const float ShotSpotWaterDepth = 0.8f;

		/// <summary>
		/// The enemy the archer last weighed a shot at, the chance of it hitting, when it weighs it again, in Time.time
		/// seconds, and whether its shot was blocked at the last weighing
		/// </summary>
		private Character shotTarget;
		private float shotChance = 1f;
		private float nextShotCheck;
		private bool shotBlocked;

		/// <summary>
		/// The spot the archer is moving to for a clear shot, whether it has one, when it next looks for one, in
		/// Time.time seconds, and whether its last look while its shot was blocked found none
		/// </summary>
		private Vector3 shotSpot;
		private bool hasShotSpot;
		private float nextShotSpotSearch;
		private bool shotNoSpot;

		/// <summary>
		/// What the archer last wrote it did about a blocked shot, and at whom (see LogShot)
		/// </summary>
		private string logShotAction;
		private Character logShotTarget;

		/// <summary>
		/// The layers an arrow hits, as the game's projectiles have them (see Projectile.Awake), and the hits found
		/// along each step of a tried arrow's flight
		/// </summary>
		private static int shotMask;
		private static readonly RaycastHit[] shotHits = new RaycastHit[32];

		/// <summary>
		/// Gets the layers an arrow hits, looked up on first use
		/// </summary>
		/// <returns>The layers, as a mask</returns>
		private static int ShotMask()
		{
			if (shotMask == 0)
			{
				shotMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");
			}
			return(shotMask);
		}

		/// <summary>
		/// Weighs the archer's shot at the enemy it fights before its AI looses one - while its bow is in its hands and the
		/// enemy is in bowshot, every ShotCheckInterval seconds - and lets the AI shoot when it's worth it (see
		/// ShotRules.WorthShooting), moving for a shot at its weak spot in between (see UpdateWeakSpotShotWalk). When it
		/// isn't, it draws its melee weapon against an enemy that has reached it, for the AI to fight with
		/// (see DrawsMeleeAt), or a mage its knife (see DrawsKnifeAt), and otherwise holds its fire and moves to the
		/// nearest spot with a clear shot it can get to (see FindShotSpot), or with none, closes in through the paths (see
		/// ShotNearest), up a ladder when that's the only way (see ClimbAfter), holding still facing the enemy once it's
		/// there, when it can't get any nearer, or when it's an enemy it doesn't close in on (see HoldsOffFrom). Each
		/// weighing is tallied for the log (see TallyWeighing)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it holds its fire or moves between shots, so the AI's own update is skipped</returns>
		private bool UpdateShotLine(float dt, Character target)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (target == null || target.IsDead() || !VikingCore.IsRanged(weapon) || humanoid.InAttack() || !ReadShot(weapon, out ShotSetup setup))
			{
				ForgetShotLine();
				return(false);
			}
			float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
			if (distance > VikingCore.RangedAttackRange)
			{
				ForgetShotLine();
				return(false);
			}
			if (target != shotTarget || Time.time >= nextShotCheck)
			{
				if (target != shotTarget)
				{
					ForgetShotLine();
				}
				shotTarget = target;
				nextShotCheck = Time.time + ShotCheckInterval;
				shotChance = ShotChance(transform.position, target, setup, false);
				// The AI walks up to an enemy it doesn't see, so one hanging back, or shooting at an enemy up high, holds
				// its fire until it does
				if ((target == hurtShot || UpOutOfReach(target)) && !ai.CanSeeTarget(target))
				{
					shotChance = 0f;
				}
				TallyWeighing(target, ShotRules.WorthShooting(shotChance));
				bool worn = !CastRules.MayCast(castHarm, FightsForLife(target));
				if (!ShotRules.WorthShooting(shotChance) && (setup.Spares ? DrawsKnifeAt(target) : DrawsMeleeAt(target)))
				{
					LogShot(target, (worn ? "draws its knife, to spare a worn piece of the village" : "draws its melee weapon, with it up close"));
					ForgetShotLine();
					return(false);
				}
			}
			if (ShotRules.WorthShooting(shotChance))
			{
				if (shotBlocked)
				{
					LogShot(target, "has a clear shot again");
				}
				shotBlocked = false;
				hasShotSpot = false;
				shotNoSpot = false;
				return(UpdateWeakSpotShotWalk(dt, target, weapon, setup));
			}
			shotBlocked = true;
			// Once it climbs after the enemy it goes on up, rather than back down to a spot on the ground
			if (!hasShotSpot && Time.time >= nextShotSpotSearch && !ClimbingAfter(target))
			{
				nextShotSpotSearch = Time.time + ShotSpotSearchInterval;
				hasShotSpot = FindShotSpot(target, setup, out shotSpot);
				shotNoSpot = !hasShotSpot;
				// One keeping clear of the monster holds where it stands rather than closing in, unless the monster is shut
				// away from it in a pen, and so does one with the enemy up high and no ladder to climb after it
				string noSpot = "finds no spot with a clear shot, so it " + (HoldsOffFrom(target) ? "holds its fire where it stands" : (ClimbsAfter(target) ? "climbs after the enemy" : "closes in"));
				LogShot(target, (hasShotSpot ? "moves to " + Coords.Of(shotSpot, "F1") + " for a clear shot" : noSpot));
			}
			if (hasShotSpot)
			{
				mover = "moving for a clear shot at " + target.GetHoverName();
				if (Go(dt, shotSpot, ShotSpotReach, true))
				{
					// There, or given up on it, it weighs its shot again from where it stands
					hasShotSpot = false;
					moveFailed = false;
					nextShotCheck = 0f;
				}
				return(true);
			}
			if (!HoldsOffFrom(target) && ClimbAfter(dt, target, ShotNearest(target, setup)))
			{
				return(true);
			}
			mover = "closing in for a clear shot at " + target.GetHoverName();
			if (HoldsOffFrom(target) || Go(dt, target.transform.position, ShotNearest(target, setup), true) || moveFailed)
			{
				moveFailed = false;
				mover = "holding its fire at " + target.GetHoverName();
				ai.StopMoving();
				ai.LookAt(target.GetCenterPoint());
			}
			return(true);
		}

		/// <summary>
		/// Has an archer whose shot is blocked pick its weapon again once the enemy has reached it - close enough to fight
		/// hand to hand (see VikingCore.CloseQuarters), not flying out of its swing's reach, and with no building piece
		/// between them. The game's AI picks the weapon, and holding its fire skips the AI's update
		/// </summary>
		/// <remarks>
		/// It keeps its bow when that's all it has, or when it's what it slaughters with while the dead rise (see
		/// VikingCore.SlaughterWeapon). A melee weapon stays in its hands until the enemy is well out of the range it's
		/// drawn at, so it doesn't switch back and forth
		/// </remarks>
		/// <param name="target">The enemy</param>
		/// <returns>True when it has drawn a melee weapon</returns>
		private bool DrawsMeleeAt(Character target)
		{
			if (viking == null || !viking.CloseQuarters(target))
			{
				return(false);
			}
			Vector3 feet = transform.position;
			Vector3 spot = target.transform.position;
			if (FlierOutOfReach(target.IsFlying(), spot.y - feet.y) || PieceAcross(feet, spot))
			{
				return(false);
			}
			viking.EquipWeapon();
			return(!VikingCore.IsRanged(humanoid.GetCurrentWeapon()));
		}

		/// <summary>
		/// Checks whether an archer with no spot for a clear shot holds its fire where it stands rather than closing in -
		/// at an enemy it shoots while it hangs back badly hurt (see ShootHangingBack), one up high (see UpOutOfReach) that
		/// it doesn't climb after (see ClimbsAfter), or a monster it keeps clear of (see Kites), unless the monster is shut
		/// away from it in a pen (see ShutAwayFromHere)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it holds where it stands</returns>
		private bool HoldsOffFrom(Character target)
		{
			return(target == hurtShot || (UpOutOfReach(target) && !ClimbsAfter(target) && !ClimbingAfter(target)) || (Kites(target) && !ShutAwayFromHere(target)));
		}

		/// <summary>
		/// The enemy the viking last looked for a way on foot to, when it looks again, in Time.time seconds, whether it
		/// was up high out of its reach (see UpOutOfReach), and whether only a ladder led to it (see UpALadder)
		/// </summary>
		private Character upHighEnemy;
		private float nextUpHighCheck;
		private bool enemyUpHigh;
		private bool enemyUpALadder;

		/// <summary>
		/// Checks whether an enemy stands up high over the viking (see ShotRules.IsUpHigh) with no way to it, or only one
		/// up a ladder, like a Fuling in its camp's tower
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it does</returns>
		private bool UpOutOfReach(Character target)
		{
			LookForWayTo(target);
			return(enemyUpHigh);
		}

		/// <summary>
		/// Checks whether an enemy stands on another floor than the viking, above it or below, that only a ladder leads to
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it does</returns>
		private bool UpALadder(Character target)
		{
			LookForWayTo(target);
			return(enemyUpALadder);
		}

		/// <summary>
		/// Looks for a way to an enemy more than ArriveBelow above or below the viking, off the ladders and over them (see
		/// UpOutOfReach and UpALadder), again every ShotSpotSearchInterval seconds
		/// </summary>
		/// <param name="target">The enemy</param>
		private void LookForWayTo(Character target)
		{
			if (target == upHighEnemy && Time.time < nextUpHighCheck)
			{
				return;
			}
			upHighEnemy = target;
			nextUpHighCheck = Time.time + ShotSpotSearchInterval;
			enemyUpHigh = false;
			enemyUpALadder = false;
			Vector3 spot = target.transform.position;
			float above = spot.y - transform.position.y;
			if (target.IsFlying() || Mathf.Abs(above) <= ArriveBelow || PathSearch.HavePathOverLadders(transform.position, spot, ai.m_pathAgentType, false))
			{
				return;
			}
			enemyUpHigh = ShotRules.IsUpHigh(above, false);
			enemyUpALadder = PathSearch.HavePathOverLadders(transform.position, spot, ai.m_pathAgentType, true);
		}

		/// <summary>
		/// Checks whether the archer would see an enemy from a spot - its eyes from the archer's, past the same things the
		/// game's AI looks past (see BaseAI.CanSeeTarget)
		/// </summary>
		/// <param name="feet">Where the archer would stand</param>
		/// <param name="target">The enemy</param>
		/// <returns>True when it would</returns>
		private bool SeesFrom(Vector3 feet, Character target)
		{
			Vector3 eye = feet + Vector3.up * (humanoid.m_eye.position.y - transform.position.y);
			Vector3 at = (target.IsCrouching() ? target.GetCenterPoint() : target.m_eye.position);
			return(!Physics.Linecast(eye, at, BaseAI.m_viewBlockMask));
		}

		/// <summary>
		/// Forgets the shot the archer weighed and the spot it was moving to for a clear one
		/// </summary>
		private void ForgetShotLine()
		{
			shotTarget = null;
			shotChance = 1f;
			shotBlocked = false;
			hasShotSpot = false;
			nextShotSpotSearch = 0f;
			shotNoSpot = false;
		}

		/// <summary>
		/// Checks whether the archer's shot at an enemy is blocked with nowhere to shoot it from - its last weighing of a
		/// shot at that enemy found too few of its arrows would hit, and its look for a spot with a clear shot found none
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		internal bool ShotBlockedAt(Character enemy)
		{
			return(enemy != null && shotTarget == enemy && shotBlocked && shotNoSpot);
		}

		/// <summary>
		/// Checks whether the archer is holding its fire at an animal right now with nowhere to shoot it from (see
		/// ShotBlockedAt) - not while something else, like getting over a fence, has kept it from weighing its shot again
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>True when it is</returns>
		private bool HoldsFireAt(Character animal)
		{
			return(ShotBlockedAt(animal) && Time.time < nextShotCheck + ShotCheckInterval);
		}

		/// <summary>
		/// Reads how the viking's shots with a bow fly, the way the game looses them (see Attack.FireProjectileBurst) -
		/// with the ammo it would shoot, drawn fully (see VikingDrawPatch) - or a mage's casts, which take no ammo
		/// </summary>
		/// <param name="weapon">The bow, crossbow, mage's staff or Dvergr mage's spell</param>
		/// <param name="setup">Set to how its shots fly</param>
		/// <param name="loosing">The arrow or bolt it's loosing, already out of its pack, or null for the one it would
		/// shoot next</param>
		/// <returns>False when it has nothing to shoot</returns>
		private bool ReadShot(ItemDrop.ItemData weapon, out ShotSetup setup, ItemDrop.ItemData loosing = null)
		{
			setup = new ShotSetup();
			Attack attack = weapon.m_shared.m_attack;
			bool casts = (VikingItems.IsAttackStaff(weapon) || string.IsNullOrEmpty(weapon.m_shared.m_ammoType));
			ItemDrop.ItemData ammo = (casts ? null : (loosing ?? humanoid.GetAmmoItem()));
			if (!casts && loosing == null && (ammo == null || !humanoid.GetInventory().ContainsItem(ammo) || ammo.m_shared.m_ammoType != weapon.m_shared.m_ammoType))
			{
				ammo = humanoid.GetInventory().GetAmmoItem(weapon.m_shared.m_ammoType);
			}
			if (attack == null || (ammo == null && !casts))
			{
				return(false);
			}
			GameObject arrow = attack.m_attackProjectile;
			float speed = attack.m_projectileVel;
			float speedMin = attack.m_projectileVelMin;
			float spread = attack.m_projectileAccuracy;
			float spreadMin = attack.m_projectileAccuracyMin;
			AnimationCurve draw = attack.m_drawVelocityCurve;
			Attack ammoAttack = ((ammo != null) ? ammo.m_shared.m_attack : null);
			if (ammoAttack != null && ammoAttack.m_attackProjectile != null)
			{
				arrow = ammoAttack.m_attackProjectile;
				speed += ammoAttack.m_projectileVel;
				speedMin += ammoAttack.m_projectileVelMin;
				spread += ammoAttack.m_projectileAccuracy;
				spreadMin += ammoAttack.m_projectileAccuracyMin;
				draw = ammoAttack.m_drawVelocityCurve;
			}
			Projectile projectile = ((arrow != null) ? arrow.GetComponent<Projectile>() : null);
			if (projectile == null)
			{
				return(false);
			}
			if (attack.m_bowDraw)
			{
				speed = Mathf.Lerp(speedMin, speed, ((draw != null) ? draw.Evaluate(1f) : 1f));
			}
			else
			{
				if (attack.m_skillAccuracy)
				{
					spread = Mathf.Lerp(spreadMin, spread, humanoid.GetSkillFactor(weapon.m_shared.m_skillType));
				}
				if (attack.m_randomVelocity)
				{
					speed = (speedMin + speed) * 0.5f;
				}
			}
			Transform origin = transform;
			if (attack.m_attackOriginJoint.Length > 0)
			{
				Transform joint = Utils.FindChild(humanoid.GetVisual().transform, attack.m_attackOriginJoint);
				if (joint != null)
				{
					origin = joint;
				}
			}
			setup.Speed = speed;
			setup.Gravity = projectile.m_gravity;
			setup.Drag = projectile.m_drag;
			setup.Radius = projectile.m_rayRadius;
			setup.Life = ((projectile.m_ttl > 0f) ? projectile.m_ttl : ShotRules.MaxSteps * ShotRules.StepTime);
			setup.Spread = Mathf.Abs(spread);
			setup.LaunchAngle = attack.m_launchAngle;
			setup.Lift = origin.position.y - transform.position.y + attack.m_attackHeight;
			setup.Ahead = attack.m_attackRange;
			setup.Side = attack.m_attackOffset;
			setup.Burst = projectile.m_aoe;
			// Training on a dummy, its casts leave every piece whole
			setup.Spares = (VikingItems.IsAttackStaff(weapon) && viking != null && viking.IsMage() && !VillageTraining.SparesPieces(humanoid));
			bool bomblets = (projectile.m_spawnOnHit != null && projectile.m_spawnOnHit.GetComponent<Projectile>() != null);
			setup.Reach = (bomblets ? BombletReach : projectile.m_aoe);
			setup.Damage = weapon.GetDamage();
			if (ammo != null)
			{
				setup.Damage.Add(ammo.GetDamage());
			}
			return(true);
		}

		/// <summary>
		/// Works out where the viking's shot at an enemy would be loosed from, facing the enemy
		/// </summary>
		/// <param name="feet">Where the viking would stand</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How its shots fly</param>
		/// <returns>The point</returns>
		private Vector3 ShotStart(Vector3 feet, Character target, ShotSetup setup)
		{
			return(ShotStart(feet, target.GetCenterPoint(), setup));
		}

		/// <summary>
		/// Works out where the viking's shot at a point would be loosed from, facing the point
		/// </summary>
		/// <param name="feet">Where the viking would stand</param>
		/// <param name="at">The point</param>
		/// <param name="setup">How its shots fly</param>
		/// <returns>Where it's loosed from</returns>
		private Vector3 ShotStart(Vector3 feet, Vector3 at, ShotSetup setup)
		{
			Vector3 forward = at - feet;
			forward.y = 0f;
			forward = ((forward.sqrMagnitude < 0.0001f) ? transform.forward : forward.normalized);
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			return(feet + Vector3.up * setup.Lift + forward * setup.Ahead + right * setup.Side);
		}

		/// <summary>
		/// Works out the chance of the viking's shot hitting an enemy from where it would stand - facing the enemy and
		/// aiming at its middle, the way its AI aims (see Attack.GetProjectileSpawnPoint), or ahead of a moving one when it
		/// aims its next arrow so (see LeadOn), or at its weak spot when it picks one (see PicksWeakSpot) - by the share of
		/// the arrows tried across the bow's spread that would hit it (see TryArrows). When too few would, it aims higher
		/// if that's worth shooting (see PicksHigher). It takes the enemy to be where it aims, so one who doesn't aim ahead
		/// shoots at a moving enemy all the same. A mage's cast that would hit a worn piece of the village has no chance
		/// unless it fights for its life (see FightsForLife), with what it would do to the pieces left in castHarm
		/// </summary>
		/// <param name="feet">Where the viking would stand</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How its shots fly</param>
		/// <param name="straightFirst">True to give up on each aim as soon as the arrow loosed right where it's aimed misses
		/// and leave out its weak spots, for trying spots quickly</param>
		/// <returns>The chance, from 0 to 1</returns>
		private float ShotChance(Vector3 feet, Character target, ShotSetup setup, bool straightFirst)
		{
			castHarm = CastHarm.None;
			Vector3 start = ShotStart(feet, target, setup);
			Vector3 toward = target.GetCenterPoint() - start;
			if (toward.sqrMagnitude < 0.0001f)
			{
				return(1f);
			}
			Vector3 lead = LeadOn(start, target, setup.Speed);
			float chance = TryArrows(start, toward + lead, setup, target, lead, straightFirst, out float damage, out WeakSpot _);
			if (!straightFirst && PicksWeakSpot(start, target, setup, lead, damage, out Vector3 _, out float spotChance))
			{
				chance = spotChance;
			}
			if (!CastRules.MayCast(castHarm, FightsForLife(target)))
			{
				chance = 0f;
			}
			if (!ShotRules.WorthShooting(chance) && PicksHigher(start, target, setup, lead, straightFirst, out Vector3 _, out float higherChance))
			{
				chance = higherChance;
			}
			return(chance);
		}

		/// <summary>
		/// Finds where above an enemy's middle the archer aims when its middle is hidden, like behind a wall or the edge of
		/// the floor it stands on - the lowest of ShotRules.HigherAims with a shot worth taking. A mage leaves out any
		/// where its cast would hit a worn piece of the village, unless it fights for its life (see FightsForLife)
		/// </summary>
		/// <remarks>
		/// It leaves what the shot it picks would do to the village's pieces in castHarm, or with none, what was there
		/// </remarks>
		/// <param name="start">Where the arrow is loosed from</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <param name="lead">How far ahead of the enemy it aims</param>
		/// <param name="straightFirst">True to give up on each aim as soon as the arrow loosed right where it's aimed
		/// misses</param>
		/// <param name="toward">Set to the way to aim, from where the arrow is loosed</param>
		/// <param name="chance">Set to the chance of hitting the enemy, from 0 to 1</param>
		/// <returns>True when it aims at one</returns>
		private bool PicksHigher(Vector3 start, Character target, ShotSetup setup, Vector3 lead, bool straightFirst, out Vector3 toward, out float chance)
		{
			CastHarm harm = castHarm;
			bool forLife = FightsForLife(target);
			Vector3 middle = target.GetCenterPoint();
			float toTop = target.GetCollider().bounds.extents.y;
			foreach (float share in ShotRules.HigherAims)
			{
				toward = WayToPoint(start, middle + Vector3.up * (toTop * share) + lead, setup);
				chance = TryArrows(start, toward, setup, target, lead, straightFirst, out float _, out WeakSpot _);
				if (ShotRules.WorthShooting(chance) && CastRules.MayCast(castHarm, forLife))
				{
					return(true);
				}
			}
			castHarm = harm;
			toward = Vector3.zero;
			chance = 0f;
			return(false);
		}

		/// <summary>
		/// Works out which way to aim a shot being loosed at an enemy whose middle is hidden, when it's better aimed higher
		/// (see PicksHigher)
		/// </summary>
		/// <param name="attack">The shot</param>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="target">The enemy</param>
		/// <param name="lead">How far ahead of the enemy it's aimed</param>
		/// <param name="aim">Set to the way to aim, no farther round than behind the viking's shoulder, as the game aims a
		/// creature's shot (see Attack.GetProjectileSpawnPoint)</param>
		/// <returns>True when it's aimed higher</returns>
		private bool AimsShotHigher(Attack attack, Vector3 start, Character target, Vector3 lead, out Vector3 aim)
		{
			aim = Vector3.zero;
			if (!ReadShot(attack.m_weapon, out ShotSetup setup, attack.m_ammoItem))
			{
				return(false);
			}
			float chance = TryArrows(start, target.GetCenterPoint() + lead - start, setup, target, lead, false, out float _, out WeakSpot _);
			if (ShotRules.WorthShooting(chance) && CastRules.MayCast(castHarm, FightsForLife(target)))
			{
				return(false);
			}
			if (!PicksHigher(start, target, setup, lead, false, out Vector3 toward, out float _))
			{
				return(false);
			}
			aim = Vector3.RotateTowards(transform.forward, toward.normalized, Mathf.PI / 2f, 1f);
			return(true);
		}

		/// <summary>
		/// Works out which way to aim a shot for it to come down on a point
		/// </summary>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="point">The point</param>
		/// <param name="setup">How it flies</param>
		/// <returns>The way to aim</returns>
		private static Vector3 WayToPoint(Vector3 start, Vector3 point, ShotSetup setup)
		{
			Vector3 way = point - start;
			way += Vector3.up * ShotRules.Drop(way.magnitude, setup.Speed, setup.Gravity);
			// The game tips the shot up by its launch angle after it's aimed
			return(ShotRules.Launch(way, -setup.LaunchAngle));
		}

		/// <summary>
		/// Tries the arrows of a shot across the bow's spread (see ShotRules.Tries), noting in castHarm what a mage's would
		/// do to the village's pieces
		/// </summary>
		/// <param name="start">Where they're loosed from</param>
		/// <param name="toward">The way the viking aims</param>
		/// <param name="setup">How they fly</param>
		/// <param name="target">The enemy</param>
		/// <param name="lead">How far from where the enemy is now to take it to be, when it's aimed ahead of</param>
		/// <param name="straightFirst">True to give up as soon as the arrow loosed straight where it aims misses</param>
		/// <param name="damage">Set to what an arrow deals the enemy on average, misses included, when the enemy has weak
		/// spots to weigh it for</param>
		/// <param name="straightOn">Set to the weak spot the arrow loosed straight where it aims lands on, or null</param>
		/// <returns>The chance of an arrow hitting the enemy, from 0 to 1</returns>
		private float TryArrows(Vector3 start, Vector3 toward, ShotSetup setup, Character target, Vector3 lead, bool straightFirst, out float damage, out WeakSpot straightOn)
		{
			damage = 0f;
			straightOn = null;
			castHarm = CastHarm.None;
			bool weighsDamage = HasWeakSpots(target);
			Vector3 aim = ShotRules.Launch(toward.normalized, setup.LaunchAngle);
			List<Vector3> tries = ShotRules.Tries(aim, setup.Spread);
			int hits = 0;
			for (int i = 0; i < tries.Count; i++)
			{
				if (ArrowHits(start, tries[i], setup, target, lead, out WeakSpot spot))
				{
					hits++;
					if (weighsDamage)
					{
						damage += VikingCore.DamageThrough(setup.Damage, target.GetDamageModifiers(spot)) / tries.Count;
					}
					if (i == 0)
					{
						straightOn = spot;
					}
				}
				else if (i == 0 && straightFirst)
				{
					return(0f);
				}
			}
			return(ShotRules.Chance(hits, tries.Count));
		}

		/// <summary>
		/// Flies an arrow at an enemy where it stands, and checks whether the first thing it hits is the enemy
		/// </summary>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="direction">Which way it's loosed, of unit length</param>
		/// <param name="setup">How it flies</param>
		/// <param name="target">The enemy</param>
		/// <returns>True when it hits the enemy</returns>
		private bool ArrowHits(Vector3 start, Vector3 direction, ShotSetup setup, Character target)
		{
			return(ArrowHits(start, direction, setup, target, Vector3.zero, out WeakSpot _));
		}

		/// <summary>
		/// Flies an arrow through the world step by step, the way the game does (see ShotRules.Step), and checks whether
		/// the first thing it hits is the enemy. Like the game's arrows, it passes through the viking and anyone who
		/// isn't its enemy, and stops at anything else - a wall, the ground, a tree, a rock or another enemy - and it
		/// misses once it has flown past the enemy or its time is up. A mage's is flown on past the enemy, to note what it
		/// would hit there (see NoteStruck)
		/// </summary>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="direction">Which way it's loosed, of unit length</param>
		/// <param name="setup">How it flies</param>
		/// <param name="target">The enemy, or null for a mage's cast at a point, flown only to note what it would
		/// hit</param>
		/// <param name="lead">How far from where the enemy is now to take it to be, when it's aimed ahead of</param>
		/// <param name="weakSpot">Set to the enemy's weak spot it hits, or that its burst counts as hit (see BurstPart), or
		/// null</param>
		/// <returns>True when it hits the enemy</returns>
		private bool ArrowHits(Vector3 start, Vector3 direction, ShotSetup setup, Character target, Vector3 lead, out WeakSpot weakSpot)
		{
			weakSpot = null;
			int layers = ShotMask();
			Vector3 position = start;
			Vector3 velocity = direction * setup.Speed;
			bool past = (target == null);
			Collider moved = ((!past && lead != Vector3.zero) ? target.GetCollider() : null);
			float toTarget = (past ? 0f : Utils.DistanceXZ(start, target.GetCenterPoint() + ((moved != null) ? lead : Vector3.zero)));
			float radius = (past ? 0f : target.GetRadius());
			int steps = Mathf.Min(ShotRules.MaxSteps, Mathf.CeilToInt(setup.Life / ShotRules.StepTime));
			for (int step = 0; step < steps; step++)
			{
				Vector3 from = position;
				ShotRules.Step(ref position, ref velocity, setup.Gravity, setup.Drag, ShotRules.StepTime);
				Vector3 segment = position - from;
				float length = segment.magnitude;
				if (length > 0.0001f)
				{
					Vector3 way = segment / length;
					int count = ((setup.Radius > 0f) ? Physics.SphereCastNonAlloc(from, setup.Radius, way, shotHits, length, layers) : Physics.RaycastNonAlloc(from, way, shotHits, length, layers));
					bool struck = false;
					bool hitTarget = false;
					Collider struckPart = null;
					Vector3 struckAt = from;
					float nearest = float.MaxValue;
					for (int i = 0; i < count; i++)
					{
						Collider collider = shotHits[i].collider;
						if (collider == null || shotHits[i].distance >= nearest)
						{
							continue;
						}
						GameObject hit = Projectile.FindHitObject(collider);
						Character character = ((hit != null) ? hit.GetComponent<Character>() : null);
						if (character != null && character != target && (character == humanoid || !BaseAI.IsEnemy(humanoid, character)))
						{
							continue;
						}
						if (character == target && moved != null)
						{
							continue;
						}
						struck = true;
						nearest = shotHits[i].distance;
						hitTarget = (character == target);
						struckPart = collider;
						// A cast that starts inside what it hits is given no point
						struckAt = ((nearest > 0f) ? shotHits[i].point : from);
					}
					if (moved != null)
					{
						// Flying the arrow that much behind its way finds the enemy where it will be, by where its body is now
						Ray behind = new Ray(from - lead, way);
						if (moved.Raycast(behind, out RaycastHit met, length) && met.distance < nearest)
						{
							struck = true;
							hitTarget = true;
							nearest = met.distance;
							struckPart = moved;
							struckAt = met.point;
						}
						if (HasWeakSpots(target))
						{
							foreach (WeakSpot spot in target.m_weakSpots)
							{
								if (CanBeHit(spot) && spot.m_collider.Raycast(behind, out RaycastHit metSpot, length) && metSpot.distance < nearest)
								{
									struck = true;
									hitTarget = true;
									nearest = metSpot.distance;
									struckPart = spot.m_collider;
									struckAt = metSpot.point;
								}
							}
						}
					}
					if (struck)
					{
						if (setup.Spares)
						{
							NoteStruck(((hitTarget && moved != null) ? struckAt + lead : struckAt), struckPart, setup.Reach, setup.Damage);
						}
						if (past)
						{
							return(false);
						}
						if (hitTarget && HasWeakSpots(target))
						{
							weakSpot = WeakSpotOf(target, ((setup.Burst > 0f) ? BurstPart(target, struckAt, setup.Burst) : struckPart));
						}
						return(hitTarget);
					}
				}
				past = (past || ShotRules.FlownPast(Utils.DistanceXZ(start, position), toTarget, radius));
				if (past && !setup.Spares)
				{
					return(false);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the nearest spot the archer can get to with a clear shot at an enemy - of those it tries around it (see
		/// ShotRules.Spots), on ground it walks on, out of deep water and in bowshot, no nearer the enemy than ShotNearest,
		/// or than the archer already is from a monster it's keeping away from (see Kites), unless that monster is shut
		/// away from the spot (see ShutAway). One hanging back badly hurt keeps away from any enemy, and to the village's
		/// core. Livestock in a pen is shot from a spot in the pen with it. For an enemy up high with no way to it (see
		/// UpOutOfReach), it tries spots farther out around the enemy instead (see ShotRules.SpotsAround), and only takes
		/// one it would see the enemy from
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>True when it found one</returns>
		private bool FindShotSpot(Character target, ShotSetup setup, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			bool hangsBack = (target == hurtShot);
			bool keepsClear = (hangsBack || Kites(target));
			float standing = Utils.DistanceXZ(target.transform.position, transform.position);
			// Only a monster in a pen can be shut away from a spot, so the paths are looked at for no other
			bool penned = (keepsClear && Village.Penned(target.transform.position));
			bool staysInPen = (Slaughtering(target) && Village.Penned(target.transform.position));
			float minRange = ShotNearest(target, setup);
			if (keepsClear && !penned)
			{
				minRange = Mathf.Max(minRange, standing);
			}
			float maxRange = target.GetRadius() + VikingCore.RangedAttackRange * ShotRules.SpotRangeShare;
			Vector3 at = target.transform.position;
			bool upHigh = UpOutOfReach(target);
			List<Vector3> spots = (upHigh ? ShotRules.SpotsAround(transform.position, at, minRange, CityWallSpots.ReachAcross(maxRange, at.y - transform.position.y)) : ShotRules.Spots(transform.position, at, minRange, maxRange));
			foreach (Vector3 each in spots)
			{
				Vector3 tried = each;
				// These lie far enough off for the ground to be well above or below the archer
				if (upHigh && ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(each, out float height))
				{
					tried.y = height;
				}
				if (!Pathfinding.instance.FindValidPoint(out Vector3 ground, tried, ShotSpotSnap, ai.m_pathAgentType))
				{
					continue;
				}
				if (upHigh && (Vector3.Distance(ground, at) - target.GetRadius() > VikingCore.RangedAttackRange || !SeesFrom(ground, target)))
				{
					continue;
				}
				if (Floating.GetLiquidLevel(ground) - ground.y > ShotSpotWaterDepth)
				{
					continue;
				}
				// Out of the village's core, one hanging back would run home rather than shoot (see WeighFight)
				if (hangsBack && !AtHome(ground))
				{
					continue;
				}
				if (!ShotRules.WorthShooting(ShotChance(ground, target, setup, true)) || !ai.HavePath(ground))
				{
					continue;
				}
				// A spot just outside a pen can count as fenced in too, so a piece between them means it's outside
				if (staysInPen && (!Village.FencedIn(ground) || PieceAcross(ground, target.transform.position)))
				{
					continue;
				}
				float nearness = Utils.DistanceXZ(target.transform.position, ground);
				if (keepsClear && !ShotRules.SpotKeepsClear(nearness, standing, (nearness < standing && ShutAway(target, ground))))
				{
					continue;
				}
				spot = ground;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// How often an archer looks again whether the monster it keeps clear of is shut away from where it stands (see
		/// ShutAwayFromHere), in seconds
		/// </summary>
		private const float ShutAwayCheckInterval = 2f;

		/// <summary>
		/// The monster the archer last looked at being shut away from where it stands, when it looks again, in Time.time
		/// seconds, and whether it was
		/// </summary>
		private Character shutAwayMonster;
		private float nextShutAwayCheck;
		private bool shutAwayHere;

		/// <summary>
		/// Checks whether a monster is shut away from a spot - standing in a pen (see Village.Penned) with no whole path
		/// from it to the spot - so a viking there is out of its way however near it stands, like one by the pen's gate
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>True when it is</returns>
		private static bool ShutAway(Character monster, Vector3 spot)
		{
			BaseAI monsterAI = ((monster != null) ? monster.GetBaseAI() : null);
			if (monsterAI == null || Pathfinding.instance == null || !Village.Penned(monster.transform.position))
			{
				return(false);
			}
			return(!Pathfinding.instance.HavePath(monster.transform.position, spot, monsterAI.m_pathAgentType));
		}

		/// <summary>
		/// Checks whether a monster is shut away from where the viking stands (see ShutAway), looked at again every
		/// ShutAwayCheckInterval seconds
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool ShutAwayFromHere(Character monster)
		{
			if (monster != shutAwayMonster || Time.time >= nextShutAwayCheck)
			{
				shutAwayMonster = monster;
				nextShutAwayCheck = Time.time + ShutAwayCheckInterval;
				shutAwayHere = ShutAway(monster, transform.position);
			}
			return(shutAwayHere);
		}

		/// <summary>
		/// Gets the nearest an archer goes to an enemy for a clear shot, from its middle - ShotRules.SpotMinRange past its
		/// size, or RootKeepAway past a root's, out of its reach, or for livestock it slaughters, only as far as its arrow
		/// needs (see ShotRules.NearestToLivestock)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <returns>The distance, in meters</returns>
		private float ShotNearest(Character target, ShotSetup setup)
		{
			if (Slaughtering(target))
			{
				return(ShotRules.NearestToLivestock(target.GetRadius(), setup.Ahead));
			}
			return(target.GetRadius() + (MonsterThreat.IsRoot(target) ? RootKeepAway : ShotRules.SpotMinRange));
		}

		/// <summary>
		/// Writes what the archer does about a shot at an enemy when it changes - holding its fire and moving for a clear
		/// shot, closing in, holding where it stands while it keeps clear of a monster (see Kites), drawing its melee
		/// weapon, or shooting again -
		/// with the chance its shot from where it stands had of hitting, counted by what it did
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="action">What it does</param>
		private void LogShot(Character target, string action)
		{
			if (!(TestLog.On || Player.m_debugMode) || (target == logShotTarget && action == logShotAction))
			{
				return;
			}
			logShotTarget = target;
			logShotAction = action;
			Plugin.Log.LogInfo("Shot: " + LogName() + " weighs a shot at " + TestLog.Name(target) + " - " + (shotChance * 100f).ToString("F0") + "% of its arrows would hit from where it stands - so it " + action + " - " + LogDoing());
			string counted = (action.StartsWith("moves to") ? "moved for a clear shot" : action);
			TestLog.Count("Blocked shots, by what the archer did", counted);
		}

		/// <summary>
		/// Whether the archer's shots at an enemy are being tallied for the log (see LogShotTally), the enemy, named as it
		/// stood when the tally began, how often the archer weighed a shot at it and found it clear, the arrows it loosed
		/// at it, how many hit it, and what the rest struck first, by name
		/// </summary>
		private bool tallying;
		private Character tallyTarget;
		private string tallyName;
		private int tallyWeighed;
		private int tallyClear;
		private int tallyLoosed;
		private int tallyHit;
		private readonly Dictionary<string, int> tallyStruck = new Dictionary<string, int>();

		/// <summary>
		/// The arrows that have left the archer's bow at the enemy it tallies its shots at, so one still flying when a
		/// tally ends isn't counted in the next enemy's
		/// </summary>
		private readonly HashSet<Projectile> tallyArrows = new HashSet<Projectile>();

		/// <summary>
		/// How each of those arrows loosed at a moving enemy was aimed (see leadAim)
		/// </summary>
		private readonly Dictionary<Projectile, string> tallyAims = new Dictionary<Projectile, string>();

		/// <summary>
		/// Which of those arrows were aimed at the enemy's weak spot (see weakSpotAim)
		/// </summary>
		private readonly HashSet<Projectile> tallyWeakSpotAims = new HashSet<Projectile>();

		/// <summary>
		/// Which of those arrows were aimed above the enemy's middle, since it was hidden (see higherAim)
		/// </summary>
		private readonly HashSet<Projectile> tallyHigherAims = new HashSet<Projectile>();

		/// <summary>
		/// Whether the last attack the archer started was a practice shot at a training dummy (see SparringWithBow). Its
		/// arrow can leave the bow after the training has ended, like when an alarm breaks it off
		/// </summary>
		private bool practiceShot;

		/// <summary>
		/// The bird the last attack the archer started was a shot at, or null when it was at anything else, and the arrows
		/// it has in the air at birds, each with the bird it was loosed at, for the log (see NoteBirdShot)
		/// </summary>
		private GameObject birdShot;
		private readonly Dictionary<Projectile, GameObject> birdArrows = new Dictionary<Projectile, GameObject>();

		/// <summary>
		/// Notes a weighing of the archer's shot at an enemy for the log, writing the last enemy's tally and starting
		/// another when it's a different one (see LogShotTally)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="clear">Whether enough of its arrows would hit (see ShotRules.WorthShooting)</param>
		private void TallyWeighing(Character target, bool clear)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			if (!tallying || target != tallyTarget)
			{
				LogShotTally();
				tallying = true;
				tallyTarget = target;
				tallyName = TestLog.Name(target);
			}
			tallyWeighed++;
			if (clear)
			{
				tallyClear++;
			}
		}

		/// <summary>
		/// Notes an arrow the archer loosed at the enemy whose shots it tallies (see TallyWeighing), leaving out a practice
		/// shot at a training dummy
		/// </summary>
		/// <param name="target">What its attack was at</param>
		private void NoteArrowLoosed(Character target)
		{
			practiceShot = SparringWithBow();
			birdShot = null;
			if (practiceShot || !tallying || target == null || target != tallyTarget || !VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				return;
			}
			tallyLoosed++;
		}

		/// <summary>
		/// Notes that the attack the archer just started is a shot at a bird, for counting what its arrow strikes. Called
		/// once the attack has started, since every attack starting forgets the bird before it (see NoteArrowLoosed)
		/// </summary>
		/// <param name="bird">The bird</param>
		private void NoteBirdShot(GameObject bird)
		{
			birdShot = bird;
		}

		/// <summary>
		/// Notes an arrow leaving the archer's bow, when it's one it loosed at a bird (see NoteBirdShot), or one of those it
		/// loosed at the enemy whose shots it tallies (see NoteArrowLoosed) and it's still after that enemy
		/// </summary>
		/// <param name="arrow">The arrow</param>
		public void NoteArrowFlying(Projectile arrow)
		{
			if (birdShot != null)
			{
				birdArrows[arrow] = birdShot;
				birdShot = null;
				TestLog.Count("Arrows at birds, by what they struck", "loosed");
				return;
			}
			if (practiceShot || !tallying || tallyArrows.Count >= tallyLoosed || tallyTarget == null || ai == null || ai.m_targetCreature != tallyTarget)
			{
				return;
			}
			tallyArrows.Add(arrow);
			if (leadAim != null)
			{
				tallyAims[arrow] = leadAim;
				TestLog.Count("Arrows at moving enemies, by skill and aim", leadAim + " - loosed");
			}
			if (weakSpotAim)
			{
				tallyWeakSpotAims.Add(arrow);
				TestLog.Count("Arrows aimed at a weak spot", "loosed");
			}
			if (higherAim)
			{
				tallyHigherAims.Add(arrow);
				TestLog.Count("Arrows aimed at the chest or head, the middle hidden", "loosed");
			}
		}

		/// <summary>
		/// Notes where an arrow the archer loosed at the enemy whose shots it tallies (see NoteArrowFlying) landed - in the
		/// enemy, or on what it struck first - counted by which, whatever the archer has gone after or drawn since. One
		/// loosed at a bird (see NoteBirdShot) is counted the same way, apart from those
		/// </summary>
		/// <param name="arrow">The arrow</param>
		/// <param name="collider">The collider that stopped the arrow, or null</param>
		public void NoteArrowLanded(Projectile arrow, Collider collider)
		{
			bool atBird = birdArrows.TryGetValue(arrow, out GameObject bird);
			if (!atBird && !tallyArrows.Contains(arrow))
			{
				return;
			}
			GameObject hit = ((collider != null) ? Projectile.FindHitObject(collider) : null);
			if (atBird)
			{
				birdArrows.Remove(arrow);
				bool struckBird = (hit != null && hit == bird);
				TestLog.Count("Arrows at birds, by what they struck", (struckBird ? "hit it" : "struck " + ((hit != null) ? Utils.GetPrefabName(hit) : "water")));
				return;
			}
			Character struck = ((hit != null) ? hit.GetComponent<Character>() : null);
			if (struck != null && struck == tallyTarget)
			{
				tallyHit++;
				if (tallyAims.TryGetValue(arrow, out string aimed))
				{
					TestLog.Count("Arrows at moving enemies, by skill and aim", aimed + " - hit it");
				}
				if (tallyWeakSpotAims.Contains(arrow))
				{
					TestLog.Count("Arrows aimed at a weak spot", ((WeakSpotOf(struck, collider) != null) ? "hit it" : "hit the enemy elsewhere"));
				}
				if (tallyHigherAims.Contains(arrow))
				{
					TestLog.Count("Arrows aimed at the chest or head, the middle hidden", "hit it");
				}
				TestLog.Count("Arrows at an enemy weighed a shot at", "hit it");
				return;
			}
			string name = ((hit != null) ? Utils.GetPrefabName(hit) : "water");
			tallyStruck[name] = (tallyStruck.TryGetValue(name, out int before) ? before : 0) + 1;
			TestLog.Count("Arrows at an enemy weighed a shot at", "struck " + name);
		}

		/// <summary>
		/// Writes the tally of the archer's shots at an enemy (see TallyWeighing) when any weighing found its shot blocked
		/// - how often it weighed a shot and found it clear, the arrows it loosed, how many hit and what the rest struck
		/// first - and ends the tally
		/// </summary>
		private void LogShotTally()
		{
			if (!tallying)
			{
				return;
			}
			tallying = false;
			if (tallyClear < tallyWeighed && (TestLog.On || Player.m_debugMode))
			{
				List<string> struck = new List<string>();
				int landed = tallyHit;
				foreach (KeyValuePair<string, int> each in tallyStruck)
				{
					struck.Add(each.Key + " " + each.Value);
					landed += each.Value;
				}
				int flown = Mathf.Max(0, tallyLoosed - landed);
				Plugin.Log.LogInfo("Shots: " + LogName() + " weighed " + tallyWeighed + " shots at " + tallyName + ", " + tallyClear + " of them clear - it loosed " + tallyLoosed + " arrows, " + tallyHit + " of them hit it" + ((struck.Count > 0) ? ", struck first: " + string.Join(", ", struck) : "") + ((flown > 0) ? ", " + flown + " flew past or hadn't landed" : ""));
			}
			tallyTarget = null;
			tallyName = null;
			tallyWeighed = 0;
			tallyClear = 0;
			tallyLoosed = 0;
			tallyHit = 0;
			tallyStruck.Clear();
			tallyArrows.Clear();
			tallyAims.Clear();
			tallyWeakSpotAims.Clear();
			tallyHigherAims.Clear();
		}

		/// <summary>
		/// Writes the tally of the archer's shots at an enemy (see LogShotTally) once it's no longer after it, or the
		/// enemy is dead or gone
		/// </summary>
		private void LogShotTallyCheck()
		{
			if (tallying && (tallyTarget == null || tallyTarget.IsDead() || ai == null || ai.m_targetCreature != tallyTarget))
			{
				LogShotTally();
			}
		}
	}
}
