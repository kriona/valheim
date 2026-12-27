using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Logs a zone getting a second terrain compiler (see TerrainCopies)
	/// </summary>
	[HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.Awake))]
	internal static class TerrainCopyMadePatch
	{
		/// <summary>
		/// Logs it once the game has noted the two
		/// </summary>
		/// <param name="__instance">The compiler just made</param>
		private static void Postfix(TerrainComp __instance)
		{
			TerrainCopies.NoteMade(__instance);
		}
	}

	/// <summary>
	/// Takes away extra copies of a zone's terrain compiler before the game destroys one with its save (see
	/// TerrainCopies)
	/// </summary>
	[HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.TryCleanInvalidTCs))]
	internal static class TerrainCopyCleanPatch
	{
		/// <summary>
		/// Takes them away
		/// </summary>
		private static void Prefix()
		{
			TerrainCopies.DropExtras();
		}
	}
}
