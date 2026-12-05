using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_spawncity console command, for trying out cities - saving a city's anchor where the player stands,
	/// with its plaza there, to be built once its ground loads (see CityBuilder) - or with the layout option, only its
	/// buildings, never becoming a village
	/// </summary>
	internal static class CitySpawnCommand
	{
		/// <summary>
		/// The command's name, and the option that builds only the city's layout
		/// </summary>
		private const string Command = "kri_vv_spawncity";
		private const string LayoutOption = "layout";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[seed] [layout] - starts a city with its plaza where you stand, leveling the ground, digging the moat and building it once all of its ground has loaded - a seed lays it out the same each time, and layout builds only its buildings, with no Vikings, village or portal links", Run, isCheat: true, optionsFetcher: () => new System.Collections.Generic.List<string> { LayoutOption });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZoneSystem.instance == null || ZNetScene.instance == null)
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
			for (int i = 1; i < args.Length; i++)
			{
				if (string.Equals(args[i], LayoutOption, System.StringComparison.OrdinalIgnoreCase))
				{
					layout = true;
				}
				else if (!int.TryParse(args[i], out seed))
				{
					args.Context.AddString("The seed has to be a whole number");
					return;
				}
			}
			Vector3 spot = player.transform.position;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			if (CityAnchor.Save(spot, seed, layout) == null)
			{
				args.Context.AddString("Couldn't find the city's anchor's prefab");
				return;
			}
			string message = "Started a " + (layout ? "city's layout" : "city") + " at " + spot.ToString("F0") + " with seed " + seed + " - it's built once all of its ground has loaded, so stay near its middle";
			Plugin.Log.LogInfo("City: " + message);
			args.Context.AddString(message);
		}
	}
}
