using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Notes that the local player is placing a piece, for kri_vv_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class UndoPlacePatch
	{
		/// <summary>
		/// Notes that the local player is placing a piece
		/// </summary>
		/// <param name="__instance">The player placing it</param>
		private static void Prefix(Player __instance)
		{
			UndoHistory.Placing = (__instance == Player.m_localPlayer);
		}

		/// <summary>
		/// Notes that the placing is over, whether or not it went through
		/// </summary>
		private static void Finalizer()
		{
			UndoHistory.Placing = false;
		}
	}

	/// <summary>
	/// Notes the piece the local player places, as the game gives it its builder, for kri_vv_undo's history (see
	/// UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
	public static class UndoPlacedPatch
	{
		/// <summary>
		/// Notes the piece, when the local player is placing it
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(Piece __instance)
		{
			if (UndoHistory.Placing)
			{
				UndoHistory.Placing = false;
				UndoHistory.NotePlaced(__instance);
			}
		}
	}

	/// <summary>
	/// Notes that the local player is taking a piece down with the hammer, and once it's gone, what it dropped, for
	/// kri_vv_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	public static class UndoRemovePatch
	{
		/// <summary>
		/// Notes that the local player is taking a piece down
		/// </summary>
		/// <param name="__instance">The player taking it down</param>
		private static void Prefix(Player __instance)
		{
			UndoHistory.Removing = (__instance == Player.m_localPlayer);
		}

		/// <summary>
		/// Notes what the piece dropped once it's gone, whether or not it went
		/// </summary>
		private static void Finalizer()
		{
			UndoHistory.Removing = false;
			UndoHistory.EndRemove();
		}
	}

	/// <summary>
	/// Notes the piece the local player takes down with the hammer as it starts to go, for kri_vv_undo's history (see
	/// UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Remove))]
	public static class UndoRemovedPatch
	{
		/// <summary>
		/// Notes the piece, when the local player is taking it down
		/// </summary>
		/// <param name="__instance">The piece's wear</param>
		private static void Prefix(WearNTear __instance)
		{
			if (UndoHistory.Removing)
			{
				UndoHistory.Removing = false;
				UndoHistory.BeginRemove(__instance);
			}
		}
	}

	/// <summary>
	/// Notes the network objects made while a piece the local player takes down goes - the items and loot sacks it
	/// drops - for kri_vv_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	public static class UndoMadePatch
	{
		/// <summary>
		/// Notes the object, when a piece is going
		/// </summary>
		/// <param name="__instance">The object's network view</param>
		private static void Postfix(ZNetView __instance)
		{
			UndoHistory.NoteMade(__instance);
		}
	}
}
