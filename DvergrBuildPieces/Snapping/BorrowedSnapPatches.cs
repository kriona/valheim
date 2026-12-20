using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives the pieces their borrowed snap points once the world has started (see BorrowedSnapPoints)
	/// </summary>
	/// <remarks>
	/// More Vanilla Build Prefabs turns its props into pieces and gives them snap points in ZoneSystem.Start, so this
	/// runs after it
	/// </remarks>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.Start))]
	public static class BorrowedSnapStartPatch
	{
		/// <summary>
		/// Gives them their snap points
		/// </summary>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix()
		{
			BorrowedSnapPoints.ApplyAll(true);
		}
	}

	/// <summary>
	/// Leaves every snap point but those taken from another piece out of the list of a piece given them, both on the
	/// piece being placed and on the pieces it could snap to
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.GetSnapPoints), new Type[] { typeof(List<Transform>) })]
	public static class BorrowedSnapPointsPatch
	{
		/// <summary>
		/// Notes how many snap points the list held before this piece's were added
		/// </summary>
		/// <param name="points">The list the piece's snap points are added to</param>
		/// <param name="__state">Set to the list's count before</param>
		private static void Prefix(List<Transform> points, out int __state)
		{
			__state = points.Count;
		}

		/// <summary>
		/// Removes the piece's other snap points when it added some taken from another piece
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="points">The list the piece's snap points were added to</param>
		/// <param name="__state">The list's count before</param>
		private static void Postfix(Piece __instance, List<Transform> points, int __state)
		{
			if (!BorrowedSnapPoints.Any || points.Count <= __state)
			{
				return;
			}
			// A built piece is looked up by its ZDO's prefab, and the placement ghost, which has no ZDO, by its name
			ZNetView nview = __instance.m_nview;
			int prefab = ((nview != null && nview.IsValid()) ? nview.GetZDO().GetPrefab() : Utils.GetPrefabName(__instance.gameObject).GetStableHashCode());
			if (!BorrowedSnapPoints.Borrows(prefab) || !AnyBorrowed(points, __state))
			{
				return;
			}
			for (int i = points.Count - 1; i >= __state; i--)
			{
				if (!BorrowedSnapPoints.IsBorrowed(points[i]))
				{
					points.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Whether any of the snap points a piece added to a list was taken from another piece
		/// </summary>
		/// <param name="points">The list</param>
		/// <param name="start">Where the piece's snap points start in it</param>
		/// <returns>True when one was</returns>
		private static bool AnyBorrowed(List<Transform> points, int start)
		{
			for (int i = start; i < points.Count; i++)
			{
				if (BorrowedSnapPoints.IsBorrowed(points[i]))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
