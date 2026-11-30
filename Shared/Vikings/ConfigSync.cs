using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Kriona.Join;
using Kriona.Shared;

namespace Kriona.Vikings
{
	/// <summary>
	/// Makes clients use the server's settings while they're connected to it
	/// </summary>
	/// <remarks>
	/// A server sends its settings to each client with the mod once the client says hello (see ServerCheck), and again
	/// to all of them whenever a setting changes, from its config file or Configuration Manager. A client sets its own
	/// entries to the server's values without saving them, puts them back whenever its own file or Configuration
	/// Manager changes one, and reads its own file again when it leaves the world. Settings in LocalSettings only
	/// affect the player's own game, so each player keeps their own. The server's Enabled is taken only once the player
	/// has the mod on or chose to turn it on as they joined (see JoinSwitch)
	/// </remarks>
	internal static class ConfigSync
	{
		/// <summary>
		/// The server's settings, sent to a client
		/// </summary>
		private static string ConfigRpc
		{
			get
			{
				return(VikingMod.Guid + ".Config");
			}
		}

		/// <summary>
		/// The keys of settings each player keeps their own value of
		/// </summary>
		private static readonly HashSet<string> LocalSettings = new HashSet<string>();

		/// <summary>
		/// The connections of the clients with the mod, on the server
		/// </summary>
		private static readonly HashSet<ZRpc> clients = new HashSet<ZRpc>();

		private static ConfigFile config;

		/// <summary>
		/// The server's values by setting, on a client that has received them, or null
		/// </summary>
		private static Dictionary<ConfigDefinition, string> serverValues;

		/// <summary>
		/// The client's SaveOnConfigSet from before it took the server's values, put back when it leaves
		/// </summary>
		private static bool savedSaveOnConfigSet;

		/// <summary>
		/// Set while entries are being set by the sync itself, so the changes don't count as the player's
		/// </summary>
		private static bool applying;

		/// <summary>
		/// Set when a setting changed, so the server sends its settings again or the client puts the server's back
		/// </summary>
		private static bool changed;

		/// <summary>
		/// Set when the client's own config file was read again, unless the sync read it, until Update has checked it
		/// </summary>
		private static bool reloaded;

		/// <summary>
		/// The Enabled setting's place in the file (see ModSwitch)
		/// </summary>
		private static readonly ConfigDefinition EnabledDefinition = new ConfigDefinition(ModSwitch.Section, ModSwitch.Key);

		/// <summary>
		/// The plugin's config file's full path, or null before Init
		/// </summary>
		public static string FilePath
		{
			get
			{
				return(config?.ConfigFilePath);
			}
		}

		/// <summary>
		/// Whether the server this client is connected to has the mod on, by the settings it sent - true until they
		/// arrive, and for a server that doesn't send Enabled
		/// </summary>
		public static bool ServerEnabled
		{
			get
			{
				if (serverValues == null || !serverValues.TryGetValue(EnabledDefinition, out string value))
				{
					return(true);
				}
				return(!string.Equals(value.Trim(), "false", StringComparison.OrdinalIgnoreCase));
			}
		}

		/// <summary>
		/// Starts listening for changes to the plugin's settings
		/// </summary>
		/// <param name="pluginConfig">The plugin's BepInEx config</param>
		/// <param name="localSettings">The keys of the settings that only affect the player's own game</param>
		public static void Init(ConfigFile pluginConfig, params string[] localSettings)
		{
			config = pluginConfig;
			LocalSettings.UnionWith(localSettings);
			config.SettingChanged += OnSettingChanged;
			config.ConfigReloaded += OnConfigReloaded;
			JoinSwitch.Init();
		}

		/// <summary>
		/// Sends the server's settings again, or puts the server's back on a client, after a setting changed - leaving a
		/// server that requires the mod when the player turned it off (see JoinSwitch) - then turns the mod on or off as
		/// its Enabled now says (see ModSwitch.ApplyPending). Call it from the plugin's Update, also while the mod is off
		/// </summary>
		public static void Update()
		{
			JoinPrompt.Update();
			UpdateChanged();
			ModSwitch.ApplyPending();
		}

		/// <summary>
		/// Puts the server's settings on the client again after the player answered the question asked as they joined
		/// (see JoinSwitch), now taking its Enabled too
		/// </summary>
		public static void TakeServerValues()
		{
			if (serverValues != null)
			{
				Apply();
			}
		}

		/// <summary>
		/// Sends the server's settings again, or puts the server's back on a client, after a setting changed
		/// </summary>
		private static void UpdateChanged()
		{
			bool wasReloaded = reloaded;
			reloaded = false;
			if (!changed)
			{
				return;
			}
			changed = false;
			if (ZNet.instance == null)
			{
				return;
			}
			if (ZNet.instance.IsServer())
			{
				SendToAll();
				return;
			}
			if (serverValues == null)
			{
				return;
			}
			if (config.TryGetEntry(EnabledDefinition, out ConfigEntry<bool> enabled) && JoinSwitch.CheckTurnedOff(enabled.Value, wasReloaded))
			{
				return;
			}
			Apply();
			MessageHud.instance?.ShowMessage(MessageHud.MessageType.TopLeft, VikingMod.Name + ": using the server's settings");
		}

		/// <summary>
		/// Listens for the server's settings on a client's connection to it
		/// </summary>
		/// <param name="peer">The server</param>
		public static void Register(ZNetPeer peer)
		{
			peer.m_rpc.Register<ZPackage>(ConfigRpc, RPC_Config);
		}

		/// <summary>
		/// Sends the server's settings to a client with the mod that just said hello, and to it again whenever they
		/// change
		/// </summary>
		/// <param name="rpc">The client's connection</param>
		public static void AddClient(ZRpc rpc)
		{
			ForgetDisconnected();
			clients.Add(rpc);
			Send(rpc);
		}

		/// <summary>
		/// Forgets the clients on a server, and reads the client's own settings again on a client, when leaving a world
		/// </summary>
		/// <remarks>
		/// The settings in LocalSettings keep the values they had while connected, and are saved to the player's file
		/// when they differ from it, since they're the player's own
		/// </remarks>
		public static void Leave()
		{
			clients.Clear();
			changed = false;
			if (serverValues == null)
			{
				return;
			}
			serverValues = null;
			Dictionary<ConfigDefinition, object> local = new Dictionary<ConfigDefinition, object>();
			foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
			{
				if (LocalSettings.Contains(pair.Key.Key))
				{
					local[pair.Key] = pair.Value.BoxedValue;
				}
			}
			bool differs = false;
			applying = true;
			try
			{
				config.Reload();
				foreach (KeyValuePair<ConfigDefinition, object> pair in local)
				{
					ConfigEntryBase entry = config[pair.Key];
					if (!Equals(entry.BoxedValue, pair.Value))
					{
						entry.BoxedValue = pair.Value;
						differs = true;
					}
				}
			}
			finally
			{
				applying = false;
				config.SaveOnConfigSet = savedSaveOnConfigSet;
			}
			if (differs && savedSaveOnConfigSet)
			{
				config.Save();
			}
			VikingMod.Log.LogInfo("Left the server, so using this game's own settings again");
		}

		/// <summary>
		/// Forgets the clients on a server that have disconnected
		/// </summary>
		private static void ForgetDisconnected()
		{
			HashSet<ZRpc> connected = new HashSet<ZRpc>();
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.m_rpc != null)
				{
					connected.Add(peer.m_rpc);
				}
			}
			clients.IntersectWith(connected);
		}

		/// <summary>
		/// Notes a change to a setting that's shared, unless the sync made it
		/// </summary>
		/// <param name="sender">The plugin's config</param>
		/// <param name="args">The setting that changed</param>
		private static void OnSettingChanged(object sender, SettingChangedEventArgs args)
		{
			if (!applying && !LocalSettings.Contains(args.ChangedSetting.Definition.Key))
			{
				changed = true;
			}
		}

		/// <summary>
		/// Notes that the config file was read again, unless the sync read it
		/// </summary>
		/// <param name="sender">The plugin's config</param>
		/// <param name="args">Unused</param>
		private static void OnConfigReloaded(object sender, EventArgs args)
		{
			if (!applying)
			{
				changed = true;
				reloaded = true;
			}
		}

		/// <summary>
		/// Sends the server's settings to every client with the mod, forgetting the ones that have disconnected
		/// </summary>
		private static void SendToAll()
		{
			HashSet<ZRpc> connected = new HashSet<ZRpc>();
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.m_rpc != null && clients.Contains(peer.m_rpc))
				{
					connected.Add(peer.m_rpc);
					Send(peer.m_rpc);
				}
			}
			clients.IntersectWith(connected);
		}

		/// <summary>
		/// Sends the server's shared settings to a client
		/// </summary>
		/// <param name="rpc">The client's connection</param>
		private static void Send(ZRpc rpc)
		{
			List<ConfigEntryBase> entries = new List<ConfigEntryBase>();
			foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
			{
				if (!LocalSettings.Contains(pair.Key.Key))
				{
					entries.Add(pair.Value);
				}
			}
			ZPackage package = new ZPackage();
			package.Write(entries.Count);
			foreach (ConfigEntryBase entry in entries)
			{
				package.Write(entry.Definition.Section);
				package.Write(entry.Definition.Key);
				package.Write(entry.GetSerializedValue());
			}
			rpc.Invoke(ConfigRpc, package);
		}

		/// <summary>
		/// Takes the server's settings on a client, without saving them to its own file
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		/// <param name="package">The settings, as a count and each one's section, key and value</param>
		private static void RPC_Config(ZRpc rpc, ZPackage package)
		{
			Dictionary<ConfigDefinition, string> values = new Dictionary<ConfigDefinition, string>();
			int count = package.ReadInt();
			for (int i = 0; i < count; i++)
			{
				string section = package.ReadString();
				string key = package.ReadString();
				values[new ConfigDefinition(section, key)] = package.ReadString();
			}
			if (serverValues == null)
			{
				savedSaveOnConfigSet = config.SaveOnConfigSet;
				config.SaveOnConfigSet = false;
				VikingMod.Log.LogInfo("Using the server's settings while connected to it");
			}
			serverValues = values;
			Apply();
		}

		/// <summary>
		/// Sets the client's entries to the server's values, skipping any this version doesn't have, and the server's
		/// Enabled while the player has the mod off and hasn't chosen to turn it on (see JoinSwitch)
		/// </summary>
		private static void Apply()
		{
			applying = true;
			try
			{
				foreach (KeyValuePair<ConfigDefinition, string> value in serverValues)
				{
					if (value.Key.Equals(EnabledDefinition) && !JoinSwitch.TakesServerEnabled)
					{
						continue;
					}
					if (config.ContainsKey(value.Key))
					{
						config[value.Key].SetSerializedValue(value.Value);
					}
				}
			}
			finally
			{
				applying = false;
			}
		}
	}
}
