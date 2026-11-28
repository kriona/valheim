using HarmonyLib;

namespace LockSigns.Locking
{
	/// <summary>
	/// Pressing the use key on a sign the local player has locked does nothing, so its text can't be opened for editing
	/// </summary>
	[HarmonyPatch(typeof(Sign), nameof(Sign.Interact))]
	public static class SignInteractPatch
	{
		/// <summary>
		/// Skips the game's text input when the sign is locked
		/// </summary>
		/// <param name="__instance">The sign being used</param>
		/// <param name="__result">Set to false when the sign is locked</param>
		/// <returns>False to skip the game's interact when the sign is locked</returns>
		private static bool Prefix(Sign __instance, ref bool __result)
		{
			if (!SignLock.IsLocked(__instance))
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Shows the lock key in a sign's hover text, and takes the use key out of it while the sign is locked
	/// </summary>
	[HarmonyPatch(typeof(Sign), nameof(Sign.GetHoverText))]
	public static class SignHoverTextPatch
	{
		/// <summary>
		/// The game's use key line, which ends the hover text whenever the player may edit the sign
		/// </summary>
		private const string UseLine = "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_use";

		/// <summary>
		/// Removes the use key line from a locked sign and adds the lock key line, for players who may edit the sign -
		/// anyone else sees only its text, as in the game
		/// </summary>
		/// <param name="__instance">The sign being hovered</param>
		/// <param name="__result">The hover text built by the game</param>
		private static void Postfix(Sign __instance, ref string __result)
		{
			if (!PrivateArea.CheckAccess(__instance.transform.position, 0f, false))
			{
				return;
			}
			bool locked = SignLock.IsLocked(__instance);
			if (locked)
			{
				string useLine = Localization.instance.Localize(UseLine);
				if (__result.EndsWith(useLine))
				{
					__result = __result.Substring(0, __result.Length - useLine.Length);
				}
			}
			__result += SignLock.KeyLine(locked);
		}
	}
}
