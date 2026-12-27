using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A living viking's power attacks - when its melee blow at an enemy is its weapon's secondary attack (see
	/// PowerAttackRules)
	/// </summary>
	internal class VikingPowerAttacks
	{
		/// <summary>
		/// How far from an enemy's edge someone stands to count as at it, fighting it hand to hand, in meters
		/// </summary>
		private const float FellowReach = 4f;

		/// <summary>
		/// The creatures near the viking, reused from one look to the next
		/// </summary>
		private static readonly List<Character> near = new List<Character>();

		/// <summary>
		/// The viking whose power attacks these are
		/// </summary>
		private readonly LivingVikingBody viking;

		/// <summary>
		/// When the viking can make its next power attack, in Time.time seconds
		/// </summary>
		private float readyAt;

		/// <summary>
		/// Starts a viking's power attacks
		/// </summary>
		/// <param name="viking">The viking</param>
		public VikingPowerAttacks(LivingVikingBody viking)
		{
			this.viking = viking;
		}

		/// <summary>
		/// Checks whether the viking's next blow at an enemy is its weapon's power attack - one that's ready, within the
		/// power attack's reach, on an enemy that doesn't fly, when it's a smart move (see PowerAttackRules.Uses) and
		/// a normal blow wouldn't do as well (see PowerAttackRules.Against)
		/// </summary>
		/// <param name="target">The enemy it attacks</param>
		/// <returns>True when it uses its power attack</returns>
		public bool Uses(Character target)
		{
			// The AI asks for a blow on every update, and the game starts none while the viking is in a swing (see
			// Humanoid.StartAttack)
			if (target == null || target.IsDead() || target.IsFlying() || Time.time < readyAt || viking.InAttack())
			{
				return(false);
			}
			ItemDrop.ItemData weapon = viking.GetCurrentWeapon();
			if (weapon == null || !weapon.HaveSecondaryAttack())
			{
				return(false);
			}
			Attack power = weapon.m_shared.m_secondaryAttack;
			PowerAttackRules.Kind kind = PowerAttackRules.Classify(weapon.m_shared.m_attack, power);
			if (kind == PowerAttackRules.Kind.None)
			{
				return(false);
			}
			Vector3 position = viking.transform.position;
			float distance = Utils.DistanceXZ(target.transform.position, position);
			float reach = power.m_attackRange + target.GetRadius();
			if (distance > reach)
			{
				return(false);
			}
			int enemies = 0;
			bool helped = false;
			bool staggerComing = false;
			near.Clear();
			Character.GetCharactersInRange(position, Mathf.Max(reach, distance + target.GetRadius() + FellowReach), near);
			foreach (Character other in near)
			{
				if (other == viking || other.IsDead())
				{
					continue;
				}
				if (BaseAI.IsEnemy(viking, other))
				{
					if (Utils.DistanceXZ(other.transform.position, position) <= power.m_attackRange + other.GetRadius())
					{
						enemies++;
					}
					continue;
				}
				// The vikings and the dvergr are of one faction, so either makes the most of an enemy the other staggers
				if (!other.IsPlayer() && other.GetFaction() != viking.GetFaction())
				{
					continue;
				}
				if (Utils.DistanceXZ(other.transform.position, target.transform.position) - target.GetRadius() > FellowReach)
				{
					continue;
				}
				helped = true;
				staggerComing |= StaggersWith(other);
			}
			near.Clear();
			bool wide = PowerAttackRules.Wide(power.m_attackAngle);
			bool staggering = target.IsStaggering();
			bool staggerable = (target.m_staggerDamageFactor > 0f);
			if (!PowerAttackRules.Uses(kind, wide, staggering, staggerable, enemies, helped, staggerComing))
			{
				return(false);
			}
			// The blow is only measured for an attack that would otherwise be used
			if ((kind & PowerAttackRules.Kind.HitsHard) == 0 || !viking.TryGetComponent(out VikingCore core))
			{
				return(true);
			}
			PowerAttackRules.Kind against = PowerAttackRules.Against(kind, target.GetHealth(), core.LeastBlow(target, enemies));
			return(against == kind || PowerAttackRules.Uses(against, wide, staggering, staggerable, enemies, helped, staggerComing));
		}

		/// <summary>
		/// Notes a power attack the viking has started, so it waits as long as a player would for the stamina before
		/// its next (see PowerAttackRules.Rest), and counts it for the test log
		/// </summary>
		/// <param name="target">The enemy it attacks</param>
		public void Made(Character target)
		{
			ItemDrop.ItemData weapon = viking.GetCurrentWeapon();
			if (weapon == null)
			{
				return;
			}
			Attack power = weapon.m_shared.m_secondaryAttack;
			readyAt = Time.time + PowerAttackRules.Rest(power.m_attackStamina);
			PowerAttackRules.Kind kind = PowerAttackRules.Classify(weapon.m_shared.m_attack, power);
			bool staggering = (target != null && target.IsStaggering());
			string why = (staggering ? "on a staggering enemy" : (((kind & PowerAttackRules.Kind.Staggers) != 0) ? "to stagger" : "to hit hard"));
			TestLog.Count("Fights", "power attacks " + why);
			TestLog.Count("Fights", "power attacks with " + weapon.m_shared.m_skillType);
		}

		/// <summary>
		/// Checks whether a player or viking holds a weapon whose power attack staggers - by the weapon in their right
		/// hand that their ZDO shows, known on every client
		/// </summary>
		/// <param name="other">The player or viking</param>
		/// <returns>True when they do</returns>
		private static bool StaggersWith(Character other)
		{
			ZDO zdo = ((other.m_nview != null && other.m_nview.IsValid()) ? other.m_nview.GetZDO() : null);
			int hash = ((zdo != null) ? zdo.GetInt(ZDOVars.s_rightItem, 0) : 0);
			GameObject prefab = ((hash != 0 && ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(hash) : null);
			ItemDrop item = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (item == null)
			{
				return(false);
			}
			ItemDrop.ItemData.SharedData shared = item.m_itemData.m_shared;
			return((PowerAttackRules.Classify(shared.m_attack, shared.m_secondaryAttack) & PowerAttackRules.Kind.Staggers) != 0);
		}
	}
}
