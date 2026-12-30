using System;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Reaches Dvergr Build Pieces through its Link class, for its pieces in the blueprints and those the vikings build
	/// back, like DvergrWoodWall. They aren't among the game's prefabs - each is one of the game's pieces, marked in its
	/// ZDO with the skin that makes it a Dvergr one
	/// </summary>
	internal static class DvergrPiecesLink
	{
		private static readonly ModLink link = new ModLink("kriona.DvergrBuildPieces", "DvergrBuildPieces.Link");

		/// <summary>
		/// On a placed piece, its skin, which Dvergr Build Pieces never changes the name of
		/// </summary>
		private static readonly int SkinKey = "kriona.DvergrBuildPieces.pieceSkin".GetStableHashCode();

		/// <summary>
		/// Gets the skin a placed piece is marked with
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <returns>The skin, or 0 for a piece as the game has it</returns>
		public static int SkinOf(ZDO zdo)
		{
			return(zdo.GetInt(SkinKey));
		}

		/// <summary>
		/// Checks whether Dvergr pieces can be placed
		/// </summary>
		/// <returns>False when the mod isn't installed, or its version can't place them for another mod</returns>
		public static bool CanPlace()
		{
			return(link.Get<Func<string, Vector3, Quaternion, GameObject[]>>("Place") != null);
		}

		/// <summary>
		/// Places a Dvergr piece
		/// </summary>
		/// <param name="pieceName">The piece's name, as a blueprint has it</param>
		/// <param name="position">Where it stands</param>
		/// <param name="rotation">How it's turned</param>
		/// <returns>What was placed, 2 objects for a curved wall's halves, or null when it's not one of the mod's pieces or
		/// the installed version can't place them</returns>
		public static GameObject[] Place(string pieceName, Vector3 position, Quaternion rotation)
		{
			Func<string, Vector3, Quaternion, GameObject[]> place = link.Get<Func<string, Vector3, Quaternion, GameObject[]>>("Place");
			return((place != null) ? place(pieceName, position, rotation) : null);
		}

		/// <summary>
		/// Finds the hammer's Dvergr piece a blueprint's piece is - by its own name, or by the name of a game prop only
		/// that mod's hammer builds, like dvergrprops_wood_beam
		/// </summary>
		/// <param name="prefabName">The name, as a blueprint has it</param>
		/// <returns>The piece, whose name Place takes, or null when it's neither or the mod isn't installed</returns>
		public static GameObject PieceFor(string prefabName)
		{
			Func<string, GameObject> pieceFor = link.Get<Func<string, GameObject>>("PieceFor");
			return((pieceFor != null) ? pieceFor(prefabName) : null);
		}

		/// <summary>
		/// Finds which game prefab, with which skin, a Dvergr piece is placed as
		/// </summary>
		/// <param name="pieceName">The piece's name</param>
		/// <param name="prefab">Set to the game prefab's hash, or 0</param>
		/// <param name="skin">Set to the skin, a curved wall's first half's, or 0</param>
		/// <returns>False when it's not one of the mod's pieces or the mod isn't installed</returns>
		public static bool PlacedAs(string pieceName, out int prefab, out int skin)
		{
			Func<string, string> placedPrefab = link.Get<Func<string, string>>("PlacedPrefab");
			Func<string, int> skinOf = link.Get<Func<string, int>>("SkinOf");
			string placed = ((placedPrefab != null) ? placedPrefab(pieceName) : null);
			prefab = ((placed != null) ? placed.GetStableHashCode() : 0);
			skin = ((placed != null && skinOf != null) ? skinOf(pieceName) : 0);
			return(skin != 0);
		}

		/// <summary>
		/// Gets the name of the Dvergr piece a placed piece is
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">Its skin</param>
		/// <returns>The name, or null when it's not one or the mod isn't installed</returns>
		public static string NameOf(int prefab, int skin)
		{
			Func<int, int, string> nameOf = ((skin != 0) ? link.Get<Func<int, int, string>>("NameOf") : null);
			return((nameOf != null) ? nameOf(prefab, skin) : null);
		}

		/// <summary>
		/// Checks whether a placed piece is a curved wall's second half, which the hammer places along with the first
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">Its skin</param>
		/// <returns>True when it is</returns>
		public static bool IsSecondHalf(int prefab, int skin)
		{
			Func<int, int, bool> isSecondHalf = ((skin != 0) ? link.Get<Func<int, int, bool>>("IsSecondHalf") : null);
			return(isSecondHalf != null && isSecondHalf(prefab, skin));
		}

		/// <summary>
		/// Gets what a placed Dvergr piece costs
		/// </summary>
		/// <param name="prefab">The placed game prefab's hash</param>
		/// <param name="skin">Its skin</param>
		/// <returns>What it costs, or null when it's not one or the mod isn't installed</returns>
		public static Piece.Requirement[] CostOf(int prefab, int skin)
		{
			Func<int, int, Piece.Requirement[]> costOf = ((skin != 0) ? link.Get<Func<int, int, Piece.Requirement[]>>("CostOf") : null);
			return((costOf != null) ? costOf(prefab, skin) : null);
		}

		/// <summary>
		/// Lists the Dvergr pieces the hammer builds
		/// </summary>
		/// <returns>The pieces, or none when the mod isn't installed</returns>
		public static GameObject[] HammerPieces()
		{
			Func<GameObject[]> hammerPieces = link.Get<Func<GameObject[]>>("HammerPieces");
			return((hammerPieces != null) ? hammerPieces() : new GameObject[0]);
		}

		/// <summary>
		/// Makes a game piece, marked with a skin before it wakes, since that's when Dvergr Build Pieces dresses it - a
		/// single half for a curved wall
		/// </summary>
		/// <param name="prefab">The game's prefab</param>
		/// <param name="skin">The skin, or 0 for a piece as the game has it</param>
		/// <param name="position">Where it stands</param>
		/// <param name="rotation">How it's turned</param>
		/// <returns>The piece</returns>
		public static GameObject Create(GameObject prefab, int skin, Vector3 position, Quaternion rotation)
		{
			ZNetView view = prefab.GetComponent<ZNetView>();
			if (skin == 0 || view == null)
			{
				return(UnityEngine.Object.Instantiate(prefab, position, rotation));
			}
			int hash = prefab.name.GetStableHashCode();
			ZDO zdo = ZDOMan.instance.CreateNewZDO(position, hash);
			zdo.Persistent = view.m_persistent;
			zdo.Type = view.m_type;
			zdo.Distant = view.m_distant;
			zdo.SetPrefab(hash);
			zdo.SetRotation(rotation);
			zdo.Set(SkinKey, skin);
			if (prefab.GetComponent<Container>() != null)
			{
				// A chest marked as having had its default items starts without the Dvergr's loot
				zdo.Set(ZDOVars.s_addedDefaultItems, true);
			}
			return(ZNetScene.instance.CreateObject(zdo));
		}
	}
}
