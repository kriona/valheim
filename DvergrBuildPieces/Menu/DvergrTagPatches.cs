using System.Collections.Generic;
using HarmonyLib;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Adds the Dvergr tag after the build menu's other categories (see DvergrTag)
	/// </summary>
	[HarmonyPatch(typeof(ByUsagePieceList), nameof(ByUsagePieceList.UpdateAvailableTags))]
	public static class DvergrTagAddPatch
	{
		/// <summary>
		/// Adds the tag
		/// </summary>
		/// <param name="__instance">The menu's categories</param>
		/// <param name="pieceTable">The tool's piece list</param>
		private static void Postfix(ByUsagePieceList __instance, PieceTable pieceTable)
		{
			if (DvergrTag.IsShown(pieceTable))
			{
				__instance.m_availableTags.Add(DvergrTag.Id);
			}
		}
	}

	/// <summary>
	/// Names the Dvergr tag, whose ID isn't a place in the game's list of names
	/// </summary>
	[HarmonyPatch(typeof(ByUsagePieceList), nameof(ByUsagePieceList.GetTagDisplayName))]
	public static class DvergrTagNamePatch
	{
		/// <summary>
		/// Names the tag
		/// </summary>
		/// <param name="__instance">The menu's categories</param>
		/// <param name="index">The tag's place in the menu</param>
		/// <param name="__result">Set to the name when it's the Dvergr tag</param>
		/// <returns>False when it's the Dvergr tag, skipping the game's lookup</returns>
		private static bool Prefix(ByUsagePieceList __instance, int index, ref string __result)
		{
			if (__instance.m_availableTags[index] != DvergrTag.Id)
			{
				return(true);
			}
			__result = DvergrCategory.CategoryName;
			return(false);
		}
	}

	/// <summary>
	/// Lists the Dvergr pieces while the Dvergr tag is picked
	/// </summary>
	[HarmonyPatch(typeof(ByUsagePieceList), nameof(ByUsagePieceList.GetAvailablePiecesWithTag))]
	public static class DvergrTagPiecesPatch
	{
		/// <summary>
		/// Lists them
		/// </summary>
		/// <param name="tagId">The picked tag's ID</param>
		/// <param name="pieceTable">The tool's piece list</param>
		/// <param name="resultOut">Gets the pieces</param>
		/// <returns>False when it's the Dvergr tag, skipping the game's lookup</returns>
		private static bool Prefix(int tagId, PieceTable pieceTable, IList<Piece> resultOut)
		{
			if (tagId != DvergrTag.Id)
			{
				return(true);
			}
			DvergrTag.AddPieces(pieceTable, resultOut);
			return(false);
		}
	}
}
