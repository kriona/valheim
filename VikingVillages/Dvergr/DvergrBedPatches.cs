using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Makes the game's Dvergr bed one the Dvergr can sleep in as each world loads (see DvergrBed) - also while the mod is
	/// turned off, so those that load then have it once it's on
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class DvergrBedPrefabPatch
	{
		/// <summary>
		/// Puts the bed on the prefab once the game's own are in - before Dvergr Build Pieces copies it for the hammer, so
		/// a blueprint's Dvergr beds count as beds
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		[HarmonyPriority(Priority.First)]
		private static void Postfix(ZNetScene __instance)
		{
			DvergrBed.Register(__instance);
		}
	}
}
