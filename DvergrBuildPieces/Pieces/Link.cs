using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// What other mods ask Dvergr Build Pieces through reflection, so they never reference its types - Snap Points asks
	/// for its pieces for the hammer and which game prefab each places, and Viking Villages has it place the Dvergr
	/// pieces in its blueprints and asks what they cost, so its vikings can build them back. A method here is never
	/// removed or renamed, and its parameters and return type never change, so every released version of the mods asking
	/// keeps working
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

		/// <summary>
		/// Places one of the mod's pieces, as a blueprint's piece is placed, owned by this client and with no creator -
		/// marked while the mod is off too, so it's a Dvergr piece once it's back on
		/// </summary>
		/// <param name="pieceName">The piece's name, as a blueprint has it</param>
		/// <param name="position">Where it stands</param>
		/// <param name="rotation">How it's turned</param>
		/// <returns>What was placed, a curved wall's two halves or one object for any other, or null when it's not one of the
		/// mod's pieces or no world is loaded</returns>
		public static GameObject[] Place(string pieceName, Vector3 position, Quaternion rotation)
		{
			DvergrPieces.Kind kind = DvergrPieces.ByCopy(pieceName.GetStableHashCode());
			return((kind != null) ? BlueprintPlacing.Place(kind, position, rotation) : null);
		}

		/// <summary>
		/// Finds the hammer's piece a blueprint's piece is - by its own name, or by the name of a game prop with no Piece,
		/// which the hammer only builds as one of the mod's pieces
		/// </summary>
		/// <param name="prefabName">The piece's or prop's name, as a blueprint has it</param>
		/// <returns>The piece, whose name Place takes, or null when it's neither</returns>
		public static GameObject PieceFor(string prefabName)
		{
			int hash = prefabName.GetStableHashCode();
			DvergrPieces.Kind kind = DvergrPieces.ByCopy(hash);
			if (kind == null)
			{
				GameObject prop = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(hash) : null);
				kind = ((prop != null && prop.GetComponent<Piece>() == null) ? DvergrProps.Of(hash, DvergrPieces.Kinds) : null);
			}
			return((kind != null) ? kind.Prefab : null);
		}

		/// <summary>
		/// Gets the skin a placed piece's ZDO is marked with for one of the mod's pieces
		/// </summary>
		/// <param name="pieceName">The piece's name</param>
		/// <returns>The skin, a curved wall's first half's, or 0 when it's not one of the mod's pieces</returns>
		public static int SkinOf(string pieceName)
		{
			DvergrPieces.Kind kind = DvergrPieces.ByCopy(pieceName.GetStableHashCode());
			return((kind != null) ? kind.Skin : 0);
		}

		/// <summary>
		/// Gets the name of the mod's piece a placed piece is
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">The skin its ZDO is marked with</param>
		/// <returns>The name, the whole curved wall's for either half, or null when it's not one of the mod's pieces</returns>
		public static string NameOf(int prefab, int skin)
		{
			DvergrPieces.Kind kind = DvergrPieces.BySource(prefab, skin, out int _);
			return((kind != null) ? kind.PrefabName : null);
		}

		/// <summary>
		/// Checks whether a placed piece is a curved wall's second half, which the hammer places along with the first
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">The skin its ZDO is marked with</param>
		/// <returns>True when it is</returns>
		public static bool IsSecondHalf(int prefab, int skin)
		{
			return(DvergrPieces.BySource(prefab, skin, out int mirror) != null && mirror < 0);
		}

		/// <summary>
		/// Gets what a placed piece costs, which is what it drops when it breaks
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">The skin its ZDO is marked with</param>
		/// <returns>What it costs, one half's share for half of a curved wall, or null when it's not one of the mod's
		/// pieces</returns>
		public static Piece.Requirement[] CostOf(int prefab, int skin)
		{
			DvergrPieces.Kind kind = DvergrPieces.BySource(prefab, skin, out int _);
			GameObject source = ((kind != null && ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			return((source != null) ? DvergrPieces.CostOf(kind, source.GetComponent<Piece>()) : null);
		}
	}
}
