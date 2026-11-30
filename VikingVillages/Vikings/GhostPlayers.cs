namespace VikingVillages
{
	/// <summary>
	/// Shares whether a player is in the game's ghost mode, a debug command the game keeps on the player's own client,
	/// with every client - so the vikings they run, and the game's own monsters, leave a ghost alone wherever they're run
	/// (see GhostModePatch) - and marks what a ghost drops as theirs to pick up at once (see GhostDropPatch)
	/// </summary>
	internal static class GhostPlayers
	{
		/// <summary>
		/// On a player, that they're in ghost mode
		/// </summary>
		private static readonly int GhostKey = "kriona.VikingVillages.playerGhost".GetStableHashCode();

		/// <summary>
		/// On an item lying on the ground, that a player in ghost mode dropped it, so the vikings take it as loot at once
		/// </summary>
		public static readonly int GhostDropKey = "kriona.VikingVillages.ghostDrop".GetStableHashCode();

		/// <summary>
		/// Whether a player in ghost mode is dropping something on this client right now (see GhostDropPatch)
		/// </summary>
		internal static bool Dropping;

		/// <summary>
		/// Notes on the local player whether they're in ghost mode, when it changes - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.m_nview == null || !player.m_nview.IsValid() || !player.m_nview.IsOwner())
			{
				return;
			}
			bool ghost = player.InGhostMode();
			ZDO zdo = player.m_nview.GetZDO();
			if (zdo.GetBool(GhostKey) != ghost)
			{
				zdo.Set(GhostKey, ghost);
			}
		}

		/// <summary>
		/// Takes the note off the local player, for when the mod is turned off and it's no longer kept up - Update notes
		/// it again once it's on
		/// </summary>
		public static void Forget()
		{
			Player player = Player.m_localPlayer;
			if (player != null && player.m_nview != null && player.m_nview.IsValid() && player.m_nview.IsOwner() && player.m_nview.GetZDO().GetBool(GhostKey))
			{
				player.m_nview.GetZDO().Set(GhostKey, false);
			}
		}

		/// <summary>
		/// Checks whether another client's player noted they're in ghost mode
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they did</returns>
		public static bool NotedGhost(Player player)
		{
			return(player != null && player != Player.m_localPlayer && player.m_nview != null && player.m_nview.IsValid() && player.m_nview.GetZDO().GetBool(GhostKey));
		}

		/// <summary>
		/// Checks whether a player is in ghost mode, on their own client or another, so the vikings neither notice them
		/// nor speak to them first - they still answer when the player talks to them
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they are</returns>
		public static bool Ghost(Player player)
		{
			return(player != null && player.InGhostMode());
		}
	}
}
