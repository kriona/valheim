using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Registers the village deer's snort in each world's prefabs (see DeerSnort) - also while the mod is turned off, so
	/// a snort playing as it's turned off isn't a missing prefab
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class DeerSnortPrefabPatch
	{
		/// <summary>
		/// Registers the prefab once the game's own are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			DeerSnort.Register(__instance);
		}
	}
}
