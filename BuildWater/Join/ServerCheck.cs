using System.Collections.Generic;
using Kriona.Shared;

namespace BuildWater
{
	/// <summary>
	/// Keeps players without the server's version of the mod out of a world whose server has it on, and keeps the water
	/// pieces off the hammer in a world whose server doesn't run it
	/// </summary>
	/// <remarks>
	/// A client says hello with its version as soon as it connects, before the game's own handshake, also while it has
	/// the mod off, and a server with the same version answers whether it requires the mod, so the answer reaches the
	/// client before it sends its PeerInfo. The server refuses a joining player whose hello didn't come or came with
	/// another version while it has the mod on, since its water is only water to a player with the same version. A
	/// player who has the mod off is asked whether to turn it on (see JoinChoice). Single player, hosting and a dedicated
	/// server always count as running the mod, since the game running them is the server
	/// </remarks>
	internal static class ServerCheck
	{
		/// <summary>
		/// The client's hello and the server's answer
		/// </summary>
		private const string HelloRpc = Plugin.PluginGuid + ".Hello";
		private const string WelcomeRpc = Plugin.PluginGuid + ".Welcome";

		/// <summary>
		/// Whether the server this client is connected to answered its hello, saying it has the mod on
		/// </summary>
		private static bool serverRequires;

		/// <summary>
		/// The version each connected client said hello with, by its connection, on the server
		/// </summary>
		private static readonly Dictionary<ZRpc, string> clientVersions = new Dictionary<ZRpc, string>();

		/// <summary>
		/// Whether the server this client is connected to requires the mod - it has the same version and has it on
		/// </summary>
		public static bool ServerRequires
		{
			get
			{
				return(serverRequires);
			}
		}

		/// <summary>
		/// Whether the world being played runs the mod - this game is its server, or the server requires the mod
		/// </summary>
		public static bool Active
		{
			get
			{
				return(ZNet.instance != null && (ZNet.instance.IsServer() || serverRequires));
			}
		}

		/// <summary>
		/// Sets up a new connection - a server listens for the client's hello, and a client listens for the server's
		/// answer and says hello, before the game's own handshake so the answer arrives before the join reaches the
		/// PeerInfo that JoinChoice may hold back to ask the player a question
		/// </summary>
		/// <param name="peer">The other end of the connection</param>
		public static void OnNewConnection(ZNetPeer peer)
		{
			if (ZNet.instance.IsServer())
			{
				peer.m_rpc.Register<string>(HelloRpc, RPC_Hello);
				return;
			}
			serverRequires = false;
			JoinChoice.OnConnect();
			peer.m_rpc.Register<string, bool>(WelcomeRpc, RPC_Welcome);
			peer.m_rpc.Invoke(HelloRpc, Plugin.PluginVersion);
		}

		/// <summary>
		/// Checks a joining player before the server lets them in, refusing one without the server's version of the mod
		/// while it's turned on
		/// </summary>
		/// <param name="rpc">The player's connection</param>
		/// <returns>True to let them in</returns>
		public static bool Allow(ZRpc rpc)
		{
			if (!ModSwitch.IsOn)
			{
				return(true);
			}
			string player = rpc.GetSocket().GetHostName();
			string required = "This server requires " + Plugin.PluginName + " " + Plugin.PluginVersion;
			if (!clientVersions.TryGetValue(rpc, out string version))
			{
				Plugin.Log.LogWarning("Refused " + player + ", who doesn't have " + Plugin.PluginName + ", which this server requires");
				ConnectRefusal.Refuse(rpc, required + ", and you don't have it");
				return(false);
			}
			if (version != Plugin.PluginVersion)
			{
				Plugin.Log.LogWarning("Refused " + player + ", who has " + Plugin.PluginName + " " + version + ", since this server has " + Plugin.PluginVersion);
				ConnectRefusal.Refuse(rpc, required + ", and you have " + version);
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Forgets the server, and the versions of its clients, when leaving a world
		/// </summary>
		public static void Clear()
		{
			serverRequires = false;
			clientVersions.Clear();
			JoinChoice.Leave();
		}

		/// <summary>
		/// Records a joining client's version and, when it's the server's, answers whether the server requires the mod,
		/// on the server
		/// </summary>
		/// <param name="rpc">The client's connection</param>
		/// <param name="version">The client's version of the mod</param>
		private static void RPC_Hello(ZRpc rpc, string version)
		{
			ForgetDisconnected();
			clientVersions[rpc] = version;
			if (version == Plugin.PluginVersion)
			{
				rpc.Invoke(WelcomeRpc, Plugin.PluginVersion, ModSwitch.IsOn);
			}
		}

		/// <summary>
		/// Notes whether the server requires the mod, as it answered, on a client
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		/// <param name="version">The server's version of the mod</param>
		/// <param name="requires">Whether the server has the mod on</param>
		private static void RPC_Welcome(ZRpc rpc, string version, bool requires)
		{
			serverRequires = requires;
			if (requires)
			{
				Plugin.Log.LogInfo("The server has " + Plugin.PluginName + " " + version + " on, so it runs in this world");
			}
			WaterPieces.Refresh();
		}

		/// <summary>
		/// Removes the versions of clients that have since disconnected, so a long-running server doesn't keep them
		/// </summary>
		private static void ForgetDisconnected()
		{
			HashSet<ZRpc> connected = new HashSet<ZRpc>();
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				connected.Add(peer.m_rpc);
			}
			List<ZRpc> gone = new List<ZRpc>();
			foreach (ZRpc rpc in clientVersions.Keys)
			{
				if (!connected.Contains(rpc))
				{
					gone.Add(rpc);
				}
			}
			foreach (ZRpc rpc in gone)
			{
				clientVersions.Remove(rpc);
			}
		}
	}
}
