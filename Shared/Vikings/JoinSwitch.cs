using System;
using System.IO;
using Kriona.Join;
using Kriona.Shared;

namespace Kriona.Vikings
{
	/// <summary>
	/// What happens to the mod's Enabled setting on a server that requires the mod - asking a player who has it off
	/// whether to turn it on as they join (see JoinPrompt), and leaving the server when they turn it off while on it
	/// </summary>
	/// <remarks>
	/// A server with the mod on requires it, and a client takes the server's settings while connected (see ConfigSync)
	/// - but not its Enabled until the player has answered. Yes writes Enabled = true to the player's own file. Only For
	/// This Connection takes the server's Enabled without saving it, the way the other settings are, so the player's own
	/// false comes back when they leave, and the file still says false if the game never gets to leave, as in a power
	/// cut. No leaves the server. Turning it off while on the server - in the file or in Configuration Manager - leaves
	/// the server too, saving false to the file when it was changed in Configuration Manager
	/// </remarks>
	internal static class JoinSwitch
	{
		/// <summary>
		/// Whether this client is connecting to or playing on a server
		/// </summary>
		private static bool connected;

		/// <summary>
		/// The player's own Enabled, from their config file, as it was when they connected or as they've set it since
		/// </summary>
		private static bool ownEnabled;

		/// <summary>
		/// Set once the player chose Only For This Connection
		/// </summary>
		private static bool thisConnection;

		/// <summary>
		/// Whether the client takes the server's Enabled - when the player has it on, or chose to turn it on
		/// </summary>
		public static bool TakesServerEnabled
		{
			get
			{
				return(ownEnabled || thisConnection);
			}
		}

		/// <summary>
		/// Sets up the question asked as a player joins
		/// </summary>
		public static void Init()
		{
			JoinPrompt.Init(VikingMod.Name, NeedsAnswer, OnAnswer);
		}

		/// <summary>
		/// Notes the player's own Enabled as a client connects to a server
		/// </summary>
		public static void OnConnect()
		{
			connected = true;
			ownEnabled = ModSwitch.IsOn;
			thisConnection = false;
		}

		/// <summary>
		/// Forgets the server and takes any question down when leaving it
		/// </summary>
		public static void Leave()
		{
			connected = false;
			thisConnection = false;
			JoinPrompt.Forget();
		}

		/// <summary>
		/// Leaves a server that requires the mod when the player turns it off while on it - checked by ConfigSync on a
		/// client using the server's settings, before it puts the server's values back
		/// </summary>
		/// <param name="value">The Enabled entry's value now</param>
		/// <param name="reloaded">Whether the player's config file was just read again, so the entry holds its value -
		/// otherwise it was changed in Configuration Manager</param>
		/// <returns>True when leaving the server</returns>
		public static bool CheckTurnedOff(bool value, bool reloaded)
		{
			if (!connected)
			{
				return(false);
			}
			bool wasOn = ownEnabled;
			if (reloaded)
			{
				ownEnabled = value;
				if (!wasOn || value || !ServerCheck.ServerRequires)
				{
					return(false);
				}
			}
			else
			{
				if (value || !ServerCheck.ServerRequires)
				{
					return(false);
				}
				if (wasOn)
				{
					WriteOwnEnabled(false);
				}
				ownEnabled = false;
				thisConnection = false;
			}
			ConnectRefusal.Leave(VikingMod.Name + " was turned off, and this server requires it", ZNet.ConnectionStatus.ErrorDisconnected);
			return(true);
		}

		/// <summary>
		/// Whether the join waits for the player's answer - while they have the mod off and the server requires it
		/// </summary>
		/// <returns>True to ask</returns>
		private static bool NeedsAnswer()
		{
			return(connected && !TakesServerEnabled && ServerCheck.ServerRequires);
		}

		/// <summary>
		/// Turns the mod on for good or for this connection, or leaves the server, as the player chose
		/// </summary>
		/// <param name="answer">What they chose</param>
		private static void OnAnswer(JoinPrompt.Answer answer)
		{
			switch (answer)
			{
				case JoinPrompt.Answer.Yes:
					WriteOwnEnabled(true);
					ownEnabled = true;
					ConfigSync.TakeServerValues();
					break;
				case JoinPrompt.Answer.ThisConnection:
					thisConnection = true;
					ConfigSync.TakeServerValues();
					VikingMod.Log.LogInfo(VikingMod.Name + " is on while connected to this server, and off again once you leave it");
					break;
				default:
					ConnectRefusal.Leave("This server requires " + VikingMod.Name + ", which you have turned off", ZNet.ConnectionStatus.ErrorVersion);
					break;
			}
		}

		/// <summary>
		/// Writes the player's own Enabled to their config file, changing only that line so the server's values taken
		/// in the meantime aren't saved with it
		/// </summary>
		/// <param name="on">Whether the mod is to be on</param>
		private static void WriteOwnEnabled(bool on)
		{
			string path = ConfigSync.FilePath;
			if (path == null)
			{
				return;
			}
			try
			{
				string text = (File.Exists(path) ? File.ReadAllText(path) : "");
				string updated = SetValue(text, ModSwitch.Section, ModSwitch.Key, (on ? "true" : "false"));
				if (updated != text)
				{
					File.WriteAllText(path, updated);
				}
			}
			catch (Exception e)
			{
				VikingMod.Log.LogWarning("Couldn't write " + path + ": " + e.Message);
			}
		}

		/// <summary>
		/// Sets one setting's value in a BepInEx config file's text, keeping every other line as it is - adding the
		/// setting, and its section at the top when that's missing too
		/// </summary>
		/// <param name="text">The file's text</param>
		/// <param name="section">The setting's section, without its brackets</param>
		/// <param name="key">The setting's key</param>
		/// <param name="value">Its new value</param>
		/// <returns>The new text, with the file's own line endings</returns>
		internal static string SetValue(string text, string section, string key, string value)
		{
			string ending = (text.Contains("\r\n") ? "\r\n" : "\n");
			string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
			string header = "[" + section + "]";
			int sectionLine = -1;
			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i].Trim();
				if (line.StartsWith("[") && line.EndsWith("]"))
				{
					if (sectionLine >= 0)
					{
						break;
					}
					if (line == header)
					{
						sectionLine = i;
					}
					continue;
				}
				if (sectionLine < 0 || line.StartsWith("#"))
				{
					continue;
				}
				int equals = line.IndexOf('=');
				if (equals > 0 && line.Substring(0, equals).Trim() == key)
				{
					lines[i] = key + " = " + value;
					return(string.Join(ending, lines));
				}
			}
			if (sectionLine >= 0)
			{
				string[] added = new string[lines.Length + 1];
				Array.Copy(lines, added, sectionLine + 1);
				added[sectionLine + 1] = key + " = " + value;
				Array.Copy(lines, sectionLine + 1, added, sectionLine + 2, lines.Length - sectionLine - 1);
				return(string.Join(ending, added));
			}
			return(header + ending + key + " = " + value + ending + ending + text);
		}
	}
}
