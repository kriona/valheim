using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using Kriona.Shared;

namespace BuildWater
{
	/// <summary>
	/// Puts the water pieces in a Water category of their own. Jotunn shows the category as a tag in the build menu, or a
	/// tab in the game's old one, so without Jotunn the pieces stay in the game's Misc category
	/// </summary>
	/// <remarks>
	/// The category is Jotunn's, made through PieceManager.AddPieceCategory by reflection, so the mod doesn't need Jotunn.
	/// It's asked for as the hammer's pieces are first sorted into their categories (see Sort), once Jotunn is loaded
	/// </remarks>
	internal static class WaterCategory
	{
		/// <summary>
		/// Jotunn's plugin ID, its manager of pieces, and the category's name
		/// </summary>
		public const string JotunnGuid = "com.jotunn.jotunn";
		private const string PieceManagerType = "Jotunn.Managers.PieceManager";
		private const string CategoryName = "Water";

		/// <summary>
		/// The category, once Jotunn has made it, and whether it's been asked for
		/// </summary>
		private static Piece.PieceCategory? category;
		private static bool asked;

		/// <summary>
		/// Moves the water pieces on a piece list into the category, when it's the hammer's and Jotunn has made it
		/// </summary>
		/// <param name="table">The piece list being sorted into its categories</param>
		public static void Sort(PieceTable table)
		{
			if (!ModSwitch.IsOn || table == null || table != WaterPieces.Hammer)
			{
				return;
			}
			Piece.PieceCategory? found = Category();
			if (found == null)
			{
				return;
			}
			foreach (UnityEngine.GameObject prefab in table.m_pieces)
			{
				Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
				if (WaterPieces.IsWater(piece))
				{
					piece.m_category = found.Value;
				}
			}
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
					Plugin.Log.LogWarning("Couldn't add the Water category to the build menu - this version of Jotunn has no PieceManager.AddPieceCategory");
					return(null);
				}
				category = (Piece.PieceCategory)add.Invoke(instance, new object[] { CategoryName });
				Plugin.Log.LogInfo("Added the Water category to the build menu through Jotunn");
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't add the Water category to the build menu through Jotunn: " + e.Message);
			}
			return(category);
		}
	}
}
