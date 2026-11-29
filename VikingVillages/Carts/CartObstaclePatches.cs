using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Gives each cart its carving obstacle as it wakes, so the vikings find their way around it (see CartObstacle)
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.Awake))]
	public static class CartObstaclePatch
	{
		/// <summary>
		/// Adds the obstacle once the cart has set itself up
		/// </summary>
		/// <param name="__instance">The cart</param>
		private static void Postfix(Vagon __instance)
		{
			CartObstacle.Add(__instance);
		}
	}
}
