using System;
using Kriona.Shared;
using UnityEngine;

namespace Kriona.Teleport
{
	/// <summary>
	/// The Ctrl + middle-click that takes the local player to where they look with the map closed, as it does on the map
	/// </summary>
	/// <remarks>
	/// A click that teleports is kept from the game until the button is let go, since middle-click is also the secondary
	/// attack, and the hammer removes the piece looked at as the button comes up (see TeleportClickHeldPatch)
	/// </remarks>
	internal static class TeleportClick
	{
		/// <summary>
		/// The button, and the key held with it
		/// </summary>
		private const KeyCode Button = KeyCode.Mouse2;
		public const KeyCode Modifier = KeyCode.LeftControl;

		/// <summary>
		/// The end of the input path of a game button bound to the middle mouse button
		/// </summary>
		private const string ButtonPath = "/middleButton";

		/// <summary>
		/// How many frames after the button is let go its click is still kept from the game, whose own buttons can lag
		/// behind it (see KeyClaims.HoldsPress)
		/// </summary>
		private const int ReleaseFrames = 2;

		/// <summary>
		/// Checks whether the mod lets the local player teleport now
		/// </summary>
		private static Func<Player, bool> allowed;

		/// <summary>
		/// Whether the button is held or was just let go, whether that click is one that teleports, and the last frame it
		/// was held
		/// </summary>
		private static bool clicked;
		private static bool kept;
		private static int heldFrame;

		/// <summary>
		/// Claims the middle-clicks that teleport
		/// </summary>
		/// <param name="mayTeleport">Whether the mod lets the local player teleport now</param>
		public static void Claim(Func<Player, bool> mayTeleport)
		{
			allowed = mayTeleport;
			KeyClaims.Add(Button, KeepsClick);
		}

		/// <summary>
		/// Checks whether the player just made a click that teleports
		/// </summary>
		/// <returns>True when they did</returns>
		public static bool Pressed()
		{
			return(KeepsClick() && KeyClaims.Down(Button));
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
		/// Checks whether a middle-click now would teleport the player - Ctrl is held, nothing like the map or a menu is
		/// open and the mod lets them
		/// </summary>
		/// <returns>True when it would</returns>
		private static bool CanTeleport()
		{
			Player player = Player.m_localPlayer;
			return(player != null && allowed != null && ZInput.GetKey(Modifier, false) && player.TakeInput() && !Hud.IsPieceSelectionVisible() && !Hud.InRadial() && allowed(player));
		}
	}
}
