using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RecentLogins.Logins
{
	/// <summary>
	/// The list of recent logins, most recent first - adding, removing, and reading and writing it as text
	/// </summary>
	/// <remarks>
	/// The text has a line per login with its fields separated by tabs: character file, character name, world file,
	/// world name, server key, server name, when it was last played, in UTC as an ISO 8601 round-trip time or empty
	/// when it isn't known, the latest boss the character has killed, or empty for none, and "dev" when the character
	/// was in Viking Villages' dev mode, or empty when not. A line without the last three fields reads as not known, no
	/// boss and not in dev mode
	/// </remarks>
	internal static class LoginList
	{
		/// <summary>
		/// The most logins kept, more than are ever shown so that deleting a world brings back older ones
		/// </summary>
		public const int MaxKept = 50;

		/// <summary>
		/// Number of tab-separated fields a line needs, before the optional last played time
		/// </summary>
		private const int FieldCount = 6;

		/// <summary>
		/// Format of the last played time - ISO 8601 round-trip
		/// </summary>
		private const string TimeFormat = "o";

		/// <summary>
		/// The field written for a login in Viking Villages' dev mode
		/// </summary>
		private const string DevField = "dev";

		/// <summary>
		/// Puts a login first, taking out an earlier one of the same character and world, and drops the oldest past
		/// MaxKept
		/// </summary>
		/// <param name="logins">The list, most recent first</param>
		/// <param name="login">The login to add</param>
		/// <returns>True when the list changed</returns>
		public static bool Add(List<Login> logins, Login login)
		{
			if (logins.Count > 0 && logins[0].SameShown(login) && logins[0].LastPlayed == login.LastPlayed)
			{
				return(false);
			}
			logins.RemoveAll(l => l.SameAs(login));
			logins.Insert(0, login);
			if (logins.Count > MaxKept)
			{
				logins.RemoveRange(MaxKept, logins.Count - MaxKept);
			}
			return(true);
		}

		/// <summary>
		/// Sets when a login was last played, leaving its place in the list
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">The login, or one of the same character and world</param>
		/// <param name="time">When it was played, in UTC</param>
		/// <returns>True when the list holds the login and its time changed</returns>
		public static bool Played(List<Login> logins, Login login, DateTime time)
		{
			Login listed = logins.Find(l => l.SameAs(login));
			if (listed == null || listed.LastPlayed == time)
			{
				return(false);
			}
			listed.LastPlayed = time;
			return(true);
		}

		/// <summary>
		/// Sets whether a login was in Viking Villages' dev mode, leaving its place in the list
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">The login, or one of the same character and world</param>
		/// <param name="devMode">Whether it was in dev mode</param>
		/// <returns>True when the list holds the login and its dev mode changed</returns>
		public static bool SetDevMode(List<Login> logins, Login login, bool devMode)
		{
			Login listed = logins.Find(l => l.SameAs(login));
			if (listed == null || listed.DevMode == devMode)
			{
				return(false);
			}
			listed.DevMode = devMode;
			return(true);
		}

		/// <summary>
		/// Checks whether the list's login of a character and world was in Viking Villages' dev mode
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">A login of the same character and world</param>
		/// <returns>True when the list holds it and it was</returns>
		public static bool WasDevMode(List<Login> logins, Login login)
		{
			Login listed = logins.Find(l => l.SameAs(login));
			return(listed != null && listed.DevMode);
		}

		/// <summary>
		/// The latest boss any login of a character has
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="characterFile">The character's save file name</param>
		/// <returns>The boss, or empty for none</returns>
		public static string CharacterBoss(List<Login> logins, string characterFile)
		{
			string latest = "";
			foreach (Login login in logins)
			{
				if (Login.SameName(login.CharacterFile, characterFile))
				{
					latest = Bosses.Strongest(latest, login.Boss);
				}
			}
			return(latest);
		}

		/// <summary>
		/// Gives every login of a character the later of the boss it has and the latest boss the character has killed
		/// now (see Bosses.Strongest)
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="characterFile">The character's save file name</param>
		/// <param name="boss">The latest boss the character has killed, or empty for none</param>
		/// <returns>True when a login's boss changed</returns>
		public static bool RaiseBoss(List<Login> logins, string characterFile, string boss)
		{
			bool changed = false;
			foreach (Login login in logins)
			{
				if (!Login.SameName(login.CharacterFile, characterFile))
				{
					continue;
				}
				string latest = Bosses.Strongest(login.Boss, boss);
				if (login.Boss != latest)
				{
					login.Boss = latest;
					changed = true;
				}
			}
			return(changed);
		}

		/// <summary>
		/// Gives every login on a server the server's name
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="serverKey">The server's key</param>
		/// <param name="name">The server's name</param>
		/// <returns>True when a login's name changed</returns>
		public static bool RenameServer(List<Login> logins, string serverKey, string name)
		{
			bool changed = false;
			foreach (Login login in logins)
			{
				if (!login.IsLocal && login.ServerKey == serverKey && login.ServerName != name)
				{
					login.ServerName = name;
					changed = true;
				}
			}
			return(changed);
		}

		/// <summary>
		/// Takes a login out of the list, for when the player removes it from the menu
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">The login, or one of the same character and world</param>
		/// <returns>True when the list held the login</returns>
		public static bool Remove(List<Login> logins, Login login)
		{
			return(logins.RemoveAll(l => l.SameAs(login)) > 0);
		}

		/// <summary>
		/// Takes out the logins to a world of the player's own, for when its save is deleted
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="worldFile">The world's save file name</param>
		/// <returns>The number of logins taken out</returns>
		public static int RemoveWorld(List<Login> logins, string worldFile)
		{
			return(logins.RemoveAll(l => l.IsLocal && Login.SameName(l.WorldFile, worldFile)));
		}

		/// <summary>
		/// Takes out every login of a character, in any world, for when its save is deleted
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="characterFile">The character's save file name</param>
		/// <returns>The number of logins taken out</returns>
		public static int RemoveCharacter(List<Login> logins, string characterFile)
		{
			return(logins.RemoveAll(l => Login.SameName(l.CharacterFile, characterFile)));
		}

		/// <summary>
		/// Reads the list from its text, skipping lines without every field or a character, and keeping at most
		/// MaxKept
		/// </summary>
		/// <param name="text">The text, or null</param>
		/// <returns>The logins, most recent first</returns>
		public static List<Login> Parse(string text)
		{
			List<Login> logins = new List<Login>();
			if (string.IsNullOrEmpty(text))
			{
				return(logins);
			}
			foreach (string line in text.Split('\n'))
			{
				string[] fields = line.TrimEnd('\r').Split('\t');
				if (fields.Length < FieldCount || fields[0].Length == 0)
				{
					continue;
				}
				Login login = new Login
				{
					CharacterFile = fields[0],
					CharacterName = fields[1],
					WorldFile = fields[2],
					WorldName = fields[3],
					ServerKey = fields[4],
					ServerName = fields[5],
					LastPlayed = (fields.Length > FieldCount ? ParseTime(fields[FieldCount]) : DateTime.MinValue),
					Boss = (fields.Length > FieldCount + 1 ? fields[FieldCount + 1] : ""),
					DevMode = (fields.Length > FieldCount + 2 && fields[FieldCount + 2] == DevField)
				};
				// A line repeating an earlier one is older, and the earlier one is kept
				if (logins.Count < MaxKept && !logins.Exists(l => l.SameAs(login)))
				{
					logins.Add(login);
				}
			}
			return(logins);
		}

		/// <summary>
		/// Writes the list as text, a line per login
		/// </summary>
		/// <param name="logins">The logins, most recent first</param>
		/// <returns>The text</returns>
		public static string Write(List<Login> logins)
		{
			StringBuilder text = new StringBuilder();
			foreach (Login login in logins)
			{
				text.Append(Clean(login.CharacterFile)).Append('\t');
				text.Append(Clean(login.CharacterName)).Append('\t');
				text.Append(Clean(login.WorldFile)).Append('\t');
				text.Append(Clean(login.WorldName)).Append('\t');
				text.Append(Clean(login.ServerKey)).Append('\t');
				text.Append(Clean(login.ServerName)).Append('\t');
				text.Append(WriteTime(login.LastPlayed)).Append('\t');
				text.Append(Clean(login.Boss)).Append('\t');
				text.Append((login.DevMode ? DevField : "")).Append('\n');
			}
			return(text.ToString());
		}

		/// <summary>
		/// Reads a last played time
		/// </summary>
		/// <param name="field">The field</param>
		/// <returns>The time in UTC, or DateTime.MinValue when the field is empty or isn't a time</returns>
		internal static DateTime ParseTime(string field)
		{
			if (!DateTime.TryParseExact(field, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time))
			{
				return(DateTime.MinValue);
			}
			return(time.ToUniversalTime());
		}

		/// <summary>
		/// Writes a last played time
		/// </summary>
		/// <param name="time">The time in UTC, or DateTime.MinValue when it isn't known</param>
		/// <returns>The time's field, empty when it isn't known</returns>
		internal static string WriteTime(DateTime time)
		{
			if (time == DateTime.MinValue)
			{
				return("");
			}
			return(DateTime.SpecifyKind(time, DateTimeKind.Utc).ToString(TimeFormat, CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Turns the tabs and line breaks in a field into spaces so they can't split it
		/// </summary>
		/// <param name="field">The field, or null</param>
		/// <returns>The field without tabs or line breaks</returns>
		internal static string Clean(string field)
		{
			if (field == null)
			{
				return("");
			}
			return(field.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '));
		}
	}
}
