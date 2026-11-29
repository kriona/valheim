using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The training dummy a PC viking spars with (see VillageLife.TrainJob) - it wields the melee weapon it would fight
	/// the dummy with, or its bow when it trains its archery, and blocks the dummy's blows as it does an enemy's
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC viking sparring with a training dummy wield its best melee weapon against it, or its bow when it
		/// trains its archery
		/// </summary>
		/// <param name="weapon">Set to the weapon, or left as it is when it isn't sparring or has none</param>
		partial void SparringWeapon(ref ItemDrop.ItemData weapon)
		{
			VillageLife own = life as VillageLife;
			Character dummy = ((own != null) ? own.SparringPartner() : null);
			if (dummy == null)
			{
				return;
			}
			ItemDrop.ItemData chosen = (own.SparringWithBow() ? TrainingBow() : BestWeapon(true, Resistances(dummy)));
			if (chosen != null)
			{
				weapon = chosen;
			}
		}

		/// <summary>
		/// Checks whether the viking has a melee weapon to spar with a training dummy hand to hand
		/// </summary>
		/// <returns>True when it has</returns>
		public bool HasMeleeWeapon()
		{
			return(GetData() != null && BestWeapon(true) != null);
		}

		/// <summary>
		/// Finds the bow the viking trains its archery with - a bow of its own that shoots arrows, whether it has arrows
		/// or not, since it crafts wooden ones to train with. A crossbow, which shoots bolts, doesn't count
		/// </summary>
		/// <returns>The bow, or null when it has none</returns>
		public ItemDrop.ItemData TrainingBow()
		{
			if (GetData() == null)
			{
				return(null);
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_skillType == Skills.SkillType.Bows && CanUse(item, false))
				{
					return(item);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking has anything to train with on a training dummy - a melee weapon, or a bow
		/// </summary>
		/// <returns>True when it has</returns>
		public bool HasSparringWeapon()
		{
			return(HasMeleeWeapon() || TrainingBow() != null);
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
