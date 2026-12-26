using System.Collections.Generic;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The village's butcher knife a PC or NPC viking wields against the livestock it's slaughtering, or the silver
	/// weapon it wields in the knife's place while the dead rise, how near the animal it swings from, and the attacks its
	/// village life follows
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC or NPC viking wield the village's butcher knife it took from a chest against the livestock it's
		/// slaughtering, while the knife has durability left (see VillageLife.ButcherKnifeRun) - and without one, while
		/// Zombie Apocalypse is running, a silver weapon, so the animal stays dead (see VillageLife.StrikeWith)
		/// </summary>
		/// <param name="weapon">Set to the knife or silver weapon, or left as it is</param>
		partial void SlaughterWeapon(ref ItemDrop.ItemData weapon)
		{
			VillageLife own = life as VillageLife;
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			if (own == null || !own.Slaughtering(target))
			{
				return;
			}
			ItemDrop.ItemData knife = own.OwnButcherKnife(true);
			if (knife != null)
			{
				weapon = knife;
				return;
			}
			ItemDrop.ItemData silver = (ZombieLink.Active() ? SilverWeapon() : null);
			if (silver != null)
			{
				weapon = silver;
			}
		}

		/// <summary>
		/// The livestock the viking is slaughtering, since when it has been within the game's range of it without its swing
		/// in reach, or -1 while it hasn't (see SlaughterSwing.HeldOff), and the colliders of the animal's body
		/// </summary>
		private Character swungAt;
		private float heldOffSince = -1f;
		private readonly List<Collider> animalBody = new List<Collider>();

		/// <summary>
		/// Has a PC or NPC viking walk up to the livestock it's slaughtering until its swing reaches the animal's body,
		/// from its side as well as its ends (see SlaughterSwing)
		/// </summary>
		/// <param name="attack">The attack of the melee weapon in its hands</param>
		/// <param name="range">The reach of its swing, set to the range its AI swings from</param>
		partial void SlaughterRange(Attack attack, ref float range)
		{
			Character animal = ((ai != null) ? ai.GetTargetCreature() : null);
			if (!(life is VillageLife own) || !own.Slaughtering(animal))
			{
				swungAt = null;
				return;
			}
			if (animal != swungAt)
			{
				swungAt = animal;
				heldOffSince = -1f;
			}
			float measured = Vector3.Distance(animal.transform.position, humanoid.transform.position) - animal.GetRadius();
			AnimalAhead(attack, animal, out float ahead, out float gap);
			bool nearEnough = SlaughterSwing.NearEnough(ahead, gap, range, humanoid.m_collider.radius * humanoid.transform.localScale.x);
			if (nearEnough || measured >= range)
			{
				heldOffSince = -1f;
			}
			else if (heldOffSince < 0f)
			{
				heldOffSince = Time.time;
			}
			range = SlaughterSwing.Range(measured, range, nearEnough, SlaughterSwing.HeldOff(heldOffSince, Time.time));
		}

		/// <summary>
		/// Measures how far an animal's body is from the viking's middle, at the heights its swing sweeps (see
		/// Attack.DoMeleeAttack)
		/// </summary>
		/// <param name="attack">The attack it swings with</param>
		/// <param name="animal">The animal</param>
		/// <param name="ahead">Set to how far the body is along the way to the animal's middle, or infinity when no
		/// height meets it</param>
		/// <param name="gap">Set to how far the nearest part of the body is</param>
		private void AnimalAhead(Attack attack, Character animal, out float ahead, out float gap)
		{
			ahead = float.PositiveInfinity;
			gap = float.PositiveInfinity;
			Vector3 feet = humanoid.transform.position;
			Vector3 toward = animal.transform.position - feet;
			toward.y = 0f;
			float length = toward.magnitude;
			animal.GetComponentsInChildren(animalBody);
			foreach (Collider part in animalBody)
			{
				if (part.isTrigger || !part.enabled)
				{
					continue;
				}
				for (int i = 0; i < 3; i++)
				{
					float height = attack.m_attackHeight + ((i == 0) ? 0f : ((i == 1) ? attack.m_attackHeightChar1 : attack.m_attackHeightChar2));
					Vector3 from = feet + Vector3.up * height;
					gap = Mathf.Min(gap, Vector3.Distance(from, part.ClosestPoint(from)));
					if (length > 0.01f && part.Raycast(new Ray(from, toward / length), out RaycastHit hit, length))
					{
						ahead = Mathf.Min(ahead, hit.distance);
					}
				}
			}
		}

		/// <summary>
		/// Finds a silver weapon the viking can fight with - one whose hits deal spirit damage, as Zombie Apocalypse's
		/// silver-lined weapons do, so a creature it slays stays dead - a melee weapon ahead of a bow or crossbow
		/// </summary>
		/// <returns>The weapon, or null when it has none</returns>
		internal ItemDrop.ItemData SilverWeapon()
		{
			ItemDrop.ItemData ranged = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!CanUse(item) || item.GetDamage().m_spirit <= 0f)
				{
					continue;
				}
				if (!IsRanged(item))
				{
					return(item);
				}
				if (ranged == null)
				{
					ranged = item;
				}
			}
			return(ranged);
		}

		/// <summary>
		/// Hands an attack the viking just started to its village life (see VillageLife.NoteAttackStarted)
		/// </summary>
		partial void AttackStarted()
		{
			if (life is VillageLife own)
			{
				own.NoteAttackStarted();
			}
		}
	}
}
