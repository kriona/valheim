using HarmonyLib;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Moves the hammer's Dvergr pieces into the Dvergr category before its pieces are sorted into their categories (see
	/// DvergrCategory.Sort)
	/// </summary>
	[HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
	public static class DvergrCategorySortPatch
	{
		/// <summary>
		/// Moves them
		/// </summary>
		/// <param name="__instance">The piece list being sorted</param>
		private static void Prefix(PieceTable __instance)
		{
			DvergrCategory.Sort(__instance);
		}
	}
}
