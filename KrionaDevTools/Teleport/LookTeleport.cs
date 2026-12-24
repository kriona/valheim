using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Teleports the local player to where they look on Ctrl + middle-click with the map closed, in debug mode with
	/// cheats allowed, as the game does on the map (see Minimap.OnMapMiddleClick and TeleportClick)
	/// </summary>
	internal static class LookTeleport
	{
		/// <summary>
		/// Whether the player was sneaking before Ctrl went down, which toggles it
		/// </summary>
		private static bool sneaking;

		/// <summary>
		/// Claims the middle-clicks that teleport
		/// </summary>
		public static void ClaimKeys()
		{
			TeleportClick.Claim(CanTeleport);
		}

		/// <summary>
		/// Teleports the player when they've just clicked
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			if (!ZInput.GetKey(TeleportClick.Modifier, false))
			{
				sneaking = player.m_crouchToggled;
			}
			if (TeleportClick.Pressed())
			{
				Teleport(player);
			}
		}

		/// <summary>
		/// Checks whether the player can teleport - they're in debug mode with cheats allowed, and aren't flying on a
		/// valkyrie they can fast travel on, which it would take them off (see ValkyrieTravel)
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when they can</returns>
		private static bool CanTeleport(Player player)
		{
			return(Player.m_debugMode && Console.instance != null && Console.instance.IsCheatsEnabled() && !ValkyrieTravel.CanTravel());
		}

		/// <summary>
		/// Teleports the player to where they look - at once where the world is loaded, and otherwise with the game's own
		/// teleport, which waits for it to load
		/// </summary>
		/// <param name="player">The local player</param>
		private static void Teleport(Player player)
		{
			player.SetCrouch(sneaking);
			if (!LookSpot.Find(player, out Vector3 spot))
			{
				player.Message(MessageHud.MessageType.TopLeft, "Nothing to teleport to there");
				return;
			}
			player.StopDoodadControl();
			player.AttachStop();
			if (!ZNetScene.instance.IsAreaReady(spot))
			{
				player.TeleportTo(spot, player.transform.rotation, true);
				return;
			}
			player.transform.position = spot;
			player.m_body.position = spot;
			player.m_body.linearVelocity = Vector3.zero;
			player.m_maxAirAltitude = spot.y;
			player.InvalidateCachedLiquidDepth();
			player.ResetCloth();
		}
	}
}
