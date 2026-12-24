using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RecentLogins.Logins
{
	/// <summary>
	/// The list of recent logins, most recent first - adding, removing, and reading and writing it as JSON
	/// </summary>
	/// <remarks>
	/// The JSON is an object whose "logins" array holds an object per login: characterFile, characterName, worldFile,
	/// worldName, serverKey, serverName, lastPlayed - in UTC as an ISO 8601 round-trip time, or null when it isn't
	/// known - boss, the latest boss the character has killed or empty for none, devMode, true when the character was in
	/// Kriona Dev Tools' dev mode, and noSpawn, true when they had natural spawning off. A field that's missing or of
	/// another type reads as empty, not known or false
	/// </remarks>
	internal static class LoginList
	{
		/// <summary>
		/// The most logins kept, more than are ever shown so that deleting a world brings back older ones
		/// </summary>
		public const int MaxKept = 50;

		/// <summary>
		/// Format of the last played time - ISO 8601 round-trip
		/// </summary>
		private const string TimeFormat = "o";

		/// <summary>
		/// The names of the JSON's fields
		/// </summary>
		private const string LoginsName = "logins";
		private const string CharacterFileName = "characterFile";
		private const string CharacterNameName = "characterName";
		private const string WorldFileName = "worldFile";
		private const string WorldNameName = "worldName";
		private const string ServerKeyName = "serverKey";
		private const string ServerNameName = "serverName";
		private const string LastPlayedName = "lastPlayed";
		private const string BossName = "boss";
		private const string DevModeName = "devMode";
		private const string NoSpawnName = "noSpawn";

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
		/// Sets whether a login had natural spawning off, leaving its place in the list
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">The login, or one of the same character and world</param>
		/// <param name="noSpawn">Whether it had natural spawning off</param>
		/// <returns>True when the list holds the login and its no spawn changed</returns>
		public static bool SetNoSpawn(List<Login> logins, Login login, bool noSpawn)
		{
			Login listed = logins.Find(l => l.SameAs(login));
			if (listed == null || listed.NoSpawn == noSpawn)
			{
				return(false);
			}
			listed.NoSpawn = noSpawn;
			return(true);
		}

		/// <summary>
		/// Checks whether the list's login of a character and world had natural spawning off
		/// </summary>
		/// <param name="logins">The list</param>
		/// <param name="login">A login of the same character and world</param>
		/// <returns>True when the list holds it and it had</returns>
		public static bool WasNoSpawn(List<Login> logins, Login login)
		{
			Login listed = logins.Find(l => l.SameAs(login));
			return(listed != null && listed.NoSpawn);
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
		/// Reads the list from its JSON, skipping logins without a character, and keeping at most MaxKept
		/// </summary>
		/// <param name="json">The JSON, or null</param>
		/// <returns>The logins, most recent first</returns>
		/// <exception cref="JsonException">When the JSON can't be read</exception>
		public static List<Login> Parse(string json)
		{
			List<Login> logins = new List<Login>();
			if (string.IsNullOrWhiteSpace(json))
			{
				return(logins);
			}
			JToken root;
			// Times are read as the text they're written as, rather than turned into dates by the reader's culture
			using (JsonTextReader reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
			{
				root = JToken.ReadFrom(reader);
			}
			JArray entries = ((root is JObject list) ? (list[LoginsName] as JArray) : null);
			if (entries == null)
			{
				return(logins);
			}
			foreach (JToken token in entries)
			{
				if (!(token is JObject entry))
				{
					continue;
				}
				Login login = new Login
				{
					CharacterFile = Text(entry, CharacterFileName),
					CharacterName = Text(entry, CharacterNameName),
					WorldFile = Text(entry, WorldFileName),
					WorldName = Text(entry, WorldNameName),
					ServerKey = Text(entry, ServerKeyName),
					ServerName = Text(entry, ServerNameName),
					LastPlayed = ParseTime(Text(entry, LastPlayedName)),
					Boss = Text(entry, BossName),
					DevMode = Flag(entry, DevModeName),
					NoSpawn = Flag(entry, NoSpawnName)
				};
				// A login repeating an earlier one is older, and the earlier one is kept
				if (login.CharacterFile.Length > 0 && logins.Count < MaxKept && !logins.Exists(l => l.SameAs(login)))
				{
					logins.Add(login);
				}
			}
			return(logins);
		}

		/// <summary>
		/// Writes the list as JSON, indented so it reads easily
		/// </summary>
		/// <param name="logins">The logins, most recent first</param>
		/// <returns>The JSON</returns>
		public static string Write(List<Login> logins)
		{
			JArray entries = new JArray();
			foreach (Login login in logins)
			{
				string time = WriteTime(login.LastPlayed);
				entries.Add(new JObject
				{
					[CharacterFileName] = login.CharacterFile ?? "",
					[CharacterNameName] = login.CharacterName ?? "",
					[WorldFileName] = login.WorldFile ?? "",
					[WorldNameName] = login.WorldName ?? "",
					[ServerKeyName] = login.ServerKey ?? "",
					[ServerNameName] = login.ServerName ?? "",
					[LastPlayedName] = ((time.Length > 0) ? new JValue(time) : JValue.CreateNull()),
					[BossName] = login.Boss ?? "",
					[DevModeName] = login.DevMode,
					[NoSpawnName] = login.NoSpawn
				});
			}
			return(new JObject { [LoginsName] = entries }.ToString(Formatting.Indented) + "\n");
		}


		/// <summary>
		/// Reads a text field of a login's JSON
		/// </summary>
		/// <param name="entry">The login's JSON object</param>
		/// <param name="name">The field's name</param>
		/// <returns>The field's text, or empty when it's missing or isn't text</returns>
		private static string Text(JObject entry, string name)
		{
			JToken value = entry[name];
			return((value != null && value.Type == JTokenType.String) ? (string)value : "");
		}

		/// <summary>
		/// Reads a true or false field of a login's JSON
		/// </summary>
		/// <param name="entry">The login's JSON object</param>
		/// <param name="name">The field's name</param>
		/// <returns>The field's value, or false when it's missing or isn't true or false</returns>
		private static bool Flag(JObject entry, string name)
		{
			JToken value = entry[name];
			return(value != null && value.Type == JTokenType.Boolean && (bool)value);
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
	}
}
