using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The spells a PC viking who's a mage shields its fellows with, cast from a player's Staff of Protection, whose
	/// shield soaks up damage, or Northern Vengeance, whose orbs strike back at whoever hits the one they circle
	/// </summary>
	internal static class MageWards
	{
		/// <summary>
		/// Gets the area a staff's spell takes in
		/// </summary>
		/// <param name="staff">The staff</param>
		/// <returns>The area, or null when the staff casts none</returns>
		public static Aoe Area(ItemDrop.ItemData staff)
		{
			GameObject spell = staff.m_shared.m_attack.m_attackProjectile;
			return((spell != null) ? spell.GetComponent<Aoe>() : null);
		}

		/// <summary>
		/// Checks whether a hit only shields what it lands on, cast by a PC viking - it does no damage and carries the
		/// effect of one of the two staffs
		/// </summary>
		/// <param name="hit">The hit, or null</param>
		/// <returns>True when it does</returns>
		public static bool IsWard(HitData hit)
		{
			if (hit == null || hit.m_statusEffectHash == 0 || hit.GetTotalDamage() > 0f || ObjectDB.instance == null || !(hit.GetAttacker() is PCVikingBody))
			{
				return(false);
			}
			StatusEffect effect = ObjectDB.instance.GetStatusEffect(hit.m_statusEffectHash);
			return(effect is SE_Shield || effect is SE_React);
		}
	}
}
