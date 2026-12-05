using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_spawncity console command, for trying out cities - saving a city's anchor where the player stands,
	/// with its plaza there, to be built once its ground loads (see CityBuilder)
	/// </summary>
	internal static class CitySpawnCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_spawncity";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[seed] - starts a city with its plaza where you stand, leveling the ground, digging the moat and building it once all of its ground has loaded - a seed lays it out the same each time", Run, isCheat: true);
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
			if (args.Length > 1 && !int.TryParse(args[1], out seed))
			{
				args.Context.AddString("The seed has to be a whole number");
				return;
			}
			Vector3 spot = player.transform.position;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			if (CityAnchor.Save(spot, seed) == null)
			{
				args.Context.AddString("Couldn't find the city's anchor's prefab");
				return;
			}
			string message = "Started a city at " + spot.ToString("F0") + " with seed " + seed + " - it's built once all of its ground has loaded, so stay near its middle";
			Plugin.Log.LogInfo("City: " + message);
			args.Context.AddString(message);
		}
	}
}
