using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a player from climbing a Sailing event's drakkar by its ladders (see SailingShip.IsOffLimits)
	/// </summary>
	[HarmonyPatch(typeof(Ladder), nameof(Ladder.Interact))]
	public static class SailingDrakkarLadderPatch
	{
		/// <summary>
		/// Turns the player away from the ladder, saying why
		/// </summary>
		/// <param name="__instance">The ladder</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False to skip the game's own for a drakkar no player boards</returns>
		private static bool Prefix(Ladder __instance, Humanoid character, bool hold, ref bool __result)
		{
			if (!(character is Player player) || !SailingShip.IsOffLimits(__instance.GetComponentInParent<Ship>()))
			{
				return(true);
			}
			if (!hold)
			{
				player.Message(MessageHud.MessageType.Center, SailingShip.DrakkarRefusal);
			}
			__result = false;
			return(false);
		}
	}
}
