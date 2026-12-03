using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the people of a village this client owns out of the cores of those they squeeze past, each physics step
	/// once the game has set how fast they walk (see CrowdPassing)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
	public static class CrowdPassingFixedPatch
	{
		/// <summary>
		/// Moves the creature out of the cores it's in and eases it apart from those it passed into
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="dt">The physics step, in seconds</param>
		private static void Postfix(Character __instance, float dt)
		{
			CrowdPassing.FixedStep(__instance, dt);
		}
	}
}
