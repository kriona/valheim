using HarmonyLib;
using Kriona.Shared;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Gives the game's own valkyries a color each as they load, on every client - while the mod is off too, so those
	/// already loaded have one once it's turned on (see ValkyrieColor)
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	[KeepPatched]
	internal static class ValkyrieColorPatch
	{
		/// <summary>
		/// Adds the color to a valkyrie once her ZDO is there to hold it
		/// </summary>
		/// <param name="__instance">The object that loaded</param>
		private static void Postfix(ZNetView __instance)
		{
			if (__instance.IsValid() && ValkyrieColor.IsGameValkyrie(__instance.GetZDO()) && __instance.GetComponent<ValkyrieColor>() == null)
			{
				__instance.gameObject.AddComponent<ValkyrieColor>();
			}
		}
	}
}
