using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has a village's own piece drop all of what it's built from when it breaks or is taken down, as a player's piece
	/// does, putting its boss drops into the village's hidden store rather than on the ground (see PieceDrops)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
	public static class PieceDropPatch
	{
		/// <summary>
		/// Takes the boss drops out of what a village's piece drops, into the village's store, and has the game count it
		/// as placed by a player while it drops the rest
		/// </summary>
		/// <param name="__instance">The piece breaking</param>
		/// <param name="__state">Set to what the piece drops as it's built, to put back after, or null when it's no
		/// village's own</param>
		private static void Prefix(Piece __instance, out Piece.Requirement[] __state)
		{
			__state = null;
			if (ZoneSystem.instance == null || ZoneSystem.instance.GetGlobalKey(__instance.FreeBuildKey()))
			{
				return;
			}
			Village village = PieceDrops.VillageOf(__instance);
			if (village == null)
			{
				// One outside its village, like those of a city's farm in the Meadows
				if (PieceDrops.BuiltAway(__instance))
				{
					PieceDrops.Dropping = __instance;
				}
				return;
			}
			__state = __instance.m_resources;
			__instance.m_resources = PieceDrops.KeepBossDrops(village, __instance);
			PieceDrops.Dropping = __instance;
		}

		/// <summary>
		/// Puts back what the piece drops as it's built
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__state">What it drops as it's built, or null when it's no village's own</param>
		private static void Finalizer(Piece __instance, Piece.Requirement[] __state)
		{
			if (__state != null)
			{
				__instance.m_resources = __state;
			}
			PieceDrops.Dropping = null;
		}
	}

	/// <summary>
	/// Counts a village's own piece as placed by a player while it drops what it's built from, so it drops all of it
	/// rather than the third the game drops for the pieces of the world's ruins (see PieceDropPatch)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.IsPlacedByPlayer))]
	public static class PieceDropPlacedPatch
	{
		/// <summary>
		/// Answers true for the village's piece dropping just now
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="__result">Whether a player placed it</param>
		private static void Postfix(Piece __instance, ref bool __result)
		{
			if (PieceDrops.Dropping != null && PieceDrops.Dropping == __instance)
			{
				__result = true;
			}
		}
	}
}
