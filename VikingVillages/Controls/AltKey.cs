using BepInEx.Configuration;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The key held with another for the mod's other use of it - with V at a village's fire to disband it, and with the
	/// use key on a viking to name them, on a door to close it to the vikings, on a chest to keep them out of it and on
	/// a player's own bed to unclaim it. Each player sets their own (see Plugin), Left Shift by default - either side of
	/// Ctrl, Shift, Alt and Command counts, as with QuickFill's ModifierKey - or None for the game's own Alt Place
	/// binding. A gamepad always takes the game's own alternate button
	/// </summary>
	internal static class AltKey
	{
		/// <summary>
		/// The setting's key in the config file, which ConfigSync leaves as each player has it
		/// </summary>
		public const string SettingName = "AltKey";

		/// <summary>
		/// The key, or KeyCode.None for the game's own Alt Place binding
		/// </summary>
		public static ConfigEntry<KeyboardShortcut> Key;

		/// <summary>
		/// Checks whether the key is held on the keyboard, for a key held with another like V - or its other side for
		/// Ctrl, Shift, Alt and Command, and the game's Alt Place binding for None
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Held()
		{
			KeyCode key = Setting();
			if (key == KeyCode.None)
			{
				return(ZInput.GetButton("AltPlace"));
			}
			KeyCode otherSide = OtherSide(key);
			return(ZInput.GetKey(key, false) || (otherSide != KeyCode.None && ZInput.GetKey(otherSide, false)));
		}

		/// <summary>
		/// Gets the matching key on the other side of the keyboard for a left or right modifier key
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>The other side's key, or KeyCode.None for a key with no other side</returns>
		internal static KeyCode OtherSide(KeyCode key)
		{
			switch (key)
			{
				case KeyCode.LeftControl:
					return(KeyCode.RightControl);
				case KeyCode.RightControl:
					return(KeyCode.LeftControl);
				case KeyCode.LeftShift:
					return(KeyCode.RightShift);
				case KeyCode.RightShift:
					return(KeyCode.LeftShift);
				case KeyCode.LeftAlt:
					return(KeyCode.RightAlt);
				case KeyCode.RightAlt:
					return(KeyCode.LeftAlt);
				case KeyCode.LeftCommand:
					return(KeyCode.RightCommand);
				case KeyCode.RightCommand:
					return(KeyCode.LeftCommand);
				default:
					return(KeyCode.None);
			}
		}

		/// <summary>
		/// Works out whether a use is the mod's other use of something - the game's own alternate use on a gamepad or with
		/// the setting None, and otherwise the key being held
		/// </summary>
		/// <param name="gameAlt">Whether the game takes it as its alternate use</param>
		/// <returns>True when it's the other use</returns>
		public static bool Use(bool gameAlt)
		{
			if (ZInput.IsGamepadActive() || Setting() == KeyCode.None)
			{
				return(gameAlt);
			}
			return(Held());
		}

		/// <summary>
		/// Gets how the key shows in hover text with the use key, ready to be localized - the gamepad's own button when
		/// one is in use
		/// </summary>
		/// <returns>The key, like "Shift" or "$KEY_AltKeys"</returns>
		public static string UseLabel()
		{
			if (ZInput.IsGamepadActive())
			{
				return((ZInput.IsNonClassicFunctionality() ? "$KEY_AltKeys" : "$KEY_AltPlace"));
			}
			return(KeyLabel());
		}

		/// <summary>
		/// Gets how the key shows on the keyboard, ready to be localized - a short name for Ctrl, Shift, Alt and Command,
		/// and the game's own Alt Place binding for None
		/// </summary>
		/// <returns>The key, like "Shift"</returns>
		public static string KeyLabel()
		{
			KeyCode key = Setting();
			return((key == KeyCode.None) ? "$KEY_AltPlace" : Name(key));
		}

		/// <summary>
		/// Gets the short name of a key, as the mod shows it
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>Its name, like "Shift" for either shift key</returns>
		internal static string Name(KeyCode key)
		{
			switch (key)
			{
				case KeyCode.LeftControl:
				case KeyCode.RightControl:
					return("Ctrl");
				case KeyCode.LeftShift:
				case KeyCode.RightShift:
					return("Shift");
				case KeyCode.LeftAlt:
				case KeyCode.RightAlt:
					return("Alt");
				case KeyCode.LeftCommand:
				case KeyCode.RightCommand:
					return("Cmd");
				default:
					return(key.ToString());
			}
		}

		/// <summary>
		/// Gets the key set, Left Shift before the settings are bound
		/// </summary>
		/// <returns>The key</returns>
		private static KeyCode Setting()
		{
			return(((Key != null) ? Key.Value.MainKey : KeyCode.LeftShift));
		}
	}
}
