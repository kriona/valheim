using System.Collections.Generic;
using Kriona.Shared;

namespace TweakStats
{
	/// <summary>
	/// Sends a server's config to the players who join it, and refuses players without a matching version of the mod
	/// when the server requires it
	/// </summary>
	/// <remarks>
	/// A joining client asks whether the server requires the mod and, while it's on, sends its version, as soon as it
	/// connects and before the game's own handshake, so both reach the server before the client's PeerInfo and the
	/// server's answer reaches the client before it sends it - a client with the mod off is asked whether to turn it on
	/// (see JoinChoice). The server sends its config once the player is in, and again whenever its config file changes
	/// </remarks>
	public static class ServerSync
	{
		private const string VersionRpc = Plugin.PluginGuid + ".Version";
		private const string ConfigRpc = Plugin.PluginGuid + ".Config";
		private const string AskRpc = Plugin.PluginGuid + ".Ask";
		private const string RequiresRpc = Plugin.PluginGuid + ".Requires";

		/// <summary>
		/// The version each connected client with the mod sent, by its connection
		/// </summary>
		private static readonly Dictionary<ZRpc, string> clientVersions = new Dictionary<ZRpc, string>();

		/// <summary>
		/// Sets up a new connection - a server listens for the client's question and version, and a client listens for
		/// the server's answer and config, asks whether the server requires the mod and, while the mod is on, sends its
		/// version
		/// </summary>
		/// <param name="peer">The other end of the connection</param>
		public static void OnNewConnection(ZNetPeer peer)
		{
			if (ZNet.instance.IsServer())
			{
				peer.m_rpc.Register<string>(VersionRpc, RPC_Version);
				peer.m_rpc.Register(AskRpc, RPC_Ask);
				return;
			}
			JoinChoice.OnConnect(peer.m_rpc);
			peer.m_rpc.Register<ZPackage>(ConfigRpc, RPC_Config);
			peer.m_rpc.Register<bool>(RequiresRpc, RPC_Requires);
			peer.m_rpc.Invoke(AskRpc);
			if (ModSwitch.IsOn)
			{
				SendVersion(peer.m_rpc);
			}
		}

		/// <summary>
		/// Sends the mod's version to the server, so it lets the player in when it requires the mod
		/// </summary>
		/// <param name="rpc">The server's connection, or null</param>
		public static void SendVersion(ZRpc rpc)
		{
			if (rpc != null && rpc.IsConnected())
			{
				rpc.Invoke(VersionRpc, Plugin.PluginVersion);
			}
		}

		/// <summary>
		/// Checks a joining player before the server lets them in
		/// </summary>
		/// <param name="rpc">The player's connection</param>
		/// <returns>True to let them in, false when the server requires the mod and they don't have a matching version</returns>
		public static bool Allow(ZRpc rpc)
		{
			if (!Tweaks.RequireMod)
			{
				return(true);
			}
			string player = rpc.GetSocket().GetHostName();
			string required = "This server requires " + Plugin.PluginName + " " + MinorVersion(Plugin.PluginVersion);
			if (!clientVersions.TryGetValue(rpc, out string version))
			{
				Plugin.Log.LogWarning("Refused " + player + ", who doesn't have " + Plugin.PluginName + ", which this server requires");
				ConnectRefusal.Refuse(rpc, required + ", and you don't have it");
				return(false);
			}
			if (!SameMinorVersion(version, Plugin.PluginVersion))
			{
				Plugin.Log.LogWarning("Refused " + player + ", who has " + Plugin.PluginName + " " + version + ", since this server has " + Plugin.PluginVersion);
				ConnectRefusal.Refuse(rpc, required + ", and you have " + version);
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Sends the server's config to a player who was just let in, when they have the mod
		/// </summary>
		/// <param name="rpc">The player's connection</param>
		public static void SendConfig(ZRpc rpc)
		{
			if (!clientVersions.ContainsKey(rpc))
			{
				return;
			}
			ZPackage package = new ZPackage();
			package.Write(Tweaks.LocalText);
			rpc.Invoke(ConfigRpc, package);
		}

		/// <summary>
		/// Sends the server's config to every connected player with the mod, after the config file changes
		/// </summary>
		public static void SendConfigToAll()
		{
			if (ZNet.instance == null)
			{
				return;
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.m_rpc != null && peer.m_uid != 0)
				{
					SendConfig(peer.m_rpc);
				}
			}
		}

		/// <summary>
		/// Forgets every connection's version when the game leaves the world
		/// </summary>
		public static void Clear()
		{
			clientVersions.Clear();
		}

		/// <summary>
		/// Tells a joining client whether the server requires the mod - while the mod is on and its config says so
		/// </summary>
		/// <param name="rpc">The client's connection</param>
		private static void RPC_Ask(ZRpc rpc)
		{
			rpc.Invoke(RequiresRpc, Tweaks.RequireMod && ModSwitch.IsOn);
		}

		/// <summary>
		/// Notes whether the server requires the mod, on a client
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		/// <param name="requires">True when it does</param>
		private static void RPC_Requires(ZRpc rpc, bool requires)
		{
			JoinChoice.OnServerRequires(requires);
		}

		/// <summary>
		/// Records the version a joining client sent
		/// </summary>
		/// <param name="rpc">The client's connection</param>
		/// <param name="version">The client's version of the mod</param>
		private static void RPC_Version(ZRpc rpc, string version)
		{
			ForgetDisconnected();
			clientVersions[rpc] = version;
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

		/// <summary>
		/// Switches to the config the server sent
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		/// <param name="package">The server's config file</param>
		private static void RPC_Config(ZRpc rpc, ZPackage package)
		{
			Tweaks.UseServerConfig(package.ReadString());
		}

		/// <summary>
		/// Whether two versions share their major and minor numbers, so 1.2.0 and 1.2.3 can play together
		/// </summary>
		/// <param name="a">The first version</param>
		/// <param name="b">The second version</param>
		/// <returns>True when the major and minor numbers match</returns>
		private static bool SameMinorVersion(string a, string b)
		{
			return(MinorVersion(a) == MinorVersion(b));
		}

		/// <summary>
		/// A version's major and minor numbers
		/// </summary>
		/// <param name="version">The version, e.g. 1.2.3</param>
		/// <returns>The major and minor numbers, e.g. 1.2</returns>
		private static string MinorVersion(string version)
		{
			string[] parts = version.Split('.');
			return((parts.Length >= 2) ? parts[0] + "." + parts[1] : version);
		}
	}
}
