using Kriona.Join;
using Kriona.Shared;

namespace TweakStats
{
	/// <summary>
	/// What happens to Enabled on a server that requires the mod - asking a player who has it off whether to turn it
	/// on as they join (see JoinPrompt), and leaving the server when they turn it off while on it
	/// </summary>
	/// <remarks>
	/// The server answers whether it requires the mod as soon as the client connects (see ServerSync), before the join
	/// reaches the PeerInfo the question holds back. Yes writes Enabled = true to the config file. Only For This
	/// Connection turns the mod on without changing the file, so it's off again once the player leaves, and the file
	/// still says false if the game never gets to leave, as in a power cut. Either sends the mod's version before the
	/// join goes on, so the server lets the player in. No leaves the server. Turning it off while on the server, in the
	/// file or in Configuration Manager, leaves the server too
	/// </remarks>
	internal static class JoinChoice
	{
		/// <summary>
		/// Whether this client is connecting to or playing on a server
		/// </summary>
		private static bool connected;

		/// <summary>
		/// The server's connection, while connected
		/// </summary>
		private static ZRpc serverRpc;

		/// <summary>
		/// Whether the server this client is connected to said it requires the mod
		/// </summary>
		public static bool ServerRequires { get; private set; }

		/// <summary>
		/// Set once the player chose Only For This Connection, keeping the mod on while the config file has it off
		/// </summary>
		public static bool ThisConnection { get; private set; }

		/// <summary>
		/// Sets up the question asked as a player joins
		/// </summary>
		public static void Init()
		{
			JoinPrompt.Init(Plugin.PluginName, NeedsAnswer, OnAnswer);
		}

		/// <summary>
		/// Starts a client's connection to a server
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		public static void OnConnect(ZRpc rpc)
		{
			connected = true;
			serverRpc = rpc;
			ServerRequires = false;
			ThisConnection = false;
		}

		/// <summary>
		/// Notes whether the server requires the mod, as it answered
		/// </summary>
		/// <param name="requires">True when it does</param>
		public static void OnServerRequires(bool requires)
		{
			ServerRequires = requires;
		}

		/// <summary>
		/// Forgets the server when leaving it, turning the mod back off when it was on only for this connection
		/// </summary>
		public static void Leave()
		{
			bool wasThisConnection = ThisConnection;
			connected = false;
			serverRpc = null;
			ServerRequires = false;
			ThisConnection = false;
			JoinPrompt.Forget();
			if (wasThisConnection)
			{
				Tweaks.SyncEnabledEntry();
				if (ModSwitch.IsOn != Tweaks.Enabled)
				{
					ModSwitch.Set(Tweaks.Enabled);
				}
			}
		}

		/// <summary>
		/// Whether the mod is to be on - when the config file has it on, or the player chose to turn it on for this
		/// connection
		/// </summary>
		/// <param name="fileEnabled">Whether the config file has it on</param>
		/// <returns>True for on</returns>
		public static bool WantsOn(bool fileEnabled)
		{
			return(fileEnabled || ThisConnection);
		}

		/// <summary>
		/// Leaves a server that requires the mod when the player turned it off in the config file while on it
		/// </summary>
		/// <param name="wasEnabled">Whether the file had it on before it was read again</param>
		/// <param name="nowEnabled">Whether it has it on now</param>
		public static void CheckFileChanged(bool wasEnabled, bool nowEnabled)
		{
			if (connected && ServerRequires && wasEnabled && !nowEnabled)
			{
				LeaveTurnedOff();
			}
		}

		/// <summary>
		/// Leaves a server that requires the mod when the player turned it off in Configuration Manager while on it
		/// </summary>
		/// <param name="value">The entry's new value</param>
		public static void CheckEntryChanged(bool value)
		{
			if (!value && connected && ServerRequires && ModSwitch.IsOn)
			{
				ThisConnection = false;
				LeaveTurnedOff();
			}
		}

		/// <summary>
		/// Leaves the server, saying the mod was turned off
		/// </summary>
		private static void LeaveTurnedOff()
		{
			ConnectRefusal.Leave(Plugin.PluginName + " was turned off, and this server requires it", ZNet.ConnectionStatus.ErrorDisconnected);
		}

		/// <summary>
		/// Whether the join waits for the player's answer - while they have the mod off and the server requires it
		/// </summary>
		/// <returns>True to ask</returns>
		private static bool NeedsAnswer()
		{
			return(connected && ServerRequires && !ModSwitch.IsOn);
		}

		/// <summary>
		/// Turns the mod on for good or for this connection, sending its version so the server lets the player in, or
		/// leaves the server, as the player chose
		/// </summary>
		/// <param name="answer">What they chose</param>
		private static void OnAnswer(JoinPrompt.Answer answer)
		{
			switch (answer)
			{
				case JoinPrompt.Answer.Yes:
					Tweaks.SetEnabled(true);
					ServerSync.SendVersion(serverRpc);
					break;
				case JoinPrompt.Answer.ThisConnection:
					ThisConnection = true;
					Tweaks.SyncEnabledEntry();
					ModSwitch.Set(true);
					ServerSync.SendVersion(serverRpc);
					Plugin.Log.LogInfo(Plugin.PluginName + " is on while connected to this server, and off again once you leave it");
					break;
				default:
					ConnectRefusal.Leave("This server requires " + Plugin.PluginName + ", which you have turned off", ZNet.ConnectionStatus.ErrorVersion);
					break;
			}
		}
	}
}
