using HarmonyLib;

namespace ZombieApocalypse
{
	/// <summary>
	/// Gives Haldor and Hildir their lines about the dead as they spawn (see TraderTalk)
	/// </summary>
	[HarmonyPatch(typeof(Trader), nameof(Trader.Start))]
	public static class TraderTalkPatch
	{
		/// <summary>
		/// Adds the lines
		/// </summary>
		/// <param name="__instance">The trader</param>
		private static void Postfix(Trader __instance)
		{
			TraderTalk.AddTo(__instance);
		}
	}

	/// <summary>
	/// Gives the Dvergr their lines about the dead as they spawn (see TraderTalk)
	/// </summary>
	[HarmonyPatch(typeof(NpcTalk), nameof(NpcTalk.Start))]
	public static class DvergrTalkPatch
	{
		/// <summary>
		/// Adds the lines
		/// </summary>
		/// <param name="__instance">What they say</param>
		private static void Postfix(NpcTalk __instance)
		{
			TraderTalk.AddTo(__instance);
		}
	}
}
