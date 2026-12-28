using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking moves around an enemy busy with someone else to get at its weak spot, like a Seeker Soldier's rear -
	/// hand to hand on its way in, and with a bow or a staff between its shots, so it never holds back a swing or a shot
	/// for it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The enemy the viking is walking around for its weak spot, or null, whether it's to swing at it rather than shoot
		/// it, and when it gives up and when it may walk around one again, in Time.time seconds
		/// </summary>
		private Character weakSpotWalk;
		private bool weakSpotWalkSwings;
		private float weakSpotWalkUntil;
		private float nextWeakSpotWalk;

		/// <summary>
		/// The spot an archer is walking to for a shot at the weak spot
		/// </summary>
		private Vector3 weakSpotShotSpot;

		/// <summary>
		/// Checks whether an enemy leaves its weak spot open to the viking - it's after someone else, or staggering, so it
		/// doesn't turn to face the viking as it walks around
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it does</returns>
		private bool LeavesWeakSpotOpen(Character target)
		{
			if (target.IsStaggering())
			{
				return(true);
			}
			BaseAI enemyAI = target.GetBaseAI();
			Character busyWith = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			return(busyWith != null && busyWith != humanoid);
		}

		/// <summary>
		/// Starts the viking around an enemy for its weak spot
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="swings">Whether it's to swing at it rather than shoot it</param>
		private void StartWeakSpotWalk(Character target, bool swings)
		{
			weakSpotWalk = target;
			weakSpotWalkSwings = swings;
			weakSpotWalkUntil = Time.time + (swings ? WeakSpotRules.SwingWalkMost : WeakSpotRules.ShotWalkMost);
			TestLog.Count("Walks around an enemy for its weak spot", (swings ? "to swing at it" : "to shoot it"));
		}

		/// <summary>
		/// Ends the viking's walk around an enemy, if it's on one, so it fights on from where it is for
		/// WeakSpotRules.WalkRest seconds at least
		/// </summary>
		private void EndWeakSpotWalk()
		{
			if (weakSpotWalkUntil > 0f)
			{
				weakSpotWalk = null;
				weakSpotWalkUntil = 0f;
				nextWeakSpotWalk = Time.time + WeakSpotRules.WalkRest;
			}
		}

		/// <summary>
		/// Checks whether the viking is still on its walk around an enemy, ending one that has taken too long, or was around
		/// another enemy or for another kind of attack
		/// </summary>
		/// <param name="target">The enemy it fights</param>
		/// <param name="swings">Whether it fights hand to hand</param>
		/// <returns>True while it is</returns>
		private bool OnWeakSpotWalk(Character target, bool swings)
		{
			if (weakSpotWalkUntil <= 0f)
			{
				return(false);
			}
			if (weakSpotWalk != target || weakSpotWalkSwings != swings || Time.time >= weakSpotWalkUntil)
			{
				EndWeakSpotWalk();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Has a viking closing in to fight hand to hand come at an enemy from the side its weak spot is on, while the enemy
		/// leaves it open (see LeavesWeakSpotOpen). It walks around out of its own reach, so an enemy within reach is
		/// always swung at, and closes in from where it is once it has taken WeakSpotRules.SwingWalkMost seconds
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it walks around, so the AI's own update is skipped</returns>
		private bool UpdateWeakSpotWalk(float dt, Character target)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (target == null || weapon == null || viking == null || VikingCore.IsRanged(weapon))
			{
				return(false);
			}
			bool walking = OnWeakSpotWalk(target, true);
			if (!walking && Time.time < nextWeakSpotWalk)
			{
				return(false);
			}
			float reach = viking.SwingReach();
			float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
			if (distance < reach || distance > reach + WeakSpotRules.SwingWalkNear || !HasWeakSpots(target) || target.IsDead() || !LeavesWeakSpotOpen(target) || !WeakSpotSide(weapon, target, out Vector3 side))
			{
				EndWeakSpotWalk();
				return(false);
			}
			Vector3 middle = target.transform.position;
			if (Mathf.Abs(WeakSpotRules.Around(side, transform.position - middle)) <= WeakSpotRules.SideAngle)
			{
				EndWeakSpotWalk();
				return(false);
			}
			// Holding its swing to block or roll, it's left to face what it blocks
			if (humanoid.InAttack() || viking.HoldsSwing(target) || (!walking && WallBetween(target)))
			{
				return(false);
			}
			if (!walking)
			{
				StartWeakSpotWalk(target, true);
			}
			mover = "circling to the weak spot of " + target.GetHoverName();
			Go(dt, WeakSpotRules.CircleSpot(middle, side, transform.position, target.GetRadius() + reach + WeakSpotRules.SwingWalkClear), 0.5f, true);
			if (moveFailed)
			{
				moveFailed = false;
				EndWeakSpotWalk();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds the side of an enemy its weak spot is on, when the weapon hurts it more there and a swing from that side
		/// goes high enough to land on it
		/// </summary>
		/// <param name="weapon">The weapon the viking swings</param>
		/// <param name="target">The enemy</param>
		/// <param name="side">Set to the way from the enemy's middle to the weak spot, across the ground</param>
		/// <returns>False when it has none like that</returns>
		private static bool WeakSpotSide(ItemDrop.ItemData weapon, Character target, out Vector3 side)
		{
			side = Vector3.zero;
			Attack attack = weapon.m_shared.m_attack;
			bool overhead = (attack != null && attack.m_attackType == Attack.AttackType.Vertical);
			if (attack == null || target.IsFlying() || (!overhead && attack.m_attackType != Attack.AttackType.Horizontal))
			{
				return(false);
			}
			HitData.DamageTypes damage = weapon.GetDamage();
			float best = VikingCore.DamageThrough(damage, target.GetDamageModifiers());
			Vector3 middle = target.transform.position;
			foreach (WeakSpot spot in target.m_weakSpots)
			{
				if (!CanBeHit(spot))
				{
					continue;
				}
				Bounds bounds = spot.m_collider.bounds;
				// The game looks for creatures along the swing's arc at two more heights
				float highest = attack.m_attackHeight + Mathf.Max(0f, attack.m_attackHeightChar1, attack.m_attackHeightChar2);
				float rise = bounds.min.y - middle.y - highest;
				if (!WeakSpotRules.ReachesUp(rise, attack.m_attackRange, attack.m_attackRayWidth, attack.m_maxYAngle, (overhead ? attack.m_attackAngle / 2f : 0f)))
				{
					continue;
				}
				Vector3 way = bounds.center - middle;
				way.y = 0f;
				// One over the enemy's middle is no nearer from any side
				if (way.magnitude < target.GetRadius() * 0.25f)
				{
					continue;
				}
				float spotDamage = VikingCore.DamageThrough(damage, target.GetDamageModifiers(spot));
				if (spotDamage > best)
				{
					best = spotDamage;
					side = way;
				}
			}
			return(side != Vector3.zero);
		}

		/// <summary>
		/// Has an archer or a mage with a clear shot at an enemy use the time until its next one is ready to walk toward a
		/// spot it can hit the enemy's weak spot from, while the enemy leaves it open (see LeavesWeakSpotOpen). It stops in
		/// time for every shot and takes it from wherever it has got to
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <param name="weapon">The bow, crossbow or staff</param>
		/// <param name="setup">How its shots fly</param>
		/// <returns>True while it walks, so the AI's own update is skipped</returns>
		private bool UpdateWeakSpotShotWalk(float dt, Character target, ItemDrop.ItemData weapon, ShotSetup setup)
		{
			bool walking = OnWeakSpotWalk(target, false);
			if (!walking && (Time.time < nextWeakSpotWalk || !HasWeakSpots(target)))
			{
				return(false);
			}
			if (target == hurtShot || Slaughtering(target) || !LeavesWeakSpotOpen(target))
			{
				EndWeakSpotWalk();
				return(false);
			}
			if (!WeakSpotRules.TimeToWalk(Time.time - weapon.m_lastAttackTime, VikingCore.ShotInterval(weapon)))
			{
				return(false);
			}
			if (!walking)
			{
				if (!FindWeakSpotShot(target, setup, out weakSpotShotSpot))
				{
					nextWeakSpotWalk = Time.time + ShotSpotSearchInterval;
					return(false);
				}
				StartWeakSpotWalk(target, false);
			}
			mover = "moving for a shot at the weak spot of " + target.GetHoverName();
			if (Go(dt, weakSpotShotSpot, ShotSpotReach, true))
			{
				moveFailed = false;
				EndWeakSpotWalk();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds the nearest spot around an enemy the viking could hit its weak spot from (see WeakSpotRules.ShotSpots) -
		/// one it can walk to, not in deep water, not out of its village unless it's out there already, and no nearer a
		/// monster it keeps clear of
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the viking's shots fly</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when there's none, or it can hit the weak spot from where it stands</returns>
		private bool FindWeakSpotShot(Character target, ShotSetup setup, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (Pathfinding.instance == null || WeakSpotShotFrom(transform.position, target, setup))
			{
				return(false);
			}
			bool inside = (village != null && village.Contains(transform.position));
			bool keepsClear = Kites(target);
			float standing = Utils.DistanceXZ(target.transform.position, transform.position);
			foreach (Vector3 tried in WeakSpotRules.ShotSpots(transform.position, target.transform.position))
			{
				if (!Pathfinding.instance.FindValidPoint(out Vector3 ground, tried, ShotSpotSnap, ai.m_pathAgentType) || Floating.GetLiquidLevel(ground) - ground.y > ShotSpotWaterDepth)
				{
					continue;
				}
				if ((inside && !village.Contains(ground)) || (keepsClear && !ShotRules.SpotKeepsClear(Utils.DistanceXZ(target.transform.position, ground), standing, false)))
				{
					continue;
				}
				if (WeakSpotShotFrom(ground, target, setup) && ai.HavePath(ground))
				{
					spot = ground;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking would aim at an enemy's weak spot from a spot (see PicksWeakSpot), first trying a
		/// single arrow at each weak spot, which rules most spots out quickly
		/// </summary>
		/// <param name="feet">Where the viking would stand</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How its shots fly</param>
		/// <returns>True when it would</returns>
		private bool WeakSpotShotFrom(Vector3 feet, Character target, ShotSetup setup)
		{
			Vector3 start = ShotStart(feet, target, setup);
			float bodyDamage = VikingCore.DamageThrough(setup.Damage, target.GetDamageModifiers());
			bool lands = false;
			foreach (WeakSpot spot in target.m_weakSpots)
			{
				if (CanBeHit(spot) && VikingCore.DamageThrough(setup.Damage, target.GetDamageModifiers(spot)) > bodyDamage)
				{
					Vector3 aim = ShotRules.Launch(WeakSpotWay(start, spot, setup, Vector3.zero).normalized, setup.LaunchAngle);
					if (ArrowHits(start, aim, setup, target, Vector3.zero, out WeakSpot hit) && hit == spot)
					{
						lands = true;
						break;
					}
				}
			}
			if (!lands)
			{
				return(false);
			}
			TryArrows(start, target.GetCenterPoint() - start, setup, target, Vector3.zero, false, out float damage, out WeakSpot _);
			return(PicksWeakSpot(start, target, setup, Vector3.zero, damage, out Vector3 _, out float _));
		}
	}
}
