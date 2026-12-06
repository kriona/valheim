using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The key pressed on its own while looking at a door to close it to the vikings or open it to them again, or at a
	/// chest in a village to keep them out of it or let them use it again - K by default, so it's never hit by accident
	/// while running. Each player sets their own (see Plugin). None leaves both to the alt key held with the use key (see
	/// AltKey), and a gamepad always takes the game's own alternate button with the use key
	/// </summary>
	internal static class LockKey
	{
		/// <summary>
		/// The setting's key in the config file, which ConfigSync leaves as each player has it
		/// </summary>
		public const string SettingName = "LockKey";

		/// <summary>
		/// The key, with any modifiers, or KeyCode.None to leave it to the alt key with the use key
		/// </summary>
		public static ConfigEntry<KeyboardShortcut> Key;

		/// <summary>
		/// Closes the door looked at to the vikings, or keeps them out of the chest looked at, when the key is pressed
		/// - the same as the alt key with the use key does with the setting None (see DoorVikingsInteractPatch and
		/// VillageChestUseInteractPatch)
		/// </summary>
		public static void Update()
		{
			if (!KeyTarget(out Player player, out Door door, out Container chest))
			{
				return;
			}
			if (door != null)
			{
				if (!door.m_checkGuardStone || PrivateArea.CheckAccess(door.transform.position))
				{
					VikingDoors.ToggleVikings(door, player);
				}
				return;
			}
			VillageChestUse.AltUse(player, chest);
		}

		/// <summary>
		/// Checks whether the key closes a door or chest to the vikings, or opens it again, this frame, so the game leaves
		/// the press alone (see KeyClaims) - a door a ward keeps the player out of counts, since the key flashes the ward
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out Door _, out Container _));
		}

		/// <summary>
		/// Gets the key set, KeyCode.None when it's left to the alt key with the use key
		/// </summary>
		/// <returns>The key</returns>
		public static KeyCode MainKey()
		{
			return(Setting().MainKey);
		}

		/// <summary>
		/// Finds the door or chest the key closes to the vikings or opens again this frame - none unless it was just
		/// pressed while the player takes input and looks at a door that can be closed to them or a chest in a village they
		/// can be kept out of
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="door">The door, or null</param>
		/// <param name="chest">The chest, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out Door door, out Container chest)
		{
			player = Player.m_localPlayer;
			door = null;
			chest = null;
			if (!Pressed() || player == null || !player.TakeInput())
			{
				return(false);
			}
			GameObject hover = player.GetHoverObject();
			if (hover == null)
			{
				return(false);
			}
			door = hover.GetComponentInParent<Door>();
			if (door != null)
			{
				return(ServerCheck.Active && VikingDoors.CanCloseToVikings(door) && door.CanInteract());
			}
			chest = hover.GetComponentInParent<Container>();
			return(VillageChestUse.AltUses(chest));
		}

		/// <summary>
		/// Works out whether a door's or chest's use is closing it to the vikings rather than using it - the game's own
		/// alternate use on a gamepad, the alt key held with the setting None (see AltKey), and otherwise never, as the
		/// key does it on its own
		/// </summary>
		/// <param name="gameAlt">Whether the game takes the use as its alternate use</param>
		/// <returns>True when it closes it to the vikings</returns>
		public static bool Use(bool gameAlt)
		{
			if (ZInput.IsGamepadActive())
			{
				return(gameAlt);
			}
			return((Setting().MainKey == KeyCode.None) && AltKey.Use(gameAlt));
		}

		/// <summary>
		/// Formats what the key does to the door or chest looked at, the way the game's hover text shows a key - the alt
		/// key with the use key on a gamepad or with the setting None (see VillageArea.AltUsePrompt)
		/// </summary>
		/// <param name="action">What it does</param>
		/// <returns>The line</returns>
		public static string Prompt(string action)
		{
			KeyboardShortcut key = Setting();
			if (ZInput.IsGamepadActive() || key.MainKey == KeyCode.None)
			{
				return(VillageArea.AltUsePrompt(action));
			}
			return("[<color=yellow><b>" + key + "</b></color>] " + action);
		}

		/// <summary>
		/// Checks whether the key was pressed this frame on the keyboard, with all of its modifiers held
		/// </summary>
		/// <returns>True when it was</returns>
		private static bool Pressed()
		{
			return(!ZInput.IsGamepadActive() && KeyClaims.Pressed(Setting()));
		}

		/// <summary>
		/// Gets the key set, K before the settings are bound
		/// </summary>
		/// <returns>The key</returns>
		private static KeyboardShortcut Setting()
		{
			return(((Key != null) ? Key.Value : new KeyboardShortcut(KeyCode.K)));
		}
	}
}
