using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the large Dvergr poles a harbor stands on from wearing in the water and rain, as the marble pillars under them
	/// don't either (see HarborWearPatches)
	/// </summary>
	internal static class HarborWear
	{
		/// <summary>
		/// The game's large Dvergr pole, which Dvergr Build Pieces' Dvergr Wood Pole (Large) is placed as
		/// </summary>
		private static readonly int LargePole = "dvergrprops_wood_pole".GetStableHashCode();

		/// <summary>
		/// Checks whether a piece is one of a harbor's large poles, standing where its water is kept calm (see CalmWater)
		/// </summary>
		/// <param name="wear">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool Spares(WearNTear wear)
		{
			return(CalmWater.Any && wear.m_nview != null && wear.m_nview.IsValid() && wear.m_nview.GetZDO().GetPrefab() == LargePole && CalmWater.Near(wear.transform.position, 0f));
		}
	}
}
