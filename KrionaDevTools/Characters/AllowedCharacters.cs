using System;
using BepInEx.Configuration;
using Kriona.Shared;

namespace KrionaDevTools
{
	/// <summary>
	/// Keeps the mod to the characters named in its AllowedCharacters setting, turning it off while anyone else is
	/// played
	/// </summary>
	internal static class AllowedCharacters
	{
		public const string SettingName = "AllowedCharacters";

		/// <summary>
		/// The mod's Enabled setting
		/// </summary>
		private static ConfigEntry<bool> enabled;

		/// <summary>
		/// The names of the characters that can use the mod, separated by commas, or empty for every character
		/// </summary>
		private static ConfigEntry<string> names;

		/// <summary>
		/// The names and character last checked, and whether the character was allowed
		/// </summary>
		private static string checkedNames;
		private static string checkedCharacter;
		private static bool allowed = true;

		/// <summary>
		/// Whether the mod is off only because the character being played isn't one of those named
		/// </summary>
		public static bool IsHoldingBack
		{
			get
			{
				return(enabled.Value && !allowed);
			}
		}

		/// <summary>
		/// Binds the Enabled setting and the names, leaving changes to Enabled for Update to act on
		/// </summary>
		/// <param name="config">The plugin's BepInEx config</param>
		public static void Bind(ConfigFile config)
		{
			enabled = ModSwitch.Bind(config, true);
			names = config.Bind("Characters", SettingName, "", "The names of the characters that can use this mod, separated by commas - leave empty for every character");
		}

		/// <summary>
		/// Turns the mod on or off, going by its Enabled setting and the character being played. In the main menu, where
		/// nobody is played yet, only Enabled counts
		/// </summary>
		public static void Update()
		{
			string character = Game.instance?.GetPlayerProfile()?.GetName();
			if (character != checkedCharacter || names.Value != checkedNames)
			{
				checkedCharacter = character;
				checkedNames = names.Value;
				allowed = (character == null || Allows(checkedNames, character));
			}
			ModSwitch.Set(enabled.Value && allowed);
		}

		/// <summary>
		/// Checks whether a character can use the mod by its settings as they are now, whether or not they're being played
		/// </summary>
		/// <param name="character">The character's name</param>
		/// <returns>True when the mod is enabled and the names allow them</returns>
		public static bool CanUse(string character)
		{
			return(enabled.Value && Allows(names.Value, character ?? ""));
		}

		/// <summary>
		/// Checks whether a list of names lets a character use the mod, in any case
		/// </summary>
		/// <param name="list">The names, separated by commas</param>
		/// <param name="character">The character's name</param>
		/// <returns>True when the character is named or the list names nobody</returns>
		internal static bool Allows(string list, string character)
		{
			bool named = false;
			foreach (string part in list.Split(','))
			{
				string name = part.Trim();
				if (name.Length == 0)
				{
					continue;
				}
				if (string.Equals(name, character.Trim(), StringComparison.OrdinalIgnoreCase))
				{
					return(true);
				}
				named = true;
			}
			return(!named);
		}
	}
}
