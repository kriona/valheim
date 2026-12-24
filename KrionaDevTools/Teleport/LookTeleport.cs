using System;
using Kriona.Shared;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Teleports the local player to where they look on Ctrl + middle-click with the map closed, in debug mode with
	/// cheats allowed, as the game does on the map (see Minimap.OnMapMiddleClick)
	/// </summary>
	/// <remarks>
	/// A click that teleports is kept from the game until the button is let go, since middle-click is also the secondary
	/// attack, and the hammer removes the piece looked at as the button comes up (see LookTeleportHeldPatch)
	/// </remarks>
	internal static class LookTeleport
	{
		/// <summary>
		/// The button, and the key held with it
		/// </summary>
		private const KeyCode Button = KeyCode.Mouse2;
		private const KeyCode Modifier = KeyCode.LeftControl;

		/// <summary>
		/// The end of the input path of a game button bound to the middle mouse button
		/// </summary>
		private const string ButtonPath = "/middleButton";

		/// <summary>
		/// How far off the player can look, in meters
		/// </summary>
		private const float Reach = 3000f;

		/// <summary>
		/// How much a surface has to face up to be stood on, and how far out from a wall or ceiling the player is set
		/// down, in meters
		/// </summary>
		private const float FloorFacing = 0.5f;
		private const float WallClear = 0.6f;

		/// <summary>
		/// How far above ground that isn't loaded the player is set down, in meters, since it may have been raised
		/// </summary>
		private const float FarLift = 2f;

		/// <summary>
		/// How many frames after the button is let go its click is still kept from the game, whose own buttons can lag
		/// behind it (see KeyClaims.HoldsPress)
		/// </summary>
		private const int ReleaseFrames = 2;

		/// <summary>
		/// Whether the button is held or was just let go, whether that click is one that teleports, and the last frame it
		/// was held
		/// </summary>
		private static bool clicked;
		private static bool kept;
		private static int heldFrame;

		/// <summary>
		/// Whether the player was sneaking before Ctrl went down, which toggles it
		/// </summary>
		private static bool sneaking;

		/// <summary>
		/// Claims the middle-clicks that teleport
		/// </summary>
		public static void ClaimKeys()
		{
			KeyClaims.Add(Button, KeepsClick);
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
			if (!ZInput.GetKey(Modifier, false))
			{
				sneaking = player.m_crouchToggled;
			}
			if (KeepsClick() && KeyClaims.Down(Button))
			{
				Teleport(player);
			}
		}

		/// <summary>
		/// Checks whether a game button is kept from the game - one bound to the middle mouse button, during a click that
		/// teleports
		/// </summary>
		/// <param name="name">The button's name</param>
		/// <returns>True when it is</returns>
		internal static bool KeepsButton(string name)
		{
			if (!KeepsClick() || ZInput.instance == null)
			{
				return(false);
			}
			string path = ZInput.instance.GetButtonDef(name)?.GetActionPath();
			return(path != null && path.EndsWith(ButtonPath, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether the middle mouse button's click now is one that teleports, decided once as the button goes down
		/// </summary>
		/// <returns>True when it is, until just after the button is let go</returns>
		private static bool KeepsClick()
		{
			if (ZInput.GetKey(Button, false))
			{
				if (!clicked)
				{
					clicked = true;
					kept = CanTeleport();
				}
				heldFrame = Time.frameCount;
			}
			else if (clicked && Time.frameCount - heldFrame > ReleaseFrames)
			{
				clicked = false;
				kept = false;
			}
			return(kept);
		}

		/// <summary>
		/// Checks whether a middle-click now would teleport the player - Ctrl is held, they're in debug mode with cheats
		/// allowed, and nothing like the map or a menu is open
		/// </summary>
		/// <returns>True when it would</returns>
		private static bool CanTeleport()
		{
			Player player = Player.m_localPlayer;
			return(player != null && Player.m_debugMode && ZInput.GetKey(Modifier, false) && Console.instance != null && Console.instance.IsCheatsEnabled() && player.TakeInput() && !Hud.IsPieceSelectionVisible() && !Hud.InRadial());
		}

		/// <summary>
		/// Teleports the player to where they look - at once where the world is loaded, and otherwise with the game's own
		/// teleport, which waits for it to load
		/// </summary>
		/// <param name="player">The local player</param>
		private static void Teleport(Player player)
		{
			player.SetCrouch(sneaking);
			if (!FindSpot(player, out Vector3 spot))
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

		/// <summary>
		/// Finds where to set the player down for where they look - on the floor, ground or sea they look at, or below the
		/// spot on a wall or ceiling they look at
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="spot">Set to where to set them down</param>
		/// <returns>False when they look at nothing within reach, like the sky</returns>
		private static bool FindSpot(Player player, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (GameCamera.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return(false);
			}
			Vector3 from = GameCamera.instance.transform.position;
			Vector3 direction = GameCamera.instance.transform.forward;
			int layers = ZoneSystem.instance.m_solidRayMask;
			bool found = Physics.Raycast(from, direction, out RaycastHit hit, Reach, layers, QueryTriggerInteraction.Ignore);
			float solid = (found ? hit.distance : float.PositiveInfinity);
			float sea = LookRay.SeaDistance(from, direction, ZoneSystem.c_WaterLevel);
			float far = (player.InInterior() ? float.PositiveInfinity : LookRay.GroundDistance(from, direction, Mathf.Min(Reach, solid), FarHeight));
			float nearest = Mathf.Min(solid, Mathf.Min(sea, far));
			if (nearest > Reach)
			{
				return(false);
			}
			spot = from + direction * nearest;
			if (nearest == far)
			{
				spot += Vector3.up * FarLift;
			}
			else if (nearest == solid && hit.normal.y < FloorFacing)
			{
				spot += hit.normal * WallClear;
				if (Physics.Raycast(spot, Vector3.down, out RaycastHit floor, Reach, layers, QueryTriggerInteraction.Ignore))
				{
					// Over the sea, it's the surface they're set down on rather than the seabed
					spot.y = Mathf.Max(floor.point.y, Mathf.Min(spot.y, ZoneSystem.c_WaterLevel));
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the ground's height as the world made it at a spot that isn't loaded, where there's nothing to cast a ray at
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The height, or NaN where the ground is loaded</returns>
		private static float FarHeight(Vector3 spot)
		{
			return((ZoneSystem.instance.IsZoneLoaded(ZoneSystem.GetZone(spot)) ? float.NaN : WorldGenerator.instance.GetHeight(spot.x, spot.z)));
		}
	}
}
