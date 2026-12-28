using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How an archer or a mage aims at an enemy's weak spot, like a troll's head or a gjall's egg sac, when it has one
	/// that its arrows or casts hurt more than its body and can reach (see ShotRules.AimsAtWeakSpot)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// For the test log, whether the archer aimed the arrow it's loosing at a weak spot
		/// </summary>
		private bool weakSpotAim;

		/// <summary>
		/// Checks whether an enemy has any weak spots
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it has</returns>
		private static bool HasWeakSpots(Character target)
		{
			return(target != null && target.m_weakSpots != null && target.m_weakSpots.Length > 0);
		}

		/// <summary>
		/// Checks whether a weak spot can be hit - some creatures keep one on a part of them that's turned off
		/// </summary>
		/// <param name="spot">The weak spot</param>
		/// <returns>True when it can</returns>
		private static bool CanBeHit(WeakSpot spot)
		{
			return(spot != null && spot.m_collider != null && spot.m_collider.enabled && spot.gameObject.activeInHierarchy);
		}

		/// <summary>
		/// Finds the weak spot of an enemy that a collider is, the way the game does (see Character.FindWeakSpotIndex)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="collider">The collider</param>
		/// <returns>The weak spot, or null when it's another part of the enemy</returns>
		private static WeakSpot WeakSpotOf(Character target, Collider collider)
		{
			return(target.GetWeakSpot(target.FindWeakSpotIndex(collider)));
		}

		/// <summary>
		/// Finds the part of an enemy that a cast's burst counts as hit - the first one found within its reach, the way
		/// the game looks (see Projectile.DoAOE)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="point">Where it bursts</param>
		/// <param name="reach">How far it bursts, in meters</param>
		/// <returns>The part's collider, or null when none is within reach</returns>
		private static Collider BurstPart(Character target, Vector3 point, float reach)
		{
			foreach (Collider collider in Physics.OverlapSphere(point, reach, ShotMask(), QueryTriggerInteraction.UseGlobal))
			{
				if (Projectile.FindHitObject(collider) == target.gameObject)
				{
					return(collider);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out which way to aim a shot being loosed at an enemy's weak spot, when it's better aimed there than at its
		/// middle (see PicksWeakSpot)
		/// </summary>
		/// <param name="attack">The shot</param>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="target">The enemy</param>
		/// <param name="lead">How far ahead of the enemy it's aimed</param>
		/// <param name="aim">Set to the way to aim, no farther round than behind the viking's shoulder, as the game aims a
		/// creature's shot (see Attack.GetProjectileSpawnPoint)</param>
		/// <returns>True when it's aimed at one</returns>
		private bool AimsShotAtWeakSpot(Attack attack, Vector3 start, Character target, Vector3 lead, out Vector3 aim)
		{
			aim = Vector3.zero;
			if (!HasWeakSpots(target) || !ReadShot(attack.m_weapon, out ShotSetup setup, attack.m_ammoItem))
			{
				return(false);
			}
			TryArrows(start, target.GetCenterPoint() + lead - start, setup, target, lead, false, out float damage, out WeakSpot _);
			if (!PicksWeakSpot(start, target, setup, lead, damage, out Vector3 toward, out float _))
			{
				return(false);
			}
			aim = Vector3.RotateTowards(transform.forward, toward.normalized, Mathf.PI / 2f, 1f);
			return(true);
		}

		/// <summary>
		/// Aims a spell a Dvergr mage is letting go at its enemy's weak spot, when it's better aimed there (see
		/// UpdateMageSpells)
		/// </summary>
		/// <param name="attack">The spell's attack</param>
		/// <param name="start">Where it's let go from</param>
		/// <param name="aim">The game's aim, turned to the weak spot</param>
		public void AimSpell(Attack attack, Vector3 start, ref Vector3 aim)
		{
			if (attack != mageCast || mageAt == null || mageAt.IsDead() || attack.m_useCharacterFacing)
			{
				return;
			}
			if (AimsShotAtWeakSpot(attack, start, mageAt, Vector3.zero, out Vector3 atSpot))
			{
				aim = atSpot;
			}
		}

		/// <summary>
		/// Works out which way to aim a shot for it to come down on a weak spot
		/// </summary>
		/// <param name="start">Where it's loosed from</param>
		/// <param name="spot">The weak spot</param>
		/// <param name="setup">How it flies</param>
		/// <param name="lead">How far ahead of the enemy it's aimed</param>
		/// <returns>The way to aim</returns>
		private static Vector3 WeakSpotWay(Vector3 start, WeakSpot spot, ShotSetup setup, Vector3 lead)
		{
			Vector3 way = spot.m_collider.bounds.center + lead - start;
			way += Vector3.up * ShotRules.Drop(way.magnitude, setup.Speed, setup.Gravity);
			// The game tips the shot up by its launch angle after it's aimed
			return(ShotRules.Launch(way, -setup.LaunchAngle));
		}

		/// <summary>
		/// Finds the weak spot of an enemy the archer aims at rather than its middle, the one its arrows hurt most at. A
		/// mage leaves out any where its cast would do worse to the village's pieces than one at the middle, unless it
		/// fights for its life (see FightsForLife)
		/// </summary>
		/// <remarks>
		/// Called right after the shot at the middle is tried, it finds what that would do to the pieces in castHarm, and
		/// leaves there what the shot it settles on would
		/// </remarks>
		/// <param name="start">Where the arrow is loosed from</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <param name="lead">How far ahead of the enemy it aims</param>
		/// <param name="middleDamage">What an arrow aimed at the enemy's middle deals on average (see TryArrows)</param>
		/// <param name="toward">Set to the way to aim, from where the arrow is loosed</param>
		/// <param name="chance">Set to the chance of hitting the enemy anywhere, from 0 to 1</param>
		/// <returns>True when it aims at one</returns>
		private bool PicksWeakSpot(Vector3 start, Character target, ShotSetup setup, Vector3 lead, float middleDamage, out Vector3 toward, out float chance)
		{
			toward = Vector3.zero;
			chance = 0f;
			if (!HasWeakSpots(target))
			{
				return(false);
			}
			bool found = false;
			float best = middleDamage;
			CastHarm harm = castHarm;
			bool forLife = FightsForLife(target);
			float bodyDamage = VikingCore.DamageThrough(setup.Damage, target.GetDamageModifiers());
			foreach (WeakSpot spot in target.m_weakSpots)
			{
				if (!CanBeHit(spot) || VikingCore.DamageThrough(setup.Damage, target.GetDamageModifiers(spot)) <= bodyDamage)
				{
					continue;
				}
				Vector3 way = WeakSpotWay(start, spot, setup, lead);
				float spotChance = TryArrows(start, way, setup, target, lead, false, out float damage, out WeakSpot straightOn);
				if ((forLife || castHarm <= harm) && ShotRules.AimsAtWeakSpot(straightOn == spot, spotChance, damage, best))
				{
					found = true;
					best = damage;
					harm = castHarm;
					toward = way;
					chance = spotChance;
				}
			}
			castHarm = harm;
			return(found);
		}
	}
}
