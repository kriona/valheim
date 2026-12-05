using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using Kriona.Shared;

namespace TweakStats
{
	/// <summary>
	/// Reads the config file and applies its tweaks, starting from the game's own values each time
	/// </summary>
	public static class Tweaks
	{
		/// <summary>
		/// Names shown in a problem message before the rest are counted
		/// </summary>
		private const int NamesShown = 3;

		/// <summary>
		/// The world being played, set when it is known - as the host or server when ZNet starts, and as a client once
		/// the server has sent it - or null at the main menu
		/// </summary>
		public static World CurrentWorld;

		/// <summary>
		/// The text of this game's config file, which a server sends to the players who join it
		/// </summary>
		public static string LocalText = "";

		private static TweakFile localFile = new TweakFile();

		/// <summary>
		/// The config the server sent, used in place of this game's own while connected to it, or null
		/// </summary>
		private static TweakFile serverFile;

		/// <summary>
		/// A message to show once the player is in the world, or null
		/// </summary>
		private static string pendingMessage;

		/// <summary>
		/// The sections the last apply skipped because they need the server to have the mod, logged once the player is in
		/// the world, since the server's config arrives just after a client first applies its own
		/// </summary>
		private static readonly List<string> skippedNotes = new List<string>();

		/// <summary>
		/// Whether the skipped sections were logged for the current connection
		/// </summary>
		private static bool skippedNoticed;

		/// <summary>
		/// Problems already logged since the file was last read, so applying the file again doesn't repeat them
		/// </summary>
		private static readonly HashSet<string> reported = new HashSet<string>();

		/// <summary>
		/// Lists Enabled in Configuration Manager
		/// </summary>
		private static ConfigMirror mirror;

		private static ConfigEntry<bool> enabledEntry;

		/// <summary>
		/// Whether this game's config file has the mod on
		/// </summary>
		public static bool Enabled
		{
			get
			{
				return(localFile.Enabled);
			}
		}

		/// <summary>
		/// Lists Enabled in Configuration Manager, before the config file is first read
		/// </summary>
		/// <param name="config">The plugin's BepInEx config</param>
		public static void Init(ConfigFile config)
		{
			mirror = new ConfigMirror(config, OnEnabledEntryChanged);
			enabledEntry = mirror.Bind(ModSwitch.Section, ModSwitch.Key, true, ModSwitch.Description, null, null, null);
		}

		/// <summary>
		/// Reads the config file and logs the lines that couldn't be read
		/// </summary>
		public static void Load()
		{
			reported.Clear();
			string text;
			try
			{
				text = File.Exists(Plugin.ConfigPath) ? File.ReadAllText(Plugin.ConfigPath) : "";
			}
			catch (Exception e)
			{
				Plugin.Log.LogError("Couldn't read " + Plugin.ConfigPath + ": " + e.Message);
				return;
			}
			LocalText = text;
			localFile = TweakFile.Parse(text);
			foreach (string problem in localFile.Problems)
			{
				Report(Path.GetFileName(Plugin.ConfigPath) + " " + problem);
			}
			SyncEnabledEntry();
		}

		/// <summary>
		/// Shows in Configuration Manager whether the mod is to be on - as the config file says, or on for this
		/// connection (see JoinChoice)
		/// </summary>
		public static void SyncEnabledEntry()
		{
			mirror?.Sync(() => enabledEntry.Value = JoinChoice.WantsOn(localFile.Enabled));
		}

		/// <summary>
		/// Reads the config file again after it changed and applies it, sending it to the players on this game's world,
		/// with a message saying so
		/// </summary>
		public static void Reload()
		{
			bool wasEnabled = localFile.Enabled;
			Load();
			JoinChoice.CheckFileChanged(wasEnabled, localFile.Enabled);
			Refresh();
			Plugin.Log.LogInfo("Reloaded " + Path.GetFileName(Plugin.ConfigPath));
			string message = Plugin.PluginName + ": config reloaded";
			if (ModSwitch.IsOn && UsingServerConfig)
			{
				message += ", but this server's config is used while you're on it";
			}
			else if (reported.Count > 0)
			{
				message += " with " + reported.Count + ((reported.Count == 1) ? " problem" : " problems") + " - see the BepInEx log";
			}
			MessageHud.instance?.ShowMessage(MessageHud.MessageType.TopLeft, message);
			if (ModSwitch.IsOn && skippedNoticed)
			{
				NoticeSkipped();
			}
		}

		/// <summary>
		/// Sends the config file just read to the players on this game's world, and turns the mod on or off as it says -
		/// or on while it's on only for this connection (see JoinChoice) - applying it when the mod is on
		/// </summary>
		/// <remarks>
		/// The config is sent while the mod is off too, so the players already on the world stop using a config it sent
		/// before
		/// </remarks>
		private static void Refresh()
		{
			if (RunsWorld)
			{
				ServerSync.SendConfigToAll();
			}
			bool on = JoinChoice.WantsOn(localFile.Enabled);
			if (ModSwitch.IsOn != on)
			{
				ModSwitch.Set(on);
			}
			else if (ModSwitch.IsOn)
			{
				Apply();
			}
		}

		/// <summary>
		/// Writes Enabled to the config file when it's changed in Configuration Manager, leaving a server that requires
		/// the mod when it was turned off (see JoinChoice), then reads the file again and applies it
		/// </summary>
		private static void OnEnabledEntryChanged()
		{
			JoinChoice.CheckEntryChanged(enabledEntry.Value);
			SetEnabled(enabledEntry.Value);
		}

		/// <summary>
		/// Writes Enabled to the config file, then reads the file again and applies it
		/// </summary>
		/// <param name="on">Whether the mod is to be on</param>
		public static void SetEnabled(bool on)
		{
			string path = Plugin.ConfigPath;
			try
			{
				string text = (File.Exists(path) ? File.ReadAllText(path) : "");
				string updated = TweakFile.SetEnabled(text, on);
				if (updated != text)
				{
					File.WriteAllText(path, updated);
				}
			}
			catch (Exception e)
			{
				Plugin.Log.LogError("Couldn't write " + path + ": " + e.Message);
			}
			Plugin.Watcher?.Remember();
			Load();
			Refresh();
		}

		/// <summary>
		/// Puts back the game's own values when the mod is turned off, and applies the tweaks again when it's turned on,
		/// adding or removing the tweakstats command
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		public static void Switched(bool on)
		{
			if (on)
			{
				CurrentWorld = FindWorld();
			}
			Commands.SetRegistered(on);
			Apply();
		}

		/// <summary>
		/// The world being played, for when the mod is turned on in it
		/// </summary>
		/// <returns>The world this game runs, or the server's once it has sent it, or null at the main menu</returns>
		private static World FindWorld()
		{
			if (ZNet.instance == null)
			{
				return(null);
			}
			if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer() != null)
			{
				return(ZNet.World);
			}
			return(null);
		}

		/// <summary>
		/// Switches to the config a server sent, telling the player when their own config file is ignored because of it,
		/// or goes back to this game's own config when the server has the mod off
		/// </summary>
		/// <param name="text">The server's config file</param>
		public static void UseServerConfig(string text)
		{
			TweakFile file = TweakFile.Parse(text);
			if (!file.Enabled)
			{
				if (serverFile != null)
				{
					Plugin.Log.LogInfo("The server has " + Plugin.PluginName + " off, so " + Path.GetFileName(Plugin.ConfigPath) + " is used");
					serverFile = null;
					pendingMessage = null;
					if (ModSwitch.IsOn)
					{
						Apply();
					}
				}
				return;
			}
			serverFile = file;
			foreach (string problem in serverFile.Problems)
			{
				Report("the server's config " + problem);
			}
			Plugin.Log.LogInfo("Using the server's config");
			if (localFile.Sections.Count > 0)
			{
				pendingMessage = Plugin.PluginName + ": this server has its own config, so your " + Path.GetFileName(Plugin.ConfigPath) + " is ignored while you're on it";
				Plugin.Log.LogInfo(pendingMessage);
			}
			if (ModSwitch.IsOn)
			{
				Apply();
			}
		}

		/// <summary>
		/// Goes back to this game's own config file after leaving a server
		/// </summary>
		public static void ClearServerConfig()
		{
			serverFile = null;
			pendingMessage = null;
			skippedNoticed = false;
		}

		/// <summary>
		/// Shows the message waiting for the player and logs the skipped sections, once they're in the world
		/// </summary>
		public static void ShowPendingMessage()
		{
			if (MessageHud.instance == null || Player.m_localPlayer == null)
			{
				return;
			}
			if (pendingMessage != null)
			{
				MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, pendingMessage);
				pendingMessage = null;
			}
			if (!skippedNoticed)
			{
				skippedNoticed = true;
				NoticeSkipped();
			}
		}

		/// <summary>
		/// Logs each section the last apply skipped, with a message saying how many
		/// </summary>
		private static void NoticeSkipped()
		{
			if (skippedNotes.Count == 0)
			{
				return;
			}
			foreach (string note in skippedNotes)
			{
				Report(note);
			}
			string message = Plugin.PluginName + ": this server doesn't have " + Plugin.PluginName + ", so " + skippedNotes.Count + ((skippedNotes.Count == 1) ? " section is" : " sections are") + " skipped - see the BepInEx log";
			MessageHud.instance?.ShowMessage(MessageHud.MessageType.TopLeft, message);
		}

		/// <summary>
		/// Whether this game runs the world - single player, hosting or a dedicated server
		/// </summary>
		public static bool RunsWorld
		{
			get
			{
				return(ZNet.instance != null && ZNet.instance.IsServer());
			}
		}

		/// <summary>
		/// Whether this game is using the config a server sent
		/// </summary>
		public static bool UsingServerConfig
		{
			get
			{
				return(serverFile != null);
			}
		}

		/// <summary>
		/// Whether creature, build piece and hit effect tweaks apply - when this game runs the world, or uses the config
		/// of a server that runs it, so every player with the mod uses the same values
		/// </summary>
		public static bool WorldTweaksApply
		{
			get
			{
				return(RunsWorld || UsingServerConfig);
			}
		}

		/// <summary>
		/// Whether this game, as the server, refuses players who don't have the same version of the mod - the
		/// requireMod setting, where auto requires it when the config has Creature, Piece or Effect sections
		/// </summary>
		public static bool RequireMod
		{
			get
			{
				if (!localFile.Settings.TryGetValue("requireMod", out string setting) || setting == "auto")
				{
					return(HasWorldSections(localFile));
				}
				return(setting == "true");
			}
		}

		/// <summary>
		/// Puts back the game's own values and, while the mod is on, applies every section that applies in the current
		/// world, then updates the creatures, pieces and equipment already in the world, and the player's known recipes
		/// while a world is running
		/// </summary>
		public static void Apply()
		{
			Instances.StartApply();
			Originals.Restore();
			skippedNotes.Clear();
			if (ModSwitch.IsOn && ObjectDB.instance != null)
			{
				foreach (TweakSection section in (serverFile ?? localFile).Sections)
				{
					if (section.Worlds == null || InWorld(section.Worlds))
					{
						ApplySection(section);
					}
				}
			}
			Instances.Sync();
			Instances.RefreshEquipmentEffects();
			// Once the world is being left, ZNet is already gone, and the prefabs in the player's piece tables may be
			// destroyed before the player is, so the game's recipe check would throw on them
			Player player = Player.m_localPlayer;
			if (player != null && ZNet.instance != null)
			{
				player.GetInventory().Changed();
			}
		}

		/// <summary>
		/// Puts back the game's own values while an action runs, then applies the tweaks again
		/// </summary>
		/// <param name="action">The action, e.g. listing the game's values</param>
		public static void WithoutTweaks(Action action)
		{
			Originals.Restore();
			try
			{
				action();
			}
			finally
			{
				Apply();
			}
		}

		/// <summary>
		/// Applies each line of a section to each object it names, logging each problem once
		/// </summary>
		/// <param name="section">The section</param>
		private static void ApplySection(TweakSection section)
		{
			string location = "line " + section.LineNumber + " [" + section.Header + "]: ";
			string source = Source() + " ";
			List<string> problems = new List<string>();
			List<string> skipped = new List<string>();
			List<Target> targets = Targets.Resolve(section.Selectors, problems, skipped);
			if (!WorldTweaksApply)
			{
				for (int i = targets.Count - 1; i >= 0; i--)
				{
					if (targets[i].NeedsServer)
					{
						skipped.Add(targets[i].Header);
						targets.RemoveAt(i);
					}
				}
			}
			foreach (string problem in problems)
			{
				Report(source + location + problem);
			}
			if (skipped.Count > 0)
			{
				skippedNotes.Add(source + location + "skipped " + DescribeNames(skipped) + " - creature, build piece and hit effect tweaks only apply in single player, when hosting, or on a server that has " + Plugin.PluginName);
			}
			foreach (TweakLine line in section.Lines)
			{
				Dictionary<string, List<string>> errors = new Dictionary<string, List<string>>();
				foreach (Target target in targets)
				{
					bool applied = target.TryApply(line.Path, line.Value, out string error);
					List<string> messages = Limits.TakeNotes();
					if (!applied && error != null)
					{
						messages.Add(error);
					}
					foreach (string message in messages)
					{
						if (!errors.TryGetValue(message, out List<string> names))
						{
							names = new List<string>();
							errors.Add(message, names);
						}
						names.Add(target.Header);
					}
				}
				foreach (KeyValuePair<string, List<string>> error in errors)
				{
					string where = source + "line " + line.LineNumber + " [" + section.Header + "]";
					if (error.Value.Count < targets.Count)
					{
						where += " " + DescribeNames(error.Value);
					}
					Report(where + ": " + line.Path + ": " + error.Key);
				}
			}
		}

		/// <summary>
		/// Whether the current world is one of a group's worlds
		/// </summary>
		/// <param name="worlds">World names or IDs, server addresses, Steam IDs or PlayFab IDs, or SinglePlayer for a
		/// world loaded without other players allowed</param>
		/// <returns>True when the current world is in the list</returns>
		private static bool InWorld(List<string> worlds)
		{
			if (CurrentWorld == null)
			{
				return(false);
			}
			foreach (string world in worlds)
			{
				if (world.Equals("SinglePlayer", StringComparison.OrdinalIgnoreCase) && ZNet.IsSinglePlayer)
				{
					return(true);
				}
				if (world.Equals(CurrentWorld.m_name, StringComparison.OrdinalIgnoreCase) || world == CurrentWorld.m_uid.ToString())
				{
					return(true);
				}
				if (IsCurrentServer(world))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Whether this game joined the world from a server matching a group entry - its address, with or without the
		/// port, or its Steam or PlayFab ID
		/// </summary>
		/// <param name="entry">The entry, e.g. 203.0.113.5, 203.0.113.5:2456 or valheim.example.com</param>
		/// <returns>True when the entry names the server this game is connected to</returns>
		private static bool IsCurrentServer(string entry)
		{
			if (ZNet.instance == null || ZNet.instance.IsServer())
			{
				return(false);
			}
			string host = ZNet.m_serverHost;
			if (!string.IsNullOrEmpty(host) && (entry.Equals(host, StringComparison.OrdinalIgnoreCase) || entry.Equals(host + ":" + ZNet.m_serverHostPort, StringComparison.OrdinalIgnoreCase)))
			{
				return(true);
			}
			if (ZNet.m_serverSteamID != 0 && entry == ZNet.m_serverSteamID.ToString())
			{
				return(true);
			}
			return(!string.IsNullOrEmpty(ZNet.m_serverPlayFabPlayerId) && entry.Equals(ZNet.m_serverPlayFabPlayerId, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Lists the objects a message is about, for when it doesn't apply to every object in the section
		/// </summary>
		/// <param name="names">The objects' section headers or selectors</param>
		/// <returns>The names in brackets, with a count of any more</returns>
		private static string DescribeNames(List<string> names)
		{
			if (names.Count <= NamesShown)
			{
				return("(" + string.Join(", ", names) + ")");
			}
			return("(" + string.Join(", ", names.GetRange(0, NamesShown)) + " and " + (names.Count - NamesShown) + " more)");
		}

		/// <summary>
		/// Logs a problem with the config file, unless it was already logged since the file was last read
		/// </summary>
		/// <param name="problem">The problem, starting with its line number</param>
		private static void Report(string problem)
		{
			if (reported.Add(problem))
			{
				Plugin.Log.LogWarning(problem);
			}
		}

		/// <summary>
		/// What the applied sections come from, for messages
		/// </summary>
		/// <returns>The config file's name, or "the server's config"</returns>
		private static string Source()
		{
			return(UsingServerConfig ? "the server's config" : Path.GetFileName(Plugin.ConfigPath));
		}

		/// <summary>
		/// Whether a config has sections whose tweaks need every player to use the same values
		/// </summary>
		/// <param name="file">The config</param>
		/// <returns>True when a section names creatures, build pieces or status effects</returns>
		private static bool HasWorldSections(TweakFile file)
		{
			foreach (TweakSection section in file.Sections)
			{
				foreach (string selector in section.Selectors)
				{
					string trimmed = selector.TrimStart();
					if (trimmed.StartsWith("Creature:", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("Piece:", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("Effect:", StringComparison.OrdinalIgnoreCase))
					{
						return(true);
					}
				}
			}
			return(false);
		}
	}
}
