using HarmonyLib;
using Kriona.Shared;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Sets up the server check on each new connection
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.OnNewConnection))]
	[KeepPatched]
	internal static class ServerCheckConnectionPatch
	{
		/// <summary>
		/// Registers the check's messages, and says hello from a client, before the game sends its own handshake
		/// </summary>
		/// <param name="peer">The other end of the connection</param>
		private static void Prefix(ZNetPeer peer)
		{
			ServerCheck.OnNewConnection(peer);
		}
	}

	/// <summary>
	/// Refuses a joining player without the server's version of the mod
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.RPC_PeerInfo))]
	[KeepPatched]
	internal static class ServerCheckPeerInfoPatch
	{
		/// <summary>
		/// Stops the game letting the player in when the server refuses them
		/// </summary>
		/// <param name="__instance">The network manager</param>
		/// <param name="rpc">The player's connection</param>
		/// <returns>False to skip the game's own handling</returns>
		private static bool Prefix(ZNet __instance, ZRpc rpc)
		{
			return(!__instance.IsServer() || ServerCheck.Allow(rpc));
		}
	}

	/// <summary>
	/// Forgets the server when leaving a world
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.OnDestroy))]
	[KeepPatched]
	internal static class ServerCheckLeavePatch
	{
		/// <summary>
		/// Forgets whether the server requires the mod, and turns it back off when it was on only for this connection
		/// </summary>
		private static void Postfix()
		{
			ServerCheck.Clear();
		}
	}
}
