using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How an archer aims ahead of a moving enemy, at where it'll be when the arrow gets there - whether it does and how
	/// well it judges it go by its skill with its bow, settled anew for each arrow (see ShotRules.LeadShare)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The skill a Dvergr, who has no skills, aims ahead as if it had, as with VikingCore.DvergrBlockingLevel
		/// </summary>
		private const float DvergrBowLevel = 50f;

		/// <summary>
		/// How far ahead the archer aims its next arrow, as a share of the way the enemy goes while it flies, or null
		/// until that's settled
		/// </summary>
		private float? leadShare;

		/// <summary>
		/// For the test log, how the archer aimed the arrow it's loosing at a moving enemy, or null for one standing still
		/// </summary>
		private string leadAim;

		/// <summary>
		/// For the test log, whether the archer aimed the arrow it's loosing above the enemy's middle, since it's hidden
		/// (see PicksHigher)
		/// </summary>
		private bool higherAim;

		/// <summary>
		/// Gets how far ahead of a moving enemy the archer aims its next arrow, settling it by its skill with the bow in
		/// its hands when it hasn't been yet (see ShotRules.LeadShare)
		/// </summary>
		/// <returns>The share of the way the enemy goes while the arrow flies</returns>
		private float LeadShare()
		{
			if (leadShare == null)
			{
				leadShare = ShotRules.LeadShare(BowLevel(), Random.value, Random.Range(-1f, 1f));
			}
			return(leadShare.Value);
		}

		/// <summary>
		/// Gets the archer's skill with the bow or crossbow in its hands
		/// </summary>
		/// <returns>The level, from 0 to 100</returns>
		private float BowLevel()
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (weapon == null || viking == null)
			{
				return(0f);
			}
			return(VikingCore.IsVillageDvergr(humanoid) ? DvergrBowLevel : Mathf.Max(0f, viking.SkillLevel(weapon.m_shared.m_skillType)));
		}

		/// <summary>
		/// Works out how far ahead of an enemy's middle the archer aims its next arrow
		/// </summary>
		/// <param name="start">Where the arrow is loosed from</param>
		/// <param name="target">The enemy</param>
		/// <param name="speed">How fast the arrow leaves the bow, in meters a second</param>
		/// <returns>The way from the enemy's middle to where it aims - none when it aims at where the enemy is</returns>
		private Vector3 LeadOn(Vector3 start, Character target, float speed)
		{
			Vector3 velocity = target.GetVelocity();
			if (!target.IsFlying())
			{
				// A jump or a fall soon ends, so only its way across the ground counts
				velocity.y = 0f;
			}
			Vector3 lead = ShotRules.Lead(target.GetCenterPoint() - start, velocity, speed);
			return((lead == Vector3.zero) ? lead : lead * LeadShare());
		}

		/// <summary>
		/// Aims the arrow the archer is loosing ahead of the enemy, and at its weak spot when it picks one (see
		/// AimsShotAtWeakSpot) or its chest or head when its middle is hidden (see AimsShotHigher), in place of the game's
		/// aim at the middle of where it is (see Attack.GetProjectileSpawnPoint)
		/// </summary>
		/// <param name="attack">The shot</param>
		/// <param name="start">Where the arrow is loosed from</param>
		/// <param name="aim">The game's aim, turned to the archer's</param>
		public void AimAhead(Attack attack, Vector3 start, ref Vector3 aim)
		{
			leadAim = null;
			weakSpotAim = false;
			higherAim = false;
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			if (target == null || attack.m_useCharacterFacing)
			{
				return;
			}
			float speed = attack.m_projectileVel;
			Attack ammo = ((attack.m_ammoItem != null) ? attack.m_ammoItem.m_shared.m_attack : null);
			if (ammo != null && ammo.m_attackProjectile != null)
			{
				speed += ammo.m_projectileVel;
			}
			Vector3 toward = target.GetCenterPoint() - start;
			Vector3 lead = LeadOn(start, target, speed);
			if (target.GetVelocity().magnitude >= ShotRules.LeadSpeedLeast)
			{
				leadAim = DodgeRules.LevelBand("Bow", BowLevel()) + ", " + ((lead != Vector3.zero) ? "aimed ahead" : "aimed where it was");
			}
			if (AimsShotAtWeakSpot(attack, start, target, lead, out Vector3 atSpot))
			{
				weakSpotAim = true;
				aim = atSpot;
			}
			else if (AimsShotHigher(attack, start, target, lead, out Vector3 higher))
			{
				higherAim = true;
				aim = higher;
			}
			else if (lead != Vector3.zero)
			{
				aim = Vector3.RotateTowards(transform.forward, (toward + lead).normalized, Mathf.PI / 2f, 1f);
			}
		}

		/// <summary>
		/// Has the archer settle anew how it aims its next arrow, as one leaves its bow (see LeadShare)
		/// </summary>
		public void NoteShotLoosed()
		{
			leadShare = null;
			leadAim = null;
			weakSpotAim = false;
			higherAim = false;
		}
	}
}
