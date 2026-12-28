using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC viking who's a mage shielding itself and those around it in a fight, with its Staff of Protection or Northern
	/// Vengeance (see MageWards) - it takes the staff in hand, casts, and goes back to what it fights with
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between looks at whether to cast, the least time from one cast to the next, how long the mage has to
		/// take the staff in hand, and the longest a cast holds it still
		/// </summary>
		private const float WardCheckInterval = 1f;
		private const float WardInterval = 15f;
		private const float WardDrawTime = 3f;
		private const float WardCastTime = 4f;

		/// <summary>
		/// The staff it's casting with, the cast once it has started, and when it gives up on it, in Time.time seconds
		/// </summary>
		private ItemDrop.ItemData wardStaff;
		private Attack wardCast;
		private float wardEndsAt;

		/// <summary>
		/// When it may cast again and when it next looks at whether to, in Time.time seconds
		/// </summary>
		private float wardReadyAt;
		private float nextWardCheck;

		/// <summary>
		/// Gets the staff the mage shields with while it's casting with it
		/// </summary>
		/// <returns>The staff, or null while it isn't</returns>
		public ItemDrop.ItemData WardInHand()
		{
			return(wardStaff);
		}

		/// <summary>
		/// Shields the mage and those around it for the fight - carrying on with a cast, or else every WardCheckInterval
		/// seconds starting one when the fight and who isn't shielded make it worth it (see MageWardRules)
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		/// <returns>True while it casts, so the rest of the update is skipped</returns>
		private bool UpdateWard(Character target)
		{
			if (wardStaff != null)
			{
				return(CarryOnWard(target));
			}
			if (target == null || target.IsDead() || viking == null || Time.time < nextWardCheck)
			{
				return(false);
			}
			if (Time.time < wardReadyAt)
			{
				nextWardCheck = Mathf.Min(Time.time + WardCheckInterval, wardReadyAt);
				return(HoldWard("cast one a moment ago"));
			}
			nextWardCheck = Time.time + WardCheckInterval;
			ItemDrop.ItemData staff = viking.WardStaff();
			Aoe area = ((staff != null) ? MageWards.Area(staff) : null);
			if (area == null)
			{
				return(HoldWard("no staff to shield with, or a broken one"));
			}
			if (!AbleToCast() || ZombieState.IsRising(target))
			{
				return(HoldWard("in the middle of an attack, staggered or otherwise not free to"));
			}
			string held = WhyWardHeld(target, area);
			if (held != null)
			{
				return(HoldWard(held));
			}
			wardStaff = staff;
			wardCast = null;
			wardEndsAt = Time.time + WardDrawTime;
			wardReadyAt = Time.time + WardInterval;
			return(CarryOnWard(target));
		}

		/// <summary>
		/// Finds why the fight or who isn't shielded doesn't make a cast worth it (see MageWardRules.WhyHeld)
		/// </summary>
		/// <param name="target">The enemy it fights</param>
		/// <param name="area">The staff's spell's area</param>
		/// <returns>Why, or null when it's worth it</returns>
		private string WhyWardHeld(Character target, Aoe area)
		{
			float distance = Vector3.Distance(transform.position, target.transform.position);
			CountAround(area, out int enemies, out int unshielded);
			bool shielded = humanoid.GetSEMan().HaveStatusEffect(area.m_statusEffect.GetStableHashCode());
			return(MageWardRules.WhyHeld(viking.IsTough(target), enemies, distance, humanoid.GetHealthPercentage(), shielded, unshielded));
		}

		/// <summary>
		/// Uses a forsaken power for the fight when one is worth it (see VikingPowers.UpdateFight) - for a mage only while
		/// it has no shield to cast (see WardComesFirst), since any viking can use a power, but only a mage its staff
		/// </summary>
		/// <param name="target">The enemy it fights</param>
		private void UpdateFightPower(Character target)
		{
			if (body.Powers.FightDue() && WardComesFirst(target))
			{
				return;
			}
			body.Powers.UpdateFight();
		}

		/// <summary>
		/// Checks whether the viking is a mage casting its shield, or about to as soon as it's free to - never while it
		/// swims, since it can't cast then
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		/// <returns>True when it is</returns>
		private bool WardComesFirst(Character target)
		{
			if (wardStaff != null)
			{
				return(true);
			}
			if (target == null || target.IsDead() || viking == null || Time.time < wardReadyAt || humanoid.IsSwimming() || ZombieState.IsRising(target))
			{
				return(false);
			}
			ItemDrop.ItemData staff = viking.WardStaff();
			Aoe area = ((staff != null) ? MageWards.Area(staff) : null);
			return(area != null && WhyWardHeld(target, area) == null);
		}

		/// <summary>
		/// Counts for the test log the time until the next look that a mage in a fight goes without casting
		/// </summary>
		/// <param name="why">Why it doesn't cast</param>
		/// <returns>False, since it isn't casting</returns>
		private bool HoldWard(string why)
		{
			if (TestLog.On && viking.IsMage())
			{
				TestLog.Count("Seconds mages in a fight held back a shield, by why", why, nextWardCheck - Time.time);
			}
			return(false);
		}

		/// <summary>
		/// Stands the mage still as it takes the staff in hand, casts and waits for the cast to end
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		/// <returns>True while it does, false once it's done</returns>
		private bool CarryOnWard(Character target)
		{
			if (wardCast != null && (wardCast.IsDone() || humanoid.m_currentAttack != wardCast))
			{
				EndWard();
				return(false);
			}
			ai.StopMoving();
			if (target != null)
			{
				ai.LookAt(target.GetCenterPoint());
			}
			mover = "shielding those around";
			if (wardCast != null)
			{
				return(true);
			}
			if (humanoid.GetCurrentWeapon() != wardStaff)
			{
				viking.EquipWeapon();
				return(true);
			}
			if (humanoid.StartAttack(null, false))
			{
				wardCast = humanoid.m_currentAttack;
				wardEndsAt = Time.time + WardCastTime;
				ai.m_timeSinceAttacking = 0f;
				TestLog.Count("Fights", "shields cast by mages");
				MageShieldLog.Begin(humanoid, wardStaff);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Mage: " + LogName() + " casts " + wardStaff.m_dropPrefab.name + " at " + humanoid.GetHealth().ToString("F0") + " health, fighting " + TestLog.Name(target));
				}
			}
			return(true);
		}

		/// <summary>
		/// Puts the staff away once a cast has run out of time - or its fight ended before it was cast
		/// </summary>
		private void EndStaleWard()
		{
			if (wardStaff != null && Time.time >= wardEndsAt)
			{
				EndWard();
			}
		}

		/// <summary>
		/// Has the mage take up what it fights with again
		/// </summary>
		private void EndWard()
		{
			wardStaff = null;
			wardCast = null;
			viking.EquipWeapon();
		}

		/// <summary>
		/// Counts the enemies around the mage and those of its fellows the spell would reach who don't have its effect,
		/// leaving out one another client owns, since only its owner knows its effects
		/// </summary>
		/// <param name="area">The spell's area</param>
		/// <param name="enemies">Set to how many enemies are within a shot of it</param>
		/// <param name="unshielded">Set to how many of its fellows lack the effect</param>
		private void CountAround(Aoe area, out int enemies, out int unshielded)
		{
			enemies = 0;
			unshielded = 0;
			int effect = area.m_statusEffect.GetStableHashCode();
			List<Character> around = new List<Character>();
			Character.GetCharactersInRange(transform.position, VikingCore.RangedAttackRange, around);
			foreach (Character other in around)
			{
				if (other == humanoid || other.IsDead())
				{
					continue;
				}
				if (BaseAI.IsEnemy(humanoid, other))
				{
					enemies += (ZombieState.IsRising(other) ? 0 : 1);
				}
				else if ((other.IsPlayer() || VikingCore.IsLivingViking(other)) && other.IsOwner() && Vector3.Distance(transform.position, other.transform.position) <= area.m_radius && !other.GetSEMan().HaveStatusEffect(effect))
				{
					unshielded++;
				}
			}
		}
	}
}
