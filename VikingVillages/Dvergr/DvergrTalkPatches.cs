using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player talk to one of the game's Dvergr as it loads (see DvergrTalk), and dresses a wandering trader who's
	/// one of them in its model (see DvergrTraderLook)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Awake))]
	public static class DvergrTalkAttachPatch
	{
		/// <summary>
		/// Puts what lets a player talk to it on one of the game's Dvergr, and its model on a trader
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (DvergrNames.IsGameDvergr(__instance))
			{
				DvergrTalk.Attach(__instance.gameObject);
				DvergrTraderLook.Attach(__instance.gameObject);
			}
		}
	}

	/// <summary>
	/// Shows the name of one of the game's Dvergr in place of the game's to a player it knows, with what it is after it
	/// (see DvergrNames.HoverName) - on its hover text, the health bar over it and anything else that names it by its
	/// hover name. A wandering trader wearing Haldor's or Hildir's model shows its name alone, since it doesn't look like
	/// a rogue, and "Trader (?)" to a player it doesn't know yet - or "Dvergr" in debug mode, where "(Trader)" follows it.
	/// It runs ahead of the envoy's marks, which go after it (see EnvoyNamePatch)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
	public static class DvergrNamePatch
	{
		/// <summary>
		/// The name of a trader wearing Haldor's or Hildir's model that doesn't know the player yet, in debug mode
		/// </summary>
		private const string DebugStranger = "Dvergr";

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
			bool model = (zdo.GetInt(Merchant.ModelKey, Merchant.NoModel) != Merchant.NoModel);
			if (name.Length == 0 || !DvergrNames.IsGameDvergr(__instance) || !DvergrNames.Knows(zdo, Player.m_localPlayer.GetPlayerID()))
			{
				if (model && DvergrNames.IsGameDvergr(__instance))
				{
					// In debug mode the envoy's marks show "(Trader)" after it whether it knows the player or not
					__result = (Player.m_debugMode ? DebugStranger : LivingVikingBody.MerchantStranger + " <color=" + LivingVikingBody.JobColor + ">" + LivingVikingBody.StrangerMark + "</color>");
				}
				return;
			}
			__result = (model ? name : DvergrNames.HoverName(name, DvergrNames.IsMagePrefab(Utils.GetPrefabName(__instance.gameObject))));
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
