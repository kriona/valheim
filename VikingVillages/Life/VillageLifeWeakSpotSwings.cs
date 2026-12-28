using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking fighting hand to hand lands its swing on its enemy's weak spot, when it has one the weapon hurts more
	/// than its body and it can reach from where it stands
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far apart the ways the game looks along a swing's arc are, in degrees (see Attack.DoMeleeAttack)
		/// </summary>
		private const float SwingStep = 4f;

		/// <summary>
		/// The hits found one way along a tried swing's arc, those of them sorted by distance, and what the swing has met
		/// </summary>
		private static readonly RaycastHit[] swingHits = new RaycastHit[50];
		private static readonly List<RaycastHit> swingSorted = new List<RaycastHit>();
		private static readonly List<GameObject> swingMet = new List<GameObject>();

		/// <summary>
		/// Turns the viking's swing at its enemy, or at the dummy it trains on, so it lands on a weak spot (see
		/// AimAtWeakSpot) and, unless it fights for its life (see FightsForLife), off a city's trees and bushes (see
		/// TurnFromTrees)
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="origin">Where the swing starts from, before its height and offset</param>
		/// <param name="direction">The way it swings, changed here</param>
		public void AimSwing(Attack attack, Transform origin, ref Vector3 direction)
		{
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			if (target == null)
			{
				target = SparringPartner();
			}
			if (target == null || target.IsDead() || origin == null || attack.m_weapon == null || attack.m_weapon.m_shared.m_tamedOnly || !Sweeps(attack))
			{
				return;
			}
			Vector3 start = origin.position + Vector3.up * attack.m_attackHeight + transform.right * attack.m_attackOffset;
			if (HasWeakSpots(target))
			{
				AimAtWeakSpot(attack, start, target, ref direction);
			}
			if (!FightsForLife(target) && CityTrees.Minds(attack.m_weapon, transform.position))
			{
				TurnFromTrees(attack, attack.m_weapon, start, target, ref direction);
			}
		}

		/// <summary>
		/// Turns the viking's swing so it lands on its enemy's weak spot, when the weapon hurts the spot more than the part
		/// the swing would land on, and turned that way it hits as many enemies
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="start">Where it starts from</param>
		/// <param name="target">The enemy</param>
		/// <param name="direction">The way it swings, changed here</param>
		private void AimAtWeakSpot(Attack attack, Vector3 start, Character target, ref Vector3 direction)
		{
			HitData.DamageTypes damage = attack.m_weapon.GetDamage();
			float bodyDamage = VikingCore.DamageThrough(damage, target.GetDamageModifiers());
			WeakSpot best = null;
			float bestDamage = bodyDamage;
			foreach (WeakSpot spot in target.m_weakSpots)
			{
				if (!CanBeHit(spot) || !SwingReaches(attack, start, spot))
				{
					continue;
				}
				float spotDamage = VikingCore.DamageThrough(damage, target.GetDamageModifiers(spot));
				if (spotDamage > bestDamage)
				{
					best = spot;
					bestDamage = spotDamage;
				}
			}
			if (best == null)
			{
				return;
			}
			int enemies = TrySwing(attack, start, direction, target, null, out Collider part);
			if (part == best.m_collider)
			{
				return;
			}
			foreach (Vector3 tried in SwingRules.WeakSpotTries(transform.forward, best.m_collider.bounds.center - start, attack.m_maxYAngle))
			{
				if (TrySwing(attack, start, tried, target, best.m_collider, out part) >= enemies && part == best.m_collider)
				{
					direction = tried;
					return;
				}
			}
		}

		/// <summary>
		/// Checks whether a weak spot is near enough for a swing to land on it
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="start">Where it starts from</param>
		/// <param name="spot">The weak spot</param>
		/// <returns>True when it is</returns>
		private static bool SwingReaches(Attack attack, Vector3 start, WeakSpot spot)
		{
			float raised = Mathf.Max(Mathf.Abs(attack.m_attackHeightChar1), Mathf.Abs(attack.m_attackHeightChar2));
			float reach = attack.m_attackRange + attack.m_attackRayWidth + attack.m_attackRayWidthCharExtra + raised;
			return(spot.m_collider.bounds.SqrDistance(start) <= reach * reach);
		}

		/// <summary>
		/// Tries a swing without striking anything, finding what it would hit the way the game does (see
		/// Attack.DoMeleeAttack) - along its arc from one end to the other, counting the part of each enemy it meets first
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="start">Where it starts from</param>
		/// <param name="direction">The way it swings</param>
		/// <param name="target">The enemy</param>
		/// <param name="wanted">The part of the enemy it's meant to land on, to give up as soon as it meets another, or null
		/// to follow the whole swing</param>
		/// <param name="part">Set to the part of the enemy it lands on, or null when it misses it</param>
		/// <returns>How many enemies it hits</returns>
		private int TrySwing(Attack attack, Vector3 start, Vector3 direction, Character target, Collider wanted, out Collider part)
		{
			part = null;
			swingMet.Clear();
			int enemies = 0;
			Vector3 local = transform.InverseTransformDirection(direction);
			float half = attack.m_attackAngle / 2f;
			for (float angle = -half; angle <= half; angle += SwingStep)
			{
				Quaternion turn = ((attack.m_attackType == Attack.AttackType.Horizontal) ? Quaternion.Euler(0f, -angle, 0f) : Quaternion.Euler(angle, 0f, 0f));
				Vector3 way = transform.TransformDirection(turn * local);
				FindSwingHits(attack, start, way);
				foreach (RaycastHit hit in swingSorted)
				{
					if (!SwingStops(attack, hit, start, way, direction, out GameObject met, out Character character))
					{
						continue;
					}
					if (!swingMet.Contains(met))
					{
						swingMet.Add(met);
						if (character != null)
						{
							enemies++;
						}
						if (character == target)
						{
							part = hit.collider;
							if (wanted != null && part != wanted)
							{
								return(0);
							}
						}
						// A swing that hits only one thing hits the first it meets
						if (!attack.m_multiHit)
						{
							return(enemies);
						}
					}
					if (!attack.m_hitThroughWalls)
					{
						break;
					}
				}
			}
			return(enemies);
		}

		/// <summary>
		/// Finds everything one way along a swing's arc, nearest first, into swingSorted
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="start">Where it starts from</param>
		/// <param name="way">The way along the arc</param>
		private static void FindSwingHits(Attack attack, Vector3 start, Vector3 way)
		{
			swingSorted.Clear();
			int layers = (attack.m_hitTerrain ? Attack.m_attackMaskTerrain : Attack.m_attackMask);
			float width = attack.m_attackRayWidth;
			if (width <= 0f)
			{
				AddSwingHits(Physics.RaycastNonAlloc(start, way, swingHits, attack.m_attackRange, layers, QueryTriggerInteraction.Ignore));
			}
			else
			{
				AddSwingHits(Physics.SphereCastNonAlloc(start, width, way, swingHits, Mathf.Max(0f, attack.m_attackRange - width), layers, QueryTriggerInteraction.Ignore));
				if (attack.m_attackRayWidthCharExtra > 0f || attack.m_attackHeightChar1 != 0f)
				{
					float wide = width + attack.m_attackRayWidthCharExtra;
					float length = Mathf.Max(0f, attack.m_attackRange - wide);
					AddSwingHits(Physics.SphereCastNonAlloc(start + Vector3.up * attack.m_attackHeightChar1, wide, way, swingHits, length, Attack.m_attackMaskCharacters, QueryTriggerInteraction.Ignore));
					if (attack.m_attackHeightChar2 != attack.m_attackHeightChar1)
					{
						AddSwingHits(Physics.SphereCastNonAlloc(start + Vector3.up * attack.m_attackHeightChar2, wide, way, swingHits, length, Attack.m_attackMaskCharacters, QueryTriggerInteraction.Ignore));
					}
				}
			}
			swingSorted.Sort((RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		}

		/// <summary>
		/// Adds the hits just found to swingSorted
		/// </summary>
		/// <param name="count">How many of swingHits were found</param>
		private static void AddSwingHits(int count)
		{
			for (int i = 0; i < count; i++)
			{
				swingSorted.Add(swingHits[i]);
			}
		}

		/// <summary>
		/// Checks whether a swing hits something in its way - not the viking itself, anyone who isn't its enemy, someone
		/// dodging, or anything behind it
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="hit">What's in its way</param>
		/// <param name="start">Where the swing starts from</param>
		/// <param name="way">The way along its arc</param>
		/// <param name="direction">The way it swings</param>
		/// <param name="met">Set to what it hits</param>
		/// <param name="character">Set to who it hits, or null when it's no one</param>
		/// <returns>True when it does</returns>
		private bool SwingStops(Attack attack, RaycastHit hit, Vector3 start, Vector3 way, Vector3 direction, out GameObject met, out Character character)
		{
			met = Projectile.FindHitObject(hit.collider);
			character = null;
			if (met == null || met == gameObject)
			{
				return(false);
			}
			Vector3 point = hit.point;
			if (hit.normal == -way && point == Vector3.zero)
			{
				point = ((hit.collider is MeshCollider) ? start + way * attack.m_attackRange : hit.collider.ClosestPoint(start));
			}
			if (attack.m_attackAngle < 180f && Vector3.Dot(point - start, direction) <= 0f)
			{
				return(false);
			}
			character = met.GetComponent<Character>();
			return(character == null || (BaseAI.IsEnemy(humanoid, character) && !(attack.m_weapon != null && attack.m_weapon.m_shared.m_dodgeable && character.IsDodgeInvincible())));
		}
	}
}
