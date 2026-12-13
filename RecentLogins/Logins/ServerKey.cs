using System;

namespace RecentLogins.Logins
{
	/// <summary>
	/// A server's key in the list - its kind and address, e.g. "Dedicated/1.2.3.4:2456", "SteamUser/7656..." or
	/// "PlayFabUser/ABC123" - which is turned back into the game's join data to join it again
	/// </summary>
	internal static class ServerKey
	{
		/// <summary>
		/// The key for a server the game can join
		/// </summary>
		/// <param name="server">The server's join data</param>
		/// <returns>Its kind and address</returns>
		public static string Make(ServerJoinData server)
		{
			return(server.m_type + "/" + server);
		}

		/// <summary>
		/// Splits a key into the server's kind and its address
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="type">The server's kind</param>
		/// <param name="address">Its address, Steam ID or PlayFab ID</param>
		/// <returns>True when the key names a kind of server the game can join and has an address</returns>
		internal static bool Split(string key, out ServerJoinDataType type, out string address)
		{
			type = ServerJoinDataType.None;
			address = "";
			int slash = (key ?? "").IndexOf('/');
			if (slash <= 0 || slash == key.Length - 1)
			{
				return(false);
			}
			address = key.Substring(slash + 1);
			return(Enum.TryParse(key.Substring(0, slash), false, out type) && Enum.IsDefined(typeof(ServerJoinDataType), type) && type != ServerJoinDataType.None);
		}

		/// <summary>
		/// Turns a key back into the game's join data
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="server">The server's join data</param>
		/// <returns>True when the key names a server the game can join</returns>
		public static bool TryParse(string key, out ServerJoinData server)
		{
			server = ServerJoinData.None;
			if (!Split(key, out ServerJoinDataType type, out string address))
			{
				return(false);
			}
			if (type == ServerJoinDataType.Dedicated)
			{
				ServerJoinDataDedicated dedicated = new ServerJoinDataDedicated(address);
				if (string.IsNullOrEmpty(dedicated.GetHost()))
				{
					return(false);
				}
				server = new ServerJoinData(dedicated);
			}
			else if (type == ServerJoinDataType.SteamUser)
			{
				if (!ulong.TryParse(address, out ulong steamId))
				{
					return(false);
				}
				server = new ServerJoinData(new ServerJoinDataSteamUser(steamId));
			}
			else if (type == ServerJoinDataType.PlayFabUser)
			{
				server = new ServerJoinData(new ServerJoinDataPlayFabUser(address));
			}
			return(server.IsValid);
		}
	}
}
