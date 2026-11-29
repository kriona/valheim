using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a stand-in for a viking out trading from being hurt (see QuestVisits), since the quest it's shown for goes on
	/// without it
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
	public static class QuestVisitDamagePatch
	{
		/// <summary>
		/// Skips the damage for a stand-in
		/// </summary>
		/// <param name="__instance">The character hit</param>
		/// <returns>False for a stand-in, to skip the damage</returns>
		private static bool Prefix(Character __instance)
		{
			return(!QuestVisits.Is(__instance));
		}
	}
}
