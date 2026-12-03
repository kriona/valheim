using HarmonyLib;

namespace Kriona.Ground
{
	/// <summary>
	/// Notes each fire as it wakes, so paths bend around it (see FireSafety)
	/// </summary>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Awake))]
	internal static class FireRegisterPatch
	{
		/// <summary>
		/// Notes the fire
		/// </summary>
		/// <param name="__instance">The fire</param>
		private static void Postfix(Fireplace __instance)
		{
			FireSafety.Register(__instance);
		}
	}
}
