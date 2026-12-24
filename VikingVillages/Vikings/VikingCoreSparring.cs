using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The training dummy a PC viking spars with (see VillageLife.TrainJob) - it wields the best melee weapon against the
	/// dummy that's fit to train with, or its bow when it trains its archery, and blocks the dummy's blows as it does an
	/// enemy's
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC viking sparring with a training dummy wield the weapon it trains with (see
		/// VillageLife.SparringWeapon), whichever of its others would hurt the dummy more
		/// </summary>
		/// <param name="weapon">Set to the weapon, or left as it is when it isn't sparring or its weapon broke</param>
		partial void SparringWeapon(ref ItemDrop.ItemData weapon)
		{
			VillageLife own = life as VillageLife;
			ItemDrop.ItemData chosen = ((own != null && own.SparringPartner() != null) ? own.SparringWeapon() : null);
			if (chosen != null && humanoid.GetInventory().ContainsItem(chosen) && CanUse(chosen, false))
			{
				weapon = chosen;
			}
		}

		/// <summary>
		/// Finds the melee weapon the viking spars with a training dummy hand to hand with - the one that hurts it most
		/// </summary>
		/// <param name="dummy">The dummy, or null for the most damage as it is</param>
		/// <param name="fit">Checks whether a weapon is fit to train with</param>
		/// <returns>The weapon, or null when it has none</returns>
		public ItemDrop.ItemData TrainingMelee(Character dummy, System.Predicate<ItemDrop.ItemData> fit)
		{
			return((GetData() != null) ? BestWeapon(true, Resistances(dummy), fit) : null);
		}

		/// <summary>
		/// Finds the bow the viking trains its archery with - a bow of its own that shoots arrows, whether it has arrows
		/// or not, since it crafts wooden ones to train with. A crossbow, which shoots bolts, doesn't count
		/// </summary>
		/// <param name="fit">Checks whether a bow is fit to train with</param>
		/// <returns>The bow, or null when it has none</returns>
		public ItemDrop.ItemData TrainingBow(System.Predicate<ItemDrop.ItemData> fit)
		{
			if (GetData() == null)
			{
				return(null);
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_skillType == Skills.SkillType.Bows && CanUse(item, false) && fit(item))
				{
					return(item);
				}
			}
			return(null);
		}

		/// <summary>
		/// Has a PC viking sparring with a training dummy watch it for its blows to block
		/// </summary>
		/// <param name="target">Set to the dummy, or left as it is when it isn't sparring</param>
		partial void SparringTarget(ref Character target)
		{
			Character dummy = ((life is VillageLife own) ? own.SparringPartner() : null);
			if (dummy != null)
			{
				target = dummy;
			}
		}
	}
}
