using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Keeps a middle-click that teleports from the game while the button is held, so it doesn't also do the secondary
	/// attack (see LookTeleport) - after every other mod's postfixes, as KeyClaims' patches run
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButton))]
	[HarmonyPriority(Priority.Last)]
	public static class LookTeleportHeldPatch
	{
		/// <summary>
		/// Finds a button held by the click not held
		/// </summary>
		/// <param name="name">The button's name</param>
		/// <param name="__result">Whether it's held</param>
		private static void Postfix(string name, ref bool __result)
		{
			if (__result && LookTeleport.KeepsButton(name))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Keeps a middle-click that teleports from the game as the button is let go, so the hammer doesn't also remove the
	/// piece looked at (see LookTeleport) - after every other mod's postfixes, as KeyClaims' patches run
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonUp))]
	[HarmonyPriority(Priority.Last)]
	public static class LookTeleportReleasedPatch
	{
		/// <summary>
		/// Finds a button let go by the click not let go
		/// </summary>
		/// <param name="name">The button's name</param>
		/// <param name="__result">Whether it was let go</param>
		private static void Postfix(string name, ref bool __result)
		{
			if (__result && LookTeleport.KeepsButton(name))
			{
				__result = false;
			}
		}
	}
}
