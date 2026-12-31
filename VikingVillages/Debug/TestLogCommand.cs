using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The vv_testlog console command, which starts a test run of the village the player is in (see TestLog) - or
	/// spawns a village or a city where they stand for the run to take up, with vv_spawnvillage or
	/// vv_spawncity - stops it and saves its totals, or says how the run is going
	/// </summary>
	internal static class TestLogCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_testlog";

		/// <summary>
		/// What follows start to spawn a village or a city for the run
		/// </summary>
		private const string VillageOption = "village";
		private const string CityOption = "city";

		/// <summary>
		/// How the date and time a run starts or stops are written, the way the run's file has them
		/// </summary>
		private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			// The parameters are written one to a bracket, the way Server Devcommands reads them to count what's given
			new Terminal.ConsoleCommand(Command, "[start/stop] [village/city] [name/seed] [confirm] - starts a test run of the village you're in, or of the next one set up near you, or stops it - start village also spawns a village where you stand for the run, called the name given, and start city a city, with the seed given and confirm to build it on ground a city wouldn't go on (devcommands, single player or host) - each run is saved to a numbered file", Run, optionsFetcher: () => new List<string> { "start", "stop", VillageOption, CityOption, CitySpawnCommand.ConfirmOption });
		}

		/// <summary>
		/// Runs the command - starting a run, stopping it, or saying how it's going with nothing after the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			string action = ((args.Length > 1) ? args[1].ToLowerInvariant() : "");
			if (action == "")
			{
				args.Context.AddString(DebugText.EscapeBackslashes(TestLog.Status()));
			}
			else if (action == "start" && args.Length > 2 && !string.Equals(args[2], VillageOption, System.StringComparison.OrdinalIgnoreCase) && !string.Equals(args[2], CityOption, System.StringComparison.OrdinalIgnoreCase))
			{
				args.Context.AddString("Use " + Command + " start, " + Command + " start " + VillageOption + " [name] to spawn a village for the run, or " + Command + " start " + CityOption + " [seed] [" + CitySpawnCommand.ConfirmOption + "] to spawn a city");
			}
			else if (action == "start")
			{
				Spawn spawn = ((args.Length <= 2) ? Spawn.None : (string.Equals(args[2], CityOption, System.StringComparison.OrdinalIgnoreCase) ? Spawn.City : Spawn.Village));
				Start(args.Context, spawn, ((args.Length > 3) ? string.Join(" ", args.Args, 3, args.Length - 3) : ""));
			}
			else if (action == "stop")
			{
				if (!TestLog.On)
				{
					args.Context.AddString("No test run is going");
					return;
				}
				TestLog.EndRun("by the command");
				args.Context.AddString("Test run stopped at " + System.DateTime.Now.ToString(TimeFormat) + ", saved to " + DebugText.EscapeBackslashes(TestLog.RunFile));
			}
			else
			{
				args.Context.AddString("Use " + Command + " start, " + Command + " stop, or " + Command + " on its own to see how the run is going - vv_quest covers the village's quests");
			}
		}

		/// <summary>
		/// What a run spawns for itself to take up - nothing, a village or a city
		/// </summary>
		private enum Spawn
		{
			None,
			Village,
			City
		}

		/// <summary>
		/// Starts a run of the village the player is in or near, or with none near, of the first one set up near them -
		/// and when asked, spawns a village or a city where they stand for it to take up, once the run has started so its
		/// generation and setup are in its file
		/// </summary>
		/// <param name="context">The console</param>
		/// <param name="spawn">What to spawn for the run</param>
		/// <param name="options">What follows the village or city option - the village's name, or "" to have it named
		/// the usual way, or the city's seed and confirm</param>
		private static void Start(Terminal context, Spawn spawn, string options)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null)
			{
				context.AddString("Load a world first");
				return;
			}
			if (TestLog.On)
			{
				context.AddString("A test run is already going - " + Command + " stop ends it");
				return;
			}
			Village village = Village.Find(player.transform.position);
			if (spawn != Spawn.None)
			{
				string trouble = ((spawn == Spawn.City) ? CitySpawnTrouble(context, village, player.transform.position, ref options) : SpawnTrouble(context, village, player.transform.position, options));
				if (trouble != null)
				{
					context.AddString(trouble);
					return;
				}
			}
			try
			{
				string file = TestLog.BeginRun(village, player.transform.position);
				context.AddString("Test run started at " + System.DateTime.Now.ToString(TimeFormat) +((village == null && spawn == Spawn.None) ? " with no village near - it takes up the first one set up near you" : "") + ", saving to " + DebugText.EscapeBackslashes(file));
				if (TestLog.RunCityWarning != null)
				{
					context.AddString(TestLog.RunCityWarning + ". Run the test in a newly built city instead");
				}
			}
			catch (System.Exception exception)
			{
				TestLog.EndRun("as it couldn't start");
				context.AddString("Couldn't start the test run: " + DebugText.EscapeBackslashes(exception.Message));
				return;
			}
			if (spawn != Spawn.None)
			{
				string command = ((spawn == Spawn.City) ? CitySpawnCommand.Command : VillageSpawnCommand.Command);
				context.TryRunCommand(command + ((options.Length > 0) ? " " + options : ""));
			}
		}

		/// <summary>
		/// Checks whether a village can be spawned where the player stands for a run, before the run starts - with
		/// devcommands on, in single player, as the host or as an admin of the server, with no village near for the run to take up in its place,
		/// away from the world's start, with a farm location to spawn, and a name the village can go by, when one is given
		/// </summary>
		/// <param name="context">The console</param>
		/// <param name="village">The village the player is in or near, or null</param>
		/// <param name="position">Where the player stands</param>
		/// <param name="name">What to call the village spawned, or ""</param>
		/// <returns>Why it can't be, or null when it can</returns>
		private static string SpawnTrouble(Terminal context, Village village, UnityEngine.Vector3 position, string name)
		{
			if (!context.IsCheatsEnabled())
			{
				return("Spawning a village needs devcommands, in single player, as the host or as an admin of the server");
			}
			if (village != null)
			{
				return("There's a village here already, which the run would take up - use " + Command + " start, or move away from it");
			}
			if (StartClearance.NearStart(position))
			{
				return("Too close to the world's start location - move farther away to spawn a village");
			}
			if (VillageSpawnCommand.FarmLocations().Count == 0)
			{
				return("Found no farm location to spawn");
			}
			return((name.Length > 0) ? VillageNames.NameTrouble(name, out string _) : null);
		}

		/// <summary>
		/// Checks whether a city can be spawned where the player stands for a run, before the run starts - with
		/// devcommands on, with no village near for the run to take up in its place, with the city's designs, and only a
		/// seed and confirm given, on ground a city would go on unless confirm is given (see CitySites.GroundProblem), and
		/// never near one of Hildir's locations (see CitySpawnCommand.NearHildir) or near enough another city for a player
		/// running either to run both (see CitySpawnCommand.NearCity)
		/// </summary>
		/// <param name="context">The console</param>
		/// <param name="village">The village the player is in or near, or null</param>
		/// <param name="position">Where the player stands</param>
		/// <param name="options">The city's seed and confirm, as typed, or "" - given a random seed when it has none, so
		/// the city spawned is the one checked</param>
		/// <returns>Why it can't be, or null when it can</returns>
		private static string CitySpawnTrouble(Terminal context, Village village, UnityEngine.Vector3 position, ref string options)
		{
			if (!context.IsCheatsEnabled())
			{
				return("Spawning a city needs devcommands, in single player, as the host or as an admin of the server");
			}
			if (village != null)
			{
				return("There's a village here already, which the run would take up - use " + Command + " start, or move away from it");
			}
			CityDesigns designs = CityDesigns.Get(CityKind.Plains);
			if (designs == null || designs.Missing != null)
			{
				return("A city can't be built: " + ((designs == null) ? "the game's prefabs aren't loaded" : designs.Missing));
			}
			bool confirmed = false;
			int? seed = null;
			foreach (string option in options.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
			{
				if (string.Equals(option, CitySpawnCommand.ConfirmOption, System.StringComparison.OrdinalIgnoreCase))
				{
					confirmed = true;
				}
				else if (int.TryParse(option, out int typed))
				{
					seed = typed;
				}
				else
				{
					return("A city for a run takes only a seed, a whole number, and " + CitySpawnCommand.ConfirmOption);
				}
			}
			if (ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return("Load a world first");
			}
			if (seed == null)
			{
				seed = UnityEngine.Random.Range(1, int.MaxValue);
				options = (seed + " " + options).Trim();
			}
			UnityEngine.Vector3 spot = position;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			CitySize size = CityBuilder.SizeAt(CityKind.Plains, seed.Value, spot);
			string hildir = CitySpawnCommand.NearHildir(spot, size);
			if (hildir != null)
			{
				return(hildir);
			}
			string city = CitySpawnCommand.NearCity(spot, size);
			if (city != null)
			{
				return(city);
			}
			if (confirmed)
			{
				return(null);
			}
			string problem = CitySites.GroundProblem(spot, size);
			return((problem != null) ? "A city wouldn't go here: " + problem + ". Add " + CitySpawnCommand.ConfirmOption + " to build it anyway" : null);
		}
	}
}
