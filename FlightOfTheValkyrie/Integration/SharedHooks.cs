using System.Collections.Generic;
using FlightOfTheValkyrie;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Flight of the Valkyrie adds that's held back in a world whose server doesn't have it
	/// </summary>
	internal static partial class CommandGuard
	{
		/// <summary>
		/// Names its console command, starting "fv_", and the valkyrie, the kinds of her other mods add and her corpse -
		/// it has no raids
		/// </summary>
		/// <param name="commandPrefixes">The starts of its commands' names, added to</param>
		/// <param name="prefabs">Its prefabs and items, added to</param>
		/// <param name="raids">Its raids, added to</param>
		static partial void AddOwned(List<string> commandPrefixes, List<string> prefabs, List<string> raids)
		{
			commandPrefixes.Add(ValkyrieSpawnCommand.CommandPrefix);
			prefabs.Add(ValkyriePrefab.PrefabName);
			prefabs.Add(ValkyrieCorpse.PrefabName);
			prefabs.AddRange(ValkyriePrefab.Kinds.Names());
		}
	}

	/// <summary>
	/// What else Flight of the Valkyrie compares as a player joins - the kinds of valkyrie other mods add (see
	/// ValkyrieApi.AddKind), since a server destroys the valkyries of a kind it doesn't have and a player can't see
	/// them - and what it forgets as it leaves a world
	/// </summary>
	/// <remarks>
	/// Colors, lines and names other mods add don't need to be the same, since each shows without its mod as something
	/// else or as it is
	/// </remarks>
	internal static partial class ServerCheck
	{
		/// <summary>
		/// The client's list of its kinds, with a comma between each, which their names can't have
		/// </summary>
		private const string KindsRpc = "kriona.FlightOfTheValkyrie.Kinds";
		private const char KindsGap = ',';

		/// <summary>
		/// Each connected client's kinds, by its connection, on the server
		/// </summary>
		private static readonly Dictionary<ZRpc, string[]> clientKinds = new Dictionary<ZRpc, string[]>();

		/// <summary>
		/// Listens for a client's kinds
		/// </summary>
		/// <param name="client">The client's connection</param>
		static partial void OnClient(ZRpc client)
		{
			client.Register<string>(KindsRpc, RPC_Kinds);
		}

		/// <summary>
		/// Sends the server this client's kinds
		/// </summary>
		/// <param name="server">The server's connection</param>
		static partial void OnServer(ZRpc server)
		{
			server.Invoke(KindsRpc, string.Join(KindsGap.ToString(), ValkyriePrefab.Kinds.BuiltNames()));
		}

		/// <summary>
		/// Notes a client's kinds, on the server
		/// </summary>
		/// <param name="client">The client's connection</param>
		/// <param name="kinds">The kinds</param>
		private static void RPC_Kinds(ZRpc client, string kinds)
		{
			clientKinds[client] = kinds.Split(new[] { KindsGap }, System.StringSplitOptions.RemoveEmptyEntries);
		}

		/// <summary>
		/// Refuses a player whose kinds aren't the server's
		/// </summary>
		/// <param name="client">The player's connection</param>
		/// <param name="problem">Set to why they can't join, or left null to let them in</param>
		static partial void Compare(ZRpc client, ref string problem)
		{
			problem = AddedKinds.Difference(ValkyriePrefab.Kinds.BuiltNames(), (clientKinds.TryGetValue(client, out string[] kinds) ? kinds : new string[0]));
		}

		/// <summary>
		/// Forgets the kinds of a client that disconnected
		/// </summary>
		/// <param name="client">The client's connection</param>
		static partial void OnClientGone(ZRpc client)
		{
			clientKinds.Remove(client);
		}

		/// <summary>
		/// Forgets the clients' kinds, and where the valkyrie from the end of the game is (see ValkyrieMarker)
		/// </summary>
		static partial void OnLeave()
		{
			clientKinds.Clear();
			ValkyrieMarker.Forget();
		}
	}
}
