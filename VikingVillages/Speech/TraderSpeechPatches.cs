using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Gives Haldor and Hildir their lines about the Vikings as they spawn (see TraderSpeech)
	/// </summary>
	[HarmonyPatch(typeof(Trader), nameof(Trader.Start))]
	public static class TraderSpeechPatch
	{
		/// <summary>
		/// Adds the lines
		/// </summary>
		/// <param name="__instance">The trader</param>
		private static void Postfix(Trader __instance)
		{
			TraderSpeech.AddTo(__instance);
		}
	}

	/// <summary>
	/// Gives the Dvergr their lines about the Vikings as they spawn (see TraderSpeech)
	/// </summary>
	[HarmonyPatch(typeof(NpcTalk), nameof(NpcTalk.Start))]
	public static class DvergrNpcSpeechPatch
	{
		/// <summary>
		/// Adds the lines
		/// </summary>
		/// <param name="__instance">What they say</param>
		private static void Postfix(NpcTalk __instance)
		{
			TraderSpeech.AddTo(__instance);
		}
	}
}
