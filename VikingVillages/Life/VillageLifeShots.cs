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
		/// ShotRules.WorthShooting). When it isn't, it draws its melee weapon against an enemy that has reached it, for the
		/// AI to fight with (see DrawsMeleeAt), and otherwise holds its fire and moves to the nearest spot with a clear shot
		/// it can get to (see FindShotSpot), or with none, closes in through the paths (see ShotNearest), holding still
		/// facing the enemy once it's there, when it can't get any nearer, or when it's a monster it keeps away from that
		/// isn't shut away from it in a pen (see HoldsOffFrom). Each weighing is tallied for the log (see TallyWeighing)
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
				// The AI walks up to an enemy it doesn't see, so one hanging back holds its fire until it does
				if (target == hurtShot && !ai.CanSeeTarget(target))
				{
					shotChance = 0f;
				}
				TallyWeighing(target, ShotRules.WorthShooting(shotChance));
				if (!ShotRules.WorthShooting(shotChance) && DrawsMeleeAt(target))
				{
					LogShot(target, "draws its melee weapon, with it up close");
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
				return(false);
			}
			shotBlocked = true;
			if (!hasShotSpot && Time.time >= nextShotSpotSearch)
			{
				nextShotSpotSearch = Time.time + ShotSpotSearchInterval;
				hasShotSpot = FindShotSpot(target, setup, out shotSpot);
				shotNoSpot = !hasShotSpot;
				// One keeping clear of the monster holds where it stands rather than closing in, unless the monster is shut
				// away from it in a pen
				string noSpot = (HoldsOffFrom(target) ? "finds no spot with a clear shot, so it holds its fire where it stands" : "finds no spot with a clear shot, so it closes in");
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
		/// at an enemy it shoots while it hangs back badly hurt (see ShootHangingBack), or a monster it keeps clear of (see
		/// Kites), unless the monster is shut away from it in a pen (see ShutAwayFromHere)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it holds where it stands</returns>
		private bool HoldsOffFrom(Character target)
		{
			return(target == hurtShot || (Kites(target) && !ShutAwayFromHere(target)));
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
		/// <param name="weapon">The bow, crossbow or mage's staff</param>
		/// <param name="setup">Set to how its shots fly</param>
		/// <returns>False when it has nothing to shoot</returns>
		private bool ReadShot(ItemDrop.ItemData weapon, out ShotSetup setup)
		{
			setup = new ShotSetup();
			Attack attack = weapon.m_shared.m_attack;
			bool casts = VikingItems.IsAttackStaff(weapon);
			ItemDrop.ItemData ammo = (casts ? null : humanoid.GetAmmoItem());
			if (!casts && (ammo == null || !humanoid.GetInventory().ContainsItem(ammo) || ammo.m_shared.m_ammoType != weapon.m_shared.m_ammoType))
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
			return(true);
		}

		/// <summary>
		/// Works out the chance of the viking's shot hitting an enemy from where it would stand - facing the enemy and
		/// aiming at its middle, the way its AI aims (see Attack.GetProjectileSpawnPoint), or ahead of a moving one when it
		/// aims its next arrow so (see LeadOn) - by the share of the arrows tried across the bow's spread (see
		/// ShotRules.Tries) that would hit it. It takes the enemy to be where it aims, so one who doesn't aim ahead shoots
		/// at a moving enemy all the same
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
			Vector3 lead = LeadOn(start, target, setup.Speed);
			Vector3 aim = ShotRules.Launch((toward + lead).normalized, setup.LaunchAngle);
			List<Vector3> tries = ShotRules.Tries(aim, setup.Spread);
			int hits = 0;
			for (int i = 0; i < tries.Count; i++)
			{
				if (ArrowHits(start, tries[i], setup, target, lead))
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
		/// <param name="lead">How far from where the enemy is now to take it to be, when it's aimed ahead of</param>
		/// <returns>True when it hits the enemy</returns>
		private bool ArrowHits(Vector3 start, Vector3 direction, ShotSetup setup, Character target, Vector3 lead = default)
		{
			int layers = ShotMask();
			Vector3 position = start;
			Vector3 velocity = direction * setup.Speed;
			Collider moved = ((lead != Vector3.zero) ? target.GetCollider() : null);
			float toTarget = Utils.DistanceXZ(start, target.GetCenterPoint() + ((moved != null) ? lead : Vector3.zero));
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
					int count = ((setup.Radius > 0f) ? Physics.SphereCastNonAlloc(from, setup.Radius, way, shotHits, length, layers) : Physics.RaycastNonAlloc(from, way, shotHits, length, layers));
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
						if (character == target && moved != null)
						{
							continue;
						}
						struck = true;
						nearest = shotHits[i].distance;
						hitTarget = (character == target);
					}
					// Flying the arrow that much behind its way finds the enemy where it will be, by where its body is now
					if (moved != null && moved.Raycast(new Ray(from - lead, way), out RaycastHit met, length) && met.distance < nearest)
					{
						return(true);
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
		/// ShotRules.Spots), on ground it walks on, out of deep water and in bowshot, no nearer the enemy than ShotNearest,
		/// or than the archer already is from a monster it's keeping away from (see Kites), unless that monster is shut
		/// away from the spot (see ShutAway). One hanging back badly hurt keeps away from any enemy, and to the village's
		/// core. Livestock in a pen is shot from a spot in the pen with it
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
		/// Whether the last attack the archer started was a practice shot at a training dummy (see SparringWithBow). Its
		/// arrow can leave the bow after the training has ended, like when an alarm breaks it off
		/// </summary>
		private bool practiceShot;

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
			if (practiceShot || !tallying || target == null || target != tallyTarget || !VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				return;
			}
			tallyLoosed++;
		}

		/// <summary>
		/// Notes an arrow leaving the archer's bow, when it's one of those it loosed at the enemy whose shots it tallies
		/// (see NoteArrowLoosed) and it's still after that enemy
		/// </summary>
		/// <param name="arrow">The arrow</param>
		public void NoteArrowFlying(Projectile arrow)
		{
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
		}

		/// <summary>
		/// Notes where an arrow the archer loosed at the enemy whose shots it tallies (see NoteArrowFlying) landed - in the
		/// enemy, or on what it struck first - counted by which, whatever the archer has gone after or drawn since
		/// </summary>
		/// <param name="arrow">The arrow</param>
		/// <param name="collider">The collider that stopped the arrow, or null</param>
		public void NoteArrowLanded(Projectile arrow, Collider collider)
		{
			if (!tallyArrows.Contains(arrow))
			{
				return;
			}
			GameObject hit = ((collider != null) ? Projectile.FindHitObject(collider) : null);
			Character struck = ((hit != null) ? hit.GetComponent<Character>() : null);
			if (struck != null && struck == tallyTarget)
			{
				tallyHit++;
				if (tallyAims.TryGetValue(arrow, out string aimed))
				{
					TestLog.Count("Arrows at moving enemies, by skill and aim", aimed + " - hit it");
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
