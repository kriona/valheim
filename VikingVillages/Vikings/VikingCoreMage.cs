using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What a PC viking who's a mage does in Viking Villages alone - taking the staff it shields its fellows with in hand
	/// while it casts (see VillageLife.UpdateWard) - and which are mages, from their ZDOs
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// On a PC viking whose gear isn't rolled yet, that it's to be rolled as a mage - one of a harbor's Watch (see
		/// CityProfessions.Assign), or one spawned as a mage (see VikingSpawnCommand)
		/// </summary>
		public static readonly int BecomesMageKey = "kriona.VikingVillages.vikingBecomesMage".GetStableHashCode();

		/// <summary>
		/// Checks whether a PC viking or PC Dvergr is a mage, from its ZDO - one whose gear holds a mage's staff of its own,
		/// or one marked to be rolled as a mage
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsMage(ZDO zdo)
		{
			if (PCDvergrMage.Of(zdo) != PCDvergrMage.None)
			{
				return(true);
			}
			Inventory inventory = SavedInventory(zdo);
			return((inventory != null) ? HasMageStaff(inventory) : zdo.GetBool(BecomesMageKey));
		}

		/// <summary>
		/// Finds the staff a mage is shielding its fellows with
		/// </summary>
		/// <param name="staff">Set to the staff, or left as it is while it isn't</param>
		partial void CastingStaff(ref ItemDrop.ItemData staff)
		{
			ItemDrop.ItemData casting = ((life is VillageLife villageLife) ? villageLife.WardInHand() : null);
			if (casting != null)
			{
				staff = casting;
			}
		}
	}
}
