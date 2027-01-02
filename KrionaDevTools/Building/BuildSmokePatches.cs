using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Fades the smoke of each piece built or repaired (see BuildSmoke) - TimedDestruction is on every effect for placing
	/// a piece, whoever placed it
	/// </summary>
	[HarmonyPatch(typeof(TimedDestruction), nameof(TimedDestruction.Awake))]
	public static class BuildSmokePatch
	{
		/// <summary>
		/// Fades the effect's smoke
		/// </summary>
		/// <param name="__instance">The effect's timer</param>
		private static void Postfix(TimedDestruction __instance)
		{
			BuildSmoke.Fade(__instance.gameObject);
		}
	}
}
