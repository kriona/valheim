using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has another client's player count as in ghost mode when they noted they are (see GhostPlayers), since the game
	/// keeps ghost mode on the player's own client - so a viking or monster this client runs leaves them alone
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.InGhostMode))]
	public static class GhostModePatch
	{
		/// <summary>
		/// Counts the player noted as in ghost mode as in it
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__result">Whether they're in ghost mode</param>
		private static void Postfix(Player __instance, ref bool __result)
		{
			if (!__result && GhostPlayers.NotedGhost(__instance))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Notes that a player in ghost mode is dropping something, while they do (see GhostDropItemPatch)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem))]
	public static class GhostDropPatch
	{
		/// <summary>
		/// Notes it as the drop starts
		/// </summary>
		/// <param name="__instance">Who drops it</param>
		private static void Prefix(Humanoid __instance)
		{
			GhostPlayers.Dropping = (__instance is Player player && player == Player.m_localPlayer && player.InGhostMode());
		}

		/// <summary>
		/// Forgets it once the drop is done
		/// </summary>
		private static void Postfix()
		{
			GhostPlayers.Dropping = false;
		}
	}

	/// <summary>
	/// Marks an item a player in ghost mode drops, so the vikings take it as loot at once, as they do what drops from a
	/// kill, rather than leaving it a while as they do a player's (see VillageLife.IsLoot)
	/// </summary>
	[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.DropItem))]
	public static class GhostDropItemPatch
	{
		/// <summary>
		/// Marks the item
		/// </summary>
		/// <param name="__result">The item dropped</param>
		private static void Postfix(ItemDrop __result)
		{
			if (GhostPlayers.Dropping && __result != null && __result.m_nview != null && __result.m_nview.IsValid())
			{
				__result.m_nview.GetZDO().Set(GhostPlayers.GhostDropKey, true);
			}
		}
	}
}
