namespace VikingVillages
{
	/// <summary>
	/// Who may have the server do what a console command asks of it - the host's own game, and a peer on the server's
	/// admin list, as the game checks for its own admin commands
	/// </summary>
	internal static class CommandAdmin
	{
		/// <summary>
		/// What the server answers a peer who isn't one of its admins
		/// </summary>
		public const string NotAdmin = "Only an admin of the server can do that";

		/// <summary>
		/// Checks, on the server, whether a request came from an admin of it - or from the server's own game, for the host
		/// </summary>
		/// <param name="sender">The peer who sent it</param>
		/// <returns>True when they're an admin</returns>
		public static bool IsAdmin(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return(false);
			}
			if (sender == ZDOMan.GetSessionID())
			{
				return(true);
			}
			ZNetPeer peer = ZNet.instance.GetPeer(sender);
			return(peer != null && peer.m_rpc != null && ZNet.instance.ListContainsId(ZNet.instance.m_adminList, peer.m_rpc.GetSocket().GetHostName()));
		}
	}
}
