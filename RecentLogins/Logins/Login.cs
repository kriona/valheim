using System;

namespace RecentLogins.Logins
{
	/// <summary>
	/// One login: a character playing a world of their own, or a world on a server
	/// </summary>
	internal class Login
	{
		/// <summary>
		/// The character's save file name, without its extension
		/// </summary>
		public string CharacterFile = "";

		/// <summary>
		/// The character's name as shown in game
		/// </summary>
		public string CharacterName = "";

		/// <summary>
		/// The world's save file name for a world of the player's own, or empty on a server
		/// </summary>
		public string WorldFile = "";

		/// <summary>
		/// The world's name as shown in game
		/// </summary>
		public string WorldName = "";

		/// <summary>
		/// What tells the server apart from others - its kind and address - or empty for a world of the player's own
		/// </summary>
		public string ServerKey = "";

		/// <summary>
		/// The server's name, or its address when it has none
		/// </summary>
		public string ServerName = "";

		/// <summary>
		/// When the character last played the world, in UTC - when they logged off, or the last time the game saved them
		/// before that - or DateTime.MinValue when it isn't known
		/// </summary>
		public DateTime LastPlayed = DateTime.MinValue;

		/// <summary>
		/// The latest boss the character has killed, by the name the game records the kill under (see Bosses), or empty
		/// for none - kept the same on every login of the character, since their kills go with them from world to world
		/// </summary>
		public string Boss = "";

		/// <summary>
		/// Whether the character was in Kriona Dev Tools' dev mode when they last played the world - they ran its zz_dev
		/// command and god mode was still on (see DevMode)
		/// </summary>
		public bool DevMode;

		/// <summary>
		/// Whether natural spawning was off, by the game's nospawn command, when the character last played the world with
		/// Kriona Dev Tools (see DevMode)
		/// </summary>
		public bool NoSpawn;

		/// <summary>
		/// Whether the world is the player's own rather than on a server
		/// </summary>
		public bool IsLocal => string.IsNullOrEmpty(ServerKey);

		/// <summary>
		/// Whether two logins are the same character in the same world - the same world file for a world of the
		/// player's own, or the same world name on the same server
		/// </summary>
		/// <param name="other">The other login</param>
		/// <returns>True when they're the same character and world</returns>
		public bool SameAs(Login other)
		{
			if (!SameName(CharacterFile, other.CharacterFile) || IsLocal != other.IsLocal)
			{
				return(false);
			}
			if (IsLocal)
			{
				return(SameName(WorldFile, other.WorldFile));
			}
			return(ServerKey == other.ServerKey && WorldName == other.WorldName);
		}

		/// <summary>
		/// Whether two logins are the same and show the same names
		/// </summary>
		/// <param name="other">The other login</param>
		/// <returns>True when they're the same and every name matches</returns>
		public bool SameShown(Login other)
		{
			return(SameAs(other) && CharacterName == other.CharacterName && WorldName == other.WorldName && ServerName == other.ServerName);
		}

		/// <summary>
		/// Compares two save file names the way the file system does on Windows, ignoring case
		/// </summary>
		/// <param name="a">One name</param>
		/// <param name="b">The other name</param>
		/// <returns>True when they name the same file</returns>
		public static bool SameName(string a, string b)
		{
			return(string.Equals(a ?? "", b ?? "", StringComparison.OrdinalIgnoreCase));
		}
	}
}
