using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What a PC viking who's a mage does in Viking Villages alone - taking the staff it shields its fellows with in hand
	/// while it casts (see VillageLife.UpdateWard)
	/// </summary>
	internal partial class VikingCore
	{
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
