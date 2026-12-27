using System;
using System.Collections.Generic;
using System.IO;

namespace RecentLogins.Logins
{
	/// <summary>
	/// The recent logins, kept in a file beside the game's own characters and worlds folders
	/// </summary>
	/// <remarks>
	/// The file sits in the game's save folder rather than BepInEx's config folder, so every mod manager profile
	/// shares it as they share the characters and worlds it names. Deleting a save from the Manage Saves screen runs
	/// on a background thread, so every use of the list is locked
	/// </remarks>
	internal static class LoginStore
	{
		private const string FileName = "RecentLogins.json";

		private static readonly object sync = new object();

		/// <summary>
		/// The logins, most recent first, or null until the file is read
		/// </summary>
		private static List<Login> logins;

		private static string path;

		/// <summary>
		/// The login being played, from when the character spawns until the game shuts down, or null outside a game
		/// </summary>
		private static Login playing;

		/// <summary>
		/// Goes up each time the list changes, so the menu knows to show it again
		/// </summary>
		private static volatile int version;

		/// <summary>
		/// Goes up each time the list changes
		/// </summary>
		public static int Version => version;

		/// <summary>
		/// The most recent logins
		/// </summary>
		/// <param name="count">The most to return</param>
		/// <returns>A copy of the first logins in the list, most recent first</returns>
		public static List<Login> Recent(int count)
		{
			lock (sync)
			{
				Load();
				return(logins.GetRange(0, Math.Min(Math.Max(count, 0), logins.Count)));
			}
		}

		/// <summary>
		/// The name a recent login gave a server
		/// </summary>
		/// <param name="serverKey">The server's key</param>
		/// <returns>The server's name in its most recent login, or null when none has it</returns>
		public static string ServerName(string serverKey)
		{
			lock (sync)
			{
				Load();
				return(logins.Find(l => l.ServerKey == serverKey)?.ServerName);
			}
		}

		/// <summary>
		/// Gives each server in the list the name the Join menu has for it, and saves the list when one changed
		/// </summary>
		public static void NameServers()
		{
			lock (sync)
			{
				Load();
				bool changed = false;
				foreach (string key in logins.FindAll(l => !l.IsLocal).ConvertAll(l => l.ServerKey))
				{
					if (!ServerKey.TryParse(key, out ServerJoinData server))
					{
						continue;
					}
					string name = ServerNames.Find(server);
					if (name != null && LoginList.RenameServer(logins, key, name))
					{
						changed = true;
					}
				}
				if (changed)
				{
					Save();
				}
			}
		}

		/// <summary>
		/// Puts a login first in the list, played now, and saves it, noting it as the login being played - with the
		/// latest boss the character has killed in any login, that boss on every other login of theirs, and the dev
		/// mode and no spawn its earlier login had, until the game saves the character again (see StillPlaying)
		/// </summary>
		/// <param name="login">The login, with the latest boss the character has killed</param>
		public static void Record(Login login)
		{
			lock (sync)
			{
				Load();
				login.LastPlayed = DateTime.UtcNow;
				login.Boss = Bosses.Strongest(login.Boss, LoginList.CharacterBoss(logins, login.CharacterFile));
				login.DevMode = LoginList.WasDevMode(logins, login);
				login.NoSpawn = LoginList.WasNoSpawn(logins, login);
				playing = login;
				bool added = LoginList.Add(logins, login);
				if (LoginList.RaiseBoss(logins, login.CharacterFile, login.Boss) || added)
				{
					Save();
				}
			}
		}

		/// <summary>
		/// Checks whether a character last played a world with natural spawning off
		/// </summary>
		/// <param name="login">A login of the character and world</param>
		/// <returns>True when the list holds their login and it had</returns>
		public static bool WasNoSpawn(Login login)
		{
			lock (sync)
			{
				Load();
				return(LoginList.WasNoSpawn(logins, login));
			}
		}

		/// <summary>
		/// Marks the login being played as played now, raises its character's boss to the latest they've killed, notes
		/// whether it's in Kriona Dev Tools' dev mode and has natural spawning off, and saves the list
		/// </summary>
		/// <param name="ended">Whether the game is shutting down, so no login is being played after this</param>
		/// <param name="boss">The latest boss the character has killed, or empty for none</param>
		/// <param name="devMode">Whether the character is in dev mode (see DevMode)</param>
		/// <param name="noSpawn">Whether natural spawning is off (see DevMode)</param>
		public static void StillPlaying(bool ended, string boss, bool devMode, bool noSpawn)
		{
			lock (sync)
			{
				if (playing == null)
				{
					return;
				}
				Load();
				bool raised = LoginList.RaiseBoss(logins, playing.CharacterFile, boss);
				bool dev = LoginList.SetDevMode(logins, playing, devMode);
				bool spawn = LoginList.SetNoSpawn(logins, playing, noSpawn);
				if (LoginList.Played(logins, playing, DateTime.UtcNow) || raised || dev || spawn)
				{
					Save();
				}
				if (ended)
				{
					playing = null;
				}
			}
		}

		/// <summary>
		/// Takes the logins to a deleted world of the player's own, or of a deleted character, out of the list and
		/// saves it
		/// </summary>
		/// <param name="dataType">Whether a world or a character was deleted</param>
		/// <param name="name">The save's file name</param>
		public static void Forget(SaveDataType dataType, string name)
		{
			lock (sync)
			{
				Load();
				int removed = 0;
				if (dataType == SaveDataType.World)
				{
					removed = LoginList.RemoveWorld(logins, name);
				}
				else if (dataType == SaveDataType.Character)
				{
					removed = LoginList.RemoveCharacter(logins, name);
				}
				if (removed > 0)
				{
					Save();
				}
			}
		}

		/// <summary>
		/// Takes a login the player removed from the menu out of the list and saves it, so an older login takes its
		/// place on the menu
		/// </summary>
		/// <param name="login">The login</param>
		public static void Remove(Login login)
		{
			lock (sync)
			{
				Load();
				if (LoginList.Remove(logins, login))
				{
					Save();
				}
			}
		}

		/// <summary>
		/// Reads the file the first time the list is used, starting an empty list when there's none or it can't be read
		/// </summary>
		private static void Load()
		{
			if (logins != null)
			{
				return;
			}
			path = Path.Combine(Utils.GetSaveDataPath(FileHelpers.FileSource.Local), FileName);
			try
			{
				logins = (File.Exists(path) ? LoginList.Parse(File.ReadAllText(path)) : new List<Login>());
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't read " + path + ": " + e.Message);
				logins = new List<Login>();
			}
		}

		/// <summary>
		/// Writes the list to the file and marks it changed
		/// </summary>
		private static void Save()
		{
			version++;
			try
			{
				File.WriteAllText(path, LoginList.Write(logins));
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't write " + path + ": " + e.Message);
			}
		}
	}
}
