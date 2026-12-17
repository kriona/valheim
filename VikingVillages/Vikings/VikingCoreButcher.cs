using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The village's butcher knife a PC or NPC viking wields against the livestock it's slaughtering, or the silver
	/// weapon it wields in the knife's place while the dead rise, and the attacks its village life follows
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
