using HarmonyLib;
using Kriona.Shared;

namespace DvergrWood
{
	/// <summary>
	/// Makes the hammer's Dvergr wood pieces as each world loads (see DvergrPieces) - also while the mod is turned off,
	/// so they're there to put on the hammer once it's on
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class DvergrPiecesPrefabPatch
	{
		/// <summary>
		/// Makes them once the game's prefabs are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			DvergrPieces.Register(__instance);
		}
	}

	/// <summary>
	/// Places the game's wood piece for a Dvergr wood piece picked on the hammer (see DvergrPieces.Placing)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class DvergrPiecesPlacePatch
	{
		/// <summary>
		/// Swaps the Dvergr piece for the game's piece
		/// </summary>
		/// <param name="piece">The piece being placed</param>
		private static void Prefix(ref Piece piece)
		{
			DvergrPieces.Placing(ref piece);
		}

		/// <summary>
		/// Forgets the piece being placed, even when placing it failed
		/// </summary>
		private static void Finalizer()
		{
			DvergrPieces.DonePlacing();
		}
	}

	/// <summary>
	/// Marks and dresses the game's piece just placed for a Dvergr piece, which the game sets the creator of right after
	/// making it (see DvergrPieces.Placed)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
	public static class DvergrPiecesCreatorPatch
	{
		/// <summary>
		/// Marks and dresses it
		/// </summary>
		/// <param name="__instance">The piece just placed</param>
		private static void Postfix(Piece __instance)
		{
			DvergrPieces.Placed(__instance);
		}
	}

	/// <summary>
	/// Dresses each Dvergr wood piece as it loads (see DvergrPieces.Loaded)
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	public static class DvergrPiecesLoadPatch
	{
		/// <summary>
		/// Dresses it once its ZDO is in
		/// </summary>
		/// <param name="__instance">The object's ZNetView</param>
		private static void Postfix(ZNetView __instance)
		{
			DvergrPieces.Loaded(__instance);
		}
	}
}
