using HarmonyLib;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Finds a key the mod acts on this frame not pressed for the game (see KeyClaims)
	/// </summary>
	/// <remarks>
	/// Both patches run after every other mod's postfixes, since Jotunn's on the button reads set the result from the
	/// game's own read again
	/// </remarks>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKeyDown))]
	[HarmonyPriority(Priority.Last)]
	internal static class KeyClaimsKeyPatch
	{
		/// <summary>
		/// Applies the patch only to a mod that claimed a key
		/// </summary>
		/// <returns>True when it did</returns>
		private static bool Prepare()
		{
			return(KeyClaims.Any);
		}

		/// <summary>
		/// Reports the key as not pressed while the mod acts on it
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it was just pressed</param>
		private static void Postfix(KeyCode key, ref bool __result)
		{
			if (__result && KeyClaims.KeepsKey(key))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a game button bound to a key the mod acts on this frame not pressed (see KeyClaims) - auto-pickup's on V,
	/// the emote wheel's on T, the Forsaken Power's on F
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonDown))]
	[HarmonyPriority(Priority.Last)]
	internal static class KeyClaimsButtonPatch
	{
		/// <summary>
		/// Applies the patch only to a mod that claimed a key
		/// </summary>
		/// <returns>True when it did</returns>
		private static bool Prepare()
		{
			return(KeyClaims.Any);
		}

		/// <summary>
		/// Reports the button as not pressed while the mod acts on its key
		/// </summary>
		/// <param name="name">The button</param>
		/// <param name="__result">Whether it was just pressed</param>
		private static void Postfix(string name, ref bool __result)
		{
			if (__result && KeyClaims.KeepsButton(name))
			{
				__result = false;
			}
		}
	}
}
