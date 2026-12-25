using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using Kriona.Shared;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Puts every Dvergr piece on the hammer in a Dvergr category of its own - the Dvergr wood pieces, the game's Dvergr
	/// pieces and those other mods add, found by "dvergr" or "dverger" in their prefab names. Jotunn shows the category
	/// as a tag in the build menu, or a tab in the game's old one. Without Jotunn the pieces stay in their categories and
	/// DvergrTag lists them. The category is there only while the Dvergr wood pieces are buildable
	/// </summary>
	/// <remarks>
	/// The category is Jotunn's, made through PieceManager.AddPieceCategory by reflection, so the mod doesn't need Jotunn.
	/// Each piece is moved as the hammer's pieces are sorted into their categories (see Sort), which catches pieces other
	/// mods put on the hammer late, and each one's own category is kept to put back as the mod is turned off
	/// </remarks>
	internal static class DvergrCategory
	{
		/// <summary>
		/// Jotunn's plugin ID, its manager of pieces, and the category's name
		/// </summary>
		public const string JotunnGuid = "com.jotunn.jotunn";
		private const string PieceManagerType = "Jotunn.Managers.PieceManager";
		internal const string CategoryName = "Dvergr";

		/// <summary>
		/// What a piece's prefab name holds to be a Dvergr piece, in lower case - the game spells it both ways, and its
		/// hexagonal gate, a Dvergr Town piece (see HexagonalGate), holds neither
		/// </summary>
		private static readonly string[] DvergrNames = { "dvergr", "dverger", HexagonalGate.PrefabName };

		/// <summary>
		/// The category, once Jotunn has made it, and whether it's been asked for
		/// </summary>
		private static Piece.PieceCategory? category;
		private static bool asked;

		/// <summary>
		/// The category each piece moved had before
		/// </summary>
		private static readonly Dictionary<Piece, Piece.PieceCategory> moved = new Dictionary<Piece, Piece.PieceCategory>();

		/// <summary>
		/// Moves the Dvergr pieces on a piece list into the category, when it's the hammer's and Jotunn has made it, while
		/// the Dvergr wood pieces are buildable (see DvergrPieces.Buildable) - putting them back in their own categories
		/// while they aren't
		/// </summary>
		/// <param name="table">The piece list being sorted into its categories</param>
		public static void Sort(PieceTable table)
		{
			if (!ModSwitch.IsOn || table == null || table != DvergrPieces.Hammer)
			{
				return;
			}
			if (!DvergrPieces.Buildable())
			{
				PutBack();
				return;
			}
			Piece.PieceCategory? found = Category();
			if (found == null)
			{
				return;
			}
			Piece.PieceCategory dvergr = found.Value;
			foreach (UnityEngine.GameObject prefab in table.m_pieces)
			{
				Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
				if (piece == null || piece.m_category == dvergr || !IsDvergr(prefab.name))
				{
					continue;
				}
				moved[piece] = piece.m_category;
				piece.m_category = dvergr;
			}
		}

		/// <summary>
		/// Puts every piece moved back in its own category, as the mod is turned off
		/// </summary>
		public static void PutBack()
		{
			foreach (KeyValuePair<Piece, Piece.PieceCategory> entry in moved)
			{
				if (entry.Key != null)
				{
					entry.Key.m_category = entry.Value;
				}
			}
			moved.Clear();
		}

		/// <summary>
		/// Checks whether a prefab name is a Dvergr piece's
		/// </summary>
		/// <param name="prefabName">The name</param>
		/// <returns>True when it holds one of DvergrNames in any case</returns>
		internal static bool IsDvergr(string prefabName)
		{
			if (string.IsNullOrEmpty(prefabName))
			{
				return(false);
			}
			string lower = prefabName.ToLowerInvariant();
			return(Array.Exists(DvergrNames, (string name) => lower.Contains(name)));
		}

		/// <summary>
		/// Checks whether Jotunn shows the category
		/// </summary>
		/// <returns>True when it made it</returns>
		public static bool IsShownByJotunn()
		{
			return(Category() != null);
		}

		/// <summary>
		/// Gets the category, having Jotunn make it the first time
		/// </summary>
		/// <returns>The category, or null when Jotunn isn't installed or couldn't make it</returns>
		private static Piece.PieceCategory? Category()
		{
			if (asked)
			{
				return(category);
			}
			asked = true;
			if (!Chainloader.PluginInfos.TryGetValue(JotunnGuid, out PluginInfo jotunn) || jotunn.Instance == null)
			{
				return(null);
			}
			try
			{
				Type manager = jotunn.Instance.GetType().Assembly.GetType(PieceManagerType);
				object instance = manager?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
				MethodInfo add = manager?.GetMethod("AddPieceCategory", new[] { typeof(string) });
				if (instance == null || add == null)
				{
					Plugin.Log.LogWarning("Couldn't add the Dvergr category to the build menu - this version of Jotunn has no PieceManager.AddPieceCategory");
					return(null);
				}
				category = (Piece.PieceCategory)add.Invoke(instance, new object[] { CategoryName });
				Plugin.Log.LogInfo("Added the Dvergr category to the build menu through Jotunn");
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't add the Dvergr category to the build menu through Jotunn: " + e.Message);
			}
			return(category);
		}
	}
}
