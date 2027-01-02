using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Registers the Ashlands Gate's prefab in each world's prefabs (see AshlandsGate) - also while the mod is turned off,
	/// so the world keeps its gates
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class AshlandsGatePrefabPatch
	{
		/// <summary>
		/// Registers the prefab once the game's own are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			AshlandsGate.Register(__instance);
		}
	}

	/// <summary>
	/// Keeps the Ashlands Gate out of the build menu unless the player has build costs turned off (see
	/// AshlandsGate.HideWithoutNoCost)
	/// </summary>
	[HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
	public static class AshlandsGateMenuPatch
	{
		/// <summary>
		/// Takes it out once the lists are made
		/// </summary>
		/// <param name="__instance">The tool's list of pieces</param>
		/// <param name="player">The player holding the tool</param>
		private static void Postfix(PieceTable __instance, Player player)
		{
			AshlandsGate.HideWithoutNoCost(__instance, player);
		}
	}
}
