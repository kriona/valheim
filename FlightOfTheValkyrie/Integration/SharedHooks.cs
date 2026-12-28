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
	/// What Flight of the Valkyrie forgets as it leaves a world
	/// </summary>
	internal static partial class ServerCheck
	{
		/// <summary>
		/// Forgets where the valkyrie from the end of the game is (see ValkyrieMarker)
		/// </summary>
		static partial void OnLeave()
		{
			ValkyrieMarker.Forget();
		}
	}
}
