using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// What other mods ask Dvergr Build Pieces through reflection, so they never reference its types - Snap Points asks
	/// for its pieces for the hammer and which game prefab each places. A method here is never removed or renamed, and
	/// its parameters and return type never change, so every released version of the mods asking keeps working
	/// </summary>
	public static class Link
	{
		/// <summary>
		/// Gets the mod's pieces for the hammer, whether they're on it now or not - they're put on it only while they're
		/// buildable, which can change at any time, like when a player turns build costs off
		/// </summary>
		/// <returns>The pieces made so far, which are made as the first world loads</returns>
		public static GameObject[] HammerPieces()
		{
			List<GameObject> pieces = new List<GameObject>();
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				if (kind.Prefab != null && !kind.OffHammer)
				{
					pieces.Add(kind.Prefab);
				}
			}
			return(pieces.ToArray());
		}

		/// <summary>
		/// Finds the game prefab placed for one of the mod's pieces on the hammer - its copies aren't in ZNetScene, and
		/// each is swapped for the game's piece or prop as it's placed (see DvergrPieces)
		/// </summary>
		/// <param name="pieceName">The name of a piece on the hammer</param>
		/// <returns>The game prefab's name, or null when it's not one of the mod's pieces</returns>
		public static string PlacedPrefab(string pieceName)
		{
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				if (kind.PrefabName == pieceName)
				{
					return(kind.Source);
				}
			}
			return(null);
		}
	}
}
