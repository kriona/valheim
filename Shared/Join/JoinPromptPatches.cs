using HarmonyLib;
using Kriona.Shared;

namespace Kriona.Join
{
	/// <summary>
	/// Holds back a joining client's PeerInfo while the mod asks whether to turn it on (see JoinPrompt) - also while
	/// the mod is off, since that's when it asks
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.SendPeerInfo))]
	[KeepPatched]
	internal static class JoinPromptPeerInfoPatch
	{
		/// <summary>
		/// Skips sending it while the question is waiting for an answer
		/// </summary>
		/// <param name="__instance">The network manager</param>
		/// <param name="rpc">The server's connection</param>
		/// <param name="password">The server password the player typed, or blank</param>
		/// <returns>False to hold it back</returns>
		private static bool Prefix(ZNet __instance, ZRpc rpc, string password)
		{
			return(__instance.IsServer() || !JoinPrompt.Hold(rpc, password));
		}
	}

	/// <summary>
	/// Puts back the popup's sizes the mod's question changed before any popup is shown (see JoinPopupLayout)
	/// </summary>
	[HarmonyPatch(typeof(UnifiedPopup), nameof(UnifiedPopup.ResetUI))]
	[KeepPatched]
	internal static class JoinPromptResetPatch
	{
		/// <summary>
		/// Puts back the game's layout once the game has hidden the buttons
		/// </summary>
		/// <param name="__instance">The popup window</param>
		private static void Postfix(UnifiedPopup __instance)
		{
			JoinPopupLayout.Restore(__instance);
		}
	}

	/// <summary>
	/// Adds the Only For This Connection button between No and Yes on the mod's question (see JoinPopup), spreading
	/// the three out
	/// </summary>
	[HarmonyPatch(typeof(UnifiedPopup), nameof(UnifiedPopup.ShowYesNo))]
	[KeepPatched]
	internal static class JoinPromptButtonPatch
	{
		/// <summary>
		/// Shows the game's middle button with its label and answer once the game has set up Yes and No, and spreads
		/// out the three buttons
		/// </summary>
		/// <param name="__instance">The popup window</param>
		/// <param name="popup">The popup being shown</param>
		private static void Postfix(UnifiedPopup __instance, YesNoPopup popup)
		{
			if (!(popup is JoinPopup join))
			{
				return;
			}
			__instance.buttonCenterText.text = JoinPrompt.ThisConnectionLabel;
			__instance.buttonCenter.gameObject.SetActive(true);
			__instance.buttonCenter.onClick.AddListener(() => join.thisConnectionCallback?.Invoke());
			JoinPopupLayout.Spread(__instance);
		}
	}
}
