using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the game's emote wheel shut when the trade key, which is also the game's emote key, is pressed to trade
	/// with the viking the player looks at (see VillageTradeWindow.TakesKey)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.CheckKeyboardRadialPressed))]
	public static class VillageTradeEmotePatch
	{
		/// <summary>
		/// Counts the key as not pressed for the wheel when it's pressed to trade
		/// </summary>
		/// <param name="__result">Whether the wheel's key was pressed</param>
		/// <returns>False when it's pressed to trade, so the game's check doesn't run</returns>
		private static bool Prefix(ref bool __result)
		{
			if (VillageTradeWindow.TakesKey())
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}
}
