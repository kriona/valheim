using HarmonyLib;

namespace BuildWater
{
	/// <summary>
	/// Moves the water pieces into the Water category as the hammer's pieces are sorted into their categories (see
	/// WaterCategory.Sort)
	/// </summary>
	[HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
	public static class WaterCategorySortPatch
	{
		/// <summary>
		/// Moves them before the pieces are sorted
		/// </summary>
		/// <param name="__instance">The piece list being sorted</param>
		private static void Prefix(PieceTable __instance)
		{
			WaterCategory.Sort(__instance);
		}
	}
}
