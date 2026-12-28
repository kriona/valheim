using System;
using System.Collections.Generic;
using System.Linq;

namespace Kriona.Modding
{
	/// <summary>
	/// Compares what other mods add with the server's as a player joins, for what has to be the same in everyone's game,
	/// by its names - so a player missing some of it, or with some the server doesn't have, is turned away and told which
	/// </summary>
	internal class AddedCheck
	{
		/// <summary>
		/// What's between the names a client sends, which no name can have
		/// </summary>
		internal const char Gap = ',';

		/// <summary>
		/// The RPC a client sends its names by, and what lists this game's
		/// </summary>
		private readonly string rpcName;
		private readonly Func<List<string>> own;

		/// <summary>
		/// Each connected client's names, by its connection, on the server
		/// </summary>
		private readonly Dictionary<ZRpc, string[]> clients = new Dictionary<ZRpc, string[]>();

		/// <summary>
		/// Makes a check
		/// </summary>
		/// <param name="rpcName">The RPC a client sends its names by</param>
		/// <param name="own">Lists the names of what's added in this game</param>
		public AddedCheck(string rpcName, Func<List<string>> own)
		{
			this.rpcName = rpcName;
			this.own = own;
		}

		/// <summary>
		/// Listens for a client's names, on the server
		/// </summary>
		/// <param name="client">The client's connection</param>
		public void Listen(ZRpc client)
		{
			client.Register<string>(rpcName, OnNames);
		}

		/// <summary>
		/// Sends the server this client's names
		/// </summary>
		/// <param name="server">The server's connection</param>
		public void Send(ZRpc server)
		{
			server.Invoke(rpcName, string.Join(Gap.ToString(), own()));
		}

		/// <summary>
		/// Notes a client's names, on the server
		/// </summary>
		/// <param name="client">The client's connection</param>
		/// <param name="names">The names</param>
		private void OnNames(ZRpc client, string names)
		{
			clients[client] = names.Split(new[] { Gap }, StringSplitOptions.RemoveEmptyEntries);
		}

		/// <summary>
		/// Compares a joining player's names with the server's
		/// </summary>
		/// <param name="client">The player's connection</param>
		/// <returns>What the player is told, or null when they're the same</returns>
		public string Compare(ZRpc client)
		{
			return(Difference(own(), (clients.TryGetValue(client, out string[] names) ? names : new string[0])));
		}

		/// <summary>
		/// Forgets the names of a client that disconnected
		/// </summary>
		/// <param name="client">The client's connection</param>
		public void Forget(ZRpc client)
		{
			clients.Remove(client);
		}

		/// <summary>
		/// Forgets every client's names, as the world is left
		/// </summary>
		public void Clear()
		{
			clients.Clear();
		}

		/// <summary>
		/// Compares two lists of names, whatever order they're in
		/// </summary>
		/// <param name="server">The server's names</param>
		/// <param name="client">The player's names</param>
		/// <returns>What the player is told, naming each only one of them has, or null when they're the same</returns>
		public static string Difference(ICollection<string> server, ICollection<string> client)
		{
			string[] missing = server.Except(client).ToArray();
			string[] extra = client.Except(server).ToArray();
			List<string> problems = new List<string>();
			if (missing.Length > 0)
			{
				problems.Add("This server requires the mod that adds " + string.Join(", ", missing) + ", and you don't have it");
			}
			if (extra.Length > 0)
			{
				problems.Add("This server doesn't have the mod that adds " + string.Join(", ", extra) + ", and you do");
			}
			return(((problems.Count > 0) ? string.Join("\n", problems) : null));
		}
	}
}
