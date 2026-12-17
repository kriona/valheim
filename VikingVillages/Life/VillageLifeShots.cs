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
		/// Weighs the archer's shot at the enemy it fights before its AI looses one - while its bow is in its hands and the
		/// enemy is in bowshot, every ShotCheckInterval seconds - and lets the AI shoot when it's worth it (see
		/// ShotRules.WorthShooting). When it isn't, it holds its fire and moves to the nearest spot with a clear shot it can
		/// get to (see FindShotSpot), or with none, closes in through the paths (see ShotNearest), holding still facing the
		/// enemy once it's there, when it can't get any nearer, or when it's a monster it keeps away from (see Kites)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it holds its fire, so the AI's own update is skipped</returns>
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
				return(false);
			}
			shotBlocked = true;
			if (!hasShotSpot && Time.time >= nextShotSpotSearch)
			{
				nextShotSpotSearch = Time.time + ShotSpotSearchInterval;
				hasShotSpot = FindShotSpot(target, setup, out shotSpot);
				shotNoSpot = !hasShotSpot;
				// One keeping clear of the monster holds where it stands rather than closing in
				string noSpot = (Kites(target) ? "finds no spot with a clear shot, so it holds its fire where it stands" : "finds no spot with a clear shot, so it closes in");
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
			mover = "closing in for a clear shot at " + target.GetHoverName();
			if (Kites(target) || Go(dt, target.transform.position, ShotNearest(target), true) || moveFailed)
			{
				moveFailed = false;
				mover = "holding its fire at " + target.GetHoverName();
				ai.StopMoving();
				ai.LookAt(target.GetCenterPoint());
			}
			return(true);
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
		/// Reads how the viking's shots with a bow fly, the way the game looses them (see Attack.FireProjectileBurst) -
		/// with the ammo it would shoot, drawn fully (see VikingDrawPatch)
		/// </summary>
		/// <param name="weapon">The bow or crossbow</param>
		/// <param name="setup">Set to how its shots fly</param>
		/// <returns>False when it has nothing to shoot</returns>
		private bool ReadShot(ItemDrop.ItemData weapon, out ShotSetup setup)
		{
			setup = new ShotSetup();
			Attack attack = weapon.m_shared.m_attack;
			ItemDrop.ItemData ammo = humanoid.GetAmmoItem();
			if (ammo == null || !humanoid.GetInventory().ContainsItem(ammo) || ammo.m_shared.m_ammoType != weapon.m_shared.m_ammoType)
			{
				ammo = humanoid.GetInventory().GetAmmoItem(weapon.m_shared.m_ammoType);
			}
			if (attack == null || ammo == null)
			{
				return(false);
			}
			GameObject arrow = attack.m_attackProjectile;
			float speed = attack.m_projectileVel;
			float speedMin = attack.m_projectileVelMin;
			float spread = attack.m_projectileAccuracy;
			float spreadMin = attack.m_projectileAccuracyMin;
			AnimationCurve draw = attack.m_drawVelocityCurve;
			Attack ammoAttack = ammo.m_shared.m_attack;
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
			return(true);
		}

		/// <summary>
		/// Works out the chance of the viking's shot hitting an enemy from where it would stand - facing the enemy and
		/// aiming at its middle, the way its AI aims (see Attack.GetProjectileSpawnPoint) - by the share of the arrows
		/// tried across the bow's spread (see ShotRules.Tries) that would hit it
		/// </summary>
		/// <param name="feet">Where the viking would stand</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How its shots fly</param>
		/// <param name="straightFirst">True to give up as soon as the arrow loosed straight where it aims misses, for
		/// trying spots quickly</param>
		/// <returns>The chance, from 0 to 1</returns>
		private float ShotChance(Vector3 feet, Character target, ShotSetup setup, bool straightFirst)
		{
			Vector3 center = target.GetCenterPoint();
			Vector3 forward = center - feet;
			forward.y = 0f;
			forward = ((forward.sqrMagnitude < 0.0001f) ? transform.forward : forward.normalized);
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Vector3 start = feet + Vector3.up * setup.Lift + forward * setup.Ahead + right * setup.Side;
			Vector3 toward = center - start;
			if (toward.sqrMagnitude < 0.0001f)
			{
				return(1f);
			}
			Vector3 aim = ShotRules.Launch(toward.normalized, setup.LaunchAngle);
			List<Vector3> tries = ShotRules.Tries(aim, setup.Spread);
			int hits = 0;
			for (int i = 0; i < tries.Count; i++)
			{
				if (ArrowHits(start, tries[i], setup, target))
				{
					hits++;
				}
				else if (i == 0 && straightFirst)
				{
					return(0f);
				}
			}
			return(ShotRules.Chance(hits, tries.Count));
		}

		/// <summary>
		/// Flies an arrow through the world step by step, the way the game does (see ShotRules.Step), and checks whether
		/// the first thing it hits is the enemy. Like the game's arrows, it passes through the viking and anyone who
		/// isn't its enemy, and stops at anything else - a wall, the ground, a tree, a rock or another enemy - and it
		/// misses once it has flown past the enemy or its time is up
		/// </summary>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="direction">Which way it's loosed, of unit length</param>
		/// <param name="setup">How it flies</param>
		/// <param name="target">The enemy</param>
		/// <returns>True when it hits the enemy</returns>
		private bool ArrowHits(Vector3 start, Vector3 direction, ShotSetup setup, Character target)
		{
			if (shotMask == 0)
			{
				shotMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");
			}
			Vector3 position = start;
			Vector3 velocity = direction * setup.Speed;
			float toTarget = Utils.DistanceXZ(start, target.GetCenterPoint());
			float radius = target.GetRadius();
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
					int count = ((setup.Radius > 0f) ? Physics.SphereCastNonAlloc(from, setup.Radius, way, shotHits, length, shotMask) : Physics.RaycastNonAlloc(from, way, shotHits, length, shotMask));
					bool struck = false;
					bool hitTarget = false;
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
						struck = true;
						nearest = shotHits[i].distance;
						hitTarget = (character == target);
					}
					if (struck)
					{
						return(hitTarget);
					}
				}
				if (ShotRules.FlownPast(Utils.DistanceXZ(start, position), toTarget, radius))
				{
					return(false);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the nearest spot the archer can get to with a clear shot at an enemy - of those it tries around it (see
		/// ShotRules.Spots), on ground it walks on, out of deep water and in bowshot, no nearer the enemy than
		/// ShotRules.SpotMinRange past its size, than RootKeepAway from a root, or than the archer already is from a
		/// monster it's keeping away from (see Kites)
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
			float minRange = ShotNearest(target);
			if (Kites(target))
			{
				minRange = Mathf.Max(minRange, Utils.DistanceXZ(target.transform.position, transform.position));
			}
			float maxRange = target.GetRadius() + VikingCore.RangedAttackRange * ShotRules.SpotRangeShare;
			foreach (Vector3 tried in ShotRules.Spots(transform.position, target.transform.position, minRange, maxRange))
			{
				if (!Pathfinding.instance.FindValidPoint(out Vector3 ground, tried, ShotSpotSnap, ai.m_pathAgentType))
				{
					continue;
				}
				if (Floating.GetLiquidLevel(ground) - ground.y > ShotSpotWaterDepth)
				{
					continue;
				}
				if (!ShotRules.WorthShooting(ShotChance(ground, target, setup, true)) || !ai.HavePath(ground))
				{
					continue;
				}
				spot = ground;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Gets the nearest an archer goes to an enemy for a clear shot, from its middle - ShotRules.SpotMinRange past its
		/// size, or RootKeepAway past a root's, out of its reach
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>The distance, in meters</returns>
		private float ShotNearest(Character target)
		{
			return(target.GetRadius() + (MonsterThreat.IsRoot(target) ? RootKeepAway : ShotRules.SpotMinRange));
		}

		/// <summary>
		/// Writes what the archer does about a shot at an enemy when it changes - holding its fire and moving for a clear
		/// shot, closing in, holding where it stands while it keeps clear of a monster (see Kites), or shooting again -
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
	}
}
