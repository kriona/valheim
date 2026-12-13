namespace RecentLogins.Logins
{
	/// <summary>
	/// The names the Join menu shows for servers - those kept with its favorite and recent servers, or the newer name a
	/// server gives itself online
	/// </summary>
	internal static class ServerNames
	{
		/// <summary>
		/// The Join menu's lists of servers whose saved names are loaded
		/// </summary>
		private static readonly string[] ServerLists = { "favorite", "recent" };

		/// <summary>
		/// The main menu the lists' names were last loaded for, as the game forgets them when the menu's scene unloads
		/// </summary>
		private static FejdStartup loadedFor;

		/// <summary>
		/// The name the Join menu shows for a server, loading the names kept with its lists the first time on each
		/// main menu
		/// </summary>
		/// <param name="server">The server</param>
		/// <returns>The server's name, or null when it has none or the main menu isn't open</returns>
		public static string Find(ServerJoinData server)
		{
			FejdStartup menu = FejdStartup.instance;
			if (menu == null || !server.IsValid)
			{
				return(null);
			}
			if (loadedFor != menu)
			{
				loadedFor = menu;
				Load();
			}
			if (!MultiBackendMatchmaking.TryGetServerName(server, out string name) || string.IsNullOrWhiteSpace(name))
			{
				return(null);
			}
			return(name);
		}

		/// <summary>
		/// Reads the Join menu's lists of servers as the menu does, which hands the name kept with each to the game's
		/// lookup of server names
		/// </summary>
		private static void Load()
		{
			foreach (string list in ServerLists)
			{
				LocalServerList servers = new LocalServerList(null, ServerListGui.GetServerListLocations(list));
				servers.Dispose();
			}
		}
	}
}
