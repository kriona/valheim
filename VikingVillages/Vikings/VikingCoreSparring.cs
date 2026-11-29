using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The training dummy a PC viking spars with (see VillageLife.TrainJob) - it wields the melee weapon it would fight
	/// the dummy with, and blocks the dummy's blows as it does an enemy's
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC viking sparring with a training dummy wield its best melee weapon against it
		/// </summary>
		/// <param name="weapon">Set to the weapon, or left as it is when it isn't sparring or has none</param>
		partial void SparringWeapon(ref ItemDrop.ItemData weapon)
		{
			Character dummy = ((life is VillageLife own) ? own.SparringPartner() : null);
			if (dummy == null)
			{
				return;
			}
			ItemDrop.ItemData melee = BestWeapon(true, Resistances(dummy));
			if (melee != null)
			{
				weapon = melee;
			}
		}

		/// <summary>
		/// Checks whether the viking has a melee weapon to spar with a training dummy - one with only a bow, or none, has
		/// nothing to train hand to hand
		/// </summary>
		/// <returns>True when it has</returns>
		public bool HasSparringWeapon()
		{
			return(GetData() != null && BestWeapon(true) != null);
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
