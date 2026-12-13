using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player talk to one of the game's Dvergr as it loads (see DvergrTalk)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Awake))]
	public static class DvergrTalkAttachPatch
	{
		/// <summary>
		/// Puts what lets a player talk to it on one of the game's Dvergr
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (DvergrNames.IsGameDvergr(__instance))
			{
				DvergrTalk.Attach(__instance.gameObject);
			}
		}
	}

	/// <summary>
	/// Shows the name of one of the game's Dvergr in place of the game's to a player it knows, with what it is after it
	/// (see DvergrNames.HoverName) - on its hover text, the health bar over it and anything else that names it by its
	/// hover name. It runs ahead of the envoy's marks, which go after it (see EnvoyNamePatch)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
	public static class DvergrNamePatch
	{
		/// <summary>
		/// Puts its name in place of the game's
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="__result">Its name</param>
		[HarmonyPriority(Priority.High)]
		private static void Postfix(Character __instance, ref string __result)
		{
			if (__instance is LivingVikingBody || Player.m_localPlayer == null || __instance.m_nview == null || !__instance.m_nview.IsValid())
			{
				return;
			}
			ZDO zdo = __instance.m_nview.GetZDO();
			string name = DvergrNames.Get(zdo);
			if (name.Length == 0 || !DvergrNames.IsGameDvergr(__instance) || !DvergrNames.Knows(zdo, Player.m_localPlayer.GetPlayerID()))
			{
				return;
			}
			__result = DvergrNames.HoverName(name, DvergrNames.IsMagePrefab(Utils.GetPrefabName(__instance.gameObject)));
		}
	}

	/// <summary>
	/// Shows the name of one of the game's Dvergr and the key to talk to it on its hover text, when the local player
	/// can (see DvergrTalk)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverText))]
	public static class DvergrHoverPatch
	{
		/// <summary>
		/// Puts the name and the key ahead of the game's hover text
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Character __instance, ref string __result)
		{
			if (__instance is LivingVikingBody)
			{
				return;
			}
			DvergrTalk talk = __instance.GetComponent<DvergrTalk>();
			if (talk == null || !talk.CanTalkTo(Player.m_localPlayer))
			{
				return;
			}
			string lines = __instance.GetHoverName() + "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Talk");
			__result = (string.IsNullOrEmpty(__result) ? lines : lines + "\n" + __result);
		}
	}
}
