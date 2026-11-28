using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The village's butcher knife a PC or NPC viking wields against the livestock it's slaughtering
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC or NPC viking wield the village's butcher knife it took from a chest against the livestock it's
		/// slaughtering, while the knife has durability left (see VillageLife.ButcherKnifeRun)
		/// </summary>
		/// <param name="weapon">Set to the knife, or left as it is</param>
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
			}
		}
	}
}
