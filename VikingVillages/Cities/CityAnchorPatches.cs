using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Registers the cities' anchor in each world's prefabs (see CityAnchor) - also while the mod is turned off, so the
	/// world keeps the cities' anchors
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class CityAnchorPrefabPatch
	{
		/// <summary>
		/// Registers the prefab once the game's own are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			CityAnchor.Register(__instance);
		}
	}
}
