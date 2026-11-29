using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a village's calm livestock - its deer, hares and seals - from running from anyone, the way its tamed
	/// livestock stands its ground, so it stays in its pen
	/// </summary>
	[HarmonyPatch(typeof(AnimalAI), nameof(AnimalAI.UpdateAI))]
	public static class VikingCalmLivestockPatch
	{
		/// <summary>
		/// How long before the animal's AI looks again for something to run from, once it's let go of what it would run
		/// from, in seconds
		/// </summary>
		private const float LookAgain = 5f;

		/// <summary>
		/// Lets go of whatever the animal would run from, and puts off looking for something new - checking whether it's
		/// livestock only as it's about to look, or has found something
		/// </summary>
		/// <param name="__instance">The animal's AI</param>
		private static void Prefix(AnimalAI __instance)
		{
			if (__instance.m_target == null && __instance.m_updateTargetTimer > 0.5f)
			{
				return;
			}
			if (FarmSpawns.IsLivestock(__instance))
			{
				__instance.m_target = null;
				__instance.m_updateTargetTimer = LookAgain;
			}
		}
	}
}
