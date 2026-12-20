using BepInEx.Configuration;
using Kriona.Join;
using Kriona.Shared;

namespace DvergrBuildPieces
{
	/// <summary>
	/// What happens to Enabled on a server that requires the mod - asking a player who has it off whether to turn it
	/// on as they join (see JoinPrompt), and leaving the server when they turn it off while on it
	/// </summary>
	/// <remarks>
	/// The server answers whether it requires the mod as soon as the client connects (see ServerCheck), before the join
	/// reaches the PeerInfo the question holds back. The client said hello with its version whether the mod was on or
	/// off, so the server lets the player in once they turn it on. Yes sets Enabled to true, which BepInEx saves. Only For
	/// This Connection turns the mod on without changing the file, so it's off again once the player leaves, and the
	/// file still says false if the game never gets to leave, as in a power cut. No leaves the server. Turning it off
	/// while on the server, in the file or in Configuration Manager, leaves the server too
	/// </remarks>
	internal static class JoinChoice
	{
		/// <summary>
		/// The Enabled setting, and the config file's watcher, which is told about the file Yes writes
		/// </summary>
		private static ConfigEntry<bool> enabled;
		private static ConfigWatcher watcher;

		/// <summary>
		/// Whether this client is connecting to or playing on a server
		/// </summary>
		private static bool connected;

		/// <summary>
		/// Set once the player chose Only For This Connection, keeping the mod on while the config file has it off
		/// </summary>
		private static bool thisConnection;

		/// <summary>
		/// Sets up the question asked as a player joins, and leaving a server that requires the mod when it's turned off
		/// </summary>
		/// <param name="entry">The Enabled setting</param>
		/// <param name="configWatcher">The config file's watcher</param>
		public static void Init(ConfigEntry<bool> entry, ConfigWatcher configWatcher)
		{
			enabled = entry;
			watcher = configWatcher;
			JoinPrompt.Init(Plugin.PluginName, NeedsAnswer, OnAnswer);
			entry.SettingChanged += (sender, args) => CheckTurnedOff();
		}

		/// <summary>
		/// Starts a client's connection to a server
		/// </summary>
		public static void OnConnect()
		{
			connected = true;
			thisConnection = false;
		}

		/// <summary>
		/// Forgets the server when leaving it, turning the mod back off when it was on only for this connection
		/// </summary>
		public static void Leave()
		{
			bool wasThisConnection = thisConnection;
			connected = false;
			thisConnection = false;
			JoinPrompt.Forget();
			if (wasThisConnection && enabled != null)
			{
				ModSwitch.Set(enabled.Value);
			}
		}

		/// <summary>
		/// Leaves a server that requires the mod when the player turns it off while on it - in the file or in
		/// Configuration Manager
		/// </summary>
		private static void CheckTurnedOff()
		{
			if (enabled.Value || !connected || !ServerCheck.ServerRequires)
			{
				return;
			}
			thisConnection = false;
			ConnectRefusal.Leave(Plugin.PluginName + " was turned off, and this server requires it", ZNet.ConnectionStatus.ErrorDisconnected);
		}

		/// <summary>
		/// Whether the join waits for the player's answer - while they have the mod off and the server requires it
		/// </summary>
		/// <returns>True to ask</returns>
		private static bool NeedsAnswer()
		{
			return(connected && ServerCheck.ServerRequires && !ModSwitch.IsOn);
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
					enabled.Value = true;
					watcher?.Remember();
					break;
				case JoinPrompt.Answer.ThisConnection:
					thisConnection = true;
					ModSwitch.Set(true);
					Plugin.Log.LogInfo(Plugin.PluginName + " is on while connected to this server, and off again once you leave it");
					break;
				default:
					ConnectRefusal.Leave("This server requires " + Plugin.PluginName + ", which you have turned off", ZNet.ConnectionStatus.ErrorVersion);
					break;
			}
		}
	}
}
