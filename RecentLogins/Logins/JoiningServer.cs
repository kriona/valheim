namespace RecentLogins.Logins
{
	/// <summary>
	/// The server the player last chose to join from the main menu, kept until they're in its world
	/// </summary>
	internal static class JoiningServer
	{
		/// <summary>
		/// The server's kind and address, or empty before any join
		/// </summary>
		public static string Key { get; private set; } = "";

		/// <summary>
		/// The server's name, or its address when it has none
		/// </summary>
		public static string Name { get; private set; } = "";

		/// <summary>
		/// Notes the server being joined, named as the Join menu names it, or as a recent login named it when the Join
		/// menu has no name for it
		/// </summary>
		/// <param name="server">The server</param>
		public static void Set(ServerJoinData server)
		{
			if (!server.IsValid)
			{
				return;
			}
			Key = ServerKey.Make(server);
			string name = ServerNames.Find(server);
			if (string.IsNullOrWhiteSpace(name))
			{
				name = LoginStore.ServerName(Key);
			}
			Name = (string.IsNullOrWhiteSpace(name) ? server.ToString() : name);
		}

		/// <summary>
		/// The server the game is connected to, as noted when it was joined, or the game's own address for it when it was
		/// joined some other way
		/// </summary>
		/// <param name="key">The server's kind and address</param>
		/// <param name="name">The server's name or address</param>
		public static void Current(out string key, out string name)
		{
			if (Key.Length > 0)
			{
				key = Key;
				name = Name;
				return;
			}
			key = ZNet.GetServerString();
			name = ZNet.GetServerString(false);
		}
	}
}
