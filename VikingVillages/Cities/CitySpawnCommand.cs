using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_spawncity console command, for trying out cities - saving a city's anchor where the player stands,
	/// with its plaza there, to be built once its ground loads (see CityBuilder) - or with the layout option, only its
	/// buildings, never becoming a village. It refuses a spot whose ground a city couldn't be placed on in a world (see
	/// CitySites.GroundProblem), saying why, unless the confirm option is given
	/// </summary>
	internal static class CitySpawnCommand
	{
		/// <summary>
		/// The command's name, the option that builds only the city's layout, and the one that builds it on ground a
		/// city wouldn't go on
		/// </summary>
		internal const string Command = "kri_vv_spawncity";
		internal const string LayoutOption = "layout";
		internal const string ConfirmOption = "confirm";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[seed] [layout] [confirm] - starts a city with its plaza where you stand, leveling the ground, digging the moat and building it once all of its ground has loaded - a seed lays it out the same each time, layout builds only its buildings, with no Vikings, village or portal links, and confirm builds it on ground a world's cities wouldn't go on", Run, isCheat: true, optionsFetcher: () => new System.Collections.Generic.List<string> { LayoutOption, ConfirmOption });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZoneSystem.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			CityDesigns designs = CityDesigns.Get();
			if (designs == null || designs.Missing != null)
			{
				args.Context.AddString("A city can't be built: " + ((designs == null) ? "the game's prefabs aren't loaded" : designs.Missing));
				return;
			}
			int seed = Random.Range(1, int.MaxValue);
			bool layout = false;
			bool confirmed = false;
			for (int i = 1; i < args.Length; i++)
			{
				if (string.Equals(args[i], LayoutOption, System.StringComparison.OrdinalIgnoreCase))
				{
					layout = true;
				}
				else if (string.Equals(args[i], ConfirmOption, System.StringComparison.OrdinalIgnoreCase))
				{
					confirmed = true;
				}
				else if (!int.TryParse(args[i], out seed))
				{
					args.Context.AddString("The seed has to be a whole number");
					return;
				}
			}
			Vector3 spot = player.transform.position;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			string problem = CitySites.GroundProblem(spot);
			if (problem != null && !confirmed)
			{
				args.Context.AddString("A city wouldn't go here: " + problem + ". Add " + ConfirmOption + " to build it anyway");
				return;
			}
			if (CityAnchor.Save(spot, seed, layout) == null)
			{
				args.Context.AddString("Couldn't find the city's anchor's prefab");
				return;
			}
			string message = "Started a " + (layout ? "city's layout" : "city") + " at " + spot.ToString("F0") + " with seed " + seed + ((problem != null) ? ", though " + problem : "") + " - it's built once all of its ground has loaded, so stay near its middle";
			Plugin.Log.LogInfo("City: " + message);
			args.Context.AddString(message);
		}
	}
}
